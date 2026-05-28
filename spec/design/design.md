# **1. 实现模型**

## **1.1 上下文视图**

### 系统上下文

AutoFileBackupSystem v2.3 BackupEngine优化在以下系统上下文中运行：

```
┌─────────────────────────────────────────────────────────────────────┐
│                    AutoFileBackupSystem v2.3                        │
│                                                                     │
│  ┌──────────────┐    ┌──────────────────────────────────────────┐  │
│  │  WPF 客户端   │    │          BackupEngine v2.3 核心层        │  │
│  │ MainWindow    │◄──│                                      │  │
│  │ BackupService │───│  ┌──────────┐  ┌──────────┐  ┌──────┐ │  │
│  └──────┬───────┘    │  │ 事件驱动  │  │ 并发复制  │  │缓存层│ │  │
│         │            │  │ 管道     │  │ WorkerPool│  │Hash  │ │  │
│         │            │  │ FSW→Q→D │  │ Channel  │  │Cache │ │  │
│         │            │  └──────────┘  └──────────┘  └──────┘ │  │
│         │            └──────────────────────────────────────────┘  │
│         │                                                          │
│         ▼                                                          │
│  ┌──────────────┐    ┌──────────────┐                             │
│  │  SignalR     │───▶│ ASP.NET Core │                             │
│  │  连接层      │    │   服务端     │                             │
│  └──────────────┘    └──────────────┘                             │
└─────────────────────────────────────────────────────────────────────┘
         │                    │                    │
         ▼                    ▼                    ▼
  ┌────────────┐    ┌────────────────┐    ┌──────────────┐
  │ Windows    │    │ 网络共享存储   │    │  SQLite      │
  │ NTFS 文件  │    │ (SMB/CIFS)    │    │ (EF Core)    │
  │ 系统       │    │                │    │              │
  └────────────┘    └────────────────┘    └──────────────┘
```

### 外部依赖关系

| 外部系统 | 交互方式 | 数据方向 | 协议/接口 |
|---------|---------|---------|-----------|
| Windows NTFS | FileSystemWatcher事件 | 推（事件源） | Created/Changed/Renamed/Deleted |
| Windows NTFS | Directory.EnumerateFiles | 拉（流式枚举） | IEnumerable<string> |
| Windows NTFS | File.Copy / CopyToAsync | 推（写入） | FileStream |
| 网络共享存储 | File.Copy / CopyToAsync | 推（写入） | UNC路径 + FileStream |
| SignalR服务端 | HubConnection | 推（进度/告警） | ReportProgressAsync/ReportAlarmAsync |
| .hashcache.json | File.ReadAllText/WriteAllText | 读/写 | JSON序列化 |
| .backup-manifest.json | File.ReadAllText/WriteAllText | 读/写 | JSON序列化 |

## **1.2 服务/组件总体架构**

### 架构总览图

```
┌───────────────────────────────────────────────────────────────────────────────┐
│                         BackupEngine v2.3 架构                                │
│                                                                               │
│  ┌─ 事件采集层 ─────────────────────────────────────────────────────────────┐ │
│  │                                                                         │ │
│  │  ┌──────────────────┐    ┌──────────────────┐                          │ │
│  │  │ FileSystemWatcher │───▶│  EventQueue      │                          │ │
│  │  │ (IChangeDetector) │    │ (Channel<...>)   │                          │ │
│  │  └──────────────────┘    └────────┬─────────┘                          │ │
│  │                                    │                                    │ │
│  │                                    ▼                                    │ │
│  │                           ┌──────────────────┐                         │ │
│  │                           │ EventDebouncer   │                         │ │
│  │                           │ (防抖合并器)      │                         │ │
│  │                           └────────┬─────────┘                         │ │
│  └────────────────────────────────────┼────────────────────────────────────┘ │
│                                        │                                     │
│  ┌─ 任务调度层 ───────────────────────┼────────────────────────────────────┐ │
│  │                                    ▼                                    │ │
│  │  ┌──────────────────────────────────────────────────┐                  │ │
│  │  │            IncrementalTaskChannel                 │                  │ │
│  │  │     (Channel<IncrementalTask>, 优先级排序)        │                  │ │
│  │  └──────────────────────┬───────────────────────────┘                  │ │
│  │                          │                                             │ │
│  │                          ▼                                             │ │
│  │  ┌──────────────────────────────────────────────────┐                  │ │
│  │  │              WorkerPool                           │                  │ │
│  │  │  ┌────────┐ ┌────────┐     ┌────────┐           │                  │ │
│  │  │  │Worker 1│ │Worker 2│ ... │Worker N│           │                  │ │
│  │  │  └────────┘ └────────┘     └────────┘           │                  │ │
│  │  └──────────────────────────────────────────────────┘                  │ │
│  └───────────────────────────────────────────────────────────────────────┘ │
│                                        │                                     │
│  ┌─ 执行与存储层 ─────────────────────┼────────────────────────────────────┐ │
│  │                                    ▼                                    │ │
│  │  ┌────────────────┐  ┌────────────────┐  ┌──────────────────────┐     │ │
│  │  │ FileCopier     │  │ HashCacheStore │  │ ManifestStore        │     │ │
│  │  │ (IFileTransfer │  │ (.hashcache    │  │ (.backup-manifest    │     │ │
│  │  │  Strategy)     │  │  .json)        │  │  .json, Dictionary)  │     │ │
│  │  └────────────────┘  └────────────────┘  └──────────────────────┘     │ │
│  └───────────────────────────────────────────────────────────────────────┘ │
│                                                                               │
│  ┌─ 双保险层 ─────────────────────────────────────────────────────────────┐ │
│  │  ┌──────────────────────┐    ┌──────────────────────────────────────┐  │ │
│  │  │ PeriodicFullScanTimer│───▶│ FullScanExecutor (流式枚举+Manifest │  │ │
│  │  │ (定时30min)          │    │  比较→推入TaskChannel)              │  │ │
│  │  └──────────────────────┘    └──────────────────────────────────────┘  │ │
│  └───────────────────────────────────────────────────────────────────────┘ │
│                                                                               │
│  ┌─ v3.0预留接口层 ──────────────────────────────────────────────────────┐ │
│  │  IChangeDetector  │  IFileTransferStrategy  │  IFileSelectionStrategy │ │
│  └───────────────────────────────────────────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────────┘
```

### 数据流主路径

```
文件变更事件
    │
    ▼
FileSystemWatcher.OnCreated/OnChanged/OnRenamed
    │
    ▼
EventQueue.Writer.TryWrite(EventQueueEntry)    ←── 非阻塞入队，溢出丢弃最旧+告警
    │
    ▼
EventDebouncer.ProcessLoop()                   ←── 消费EventQueue，按FilePath合并
    │
    ▼
IncrementalTaskChannel.Writer.TryWrite(task)   ←── 合并后的增量任务，按FileSize优先级排序
    │
    ▼
Worker[i].ExecuteLoop()                        ←── Worker Pool并发拉取
    │
    ├──▶ FileCopier.CopyFile()                 ←── 小文件: File.Copy / 大文件: CopyToAsync
    ├──▶ HashCacheStore.Update()               ←── Hash计算后更新缓存
    ├──▶ ManifestStore.MarkCompleted()         ←── 标记该文件备份完成
    └──▶ ProgressReporter.Report()             ←── 上报进度
```

### 双保险数据流

```
PeriodicFullScanTimer (每30min)
    │
    ▼
FullScanExecutor.Execute()
    │
    ├──▶ Directory.EnumerateFiles()            ←── 流式枚举，并行子目录
    ├──▶ ManifestStore.DictionaryLookup()      ←── O(1)查找
    ├──▶ 检测遗漏文件
    └──▶ IncrementalTaskChannel.Writer.TryWrite(missedTasks)  ←── 推入同一任务通道
```

## **1.3 实现设计文档**

### 1.3.1 第一阶段：事件驱动 + 防抖 + 流式枚举 + Manifest Dictionary索引

#### 1.3.1.1 IChangeDetector接口（事件源抽象）

```csharp
/// <summary>
/// 文件变更检测器接口。v2.3实现为FileSystemWatcher，v3.0可替换为USN Journal。
/// </summary>
public interface IChangeDetector : IDisposable
{
    /// <summary>
    /// 启动变更检测。变更事件通过onChange回调推入外部队列。
    /// </summary>
    /// <param name="sourcePaths">监控的源路径列表</param>
    /// <param name="onChange">变更事件回调（推入EventQueue，不在回调中执行IO）</param>
    /// <param name="onError">错误回调（如缓冲区溢出）</param>
    /// <param name="cancellationToken">取消令牌</param>
    void Start(
        IReadOnlyList<string> sourcePaths,
        Action<FileChangeEvent> onChange,
        Action<ChangeDetectorError> onError,
        CancellationToken cancellationToken);

    /// <summary>
    /// 停止变更检测。
    /// </summary>
    void Stop();
}

/// <summary>
/// 文件变更事件。
/// </summary>
public sealed class FileChangeEvent
{
    public required string FilePath { get; init; }
    public required FileChangeType ChangeType { get; init; }
    public required DateTime TimestampUtc { get; init; }
    public required string SourcePath { get; init; }
}

public enum FileChangeType
{
    Created,
    Changed,
    Renamed,
    Deleted
}

/// <summary>
/// 变更检测器错误。
/// </summary>
public sealed class ChangeDetectorError
{
    public required string Message { get; init; }
    public Exception? Exception { get; init; }
}
```

