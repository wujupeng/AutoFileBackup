# AutoFileBackupSystem v2.3 编码任务列表

> **文档版本**：v1.0  
> **项目版本**：v2.2.4 → v2.3  
> **核心主题**：事件驱动 + 并发IO  
> **技术栈**：C# / .NET 8  
> **编写日期**：2026-05-26  

---

## 任务总览

| 阶段 | 任务数 | 预计工时 | 核心目标 |
|------|--------|---------|---------|
| Phase 1（事件驱动+流式枚举+Manifest索引） | 12 | 36h | 消除定时轮询，流式枚举，O(1)查找 |
| Phase 2（并发复制+Hash缓存+异步大文件） | 10 | 30h | 并发IO，缓存跳过，大文件异步 |
| Phase 3（v3.0预留接口） | 3 | 6h | 抽象接口定义 |
| 集成与测试 | 5 | 18h | 端到端集成，性能验证，兼容性 |
| **合计** | **30** | **90h** | — |

---

## 1. Phase 1：事件驱动 + 流式枚举 + Manifest Dictionary索引

### 1.1 新增数据模型定义

- [ ] **T001** 新增事件与任务相关数据模型
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：无
  - **涉及文件**：`CiiSysBkTool.Shared/Models.cs`（修改）
  - **任务描述**：在 Models.cs 中新增以下类型定义：
    - `FileChangeType` 枚举（Created/Changed/Renamed/Deleted）
    - `FileChangeEvent` 类（FilePath, ChangeType, TimestampUtc, SourcePath）
    - `EventQueueEntry` 类（FilePath, ChangeType, TimestampUtc, SourcePath）
    - `IncrementalTask` 类（SourceFilePath, TargetFilePath, RelativePath, FileSize, Decision）
    - `ChangeDetectorError` 类（Message, Exception）
    - `FileCopyResult` 类（Success, BytesCopied, HashComputed, HashEntry, ErrorMessage）
    - `WorkerPoolStatistics` 类（CompletedCount, FailedCount, TotalBytesCopied, Failures）
    - `HashCacheStatistics` 类（TotalEntries, HitCount, MissCount, HitRate）
    - `BackupDecision` 枚举（New/Updated/Unchanged）
    - `BackupFailure` 类（RelativePath, ErrorMessage）
  - **验收标准**：所有新类型编译通过，字段类型和访问修饰符符合设计文档定义

### 1.2 IChangeDetector 接口定义与 FSW 实现

- [ ] **T002** 定义 IChangeDetector 接口
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/IChangeDetector.cs`（新建）
  - **任务描述**：定义文件变更检测器抽象接口，包含：
    - `Start(IReadOnlyList<string> sourcePaths, Action<FileChangeEvent> onChange, Action<ChangeDetectorError> onError, CancellationToken ct)` 方法
    - `Stop()` 方法
    - 继承 `IDisposable`
  - **验收标准**：接口编译通过，方法签名与设计文档一致

- [ ] **T003** 实现 FileSystemWatcherChangeDetector
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T002
  - **涉及文件**：`CiiSysBkTool.Shared/FileSystemWatcherChangeDetector.cs`（新建）
  - **任务描述**：基于 FileSystemWatcher 实现 IChangeDetector 接口：
    - 为每个 sourcePath 创建 FileSystemWatcher，IncludeSubdirectories=true
    - NotifyFilter 包含 FileName | DirectoryName | LastWrite | CreationTime | Size
    - InternalBufferSize = 65536（64KB，减少溢出）
    - 事件回调中仅调用 onChange 委托推入事件队列，禁止执行任何IO操作
    - Error 事件调用 onError 委托
    - 实现 Stop() 方法释放所有 Watcher
    - 支持目录不存在时跳过并记录 Warn 日志
  - **验收标准**：文件变更时 onChange 被调用且不执行IO；Error事件触发 onError；Stop后不再触发事件

### 1.3 EventQueue 事件缓冲队列

- [ ] **T004** 实现 EventQueue 有界缓冲队列
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/EventQueue.cs`（新建）
  - **任务描述**：实现文件变更事件的有界 Channel 缓冲队列：
    - 使用 `Channel<EventQueueEntry>` 创建有界通道，容量默认10000
    - `TryWrite(EventQueueEntry entry)` 非阻塞入队，队列满时丢弃最旧事件并记录 Warn 日志
    - 溢出逻辑：TryWrite 失败时 TryRead 最旧事件，Interlocked.Increment 丢弃计数，重试入队
    - 提供 `Reader` 属性供 EventDebouncer 消费
    - 提供 `DroppedCount` 属性统计已丢弃事件数
    - 实现 IDisposable
  - **验收标准**：队列满时新事件入队后最旧事件被丢弃且记录日志；DroppedCount 准确