#### 1.3.1.2 FileSystemWatcherChangeDetector（IChangeDetector的v2.3实现）

```csharp
/// <summary>
/// 基于FileSystemWatcher的变更检测器实现。
/// </summary>
public sealed class FileSystemWatcherChangeDetector : IChangeDetector
{
    private readonly IBackupLogger _logger;
    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly object _watchersLock = new();
    private Action<FileChangeEvent>? _onChange;
    private Action<ChangeDetectorError>? _onError;
    private bool _running;

    public FileSystemWatcherChangeDetector(IBackupLogger logger);

    public void Start(
        IReadOnlyList<string> sourcePaths,
        Action<FileChangeEvent> onChange,
        Action<ChangeDetectorError> onError,
        CancellationToken cancellationToken);

    public void Stop();

    // 私有方法
    private void RegisterWatcher(string sourcePath, CancellationToken cancellationToken);
    private void OnFileSystemEvent(string sourcePath, bool fileSource, string fullPath, FileChangeType changeType);
    private void OnWatcherError(Exception ex);
}
```

**核心流程伪代码**：

```
PROCEDURE Start(sourcePaths, onChange, onError, cancellationToken):
    _onChange = onChange
    _onError = onError
    _running = true
    
    FOREACH path IN sourcePaths:
        IF Directory.Exists(path):
            watcher = NEW FileSystemWatcher(path, "*.*")
            watcher.IncludeSubdirectories = true
            watcher.NotifyFilter = FileName | DirectoryName | LastWrite | CreationTime | Size
            watcher.InternalBufferSize = 65536  // 64KB，减少溢出
            watcher.Created += (s, e) => OnFileSystemEvent(path, false, e.FullPath, Created)
            watcher.Changed += (s, e) => OnFileSystemEvent(path, false, e.FullPath, Changed)
            watcher.Renamed += (s, e) => OnFileSystemEvent(path, false, e.FullPath, Renamed)
            watcher.Error += (s, e) => OnWatcherError(e.GetException())
            watcher.EnableRaisingEvents = true
            _watchers.Add(watcher)

PROCEDURE OnFileSystemEvent(sourcePath, fileSource, fullPath, changeType):
    // 关键：仅推入事件队列，不执行任何IO操作
    evt = FileChangeEvent { FilePath=fullPath, ChangeType=changeType, ... }
    _onChange(evt)  // 推入EventQueue

PROCEDURE OnWatcherError(ex):
    _onError(ChangeDetectorError { Message="Watcher buffer overflow", Exception=ex })
```

#### 1.3.1.3 EventQueue（事件缓冲队列）

```csharp
/// <summary>
/// 文件变更事件的有界缓冲队列。
/// 溢出策略：丢弃最旧事件 + 记录告警日志。
/// </summary>
public sealed class EventQueue : IDisposable
{
    private readonly Channel<EventQueueEntry> _channel;
    private readonly IBackupLogger _logger;
    private long _droppedCount;

    public EventQueue(int capacity, IBackupLogger logger);

    /// <summary>
    /// 非阻塞入队。队列满时丢弃最旧事件。
    /// </summary>
    public bool TryWrite(EventQueueEntry entry);

    /// <summary>
    /// 获取读取器（供EventDebouncer消费）。
    /// </summary>
    public ChannelReader<EventQueueEntry> Reader { get; }

    /// <summary>
    /// 已丢弃事件数。
    /// </summary>
    public long DroppedCount => _droppedCount;

    public void Dispose();
}

public sealed class EventQueueEntry
{
    public required string FilePath { get; init; }
    public required FileChangeType ChangeType { get; init; }
    public required DateTime TimestampUtc { get; init; }
    public required string SourcePath { get; init; }
}
```

**溢出处理伪代码**：

```
PROCEDURE TryWrite(entry):
    success = _channel.Writer.TryWrite(entry)
    IF NOT success:
        // 队列已满，尝试丢弃最旧事件腾出空间
        IF _channel.Reader.TryRead(out var oldest):
            Interlocked.Increment(ref _droppedCount)
            _logger.Log(Warn, "Event queue overflow, oldest event dropped: " + oldest.FilePath)
            _channel.Writer.TryWrite(entry)  // 重试入队
        ELSE:
            _logger.Log(Warn, "Event queue full, event dropped: " + entry.FilePath)
    RETURN success
```

#### 1.3.1.4 EventDebouncer（防抖合并器）

```csharp
/// <summary>
/// 事件防抖合并器。对同一文件的短时间多条变更事件合并为一条增量任务。
/// </summary>
public sealed class EventDebouncer : IDisposable
{
    private readonly int _debounceWindowMs;
    private readonly IBackupLogger _logger;
    private readonly Dictionary<string, DebounceEntry> _pending;
    private readonly object _pendingLock = new();
    private Timer? _flushTimer;

    public EventDebouncer(int debounceWindowMs, IBackupLogger logger);

    /// <summary>
    /// 处理一条事件。若同一文件已有待处理事件，则合并（更新时间戳和变更类型）。
    /// </summary>
    public void OnEvent(EventQueueEntry entry);

    /// <summary>
    /// 启动防抖定时器，定期刷新已过防抖窗口的事件。
    /// </summary>
    /// <param name="onFlushed">刷新后的增量任务回调（推入IncrementalTaskChannel）</param>
    public void Start(Action<IncrementalTask> onFlushed);

    /// <summary>
    /// 立即刷新所有待处理事件（用于停机前确保不丢事件）。
    /// </summary>
    public IReadOnlyList<IncrementalTask> FlushAll();

    public void Dispose();
}

internal sealed class DebounceEntry
{
    public required string FilePath { get; init; }
    public required string SourcePath { get; init; }
    public required FileChangeType LatestChangeType { get; set; }
    public required DateTime FirstEventUtc { get; init; }
    public required DateTime LastEventUtc { get; set; }
}
```

**防抖核心算法伪代码**：

```
PROCEDURE OnEvent(entry):
    LOCK _pendingLock:
        IF _pending.ContainsKey(entry.FilePath):
            // 合并：更新变更类型和时间戳
            existing = _pending[entry.FilePath]
            existing.LastEventUtc = entry.TimestampUtc
            // 合并策略：Created+Changed=Created, Changed+Changed=Changed
            existing.LatestChangeType = MergeChangeType(existing.LatestChangeType, entry.ChangeType)
        ELSE:
            _pending[entry.FilePath] = DebounceEntry { ... }

PROCEDURE FlushCallback():  // 每 debounceWindowMs/2 触发一次
    now = DateTime.UtcNow
    flushed = EMPTY_LIST
    LOCK _pendingLock:
        expired = _pending WHERE (now - LastEventUtc) >= debounceWindowMs
        FOREACH entry IN expired:
            _pending.Remove(entry.FilePath)
            task = ConvertToIncrementalTask(entry)
            flushed.Add(task)
    FOREACH task IN flushed:
        onFlushed(task)

FUNCTION MergeChangeType(existing, incoming) -> FileChangeType:
    // Created + Changed → Created（文件新建后的修改仍视为新建）
    IF existing == Created: RETURN Created
    // Deleted + Created → Changed（删除后重建视为修改）
    IF existing == Deleted AND incoming == Created: RETURN Changed
    // 其他情况取最新
    RETURN incoming
```

#### 1.3.1.5 ManifestStore（Manifest Dictionary索引）

```csharp
/// <summary>
/// Manifest持久化存储，提供Dictionary O(1)查找能力。
/// </summary>
public sealed class ManifestStore
{
    private readonly IBackupLogger _logger;
    private readonly StringComparer _comparer;
    private Dictionary<string, BackupFileEntry> _index;
    private BackupManifest? _currentManifest;
    private string? _manifestPath;

    public ManifestStore(IBackupLogger logger);

    /// <summary>
    /// 从文件加载Manifest并构建Dictionary索引。
    /// 若文件损坏，返回null并记录Warn日志（调用方降级为全量备份）。
    /// </summary>
    public async Task<bool> LoadAsync(string manifestPath, CancellationToken cancellationToken);

    /// <summary>
    /// O(1)查找。Windows平台大小写不敏感。
    /// </summary>
    public BackupFileEntry? Lookup(string relativePath);

    /// <summary>
    /// 标记文件备份完成，更新内存索引（增量更新，非全量重建）。
    /// </summary>
    public void MarkCompleted(string relativePath, BackupFileEntry entry);

    /// <summary>
    /// 标记文件备份失败，保留旧条目。
    /// </summary>
    public void MarkFailed(string relativePath);

    /// <summary>
    /// 持久化当前Manifest到文件。
    /// </summary>
    public async Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 当前索引中的条目数。
    /// </summary>
    public int Count => _index.Count;

    /// <summary>
    /// 获取所有当前条目（用于全量校验遍历）。
    /// </summary>
    public IReadOnlyDictionary<string, BackupFileEntry> CurrentIndex => _index;
}
```

**Dictionary索引构建伪代码**：

```
ASYNC PROCEDURE LoadAsync(manifestPath, cancellationToken):
    IF NOT File.Exists(manifestPath):
        _index = NEW Dictionary<string, BackupFileEntry>(_comparer)
        RETURN true  // 首次备份，空索引

    TRY:
        json = AWAIT ReadAllTextAsync(manifestPath, cancellationToken)
        _currentManifest = Deserialize<BackupManifest>(json)
        _index = NEW Dictionary<string, BackupFileEntry>(_comparer)
        FOREACH entry IN _currentManifest.Files:
            IF _index.ContainsKey(entry.RelativePath):
                _logger.Log(Warn, "Duplicate manifest entry: " + entry.RelativePath)
            _index[entry.RelativePath] = entry  // 后加载覆盖
        RETURN true
    CATCH Exception:
        _logger.Log(Warn, "Manifest corrupted, will rebuild from full backup")
        _index = NEW Dictionary<string, BackupFileEntry>(_comparer)
        RETURN false  // 调用方降级为全量备份
```

#### 1.3.1.6 StreamScanner（流式枚举 + 并行扫描）

```csharp
/// <summary>
/// 流式文件扫描器，支持并行子目录扫描。
/// </summary>
public sealed class StreamScanner
{
    private readonly IBackupLogger _logger;
    private readonly int _maxParallelism;

    public StreamScanner(IBackupLogger logger, int maxParallelism);

    /// <summary>
    /// 流式枚举源目录所有文件。
    /// 使用Directory.EnumerateFiles替代Directory.GetFiles。
    /// 多子目录时并行扫描。
    /// </summary>
    public IAsyncEnumerable<string> EnumerateFilesAsync(
        string sourceRoot,
        CancellationToken cancellationToken);
}
```

**流式枚举伪代码**：

```
ASYNC PROCEDURE EnumerateFilesAsync(sourceRoot, cancellationToken):
    subDirs = Directory.EnumerateDirectories(sourceRoot, "*", SearchOption.TopDirectoryOnly)
    
    // 先yield源目录根层文件
    FOREACH file IN Directory.EnumerateFiles(sourceRoot, "*", SearchOption.TopDirectoryOnly):
        cancellationToken.ThrowIfCancellationRequested()
        YIELD RETURN file

    // 并行扫描子目录
    AWAIT Parallel.ForEachAsync(
        subDirs,
        NEW ParallelOptions { MaxDegreeOfParallelism = _maxParallelism, CancellationToken = cancellationToken },
        async (subDir, ct) =>
            FOREACH file IN Directory.EnumerateFiles(subDir, "*", SearchOption.AllDirectories):
                ct.ThrowIfCancellationRequested()
                YIELD RETURN file
    )
```

### 1.3.2 第二阶段：Channel并发复制 + Hash缓存 + 异步大文件

#### 1.3.2.1 IncrementalTaskChannel（优先级任务通道）

```csharp
/// <summary>
/// 增量备份任务通道。小文件优先执行。
/// 内部使用PriorityQueue按FileSize排序，小文件先出队。
/// </summary>
public sealed class IncrementalTaskChannel : IDisposable
{
    private readonly Channel<IncrementalTask> _channel;
    private readonly int _backpressureThreshold;

    public IncrementalTaskChannel(int capacity, int backpressureThreshold, IBackupLogger logger);

    /// <summary>
    /// 推入任务。小文件(<1MB)插入优先位置。
    /// </summary>
    public bool TryWrite(IncrementalTask task);

    /// <summary>
    /// 获取读取器（供Worker Pool消费）。
    /// </summary>
    public ChannelReader<IncrementalTask> Reader { get; }

    /// <summary>
    /// 当前积压任务数。超过阈值时触发背压控制。
    /// </summary>
    public int PendingCount { get; }

    /// <summary>
    /// 是否触发背压（积压超过阈值）。
    /// </summary>
    public bool IsBackpressured => PendingCount >= _backpressureThreshold;

    public void Dispose();
}

public sealed class IncrementalTask
{
    public required string SourceFilePath { get; init; }
    public required string TargetFilePath { get; init; }
    public required string RelativePath { get; init; }
    public required long FileSize { get; init; }
    public required BackupDecision Decision { get; init; }
}
```

#### 1.3.2.2 WorkerPool（并发工作池）

```csharp
/// <summary>
/// 并发文件复制工作池。
/// 每个Worker独立消费IncrementalTaskChannel，并发执行文件复制。
/// </summary>
public sealed class WorkerPool : IDisposable
{
    private readonly IncrementalTaskChannel _taskChannel;
    private readonly FileCopier _fileCopier;
    private readonly ManifestStore _manifestStore;
    private readonly HashCacheStore _hashCacheStore;
    private readonly IBackupLogger _logger;
    private readonly List<Task> _workers;
    private readonly int _workerCount;

    public WorkerPool(
        int workerCount,
        IncrementalTaskChannel taskChannel,
        FileCopier fileCopier,
        ManifestStore manifestStore,
        HashCacheStore hashCacheStore,
        IBackupLogger logger);

    /// <summary>
    /// 启动所有Worker。
    /// </summary>
    public void Start(CancellationToken cancellationToken);

    /// <summary>
    /// 等待所有Worker完成（通道关闭后自然退出）。
    /// </summary>
    public Task WaitForCompletionAsync();

    /// <summary>
    /// 获取已完成/失败文件统计。
    /// </summary>
    public WorkerPoolStatistics GetStatistics();

    public void Dispose();
}

public sealed class WorkerPoolStatistics
{
    public int CompletedCount { get; init; }
    public int FailedCount { get; init; }
    public long TotalBytesCopied { get; init; }
    public IReadOnlyList<BackupFailure> Failures { get; init; } = Array.Empty<BackupFailure>();
}
```

**Worker执行循环伪代码**：

```
ASYNC PROCEDURE WorkerLoop(workerId, cancellationToken):
    AWAIT FOREACH task IN _taskChannel.Reader.ReadAllAsync(cancellationToken):
        TRY:
            // 文件级互斥（防止并发写同一文件）
            AWAIT _fileLock.WaitAsync(task.TargetFilePath, cancellationToken)
            TRY:
                copyResult = AWAIT _fileCopier.CopyFileAsync(
                    task.SourceFilePath, task.TargetFilePath,
                    task.FileSize, cancellationToken)
                
                // 更新Manifest索引
                entry = BuildEntry(task.RelativePath, copyResult)
                _manifestStore.MarkCompleted(task.RelativePath, entry)
                
                // 更新Hash缓存（如果Hash被计算）
                IF copyResult.HashComputed:
                    _hashCacheStore.Update(task.RelativePath, copyResult.HashEntry)
                
                // 上报进度
                Interlocked.Add(ref _totalBytesCopied, task.FileSize)
                Interlocked.Increment(ref _completedCount)
            FINALLY:
                _fileLock.Release(task.TargetFilePath)
        CATCH OperationCanceledException:
            BREAK  // 正常退出
        CATCH Exception ex:
            _manifestStore.MarkFailed(task.RelativePath)
            _failures.Add(NEW BackupFailure(task.RelativePath, ex.Message))
            _logger.Log(Error, $"Worker {workerId} copy failed: {task.RelativePath} - {ex.Message}")
            // 不中断Worker，继续处理下一个任务
```

#### 1.3.2.3 FileCopier（文件复制器，IFileTransferStrategy实现）

```csharp
/// <summary>
/// 文件复制器。v2.3实现为本地文件复制，v3.0可扩展为分块传输。
/// </summary>
public sealed class FileCopier
{
    private readonly long _largeFileThresholdBytes;
    private readonly int _asyncCopyBufferSize;
    private readonly IBackupLogger _logger;

    public FileCopier(long largeFileThresholdBytes, int asyncCopyBufferSize, IBackupLogger logger);

    /// <summary>
    /// 复制文件。小文件用File.Copy，大文件用CopyToAsync。
    /// </summary>
    public async Task<FileCopyResult> CopyFileAsync(
        string sourcePath,
        string targetPath,
        long fileSize,
        CancellationToken cancellationToken);
}

/// <summary>
/// v3.0预留：文件传输策略接口。
/// </summary>
public interface IFileTransferStrategy
{
    Task<FileCopyResult> TransferAsync(
        string sourcePath,
        string targetPath,
        long fileSize,
        CancellationToken cancellationToken);
}

public sealed class FileCopyResult
{
    public required bool Success { get; init; }
    public required long BytesCopied { get; init; }
    public bool HashComputed { get; init; }
    public HashCacheEntry? HashEntry { get; init; }
    public string? ErrorMessage { get; init; }
}
```