### 1.4 EventDebouncer 防抖合并器

- [ ] **T005** 实现 EventDebouncer 防抖合并器
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/EventDebouncer.cs`（新建）
  - **任务描述**：实现事件防抖合并逻辑：
    - `OnEvent(EventQueueEntry entry)` 方法：同一文件多条事件合并，更新时间戳和变更类型
    - 合并策略：Created+Changed→Created；Deleted+Created→Changed；其他取最新
    - 内部用 `Dictionary<string, DebounceEntry>` 维护待处理事件，按 FilePath 键
    - `Start(Action<IncrementalTask> onFlushed)` 启动定时器，每 debounceWindowMs/2 触发一次刷新
    - 刷新逻辑：检查所有待处理事件，超过防抖窗口的转换为 IncrementalTask 推出
    - 防抖窗口默认2000ms，支持1~3000ms范围配置
    - `FlushAll()` 立即刷新所有待处理事件（停机前确保不丢事件）
    - 实现 IDisposable
  - **验收标准**：同一文件1秒内3次Changed事件仅生成1条增量任务；防抖窗口到期后事件被刷新；FlushAll返回所有待处理事件

### 1.5 StreamScanner 流式枚举 + 并行扫描

- [ ] **T006** 实现 StreamScanner 流式文件扫描器
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：无
  - **涉及文件**：`CiiSysBkTool.Shared/StreamScanner.cs`（新建）
  - **任务描述**：实现流式文件枚举和并行子目录扫描：
    - `EnumerateFilesAsync(string sourceRoot, CancellationToken ct)` 返回 `IAsyncEnumerable<string>`
    - 先 yield 源目录根层文件（EnumerateFiles + TopDirectoryOnly）
    - 获取子目录列表后，使用 `Parallel.ForEachAsync` 并行扫描子目录
    - 最大并行度 = `Math.Clamp(Environment.ProcessorCount, 2, 16)`
    - 目录权限不足时跳过并记录 Warn 日志，继续枚举其他目录
    - 检测并跳过符号链接，不递归进入
    - 支持 CancellationToken 即时停止
  - **验收标准**：使用 EnumerateFiles 而非 GetFiles；多子目录并行扫描；取消后1秒内停止；权限不足时跳过不中断

### 1.6 ManifestStore Dictionary 索引

- [ ] **T007** 实现 ManifestStore（Manifest Dictionary 索引存储）
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/ManifestStore.cs`（新建）
  - **任务描述**：实现 Manifest 的 Dictionary 哈希表索引存储：
    - `LoadAsync(string manifestPath, CancellationToken ct)` 加载 JSON 并构建 `Dictionary<string, BackupFileEntry>` 索引
    - 键为 RelativePath，比较器为 `StringComparer.OrdinalIgnoreCase`（Windows 大小写不敏感）
    - 重复键保留后加载条目，记录 Warn 日志
    - Manifest 文件损坏时返回 false，调用方降级为全量备份
    - Manifest 不存在时创建空索引，返回 true（首次备份）
    - `Lookup(string relativePath)` O(1) 查找
    - `MarkCompleted(string relativePath, BackupFileEntry entry)` 增量更新内存索引
    - `MarkFailed(string relativePath)` 标记失败，保留旧条目
    - `SaveAsync(CancellationToken ct)` 持久化当前 Manifest 到文件
    - `CurrentIndex` 属性供全量校验遍历使用
  - **验收标准**：10万条目查找耗时≤0.01ms；大小写不敏感查找正确；损坏时返回false；增量更新不重建全量索引

### 1.7 BackupEngineOptions 扩展