**大小文件分轨复制伪代码**：

```
ASYNC PROCEDURE CopyFileAsync(sourcePath, targetPath, fileSize, cancellationToken):
    // 确保目标目录存在
    dir = Path.GetDirectoryName(targetPath)
    Directory.CreateDirectory(dir)

    IF fileSize < _largeFileThresholdBytes:
        // 小文件：同步快速路径（File.Copy）
        File.Copy(sourcePath, targetPath, overwrite: true)
        RETURN NEW FileCopyResult { Success=true, BytesCopied=fileSize }
    ELSE:
        // 大文件：异步复制路径（CopyToAsync + SequentialScan + 4MB分块）
        USING srcStream = NEW FileStream(
            sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite,
            bufferSize: _asyncCopyBufferSize, FileOptions.SequentialScan | FileOptions.Asynchronous)
        USING destStream = NEW FileStream(
            targetPath, FileMode.Create, FileAccess.Write, FileShare.None,
            bufferSize: _asyncCopyBufferSize, FileOptions.Asynchronous)
        
        totalCopied = 0L
        progressReportInterval = 64 * 1024 * 1024  // 每64MB报告一次
        nextReport = progressReportInterval
        
        // 4MB分块循环复制
        AWAIT srcStream.CopyToAsync(destStream, _asyncCopyBufferSize, cancellationToken)
        
        RETURN NEW FileCopyResult { Success=true, BytesCopied=srcStream.Length }
```

#### 1.3.2.4 HashCacheStore（Hash缓存存储）

```csharp
/// <summary>
/// Hash缓存存储。内存中维护Dictionary索引，备份完成后持久化到.hashcache.json。
/// </summary>
public sealed class HashCacheStore
{
    private readonly IBackupLogger _logger;
    private readonly StringComparer _comparer;
    private Dictionary<string, HashCacheEntry> _cache;
    private string? _cacheFilePath;

    public HashCacheStore(IBackupLogger logger);

    /// <summary>
    /// 从文件加载Hash缓存。损坏时返回false，按无缓存模式执行。
    /// </summary>
    public async Task<bool> LoadAsync(string cacheFilePath, CancellationToken cancellationToken);

    /// <summary>
    /// 查询缓存。若文件元数据与缓存一致，返回缓存Hash；否则返回null（需重新计算）。
    /// </summary>
    public HashCacheEntry? Lookup(string relativePath, long size, DateTime lastWriteUtc);

    /// <summary>
    /// 更新/新增缓存记录。
    /// </summary>
    public void Update(string relativePath, HashCacheEntry entry);

    /// <summary>
    /// 清理不存在于当前Manifest的缓存记录。
    /// </summary>
    public void Cleanup(IReadOnlyDictionary<string, BackupFileEntry> currentManifest);

    /// <summary>
    /// 持久化缓存到文件。
    /// </summary>
    public async Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 缓存命中统计。
    /// </summary>
    public HashCacheStatistics GetStatistics();
}

public sealed class HashCacheEntry
{
    public required string RelativePath { get; set; }
    public required long Size { get; set; }
    public required DateTime LastWriteUtc { get; set; }
    public required string Hash { get; set; }  // SHA256, 64字符十六进制大写
}

public sealed class HashCacheFile
{
    public string Version { get; set; } = "1.0";
    public string SourceRoot { get; set; } = "";
    public DateTime LastUpdatedUtc { get; set; }
    public Dictionary<string, HashCacheEntry> Entries { get; set; } = new();
}

public sealed class HashCacheStatistics
{
    public long TotalEntries { get; init; }
    public long HitCount { get; init; }
    public long MissCount { get; init; }
    public double HitRate => TotalQueries > 0 ? (double)HitCount / TotalQueries : 0;
    public long TotalQueries => HitCount + MissCount;
}
```

**Hash缓存查找伪代码**：

```
FUNCTION Lookup(relativePath, size, lastWriteUtc) -> HashCacheEntry?:
    IF _cache.TryGetValue(relativePath, out var entry):
        // 元数据一致 → 缓存命中，跳过Hash计算
        IF entry.Size == size AND entry.LastWriteUtc == lastWriteUtc:
            Interlocked.Increment(ref _hitCount)
            RETURN entry
        ELSE:
            // 元数据不一致 → 缓存失效，返回null
            Interlocked.Increment(ref _missCount)
            RETURN null
    ELSE:
        Interlocked.Increment(ref _missCount)
        RETURN null
```

#### 1.3.2.5 IFileSelectionStrategy（v3.0预留接口）

```csharp
/// <summary>
/// 文件选择策略接口。v2.3实现为全量选择，v3.0可扩展为冷热路径选择。
/// </summary>
public interface IFileSelectionStrategy
{
    /// <summary>
    /// 判断文件是否应纳入备份。
    /// </summary>
    bool ShouldInclude(string relativePath, long fileSize, DateTime lastWriteUtc);
}

/// <summary>
/// 全量文件选择策略（v2.3默认实现）。
/// </summary>
public sealed class AllFilesSelectionStrategy : IFileSelectionStrategy
{
    public bool ShouldInclude(string relativePath, long fileSize, DateTime lastWriteUtc) => true;
}
```

### 1.3.3 增强的BackupEngineOptions（新增配置项）

```csharp
public sealed class BackupEngineOptions
{
    // 现有字段（保持不变）
    public string SourcePath { get; set; } = "";
    public string TargetPath { get; set; } = "";
    public BackupMode Mode { get; set; } = BackupMode.Incremental;
    public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
    public string? ManifestPath { get; set; }
    public string? ReportPath { get; set; }
    public bool EnableHashWhenUncertain { get; set; } = true;

    // ===== v2.3 新增字段 =====
    
    /// <summary>
    /// 防抖窗口毫秒数。取值范围[1000, 3000]，默认2000。
    /// </summary>
    public int DebounceWindowMs { get; set; } = 2000;

    /// <summary>
    /// 最大并发线程数。取值范围[2, 16]，默认Environment.ProcessorCount。
    /// </summary>
    public int MaxConcurrency { get; set; } = Math.Clamp(Environment.ProcessorCount, 2, 16);

    /// <summary>
    /// 定时全量校验周期分钟数。取值范围[5, 1440]，默认30。
    /// </summary>
    public int FullScanIntervalMinutes { get; set; } = 30;

    /// <summary>
    /// 大文件阈值字节数。默认67108864（64MB）。
    /// </summary>
    public long LargeFileThresholdBytes { get; set; } = 64 * 1024 * 1024;

    /// <summary>
    /// 异步复制缓冲区字节数。默认4194304（4MB）。
    /// </summary>
    public int AsyncCopyBufferSize { get; set; } = 4 * 1024 * 1024;

    /// <summary>
    /// 事件队列容量上限。默认10000。
    /// </summary>
    public int EventQueueCapacity { get; set; } = 10000;

    /// <summary>
    /// 增量任务通道容量。默认为 2 * MaxConcurrency。
    /// </summary>
    public int TaskChannelCapacity { get; set; } = 0;  // 0表示自动计算

    /// <summary>
    /// 背压阈值。默认为 2 * MaxConcurrency。
    /// </summary>
    public int BackpressureThreshold { get; set; } = 0;  // 0表示自动计算

    /// <summary>
    /// Hash缓存文件路径。null时默认为目标目录下的.hashcache.json。
    /// </summary>
    public string? HashCachePath { get; set; }
}
```

---

# **2. 接口设计**

## **2.1 总体设计**

### 接口分层原则

| 层次 | 接口 | 职责 | 使用者 |
|------|------|------|--------|
| 事件源层 | IChangeDetector | 抽象变更检测方式 | BackupEngine |
| 传输策略层 | IFileTransferStrategy | 抽象文件传输方式 | FileCopier |
| 选择策略层 | IFileSelectionStrategy | 抽象文件选择逻辑 | StreamScanner |
| 内部管道层 | EventQueue / EventDebouncer / IncrementalTaskChannel | 事件处理管道 | BackupEngine |
| 存储层 | ManifestStore / HashCacheStore | 数据持久化与索引 | WorkerPool / BackupEngine |
| 执行层 | WorkerPool / FileCopier | 并发文件复制 | BackupEngine |

### 接口调用关系

```
BackupEngine
    │
    ├── IChangeDetector.Start()            → 事件源启动
    │       └── FileSystemWatcherChangeDetector (v2.3)
    │
    ├── EventQueue.TryWrite()              → 事件入队
    ├── EventDebouncer.Start()             → 防抖处理
    │       └── IncrementalTaskChannel.TryWrite()  → 任务入队
    │
    ├── WorkerPool.Start()                 → 并发执行
    │       ├── FileCopier.CopyFileAsync()  → 文件复制
    │       │       └── IFileTransferStrategy (v3.0预留)
    │       ├── ManifestStore.MarkCompleted()  → 更新索引
    │       └── HashCacheStore.Update()     → 更新缓存
    │
    ├── PeriodicFullScanTimer              → 定时全量校验
    │       ├── StreamScanner.EnumerateFilesAsync()  → 流式枚举
    │       │       └── IFileSelectionStrategy (v3.0预留)
    │       └── ManifestStore.Lookup()     → O(1)比较
    │
    ├── ManifestStore.SaveAsync()          → 持久化Manifest
    └── HashCacheStore.SaveAsync()         → 持久化Hash缓存
```

## **2.2 接口清单**

### 核心接口

| 接口/类 | 方法 | 签名 | 职责 | 阶段 |
|---------|------|------|------|------|
| IChangeDetector | Start | `void Start(IReadOnlyList<string> sourcePaths, Action<FileChangeEvent> onChange, Action<ChangeDetectorError> onError, CancellationToken ct)` | 启动变更检测 | 1 |
| IChangeDetector | Stop | `void Stop()` | 停止变更检测 | 1 |
| IFileTransferStrategy | TransferAsync | `Task<FileCopyResult> TransferAsync(string sourcePath, string targetPath, long fileSize, CancellationToken ct)` | 文件传输（v3.0预留） | 3 |
| IFileSelectionStrategy | ShouldInclude | `bool ShouldInclude(string relativePath, long fileSize, DateTime lastWriteUtc)` | 文件选择（v3.0预留） | 3 |

### 管道组件

| 类 | 方法 | 签名 | 职责 | 阶段 |
|----|------|------|------|------|
| EventQueue | TryWrite | `bool TryWrite(EventQueueEntry entry)` | 非阻塞事件入队 | 1 |
| EventQueue | Reader | `ChannelReader<EventQueueEntry> Reader { get; }` | 事件读取器 | 1 |
| EventDebouncer | OnEvent | `void OnEvent(EventQueueEntry entry)` | 防抖处理事件 | 1 |
| EventDebouncer | Start | `void Start(Action<IncrementalTask> onFlushed)` | 启动防抖定时器 | 1 |
| EventDebouncer | FlushAll | `IReadOnlyList<IncrementalTask> FlushAll()` | 立即刷新所有待处理 | 1 |
| IncrementalTaskChannel | TryWrite | `bool TryWrite(IncrementalTask task)` | 任务入队 | 2 |
| IncrementalTaskChannel | Reader | `ChannelReader<IncrementalTask> Reader { get; }` | 任务读取器 | 2 |

### 存储组件

| 类 | 方法 | 签名 | 职责 | 阶段 |
|----|------|------|------|------|
| ManifestStore | LoadAsync | `Task<bool> LoadAsync(string manifestPath, CancellationToken ct)` | 加载并构建Dictionary索引 | 1 |
| ManifestStore | Lookup | `BackupFileEntry? Lookup(string relativePath)` | O(1)查找 | 1 |
| ManifestStore | MarkCompleted | `void MarkCompleted(string relativePath, BackupFileEntry entry)` | 增量更新 | 1 |
| ManifestStore | SaveAsync | `Task SaveAsync(CancellationToken ct)` | 持久化 | 1 |
| HashCacheStore | LoadAsync | `Task<bool> LoadAsync(string cacheFilePath, CancellationToken ct)` | 加载Hash缓存 | 2 |
| HashCacheStore | Lookup | `HashCacheEntry? Lookup(string relativePath, long size, DateTime lastWriteUtc)` | 缓存命中查询 | 2 |
| HashCacheStore | Update | `void Update(string relativePath, HashCacheEntry entry)` | 更新缓存 | 2 |
| HashCacheStore | SaveAsync | `Task SaveAsync(CancellationToken ct)` | 持久化 | 2 |

### 执行组件

| 类 | 方法 | 签名 | 职责 | 阶段 |
|----|------|------|------|------|
| WorkerPool | Start | `void Start(CancellationToken ct)` | 启动Worker | 2 |
| WorkerPool | WaitForCompletionAsync | `Task WaitForCompletionAsync()` | 等待完成 | 2 |
| FileCopier | CopyFileAsync | `Task<FileCopyResult> CopyFileAsync(string sourcePath, string targetPath, long fileSize, CancellationToken ct)` | 文件复制 | 2 |
| StreamScanner | EnumerateFilesAsync | `IAsyncEnumerable<string> EnumerateFilesAsync(string sourceRoot, CancellationToken ct)` | 流式枚举 | 1 |

---

# **3. 并发与线程模型**

## **3.1 线程划分**

```
┌─────────────────────────────────────────────────────────────────┐
│                     线程模型全景图                               │
│                                                                 │
│  ┌─ 线程1: FileSystemWatcher事件线程 ────────────────────────┐  │
│  │  职责: 接收OS文件变更事件，推入EventQueue                    │  │
│  │  特征: OS内部线程，极短处理，不执行IO                        │  │
│  └────────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌─ 线程2: EventDebouncer防抖线程 ───────────────────────────┐  │
│  │  职责: 消费EventQueue，合并同文件事件，刷新到TaskChannel   │  │
│  │  特征: Timer回调线程，轻量操作                              │  │
│  └────────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌─ 线程3: PeriodicFullScanTimer全量校验线程 ────────────────┐  │
│  │  职责: 定时触发全量扫描，比较Manifest，推入TaskChannel      │  │
│  │  特征: Timer回调线程，枚举+比较，可取消                     │  │
│  └────────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌─ 线程4~N: Worker Pool工作线程 ───────────────────────────┐  │
│  │  职责: 并发消费TaskChannel，执行文件复制                    │  │
│  │  数量: Environment.ProcessorCount (min=2, max=16)          │  │
│  │  特征: 长驻线程，阻塞在Channel.Reader.ReadAllAsync          │  │
│  └────────────────────────────────────────────────────────────┘  │
│                                                                 │
│  ┌─ 线程N+1: 进度上报线程 ───────────────────────────────────┐  │
│  │  职责: 定期汇总Worker进度，通过SignalR上报                   │  │
│  │  特征: Timer回调，读原子计数器，不阻塞Worker                │  │
│  └────────────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

## **3.2 同步机制**

| 同步对象 | 类型 | 保护资源 | 使用位置 |
|---------|------|---------|---------|
| EventQueue._channel | `Channel<EventQueueEntry>` (Bounded) | 事件队列容量 | FSW→Debouncer |
| IncrementalTaskChannel._channel | `Channel<IncrementalTask>` (Bounded) | 任务队列容量 | Debouncer→Workers |
| EventDebouncer._pendingLock | `object` (lock) | 防抖待处理字典 | Debouncer.OnEvent / Flush |
| ManifestStore._index | 不可变字典（备份开始时构建，完成后替换） | Manifest索引 | 各线程只读，MarkCompleted串行 |
| HashCacheStore._cache | `ConcurrentDictionary<string, HashCacheEntry>` | Hash缓存 | Worker并发更新 |
| WorkerPool._fileLock | `ConcurrentDictionary<string, SemaphoreSlim>` | 文件级写入互斥 | Worker并发复制 |
| WorkerPool统计字段 | `Interlocked` 原子操作 | 完成数/失败数/字节数 | Worker并发更新 |
| CancellationTokenSource | 协作式取消 | 全局取消 | 所有线程响应取消 |

## **3.3 文件级互斥锁设计**

```csharp
/// <summary>
/// 文件级锁管理器。防止并发写同一目标文件。
/// </summary>
internal sealed class FileLockManager
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks 
        = new(StringComparer.OrdinalIgnoreCase);

    public async Task WaitAsync(string filePath, CancellationToken cancellationToken)
    {
        var sem = _locks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));
        await sem.WaitAsync(cancellationToken);
    }

    public void Release(string filePath)
    {
        if (_locks.TryGetValue(filePath, out var sem))
        {
            sem.Release();
        }
    }
}
```

## **3.4 背压控制机制**

```
EventQueue ──TryWrite──▶ EventDebouncer ──TryWrite──▶ IncrementalTaskChannel
                                                          │
                                              ┌───────────┤
                                              │           │
                                              ▼           ▼
                                     IsBackpressured?   Worker Pool
                                              │           │
                                     ┌──true──┤     ┌─────┘
                                     │        │     │
                                     ▼        │     ▼
                            暂停EventQueue   │   消费任务
                            入队（Debouncer  │
                            延迟Flush）      │
                                     │        │
                                     └──false─┘
                                     恢复正常入队
```

---

# **4. 数据模型**

## **4.1 设计目标**

1. **向后兼容**：v2.3的Manifest格式必须兼容v2.2.4，旧Manifest可正常加载
2. **O(1)查找**：Manifest和HashCache均使用Dictionary<string, T>索引
3. **增量更新**：备份完成后Manifest增量合并，非全量重建
4. **线程安全**：并发读取+串行写入模式，读取无锁
5. **可序列化**：所有持久化模型支持System.Text.Json序列化

## **4.2 模型实现**

### 4.2.1 BackupManifest（兼容v2.2.4，新增Dictionary索引）

```csharp
// v2.2.4现有结构（不改变）
public sealed class BackupManifest
{
    public string Version { get; set; } = "1.0";
    public string SourceRoot { get; set; } = "";
    public DateTime LastBackupUtc { get; set; }
    public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
    public List<BackupFileEntry> Files { get; set; } = new();
}