- [ ] **T008** 扩展 BackupEngineOptions 新增配置字段
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/Models.cs`（修改）
  - **任务描述**：在 BackupEngineOptions 中新增 v2.3 配置字段：
    - `DebounceWindowMs`（默认2000，范围[1000, 3000]）
    - `MaxConcurrency`（默认 Math.Clamp(Environment.ProcessorCount, 2, 16)，范围[2, 16]）
    - `FullScanIntervalMinutes`（默认30，范围[5, 1440]）
    - `LargeFileThresholdBytes`（默认64MB）
    - `AsyncCopyBufferSize`（默认4MB）
    - `EventQueueCapacity`（默认10000）
    - `TaskChannelCapacity`（默认0，0表示自动计算为2×MaxConcurrency）
    - `BackpressureThreshold`（默认0，0表示自动计算为2×MaxConcurrency）
    - `HashCachePath`（可选，null时默认为目标目录下.hashcache.json）
  - **验收标准**：新增字段编译通过；默认值与设计文档一致；范围约束可配置生效

### 1.8 定时全量校验执行器

- [ ] **T009** 实现全量校验执行器（双保险机制）
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T006, T007
  - **涉及文件**：`CiiSysBkTool.Shared/FullScanExecutor.cs`（新建）
  - **任务描述**：实现定时全量校验执行逻辑：
    - `ExecuteAsync(sourceRoot, manifestStore, hashCacheStore, taskChannel, streamScanner, ct)` 方法
    - 使用 StreamScanner 流式枚举所有文件
    - 逐文件调用 ManifestStore.Lookup 比较，找出遗漏/变更文件
    - 遗漏文件转换为 IncrementalTask 推入 IncrementalTaskChannel
    - 记录遗漏文件数量的 Warn 日志
    - 源目录不可访问时记录 Error 日志，跳过本次校验，不中断实时监听
    - 支持 CancellationToken
  - **验收标准**：实时监听遗漏的文件被定时校验发现并推入任务通道；源目录不可访问时不中断实时监听

### 1.9 BackupReport 增强（耗时明细）

- [ ] **T010** 新增 BackupTiming 模型并扩展 BackupReport
  - **阶段**：Phase1 | **优先级**：P1 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/Models.cs`（修改）
  - **任务描述**：
    - 新增 `BackupTiming` 类，包含 ScanSeconds/CompareSeconds/CopySeconds/HashSeconds/ManifestSaveSeconds 字段
    - 在 `BackupReport` 中新增 `Breakdown` 属性（类型 BackupTiming，默认 new()）
  - **验收标准**：BackupTiming 编译通过；BackupReport 新字段向后兼容（v2.2.4反序列化时忽略新字段）

### 1.10 IBackupLogger 接口确认/扩展

- [ ] **T011** 确认或扩展 IBackupLogger 日志接口
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：无
  - **涉及文件**：`CiiSysBkTool.Shared/IBackupLogger.cs`（修改或确认）
  - **任务描述**：
    - 确认 IBackupLogger 接口是否已满足新组件的日志需求
    - 若不满足，扩展 Log 方法支持 Warn/Error 级别和结构化日志
    - 确保所有新组件（EventQueue/EventDebouncer/WorkerPool/HashCacheStore等）可使用统一日志接口
  - **验收标准**：IBackupLogger 可被所有新组件注入使用；支持 Warn/Error/Info 级别日志

### 1.11 Phase 1 单元测试

- [ ] **T012** Phase 1 核心组件单元测试
  - **阶段**：Phase1 | **优先级**：P0 | **依赖**：T003, T004, T005, T006, T007, T009
  - **涉及文件**：`CiiSysBkTool.Shared.Tests/`（新建测试类）
  - **任务描述**：为 Phase 1 所有新组件编写单元测试：
    - EventQueue：入队/溢出丢弃/DroppedCount 准确性
    - EventDebouncer：防抖合并正确性/MergeChangeType逻辑/FlushAll不丢事件
    - FileSystemWatcherChangeDetector：事件推入不执行IO/错误回调触发
    - StreamScanner：使用EnumerateFiles而非GetFiles/取消支持/权限不足跳过
    - ManifestStore：O(1)查找/大小写不敏感/损坏降级/增量更新
    - FullScanExecutor：遗漏文件发现/源目录不可访问处理
  - **验收标准**：所有单元测试通过；覆盖正常路径和异常路径

---

## 2. Phase 2：并发复制 + Hash缓存 + 异步大文件

### 2.1 IncrementalTaskChannel 优先级任务通道

- [ ] **T013** 实现 IncrementalTaskChannel（优先级任务通道）
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T001, T004
  - **涉及文件**：`CiiSysBkTool.Shared/IncrementalTaskChannel.cs`（新建）
  - **任务描述**：实现增量备份任务通道：
    - 使用 `Channel<IncrementalTask>` 创建有界通道
    - `TryWrite(IncrementalTask task)` 推入任务
    - 小文件（<1MB）优先执行机制：可使用 PriorityQueue 或双通道（小文件通道+大文件通道）实现优先级
    - `PendingCount` 当前积压任务数
    - `IsBackpressured` 积压超过阈值时触发背压控制（阈值默认 2×ProcessorCount）
    - 提供 `Reader` 属性供 Worker Pool 消费
    - 实现 IDisposable
  - **验收标准**：小文件任务先于大文件被消费；背压阈值触发时 IsBackpressured=true；通道容量正确

### 2.2 FileLockManager 文件级互斥锁

- [ ] **T014** 实现 FileLockManager（文件级写入互斥锁）
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：无
  - **涉及文件**：`CiiSysBkTool.Shared/FileLockManager.cs`（新建）
  - **任务描述**：实现文件级并发写入互斥锁管理器：
    - 内部使用 `ConcurrentDictionary<string, SemaphoreSlim>` 管理每个目标文件路径的信号量
    - 键比较使用 `StringComparer.OrdinalIgnoreCase`
    - `WaitAsync(string filePath, CancellationToken ct)` 获取文件锁
    - `Release(string filePath)` 释放文件锁
    - 使用 GetOrAdd 确保 SemaphoreSlim 只创建一次（初始1，最大1）
  - **验收标准**：并发写同一目标文件时串行化；不同文件可并行写入；锁释放后下一个等待者可获取