// v2.2.4现有结构（不改变）
public sealed class BackupFileEntry
{
    public string RelativePath { get; set; } = "";
    public long Size { get; set; }
    public DateTime LastWriteUtc { get; set; }
    public string? Hash { get; set; }
}
```

**说明**：Manifest的JSON格式不变，Dictionary索引仅在运行时内存中构建，不影响序列化格式。

### 4.2.2 HashCacheFile（新增）

```csharp
/// <summary>
/// Hash缓存文件格式。
/// 存储路径：目标目录/.hashcache.json
/// </summary>
public sealed class HashCacheFile
{
    /// <summary>
    /// 缓存文件格式版本。当前"1.0"。
    /// </summary>
    public string Version { get; set; } = "1.0";
    
    /// <summary>
    /// 源目录根路径。
    /// </summary>
    public string SourceRoot { get; set; } = "";
    
    /// <summary>
    /// 最后更新时间（UTC）。
    /// </summary>
    public DateTime LastUpdatedUtc { get; set; }
    
    /// <summary>
    /// Hash缓存条目列表（序列化格式）。
    /// 运行时构建为Dictionary索引。
    /// </summary>
    public List<HashCacheEntry> Entries { get; set; } = new();
}

/// <summary>
/// 单个文件的Hash缓存条目。
/// </summary>
public sealed class HashCacheEntry
{
    /// <summary>
    /// 文件相对路径（查找键）。
    /// </summary>
    public string RelativePath { get; set; } = "";
    
    /// <summary>
    /// 文件大小（字节）。
    /// </summary>
    public long Size { get; set; }
    
    /// <summary>
    /// 文件最后修改时间（UTC）。
    /// </summary>
    public DateTime LastWriteUtc { get; set; }
    
    /// <summary>
    /// SHA256哈希值。64字符十六进制大写字符串。
    /// </summary>
    public string Hash { get; set; } = "";
}
```

**.hashcache.json示例**：

```json
{
  "Version": "1.0",
  "SourceRoot": "C:\\Projects\\MyApp",
  "LastUpdatedUtc": "2026-05-26T10:30:00Z",
  "Entries": [
    {
      "RelativePath": "src\\Program.cs",
      "Size": 2048,
      "LastWriteUtc": "2026-05-25T08:00:00Z",
      "Hash": "A1B2C3D4E5F6...64CHARS"
    }
  ]
}
```

### 4.2.3 FileChangeEvent（新增）

```csharp
public sealed class FileChangeEvent
{
    public required string FilePath { get; init; }
    public required FileChangeType ChangeType { get; init; }
    public required DateTime TimestampUtc { get; init; }
    public required string SourcePath { get; init; }
}

public enum FileChangeType
{
    Created,
    Changed,
    Renamed,
    Deleted
}
```

### 4.2.4 IncrementalTask（新增）

```csharp
public sealed class IncrementalTask
{
    public required string SourceFilePath { get; init; }
    public required string TargetFilePath { get; init; }
    public required string RelativePath { get; init; }
    public required long FileSize { get; init; }
    public required BackupDecision Decision { get; init; }
}
```

### 4.2.5 BackupReport增强（新增耗时明细）

```csharp
public sealed class BackupReport
{
    // 现有字段保持不变
    public DateTime StartedAtUtc { get; set; }
    public DateTime FinishedAtUtc { get; set; }
    public string SourceRoot { get; set; } = "";
    public string TargetRoot { get; set; } = "";
    public string Mode { get; set; } = "";
    public string CompareStrategy { get; set; } = "";
    public BackupReportSummary Summary { get; set; } = new();
    public BackupReportDetails Details { get; set; } = new();

    // ===== v2.3 新增 =====
    /// <summary>
    /// 耗时明细（秒）。
    /// </summary>
    public BackupTiming Breakdown { get; set; } = new();
}

/// <summary>
/// 备份耗时明细。
/// </summary>
public sealed class BackupTiming
{
    /// <summary>
    /// 扫描耗时（秒）。
    /// </summary>
    public double ScanSeconds { get; set; }
    
    /// <summary>
    /// 比较耗时（秒）。
    /// </summary>
    public double CompareSeconds { get; set; }
    
    /// <summary>
    /// 复制耗时（秒）。
    /// </summary>
    public double CopySeconds { get; set; }
    
    /// <summary>
    /// Hash计算耗时（秒）。
    /// </summary>
    public double HashSeconds { get; set; }
    
    /// <summary>
    /// Manifest持久化耗时（秒）。
    /// </summary>
    public double ManifestSaveSeconds { get; set; }
}
```

### 4.2.6 ChangeDetectorError（新增）

```csharp
public sealed class ChangeDetectorError
{
    public required string Message { get; init; }
    public Exception? Exception { get; init; }
}
```

---

# **5. 与现有代码的集成方案**

## **5.1 BackupEngine.cs改造点**

### 5.1.1 RunAsync方法改造

**当前实现**（v2.2.4）：

```csharp
// 当前: foreach串行扫描 → 比较 → File.Copy串行复制
foreach (var sourceFile in EnumerateSourceFiles(sourceRoot, sourceIsFile))
{
    // 线性遍历 previousMap (已用Dictionary，但复制是串行的)
    File.Copy(sourceFile, targetFile, true);  // 串行复制
}
```

**v2.3改造后**：

```csharp
// 改造: 流式枚举 → Dictionary查找 → Channel并发复制
await foreach (var sourceFile in _streamScanner.EnumerateFilesAsync(sourceRoot, cancellationToken))
{
    var previousEntry = _manifestStore.Lookup(relativePath);  // O(1)
    var decision = EvaluateIncrementalWithCache(sourceInfo, previousEntry, ...);
    
    if (decision != BackupDecision.Unchanged)
    {
        _taskChannel.TryWrite(new IncrementalTask { ... });  // 推入并发通道
    }
}

// 完成扫描后关闭写入端，等待Worker Pool完成
_taskChannel.Writer.TryComplete();
await _workerPool.WaitForCompletionAsync();