### 2.3 FileCopier 文件复制器（大小文件分轨）

- [ ] **T015** 实现 FileCopier（大小文件分轨复制）
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/FileCopier.cs`（新建）
  - **任务描述**：实现文件复制器，支持大小文件分轨复制策略：
    - `CopyFileAsync(sourcePath, targetPath, fileSize, ct)` 方法
    - 小文件（<64MB）：使用 `File.Copy` 同步快速路径
    - 大文件（≥64MB）：使用 `CopyToAsync` 异步复制路径
      - 源文件流：FileMode.Open, FileAccess.Read, FileShare.ReadWrite, FileOptions.SequentialScan | FileOptions.Asynchronous
      - 目标文件流：FileMode.Create, FileAccess.Write, FileShare.None, FileOptions.Asynchronous
      - 缓冲区大小：4MB（4×1024×1024）
    - 确保目标目录存在（Directory.CreateDirectory）
    - 大文件复制中断时删除不完整目标文件
    - 源文件被占用时标记失败（sharing violation），不中断
    - 返回 FileCopyResult 包含成功状态和已复制字节数
  - **验收标准**：小文件走 File.Copy；大文件走 CopyToAsync + SequentialScan + 4MB缓冲区；取消时删除不完整文件；源文件锁定时不中断

### 2.4 WorkerPool 并发工作池

- [ ] **T016** 实现 WorkerPool（并发文件复制工作池）
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T013, T014, T015, T007
  - **涉及文件**：`CiiSysBkTool.Shared/WorkerPool.cs`（新建）
  - **任务描述**：实现并发文件复制工作池：
    - 构造函数接收 workerCount/taskChannel/fileCopier/manifestStore/hashCacheStore/logger
    - `Start(CancellationToken ct)` 启动 workerCount 个 Worker 循环
    - Worker 循环：`await foreach task in _taskChannel.Reader.ReadAllAsync(ct)` 拉取任务
    - 每个任务执行流程：
      1. `_fileLock.WaitAsync(task.TargetFilePath)` 获取文件级互斥锁
      2. `_fileCopier.CopyFileAsync(...)` 执行复制
      3. `_manifestStore.MarkCompleted(...)` 更新 Manifest 索引
      4. Hash 计算时更新 HashCacheStore
      5. `_fileLock.Release(task.TargetFilePath)` 释放锁
    - 成功时 `Interlocked.Increment(ref _completedCount)` 和 `Interlocked.Add(ref _totalBytesCopied, fileSize)`
    - 单文件失败时记录到 `_failures` 列表，不中断 Worker 继续处理下一个任务
    - `WaitForCompletionAsync()` 等待所有 Worker 完成
    - `GetStatistics()` 返回统计数据
    - Worker 线程未处理异常：Task 包 try-catch，记录 Error，Worker 自动退出
  - **验收标准**：并发度 = workerCount；单文件失败不中断其他；统计计数准确；文件级互斥正确

### 2.5 HashCacheStore Hash 缓存存储

- [ ] **T017** 实现 HashCacheStore（Hash 缓存存储）
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T007
  - **涉及文件**：`CiiSysBkTool.Shared/HashCacheStore.cs`（新建）
  - **任务描述**：实现 Hash 缓存的加载/查找/更新/持久化：
    - `LoadAsync(string cacheFilePath, CancellationToken ct)` 加载 .hashcache.json
      - 文件不存在：创建空缓存，返回 true
      - 文件损坏/版本不兼容：返回 false，按无缓存模式执行
    - 内部使用 `Dictionary<string, HashCacheEntry>` 索引，键为 RelativePath
    - `Lookup(relativePath, size, lastWriteUtc)` 查询缓存
      - 路径匹配且 Size+LastWriteUtc 一致 → 缓存命中，返回 entry
      - 路径不匹配或元数据不一致 → 缓存未命中，返回 null
    - 命中/未命中计数使用 Interlocked 原子操作
    - `Update(relativePath, HashCacheEntry entry)` 更新/新增缓存记录
    - `Cleanup(IReadOnlyDictionary<string, BackupFileEntry> currentManifest)` 清理不存在于当前 Manifest 的缓存记录
    - `SaveAsync(CancellationToken ct)` 持久化到 .hashcache.json
    - `GetStatistics()` 返回命中/未命中/命中率统计
  - **验收标准**：元数据一致时缓存命中返回Hash；元数据变更时缓存失效返回null；持久化后重新加载内容一致；清理后不包含已删除文件缓存

### 2.6 HashCacheFile/HashCacheEntry 数据模型

- [ ] **T018** 新增 HashCacheFile 和 HashCacheEntry 数据模型
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T001
  - **涉及文件**：`CiiSysBkTool.Shared/Models.cs`（修改）
  - **任务描述**：新增 Hash 缓存相关的数据模型：
    - `HashCacheEntry` 类：RelativePath（键）、Size、LastWriteUtc、Hash（64字符十六进制大写）
    - `HashCacheFile` 类：Version（"1.0"）、SourceRoot、LastUpdatedUtc、Entries（List<HashCacheEntry>）
    - 确保支持 System.Text.Json 序列化/反序列化
  - **验收标准**：模型可正确序列化/反序列化为 .hashcache.json 格式；Hash 字段格式正确

### 2.7 EvaluateIncrementalWithCache 集成 Hash 缓存

- [ ] **T019** 改造 BackupEngine.EvaluateIncremental 集成 Hash 缓存
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T007, T017
  - **涉及文件**：`CiiSysBkTool.Shared/BackupEngine.cs`（修改）
  - **任务描述**：改造增量文件比较逻辑，集成 Hash 缓存：
    - 新增 `EvaluateIncrementalWithCache` 方法
    - CompareMode.TimeSize：仅元数据比较，逻辑不变
    - CompareMode.Hash 或 Auto+元数据变更时：
      1. 先查 HashCacheStore.Lookup，命中则使用缓存 Hash，跳过 SHA256 计算
      2. 未命中则计算 SHA256 并调用 HashCacheStore.Update 更新缓存
    - Auto 模式：先元数据判断→元数据未变则查 Hash 缓存→缓存命中跳过→缓存未命中才计算 Hash
    - EnableHashWhenUncertain=true 时，元数据变更后仍用 Hash 二次确认
  - **验收标准**：Auto 模式下元数据未变文件跳过 Hash 计算；缓存命中时不调用 ComputeHash；结果与 v2.2.4 一致

### 2.8 大文件进度报告

- [ ] **T020** 实现大文件异步复制进度报告
  - **阶段**：Phase2 | **优先级**：P1 | **依赖**：T015
  - **涉及文件**：`CiiSysBkTool.Shared/FileCopier.cs`（修改）
  - **任务描述**：在大文件异步复制过程中添加进度报告机制：
    - 每 64MB 报告一次复制进度更新
    - 通过回调或事件通知当前已复制字节数/总字节数/当前文件路径
    - 进度报告不阻塞复制流程
  - **验收标准**：2GB 文件复制过程中每 64MB 触发一次进度回调；进度回调不增加复制耗时

### 2.9 Phase 2 单元测试

- [ ] **T021** Phase 2 核心组件单元测试
  - **阶段**：Phase2 | **优先级**：P0 | **依赖**：T013, T014, T015, T016, T017
  - **涉及文件**：`CiiSysBkTool.Shared.Tests/`（修改）
  - **任务描述**：为 Phase 2 所有新组件编写单元测试：
    - IncrementalTaskChannel：优先级排序/背压控制/容量限制
    - FileLockManager：并发写同一文件串行化/不同文件并行
    - FileCopier：小文件走File.Copy/大文件走CopyToAsync/SequentialScan/4MB缓冲区/取消删除不完整文件
    - WorkerPool：并发度正确/单文件失败不中断/统计准确
    - HashCacheStore：命中/未命中/持久化/清理/损坏恢复
    - EvaluateIncrementalWithCache：Auto模式/缓存命中跳过/缓存失效重新计算
  - **验收标准**：所有单元测试通过；覆盖正常路径、边界条件和异常路径

### 2.10 背压控制集成

- [ ] **T022** 实现背压控制机制集成
  - **阶段**：Phase2 | **优先级**：P1 | **依赖**：T005, T013
  - **涉及文件**：`CiiSysBkTool.Shared/EventDebouncer.cs`（修改）, `CiiSysBkTool.Shared/IncrementalTaskChannel.cs`（修改）
  - **任务描述**：实现 EventDebouncer → IncrementalTaskChannel 的背压控制：
    - 当 IncrementalTaskChannel.IsBackpressured=true 时，EventDebouncer 延迟 Flush（暂停推入新任务）
    - 背压解除后恢复正常 Flush
    - 记录背压触发/解除的 Warn 日志
  - **验收标准**：Channel 积压超过阈值时防抖器暂停推入；Worker 消化后恢复；日志记录背压事件

---

## 3. Phase 3：v3.0 预留接口

### 3.1 IFileTransferStrategy 接口

- [ ] **T023** 定义 IFileTransferStrategy 接口及默认实现
  - **阶段**：Phase3 | **优先级**：P2 | **依赖**：T015
  - **涉及文件**：`CiiSysBkTool.Shared/IFileTransferStrategy.cs`（新建）, `CiiSysBkTool.Shared/LocalFileTransferStrategy.cs`（新建）
  - **任务描述**：
    - 定义 `IFileTransferStrategy` 接口：`Task<FileCopyResult> TransferAsync(sourcePath, targetPath, fileSize, ct)`
    - 实现 `LocalFileTransferStrategy` 作为 v2.3 默认实现，内部委托给 FileCopier
    - v2.3 禁止实现分块传输协议
  - **验收标准**：接口编译通过；LocalFileTransferStrategy 功能与 FileCopier 一致

### 3.2 IFileSelectionStrategy 接口

- [ ] **T024** 定义 IFileSelectionStrategy 接口及默认实现
  - **阶段**：Phase3 | **优先级**：P2 | **依赖**：T006
  - **涉及文件**：`CiiSysBkTool.Shared/IFileSelectionStrategy.cs`（新建）, `CiiSysBkTool.Shared/AllFilesSelectionStrategy.cs`（新建）
  - **任务描述**：
    - 定义 `IFileSelectionStrategy` 接口：`bool ShouldInclude(relativePath, fileSize, lastWriteUtc)`
    - 实现 `AllFilesSelectionStrategy` 返回 true（全量选择，v2.3 默认）
    - v2.3 禁止实现冷热分类算法
  - **验收标准**：接口编译通过；AllFilesSelectionStrategy 对所有文件返回 true

### 3.3 Phase 3 接口预留集成验证

- [ ] **T025** 验证 v3.0 预留接口与现有组件的集成
  - **阶段**：Phase3 | **优先级**：P2 | **依赖**：T023, T024
  - **涉及文件**：`CiiSysBkTool.Shared.Tests/`（修改）
  - **任务描述**：
    - 验证 FileCopier 可通过 IFileTransferStrategy 替换
    - 验证 StreamScanner 可通过 IFileSelectionStrategy 过滤文件
    - 验证 IChangeDetector 可替换为其他实现
    - 编写简单替换测试，确认接口抽象正确
  - **验收标准**：接口替换后功能不变；v2.3 代码中不存在 USN Journal P/Invoke、分块传输实现、冷热分类实现

---

## 4. 集成与端到端测试

### 4.1 BackupEngine.RunEventDrivenAsync 集成

- [ ] **T026** 实现 BackupEngine.RunEventDrivenAsync 方法（事件驱动入口）
  - **阶段**：集成 | **优先级**：P0 | **依赖**：T003, T004, T005, T006, T007, T009, T013, T016, T017
  - **涉及文件**：`CiiSysBkTool.Shared/BackupEngine.cs`（修改）
  - **任务描述**：实现事件驱动增量备份入口方法，组装所有组件：
    - 初始化 ManifestStore、HashCacheStore、EventQueue、IncrementalTaskChannel、EventDebouncer、IChangeDetector、FileCopier、WorkerPool
    - 启动防抖器（防抖输出→任务通道）
    - 启动事件消费循环（EventQueue.Reader→Debouncer.OnEvent）
    - 启动 Worker Pool
    - 启动 IChangeDetector（FSW事件→EventQueue.TryWrite；Error→日志+触发全量扫描）
    - 启动定时全量校验（PeriodicTimer，不可关闭）
    - 等待取消后优雅停机：Stop FSW → FlushAll → Complete通道 → WaitForCompletion → Save Manifest → Save HashCache
  - **验收标准**：文件变更后事件正确流转到 Worker Pool 执行备份；定时全量校验并行运行；优雅停机不丢事件

### 4.2 BackupEngine.RunAsync 改造（流式枚举+并发复制+Hash缓存）

- [ ] **T027** 改造 BackupEngine.RunAsync 集成流式枚举+并发复制+Hash缓存
  - **阶段**：集成 | **优先级**：P0 | **依赖**：T006, T007, T013, T016, T017, T019
  - **涉及文件**：`CiiSysBkTool.Shared/BackupEngine.cs`（修改）
  - **任务描述**：改造现有 RunAsync 方法：
    - 替换 Directory.GetFiles 为 StreamScanner.EnumerateFilesAsync
    - 替换线性遍历 Manifest 为 ManifestStore.Lookup O(1) 查找
    - 替换 foreach 串行 File.Copy 为 IncrementalTaskChannel + WorkerPool 并发复制
    - 替换直接 ComputeHash 为 EvaluateIncrementalWithCache（集成 Hash 缓存）
    - 流式枚举完成后关闭 TaskChannel 写入端，等待 WorkerPool 完成
    - 备份完成后持久化 Manifest 和 HashCache
    - 记录耗时明细到 BackupReport.Breakdown
  - **验收标准**：备份结果与 v2.2.4 一致；10,000 小文件备份耗时降低 ≥60%；Manifest 查找 O(1)

### 4.3 BackupService.cs 改造

- [ ] **T028** 改造 BackupService 集成新 BackupEngine
  - **阶段**：集成 | **优先级**：P0 | **依赖**：T026, T027
  - **涉及文件**：`AutoFileBackup/BackupService.cs`（修改）
  - **任务描述**：改造 BackupService 对接新 BackupEngine：
    - Start 方法：增量模式时启动 `_backupEngine.RunEventDrivenAsync`
    - PerformBackup 方法：移除模拟延迟循环，使用 `_backupEngine.RunAsync`
    - 移除 `_recentEvents` 和 `_eventSync`（由 EventQueue+EventDebouncer+WorkerPool 替代）
    - 移除 `QueueRealtimeBackup()` 和 `HandleRealtimeChangeAsync()`（由 Worker Pool 替代）
    - 移除 `CopyDirectoryAsync()` 串行复制（由 Worker Pool 并发复制替代）
    - 移除直接 FSW 创建和管理（由 IChangeDetector 替代）
    - 保留 BackupService 对 MainWindow 的进度通知接口不变
  - **验收标准**：增量备份启动后 FSW+定时校验同时运行；手动备份使用新 RunAsync；旧代码完全移除

### 4.4 MainWindow.xaml.cs 和 BkSystemReporter 适配

- [ ] **T029** 适配 MainWindow 和 BkSystemReporter 对接新进度报告
  - **阶段**：集成 | **优先级**：P1 | **依赖**：T027, T028
  - **涉及文件**：`AutoFileBackup/MainWindow.xaml.cs`（修改）, `AutoFileBackup/BkSystemReporter.cs`（修改）
  - **任务描述**：
    - MainWindow 适配新的备份进度通知格式（WorkerPool 统计 + 耗时明细）
    - 显示新增的耗时明细（扫描/比较/复制/Hash/持久化 各阶段耗时）
    - 显示 Hash 缓存命中率
    - BkSystemReporter 上报新增的 BackupTiming 字段
    - 上报 WorkerPoolStatistics 和 HashCacheStatistics
  - **验收标准**：MainWindow 可显示新格式进度和耗时明细；BkSystemReporter 正确上报新字段

### 4.5 端到端测试与性能验证

- [ ] **T030** 端到端集成测试与性能基准验证
  - **阶段**：集成 | **优先级**：P0 | **依赖**：T026, T027, T028, T029
  - **涉及文件**：`CiiSysBkTool.Shared.Tests/`（修改）, `AutoFileBackup.Tests/`（新建/修改）
  - **任务描述**：端到端集成测试和性能基准验证：
    - **向后兼容测试**：v2.2.4 格式 Manifest 可正常加载和升级
    - **双保险测试**：FSW 丢事件后定时校验补偿发现遗漏文件
    - **优雅停机测试**：取消后不丢事件，Manifest/HashCache 正确持久化
    - **并发安全测试**：多 Worker 并发复制文件级原子性正确
    - **性能基准测试**：
      - 10,000 小文件（平均10KB）增量备份耗时相比 v2.2.4 降低 ≥60%
      - Manifest 单次查找耗时 ≤0.01ms
      - Hash 缓存命中率 ≥90%
      - 流式枚举 1,000,000 文件内存增量 ≤100MB
      - 事件启动延迟 ≤3s
      - Worker Pool 并发线程数 ≤MaxConcurrency
    - **兼容性测试**：Full/Incremental 模式、Auto/TimeSize/Hash CompareMode 行为不变
  - **验收标准**：所有验收标准 AC-1.x/AC-2.x/AC-3.x/AC-NF.x 全部通过

---

## 依赖关系图

```
T001 ─┬─→ T002 ─→ T003 ─┐
      ├─→ T004 ──────────┤
      ├─→ T005 ──────────┤
      ├─→ T007 ─┬───────→┤
      ├─→ T008  │        │
      ├─→ T010  │        │
      └─→ T018  │        │
               │        │