// 持久化
await _manifestStore.SaveAsync(cancellationToken);
await _hashCacheStore.SaveAsync(cancellationToken);
```

### 5.1.2 EvaluateIncremental增强（集成Hash缓存）

**当前实现**：Hash比较时直接ComputeHash。

**v2.3增强**：先查Hash缓存，命中跳过，未命中才计算。

```csharp
private BackupDecision EvaluateIncrementalWithCache(
    FileInfo sourceInfo,
    string targetFile,
    BackupFileEntry? previousEntry,
    CompareMode compareMode,
    bool enableHashWhenUncertain,
    out string? computedSourceHash)
{
    computedSourceHash = null;
    
    if (previousEntry == null)
        return File.Exists(targetFile) ? BackupDecision.Updated : BackupDecision.New;

    var metadataChanged = IsMetadataChanged(sourceInfo, previousEntry);
    
    if (compareMode == CompareMode.TimeSize)
        return metadataChanged ? BackupDecision.Updated : BackupDecision.Unchanged;

    if (compareMode == CompareMode.Hash || (compareMode == CompareMode.Auto && metadataChanged))
    {
        // ★ v2.3新增：先查Hash缓存
        var cached = _hashCacheStore.Lookup(
            relativePath, sourceInfo.Length, sourceInfo.LastWriteTimeUtc);
        
        if (cached != null)
        {
            // 缓存命中，使用缓存Hash，跳过SHA256计算
            computedSourceHash = cached.Hash;
        }
        else
        {
            // 缓存未命中，计算SHA256并更新缓存
            computedSourceHash = ComputeHash(sourceInfo.FullName);
            _hashCacheStore.Update(relativePath, new HashCacheEntry { ... });
        }

        if (!string.IsNullOrWhiteSpace(previousEntry.Hash))
        {
            return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                ? BackupDecision.Unchanged
                : BackupDecision.Updated;
        }
        return BackupDecision.Updated;
    }

    return metadataChanged ? BackupDecision.Updated : BackupDecision.Unchanged;
}
```

### 5.1.3 新增RunEventDrivenAsync方法（事件驱动入口）

```csharp
/// <summary>
/// 事件驱动增量备份入口。启动FSW监听+防抖+Worker Pool+定时全量校验。
/// 长驻运行，直到CancellationToken取消。
/// </summary>
public async Task RunEventDrivenAsync(BackupEngineOptions options, CancellationToken cancellationToken)
{
    // 初始化各组件
    var manifestStore = new ManifestStore(_logger);
    await manifestStore.LoadAsync(manifestPath, cancellationToken);
    
    var hashCacheStore = new HashCacheStore(_logger);
    await hashCacheStore.LoadAsync(hashCachePath, cancellationToken);
    
    var eventQueue = new EventQueue(options.EventQueueCapacity, _logger);
    var taskChannel = new IncrementalTaskChannel(capacity, backpressureThreshold, _logger);
    var debouncer = new EventDebouncer(options.DebounceWindowMs, _logger);
    var changeDetector = new FileSystemWatcherChangeDetector(_logger);
    var fileCopier = new FileCopier(options.LargeFileThresholdBytes, options.AsyncCopyBufferSize, _logger);
    var workerPool = new WorkerPool(options.MaxConcurrency, taskChannel, fileCopier, manifestStore, hashCacheStore, _logger);
    
    // 启动防抖器（防抖输出→任务通道）
    debouncer.Start(task => taskChannel.TryWrite(task));
    
    // 启动事件消费循环（EventQueue→Debouncer）
    var eventConsumerTask = Task.Run(async () => {
        await foreach (var evt in eventQueue.Reader.ReadAllAsync(cancellationToken))
        {
            debouncer.OnEvent(evt);
        }
    });
    
    // 启动Worker Pool
    workerPool.Start(cancellationToken);
    
    // 启动FSW（事件→EventQueue）
    changeDetector.Start(
        sourcePaths,
        onChange: evt => eventQueue.TryWrite(new EventQueueEntry { ... }),
        onError: err => { _logger.Log(Error, err.Message); ScheduleFullScan(); },
        cancellationToken);
    
    // 启动定时全量校验（不可关闭）
    using var fullScanTimer = new PeriodicTimer(TimeSpan.FromMinutes(options.FullScanIntervalMinutes));
    var fullScanTask = Task.Run(async () => {
        while (await fullScanTimer.WaitForNextTickAsync(cancellationToken))
        {
            await ExecuteFullScanAsync(sourceRoot, manifestStore, hashCacheStore, taskChannel, cancellationToken);
        }
    });
    
    // 等待取消
    try { await Task.Delay(Timeout.Infinite, cancellationToken); }
    catch (OperationCanceledException) { }
    
    // 优雅停机
    changeDetector.Stop();
    var remaining = debouncer.FlushAll();
    foreach (var task in remaining) taskChannel.TryWrite(task);
    taskChannel.Writer.TryComplete();
    await workerPool.WaitForCompletionAsync();
    await manifestStore.SaveAsync(CancellationToken.None);
    await hashCacheStore.SaveAsync(CancellationToken.None);
}
```

## **5.2 BackupService.cs改造点**

### 5.2.1 改造概览

| 现有代码 | 改造方式 | 说明 |
|---------|---------|------|
| `_recentEvents` (Dictionary去重) | **替换** → EventQueue + EventDebouncer | 防抖逻辑从800ms硬编码改为可配置防抖窗口 |
| `_eventSync` (SemaphoreSlim串行化) | **移除** | Worker Pool替代串行执行 |
| `QueueRealtimeBackup()` → `Task.Run(HandleRealtimeChangeAsync)` | **替换** → EventQueue.TryWrite() | 事件入队替代直接Task.Run |
| `HandleRealtimeChangeAsync()` (直接执行备份) | **移除** | 由Worker Pool统一执行 |
| `CopyDirectoryAsync()` (串行复制) | **替换** → Worker Pool并发复制 | 通过IncrementalTaskChannel分发 |
| `FileSystemWatcher`直接创建 | **替换** → IChangeDetector | 通过接口抽象，便于测试和v3.0替换 |
| `_watchers` (Dictionary管理) | **移至** FileSystemWatcherChangeDetector | 管理职责下沉 |

### 5.2.2 Start方法改造

**当前**：
```csharp
if (_incremental) {
    StartRealtimeMonitoring();  // 直接启动FSW，事件中Task.Run执行备份
}
```

**v2.3改造**：
```csharp
if (_incremental) {
    // 启动BackupEngine的事件驱动模式
    _backupEngineCts = new CancellationTokenSource();
    _eventDrivenTask = _backupEngine.RunEventDrivenAsync(_engineOptions, _backupEngineCts.Token);
}
```

### 5.2.3 PerformBackup改造

**当前**：串行CopyDirectoryAsync，含模拟延迟循环。

**v2.3改造**：
```csharp
private async void PerformBackup(CancellationToken token)
{
    // 移除模拟延迟循环
    // 使用BackupEngine.RunAsync（已集成流式枚举+并发复制+Hash缓存）
    var report = await _backupEngine.RunAsync(_engineOptions, token);
    // 上报结果...
}
```

## **5.3 Models.cs新增模型**

| 模型 | 说明 | 是否新增 |
|------|------|---------|
| BackupTiming | 备份耗时明细 | **新增** |
| HashCacheEntry | Hash缓存条目 | **新增** |
| HashCacheFile | Hash缓存文件 | **新增** |
| FileChangeEvent | 文件变更事件 | **新增** |
| FileChangeType | 变更类型枚举 | **新增** |
| IncrementalTask | 增量备份任务 | **新增** |
| ChangeDetectorError | 变更检测器错误 | **新增** |
| FileCopyResult | 文件复制结果 | **新增** |
| WorkerPoolStatistics | Worker池统计 | **新增** |
| HashCacheStatistics | Hash缓存统计 | **新增** |
| BackupEngineOptions新增字段 | DebounceWindowMs等 | **扩展** |
| BackupReport新增字段 | Breakdown | **扩展** |

## **5.4 向后兼容策略**

### 5.4.1 Manifest格式兼容

| 场景 | 处理策略 |
|------|---------|
| v2.2.4 Manifest → v2.3读取 | ✅ 直接兼容，JSON结构不变，Version="1.0" |
| v2.3 Manifest → v2.2.4读取 | ✅ 新增字段（Breakdown）在v2.2.4中忽略（JSON反序列化容错） |
| Manifest损坏 | ⚠️ 记录Warn日志，降级为全量备份，重建Manifest |

### 5.4.2 Hash缓存文件兼容

| 场景 | 处理策略 |
|------|---------|
| 无.hashcache.json | ✅ 按无缓存模式执行，备份完成后创建 |
| .hashcache.json损坏 | ⚠️ 记录Warn日志，按无缓存模式执行，备份完成后重建 |
| .hashcache.json版本不兼容 | ⚠️ 记录Warn日志，忽略缓存，备份完成后重建 |

### 5.4.3 备份模式兼容

| 模式 | v2.2.4行为 | v2.3行为 | 兼容性 |
|------|-----------|---------|--------|
| Full Backup | 全量扫描+全量复制 | 全量扫描(流式)+并发复制 | ✅ 结果一致，性能提升 |
| Incremental Backup | 定时轮询+串行复制 | 事件驱动+并发复制+双保险 | ✅ 结果一致，性能提升 |
| CompareMode.TimeSize | 元数据比较 | 元数据比较(同逻辑) | ✅ 完全兼容 |
| CompareMode.Hash | Hash比较(每次计算) | Hash比较(缓存优先) | ✅ 结果一致，性能提升 |
| CompareMode.Auto | TimeSize+Hash混合 | TimeSize+HashCache混合 | ✅ 结果一致，性能提升 |

### 5.4.4 BackupService渐进改造策略

```
Phase 1: 引入BackupEngine.RunAsync（流式枚举+Manifest Dictionary）
         BackupService.PerformBackup内部调用新RunAsync
         FileSystemWatcher保留现有实现（暂不改造）
         
Phase 2: 引入EventQueue+EventDebouncer+WorkerPool
         替换BackupService的FSW事件处理
         引入HashCacheStore

Phase 3: BackupService.Start切换到RunEventDrivenAsync
         移除旧的_recentEvents和_eventSync
```

---

# **6. 错误处理与恢复**

## **6.1 FileSystemWatcher丢事件恢复**

| 场景 | 检测方式 | 恢复策略 | 预期结果 |
|------|---------|---------|---------|
| FSW内部缓冲区溢出 | `watcher.Error`事件触发 | 触发立即全量扫描补偿 | 遗漏文件在下次全量校验前被捕获 |
| FSW事件丢失（无Error事件） | 定时全量校验发现Manifest不一致 | 推入IncrementalTaskChannel补备份 | 最坏延迟=FullScanIntervalMinutes |
| 源目录被删除后重建 | FSW抛出Error→目录不存在 | 全量校验时发现目录恢复，重新注册FSW | 恢复监控 |

**恢复流程**：

```
FSW.Error事件触发
    │
    ▼
记录Error日志 + 发送BackupAlarm
    │
    ▼
ScheduleImmediateFullScan()         ←── 立即触发一次全量校验
    │
    ▼
ExecuteFullScanAsync()
    ├── 流式枚举所有文件
    ├── 逐文件比较Manifest
    ├── 发现遗漏文件 → 推入TaskChannel
    └── 重新注册FSW（若源目录恢复）
```

## **6.2 Worker异常处理**

| 异常类型 | 处理策略 | 影响范围 |
|---------|---------|---------|
| 单文件复制失败 | 记录失败原因到failures列表，继续处理其他文件 | 仅该文件 |
| 目标磁盘空间不足 | 标记文件失败，记录ERROR_DISK_FULL，不中断Worker Pool | 仅该文件 |
| 源文件被占用(SharingViolation) | 标记文件失败，记录原因，后续全量校验可重试 | 仅该文件 |
| Worker线程未处理异常 | Task包装try-catch，记录Error日志，Worker自动退出并补充 | 单个Worker |
| 所有Worker阻塞 | Channel积压触发背压，暂停事件入队 | 全局延迟 |
| OperationCanceledException | 正常退出Worker循环 | 优雅停机 |

**Worker异常不扩散原则**：单个文件的复制失败绝不中断整个Worker Pool的运行。

## **6.3 HashCache损坏恢复**

| 场景 | 检测方式 | 恢复策略 |
|------|---------|---------|
| .hashcache.json格式错误 | JsonSerializer.Deserialize抛出JsonException | 记录Warn日志，_cache设为空字典，按无缓存模式执行，备份完成后重建 |
| .hashcache.json版本号不兼容 | Version字段 > "1.0" | 记录Warn日志，忽略缓存，按无缓存模式执行 |
| 单个Entry的Hash字段格式错误 | Hash.Length != 64 或含非法字符 | 忽略该条目，记录Warn日志 |
| Hash缓存与实际文件不一致 | 文件Size/LastWriteUtc已变更 | Lookup返回null（缓存自动失效），重新计算Hash并更新 |

## **6.4 Manifest损坏恢复**

| 场景 | 检测方式 | 恢复策略 |
|------|---------|---------|
| .backup-manifest.json格式错误 | LoadAsync返回false | 调用方降级为全量备份模式(isFull=true)，备份完成后重建Manifest |
| Manifest条目重复键 | Dictionary构建时检测 | 保留后加载条目，记录Warn日志 |
| Manifest与目标目录实际不一致 | 定时全量校验发现 | 推入增量任务修正 |

---

# **7. 性能预估**

## **7.1 各优化项预期性能提升**

| 优化项 | 优化前(v2.2.4) | 优化后(v2.3) | 预期提升 | 提升原理 |
|--------|---------------|-------------|---------|---------|
| **FileSystemWatcher事件驱动** | 定时轮询(10min间隔) | 实时事件(≤3s延迟) | 启动延迟降低99%+ | 事件驱动替代轮询 |
| **防抖合并** | 同文件800ms内多事件多次备份 | 合并为1次 | 备份次数降低50~80% | 减少重复IO |
| **流式枚举** | GetFiles全量加载(1M文件≈2GB内存) | EnumerateFiles惰性(≤100MB) | 内存占用降低95% | 惰性枚举不预分配 |
| **Manifest Dictionary索引** | List线性遍历O(N) | Dictionary哈希查找O(1) | 查找性能提升100~1000倍 | 10万条目: 100ms→0.01ms |
| **Channel并发复制** | foreach串行复制 | N个Worker并发(N=CPU核数) | 小文件吞吐提升3~8倍 | 并行IO利用多核 |
| **小文件优先级** | 按发现顺序执行 | 小文件先执行 | 长尾延迟降低50%+ | 大文件不阻塞小文件 |
| **Hash缓存** | 每次Hash变更都计算SHA256 | 元数据未变→缓存命中跳过 | Hash计算减少90%+ | 空间换时间 |
| **大文件异步复制** | File.Copy同步阻塞 | CopyToAsync不阻塞 | 大文件不阻塞Worker | 异步IO+SequentialScan |
| **4MB分块** | 默认80KB缓冲区 | 4MB缓冲区 | 大文件复制速度提升2~5倍 | 减少系统调用次数 |

## **7.2 综合性能预估**

### 场景1：10,000个小文件（平均10KB）增量备份

| 指标 | v2.2.4 | v2.3 | 提升 |
|------|--------|------|------|
| 扫描耗时 | ~2s (GetFiles) | ~0.5s (EnumerateFiles) | 4x |
| 比较耗时 | ~5s (List线性查找) | ~0.05s (Dictionary) | 100x |
| 复制耗时 | ~30s (串行) | ~5s (8并发) | 6x |
| Hash计算 | ~20s (全量计算) | ~2s (90%缓存命中) | 10x |
| **总耗时** | **~57s** | **~7.5s** | **7.6x (降低87%)** |

### 场景2：大目录全量校验（1,000,000文件）

| 指标 | v2.2.4 | v2.3 | 提升 |
|------|--------|------|------|
| 内存占用(枚举) | ~2GB | ~100MB | 20x |
| 扫描+比较 | ~60s | ~10s (并行扫描+Dictionary) | 6x |

---

# **8. 实现顺序与依赖关系**

## **8.1 实现依赖图**

```
┌─────────────────────────────────────────────────────┐
│                   实现依赖关系图                      │
│                                                      │
│   Phase 1a ───────────────┐                         │
│   ├─ EventQueue           │                         │
│   ├─ EventDebouncer       │  Phase 1c              │
│   └─ IChangeDetector      ──┼─ ManifestStore       │
│       (FSW实现)            │  (Dictionary索引)      │
│                            │                         │
│   Phase 1b ───────────────┤                         │
│   ├─ StreamScanner        │                         │
│   └─ 全量校验执行器        │                         │
│                            │                         │
│                            ▼                         │
│                      Phase 2a ─────────────┐        │
│                      ├─ IncrementalTaskChannel│      │
│                      ├─ WorkerPool        │  │      │
│                      └─ FileCopier        │  │      │
│                                          │  │      │
│                      Phase 2b ───────────┤  │      │
│                      ├─ HashCacheStore   │  │      │
│                      └─ 异步大文件复制    │  │      │
│                                          │  │      │
│                      Phase 3 ────────────┘  │      │
│                      ├─ IFileTransferStrategy    │  │
│                      ├─ IFileSelectionStrategy   │  │
│                      └─ IChangeDetector扩展      │  │
│                                              │      │
│                      BackupEngine集成 ◄──────┘      │
│                      (RunEventDrivenAsync)          │
└─────────────────────────────────────────────────────┘
```

## **8.2 并行开发可行性**

| 工作流 | 可并行项 | 前置依赖 | 估时 |
|--------|---------|---------|------|
| **Phase 1a: 事件管道** | EventQueue, EventDebouncer, IChangeDetector+FSW实现 | 无 | 3天 |
| **Phase 1b: 流式扫描** | StreamScanner, 全量校验执行器 | 无 | 2天 |
| **Phase 1c: Manifest索引** | ManifestStore | 无 | 1天 |
| **Phase 2a: 并发复制** | IncrementalTaskChannel, WorkerPool, FileCopier | Phase 1a(EventQueue) + Phase 1c(ManifestStore) | 4天 |
| **Phase 2b: 缓存与异步** | HashCacheStore, 异步大文件复制 | Phase 1c(ManifestStore) | 3天 |
| **Phase 3: 预留接口** | IFileTransferStrategy, IFileSelectionStrategy | Phase 2a | 1天 |
| **集成: BackupEngine** | RunEventDrivenAsync, EvaluateIncrementalWithCache | All Phases | 3天 |
| **集成: BackupService** | 改造Start/PerformBackup/移除旧逻辑 | BackupEngine集成 | 2天 |

## **8.3 建议实现路线**

```
Week 1:  Phase 1a + Phase 1b + Phase 1c (并行开发)
         ├─ 开发者A: EventQueue + EventDebouncer + IChangeDetector
         ├─ 开发者B: StreamScanner + 全量校验执行器
         └─ 开发者C: ManifestStore

Week 2:  Phase 2a + Phase 2b (并行开发)
         ├─ 开发者A: WorkerPool + IncrementalTaskChannel
         ├─ 开发者B: FileCopier (大小文件分轨)
         └─ 开发者C: HashCacheStore

Week 3:  Phase 3 + 集成 + 测试
         ├─ 开发者A: IFileTransferStrategy + IFileSelectionStrategy
         ├─ 开发者B: BackupEngine.RunEventDrivenAsync集成
         ├─ 开发者C: BackupService改造
         └─ 所有人: 集成测试 + 性能基准测试
```

## **8.4 验证检查点**

| 检查点 | 验证内容 | 通过标准 |
|--------|---------|---------|
| CP1 (Phase 1完成) | EventQueue入队/溢出、防抖合并、流式枚举内存、Manifest O(1)查找 | 单元测试全部通过 |
| CP2 (Phase 2完成) | Worker Pool并发度、Hash缓存命中率、大文件异步不阻塞 | 性能基准测试达标 |
| CP3 (集成完成) | 向后兼容、双保险补偿、优雅停机 | 集成测试全部通过 |
| CP4 (发布前) | 10,000小文件耗时降低≥60%、事件延迟≤3s、Manifest查找≤0.01ms | 验收标准AC-NF全通过 |