T006 ──────┬──→┤        │
           │   │        │
T011 ──────┤   │        │
           │   │        │
T009 ← T006+T007       │
                       │
T012 ← T003+T004+T005+T006+T007+T009
                       │
T013 ← T001+T004 ─────┤
T014 (无依赖) ────────→┤
T015 ← T001 ──────────→┤
T016 ← T013+T014+T015+T007
T017 ← T007 ──────────→┤
T019 ← T007+T017 ──────→┤
T020 ← T015             │
T022 ← T005+T013        │
T021 ← T013+T014+T015+T016+T017
                       │
T023 ← T015             │
T024 ← T006             │
T025 ← T023+T024        │
                       │
T026 ← T003+T004+T005+T006+T007+T009+T013+T016+T017
T027 ← T006+T007+T013+T016+T017+T019
T028 ← T026+T027 ─────→┤
T029 ← T027+T028        │
T030 ← T026+T027+T028+T029
```

---

## 并行度分析

### 可并行开发的任务组

| 并行组 | 任务 | 预计工时 | 说明 |
|--------|------|---------|------|
| **并行组A** | T001, T002, T006, T014 | 10h | 数据模型+接口定义+StreamScanner+FileLockManager，无相互依赖 |
| **并行组B**（依赖A） | T003, T004, T005, T007 | 12h | FSW实现+EventQueue+Debouncer+ManifestStore，依赖T001/T002 |
| **并行组C**（依赖B） | T009, T013, T015, T017, T018 | 14h | 全量校验+TaskChannel+FileCopier+HashCacheStore+HashCache模型 |
| **并行组D**（依赖C） | T016, T019, T022 | 10h | WorkerPool+EvaluateWithCache+背压控制 |
| **并行组E**（依赖D） | T023, T024 | 4h | v3.0预留接口 |
| **集成组**（依赖全部） | T026, T027, T028, T029, T030 | 18h | 端到端集成与测试 |

### 关键路径

```
T001 → T002 → T003 → T013 → T016 → T026 → T028 → T030
  3h    2h     4h     3h     4h     6h     4h     6h = 32h（关键路径工时）
```

### 建议开发节奏（单人/双人）

**Week 1（36h）**：Phase 1 全部完成
- Day 1-2：T001+T002+T006+T014+T008+T010+T011（基础模型+接口+StreamScanner）
- Day 3-4：T003+T004+T005+T007（FSW+EventQueue+Debouncer+ManifestStore）
- Day 5：T009+T012（全量校验+Phase1测试）

**Week 2（30h）**：Phase 2 全部完成
- Day 1-2：T013+T014+T015+T018+T017（TaskChannel+FileCopier+HashCache）
- Day 3-4：T016+T019+T020+T022（WorkerPool+EvaluateWithCache+进度+背压）
- Day 5：T021（Phase2测试）

**Week 3（24h）**：Phase 3 + 集成 + 验收
- Day 1：T023+T024+T025（v3.0预留接口）
- Day 2-3：T026+T027（BackupEngine集成）
- Day 4：T028+T029（BackupService+UI适配）
- Day 5：T030（端到端测试+性能验证）

---

## 工时明细

| 任务ID | 任务名称 | 阶段 | 预计工时 |
|--------|---------|------|---------|
| T001 | 新增数据模型定义 | Phase1 | 3h |
| T002 | IChangeDetector 接口定义 | Phase1 | 2h |
| T003 | FileSystemWatcherChangeDetector 实现 | Phase1 | 4h |
| T004 | EventQueue 有界缓冲队列 | Phase1 | 3h |
| T005 | EventDebouncer 防抖合并器 | Phase1 | 4h |
| T006 | StreamScanner 流式扫描器 | Phase1 | 3h |
| T007 | ManifestStore Dictionary 索引 | Phase1 | 3h |
| T008 | BackupEngineOptions 扩展 | Phase1 | 2h |
| T009 | 全量校验执行器 | Phase1 | 3h |
| T010 | BackupTiming+BackupReport增强 | Phase1 | 2h |
| T011 | IBackupLogger 确认/扩展 | Phase1 | 2h |
| T012 | Phase 1 单元测试 | Phase1 | 5h |
| T013 | IncrementalTaskChannel 任务通道 | Phase2 | 3h |
| T014 | FileLockManager 文件级锁 | Phase2 | 2h |
| T015 | FileCopier 文件复制器 | Phase2 | 4h |
| T016 | WorkerPool 并发工作池 | Phase2 | 4h |
| T017 | HashCacheStore Hash 缓存 | Phase2 | 4h |
| T018 | HashCacheFile/Entry 数据模型 | Phase2 | 2h |
| T019 | EvaluateIncrementalWithCache | Phase2 | 3h |
| T020 | 大文件进度报告 | Phase2 | 2h |
| T021 | Phase 2 单元测试 | Phase2 | 5h |
| T022 | 背压控制集成 | Phase2 | 3h |
| T023 | IFileTransferStrategy 接口 | Phase3 | 2h |
| T024 | IFileSelectionStrategy 接口 | Phase3 | 2h |
| T025 | v3.0 预留接口集成验证 | Phase3 | 2h |
| T026 | RunEventDrivenAsync 集成 | 集成 | 6h |
| T027 | RunAsync 改造 | 集成 | 4h |
| T028 | BackupService 改造 | 集成 | 4h |
| T029 | MainWindow/BkSystemReporter 适配 | 集成 | 3h |
| T030 | 端到端测试与性能验证 | 集成 | 6h |
| **合计** | **30 个任务** | — | **90h** |
