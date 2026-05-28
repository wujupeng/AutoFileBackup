using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AutoFileSystem.Shared.Backup
{
    /// <summary>
    /// Backup execution mode.
    /// </summary>
    public enum BackupMode
    {
        Full,
        Incremental
    }

    /// <summary>
    /// File compare strategy selector.
    /// </summary>
    public enum CompareMode
    {
        Auto,
        TimeSize,
        Hash
    }

    /// <summary>
    /// Compare decision for a file.
    /// </summary>
    public enum BackupDecision
    {
        New,
        Updated,
        Unchanged
    }

    /// <summary>
    /// Log level for backup pipeline.
    /// </summary>
    public enum BackupLogLevel
    {
        Trace = 0,
        Info = 1,
        Warn = 2,
        Error = 3
    }

    /// <summary>
    /// Minimal logging interface for backup engine.
    /// </summary>
    public interface IBackupLogger
    {
        void Log(BackupLogLevel level, string message);
    }

    /// <summary>
    /// No-op logger implementation.
    /// </summary>
    public sealed class NullBackupLogger : IBackupLogger
    {
        public void Log(BackupLogLevel level, string message)
        {
        }
    }

    /// <summary>
    /// Basic file logger for backup engine.
    /// </summary>
    public sealed class FileBackupLogger : IBackupLogger
    {
        private readonly BackupLogLevel _minLevel;
        private readonly string _filePath;
        private readonly object _gate = new();

        public FileBackupLogger(string filePath, BackupLogLevel minLevel = BackupLogLevel.Info)
        {
            _filePath = filePath;
            _minLevel = minLevel;
        }

        public void Log(BackupLogLevel level, string message)
        {
            if (level < _minLevel) return;
            var line = $"{DateTime.UtcNow:O} [{level}] {message}";
            lock (_gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_filePath))!);
                File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }
    }

    /// <summary>
    /// Strategy interface for file comparison.
    /// </summary>
    public interface IFileCompareStrategy
    {
        bool IsChanged(FileInfo source, FileInfo target);
    }

    /// <summary>
    /// Compare by last write time and size.
    /// </summary>
    public sealed class TimeSizeCompareStrategy : IFileCompareStrategy
    {
        public bool IsChanged(FileInfo source, FileInfo target)
        {
            return source.Length != target.Length || source.LastWriteTimeUtc != target.LastWriteTimeUtc;
        }
    }

    /// <summary>
    /// Compare by SHA256 hash.
    /// </summary>
    public sealed class HashCompareStrategy : IFileCompareStrategy
    {
        public bool IsChanged(FileInfo source, FileInfo target)
        {
            var sourceHash = ComputeHash(source.FullName);
            var targetHash = ComputeHash(target.FullName);
            return !string.Equals(sourceHash, targetHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string ComputeHash(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha.ComputeHash(stream);
            return BackupEngineHelpers.ToHexString(hash);
        }
    }

    /// <summary>
    /// Manifest entry for a single file.
    /// </summary>
    public sealed class BackupFileEntry
    {
        public string RelativePath { get; set; } = "";
        public long Size { get; set; }
        public DateTime LastWriteUtc { get; set; }
        public string? Hash { get; set; }
    }

    /// <summary>
    /// Manifest saved in target directory.
    /// </summary>
    public sealed class BackupManifest
    {
        public string Version { get; set; } = "1.0";
        public string SourceRoot { get; set; } = "";
        public DateTime LastBackupUtc { get; set; }
        public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
        public List<BackupFileEntry> Files { get; set; } = new();
    }

    /// <summary>
    /// Backup execution report.
    /// </summary>
    public sealed class BackupReport
    {
        public DateTime StartedAtUtc { get; set; }
        public DateTime FinishedAtUtc { get; set; }
        public string SourceRoot { get; set; } = "";
        public string TargetRoot { get; set; } = "";
        public string Mode { get; set; } = "";
        public string CompareStrategy { get; set; } = "";
        public BackupReportSummary Summary { get; set; } = new();
        public BackupReportDetails Details { get; set; } = new();
        public BackupTiming Breakdown { get; set; } = new();
    }

    /// <summary>
    /// Summary section of report.
    /// </summary>
    public sealed class BackupReportSummary
    {
        public int Total { get; set; }
        public int Copied { get; set; }
        public int NewCount { get; set; }
        public int UpdatedCount { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public double TotalSeconds { get; set; }
    }

    /// <summary>
    /// Details section of report.
    /// </summary>
    public sealed class BackupReportDetails
    {
        public List<string> Added { get; set; } = new();
        public List<string> Updated { get; set; } = new();
        public List<string> Skipped { get; set; } = new();
        public List<BackupFailure> Failed { get; set; } = new();
    }

    /// <summary>
    /// Failure record for a specific file.
    /// </summary>
    public sealed class BackupFailure
    {
        public BackupFailure(string path, string error)
        {
            Path = path;
            Error = error;
        }

        public string Path { get; }
        public string Error { get; }
    }

    /// <summary>
    /// File change event type.
    /// </summary>
    public enum FileChangeType
    {
        Created,
        Changed,
        Renamed,
        Deleted
    }

    /// <summary>
    /// File change event pushed from IChangeDetector.
    /// </summary>
    public sealed class FileChangeEvent
    {
        public string FilePath { get; set; } = "";
        public FileChangeType ChangeType { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public string SourcePath { get; set; } = "";
    }

    /// <summary>
    /// Entry in the event queue (same shape as FileChangeEvent for Channel compatibility).
    /// </summary>
    public sealed class EventQueueEntry
    {
        public string FilePath { get; set; } = "";
        public FileChangeType ChangeType { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public string SourcePath { get; set; } = "";
    }

    /// <summary>
    /// Incremental task produced by EventDebouncer for Worker Pool.
    /// </summary>
    public sealed class IncrementalTask
    {
        public string SourceFilePath { get; set; } = "";
        public string TargetFilePath { get; set; } = "";
        public string RelativePath { get; set; } = "";
        public long FileSize { get; set; }
        public BackupDecision Decision { get; set; }
    }

    /// <summary>
    /// Error reported by IChangeDetector.
    /// </summary>
    public sealed class ChangeDetectorError
    {
        public string Message { get; set; } = "";
        public Exception? Exception { get; set; }
    }

    /// <summary>
    /// Result of a single file copy operation.
    /// </summary>
    public sealed class FileCopyResult
    {
        public bool Success { get; set; }
        public long BytesCopied { get; set; }
        public bool HashComputed { get; set; }
        public string? ComputedHash { get; set; }
        public HashCacheEntry? HashEntry { get; set; }
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// Statistics from Worker Pool.
    /// </summary>
    public sealed class WorkerPoolStatistics
    {
        public int CompletedCount { get; set; }
        public int FailedCount { get; set; }
        public long TotalBytesCopied { get; set; }
        public List<BackupFailure> Failures { get; set; } = new();
    }

    /// <summary>
    /// Statistics from HashCacheStore.
    /// </summary>
    public sealed class HashCacheStatistics
    {
        public int TotalEntries { get; set; }
        public long HitCount { get; set; }
        public long MissCount { get; set; }
        public double HitRate => HitCount + MissCount > 0 ? (double)HitCount / (HitCount + MissCount) : 0;
    }

    /// <summary>
    /// Hash cache entry for a single file.
    /// </summary>
    public sealed class HashCacheEntry
    {
        public string RelativePath { get; set; } = "";
        public long Size { get; set; }
        public DateTime LastWriteUtc { get; set; }
        public string Hash { get; set; } = "";
    }

    /// <summary>
    /// Hash cache file persisted in target directory.
    /// </summary>
    public sealed class HashCacheFile
    {
        public string Version { get; set; } = "1.0";
        public string SourceRoot { get; set; } = "";
        public DateTime LastUpdatedUtc { get; set; }
        public List<HashCacheEntry> Entries { get; set; } = new();
    }

    /// <summary>
    /// Backup timing breakdown for report.
    /// </summary>
    public sealed class BackupTiming
    {
        public double ScanSeconds { get; set; }
        public double CompareSeconds { get; set; }
        public double CopySeconds { get; set; }
        public double HashSeconds { get; set; }
        public double ManifestSaveSeconds { get; set; }
    }

    /// <summary>
    /// Options for backup engine.
    /// </summary>
    public sealed class BackupEngineOptions
    {
        public string SourcePath { get; set; } = "";
        public string TargetPath { get; set; } = "";
        public BackupMode Mode { get; set; } = BackupMode.Incremental;
        public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
        public string? ManifestPath { get; set; }
        public string? ReportPath { get; set; }
        public bool EnableHashWhenUncertain { get; set; } = true;

        public int DebounceWindowMs { get; set; } = 2000;
        public int MaxConcurrency { get; set; } = Math.Clamp(Environment.ProcessorCount, 2, 16);
        public int FullScanIntervalMinutes { get; set; } = 30;
        public int ManifestSaveIntervalMinutes { get; set; } = 5;
        public long LargeFileThresholdBytes { get; set; } = 64 * 1024 * 1024;
        public int AsyncCopyBufferSize { get; set; } = 4 * 1024 * 1024;
        public int EventQueueCapacity { get; set; } = 10000;
        public int TaskChannelCapacity { get; set; }
        public int BackpressureThreshold { get; set; }
        public string? HashCachePath { get; set; }
        public bool EnableAdaptiveRuntime { get; set; }
        public Adaptive.AdaptivePolicyConfig? AdaptivePolicyConfig { get; set; }
        public Adaptive.BufferTierConfig? BufferTierConfig { get; set; }

        public bool EnableAsyncPipeline { get; set; }
        public bool EnableSMBParallel { get; set; }
        public int SMBMaxConnections { get; set; } = 2;
        public bool EnablePartialHash { get; set; }
        public long PartialHashThresholdBytes { get; set; } = 10 * 1024 * 1024;
    }

    /// <summary>
    /// Backup engine with scan/compare/execute/report pipeline.
    /// v2.3: Added RunAsyncV2 (streaming+concurrent+hashCache) and RunEventDrivenAsync (event-driven).
    /// </summary>
    public sealed class BackupEngine
    {
        private readonly IBackupLogger _logger;
        private Action<int, int, long>? _onProgress;

        public BackupEngine(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
        }

        public void SetProgressCallback(Action<int, int, long> onProgress)
        {
            _onProgress = onProgress;
        }

        /// <summary>
        /// v2.3 Event-driven incremental backup entry point.
        /// Assembles FSW + EventQueue + Debouncer + TaskChannel + WorkerPool + FullScanExecutor.
        /// Runs until cancellationToken is cancelled.
        /// </summary>
        public async Task<BackupReport> RunEventDrivenAsync(BackupEngineOptions options, CancellationToken cancellationToken = default)
        {
            try
            {
                return await RunEventDrivenAsyncCore(options, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"RunEventDrivenAsync failed: {ex.Message}\n{ex.StackTrace}");
                throw;
            }
        }

        private async Task<BackupReport> RunEventDrivenAsyncCore(BackupEngineOptions options, CancellationToken cancellationToken)
        {
            ValidateOptions(options);
            var sourceRoot = Path.GetFullPath(options.SourcePath);
            var targetRoot = Path.GetFullPath(options.TargetPath);

            _logger.Log(BackupLogLevel.Info, $"RunEventDrivenAsync: source={sourceRoot}, target={targetRoot}");
            _logger.Log(BackupLogLevel.Info, $"  Source exists={Directory.Exists(sourceRoot) || File.Exists(sourceRoot)}, Target exists={Directory.Exists(targetRoot)}");

            try
            {
                Directory.CreateDirectory(targetRoot);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"Cannot create target directory '{targetRoot}': {ex.Message}");
                throw new DirectoryNotFoundException($"Target directory cannot be created or accessed: {targetRoot}. Please verify the network path exists and credentials are correct. Error: {ex.Message}");
            }

            var manifestPath = options.ManifestPath ?? Path.Combine(targetRoot, ".backup-manifest.json");
            var hashCachePath = options.HashCachePath ?? Path.Combine(targetRoot, ".hashcache.json");
            var reportPath = options.ReportPath ?? Path.Combine(targetRoot, $"backup-report-{DateTime.UtcNow:yyyyMMddHHmmss}.json");

            var manifestStore = new Manifest.ManifestStore(_logger);
            var manifestLoaded = await manifestStore.LoadAsync(manifestPath, cancellationToken);
            manifestStore.SetSourceRoot(sourceRoot);
            manifestStore.SetCompareMode(options.CompareMode);

            if (!manifestLoaded)
            {
                _logger.Log(BackupLogLevel.Warn, "RunEventDrivenAsync: Manifest load failed, degraded to full backup on first scan.");
            }
            else if (manifestStore.CurrentIndex.Count == 0)
            {
                _logger.Log(BackupLogLevel.Info, "RunEventDrivenAsync: No existing manifest entries. First backup will be full.");
            }
            else
            {
                _logger.Log(BackupLogLevel.Info, $"RunEventDrivenAsync: Manifest loaded with {manifestStore.CurrentIndex.Count} entries. Incremental mode active.");
            }

            var hashCacheStore = new HashCache.HashCacheStore(_logger);
            await hashCacheStore.LoadAsync(hashCachePath, cancellationToken);
            hashCacheStore.SetSourceRoot(sourceRoot);

            var taskChannel = new Concurrency.IncrementalTaskChannel(
                options.TaskChannelCapacity, options.BackpressureThreshold, _logger);
            var fileLock = new Concurrency.FileLockManager();

            Adaptive.AdaptiveRuntimeCoordinator? coordinator = null;
            if (options.EnableAdaptiveRuntime)
            {
                var adaptivePolicy = options.AdaptivePolicyConfig ?? new Adaptive.AdaptivePolicyConfig();
                var bufferTier = options.BufferTierConfig ?? new Adaptive.BufferTierConfig();
                coordinator = new Adaptive.AdaptiveRuntimeCoordinator(taskChannel, adaptivePolicy, bufferTier, _logger);
                var fileCopierAdaptive = new Copying.FileCopier(options.LargeFileThresholdBytes, options.AsyncCopyBufferSize, _logger, coordinator.BufferManager, options.EnableAsyncPipeline);
                var smbParallelAdaptive = options.EnableSMBParallel ? new Copying.SMBParallelTransfer(options.SMBMaxConnections, _logger) : null;
                var workerPoolAdaptive = new Workers.WorkerPool(
                    options.MaxConcurrency, taskChannel, fileCopierAdaptive, fileLock,
                    manifestStore, options.CompareMode, hashCacheStore, _logger, smbParallelAdaptive);

                if (_onProgress != null) workerPoolAdaptive.SetProgressCallback(_onProgress);

                var eventQueueAdaptive = new EventQueue.EventQueue(options.EventQueueCapacity, _logger);
                var debouncerAdaptive = new Debouncing.EventDebouncer(options.DebounceWindowMs, _logger);
                debouncerAdaptive.SetPaths(sourceRoot, targetRoot);
                debouncerAdaptive.SetBackpressureCheck(() => taskChannel.IsBackpressured);
                taskChannel.SetOnPressureChange(level => debouncerAdaptive.SetPressureLevel(level));

                var changeDetectorAdaptive = new ChangeDetection.FileSystemWatcherChangeDetector(_logger);
                var fullScanExecutorAdaptive = new Scanning.FullScanExecutor(_logger);

                var startAdaptive = DateTime.UtcNow;

                debouncerAdaptive.Start(task => taskChannel.TryWrite(task));

                var eventConsumerTaskAdaptive = Task.Run(async () =>
                {
                    await foreach (var entry in eventQueueAdaptive.Reader.ReadAllAsync(cancellationToken))
                    {
                        debouncerAdaptive.OnEvent(new EventQueueEntry
                        {
                            FilePath = entry.FilePath,
                            ChangeType = entry.ChangeType,
                            TimestampUtc = entry.TimestampUtc,
                            SourcePath = entry.SourcePath
                        });
                    }
                }, cancellationToken);

                changeDetectorAdaptive.Start(
                    new[] { sourceRoot },
                    onChange: evt => eventQueueAdaptive.TryWrite(new EventQueueEntry
                    {
                        FilePath = evt.FilePath,
                        ChangeType = evt.ChangeType,
                        TimestampUtc = evt.TimestampUtc,
                        SourcePath = evt.SourcePath
                    }),
                    onError: err =>
                    {
                        _logger.Log(BackupLogLevel.Error, $"ChangeDetector error: {err.Message}");
                        _ = fullScanExecutorAdaptive.ExecuteAsync(
                            sourceRoot, targetRoot, manifestStore, taskChannel, new Scanning.StreamScanner(_logger),
                            options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, CancellationToken.None);
                    },
                    cancellationToken);

                workerPoolAdaptive.Start(cancellationToken);

                coordinator.Initialize(workerPoolAdaptive, debouncerAdaptive);
                coordinator.Start();

                if (_onProgress != null) workerPoolAdaptive.SetProgressCallback((completed, failed, bytes) =>
                {
                    try { _onProgress(completed, failed, bytes); } catch { }
                    coordinator.NotifyTaskCompleted(bytes);
                });

                _logger.Log(BackupLogLevel.Info, "Event-driven: Executing initial full scan...");
                try
                {
                    var initialResult = await fullScanExecutorAdaptive.ExecuteAsync(
                        sourceRoot, targetRoot, manifestStore, taskChannel, new Scanning.StreamScanner(_logger),
                        options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, cancellationToken);
                    _logger.Log(BackupLogLevel.Info, $"Event-driven: Initial scan complete. Total={initialResult.Total} New={initialResult.New} Updated={initialResult.Updated} Skipped={initialResult.Skipped} Queued={initialResult.Queued}");
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    _logger.Log(BackupLogLevel.Error, $"Event-driven: Initial scan error: {ex.Message}");
                }

                var fullScanCtsA = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var fullScanTaskA = Task.Run(async () =>
                {
                    using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.FullScanIntervalMinutes));
                    while (await timer.WaitForNextTickAsync(fullScanCtsA.Token))
                    {
                        try
                        {
                            await fullScanExecutorAdaptive.ExecuteAsync(
                                sourceRoot, targetRoot, manifestStore, taskChannel, new Scanning.StreamScanner(_logger),
                                options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, fullScanCtsA.Token);
                        }
                        catch (OperationCanceledException) { break; }
                        catch (Exception ex)
                        {
                            _logger.Log(BackupLogLevel.Error, $"Periodic scan error: {ex.Message}");
                        }
                    }
                }, fullScanCtsA.Token);

                var manifestSaveIntervalA = TimeSpan.FromMinutes(options.ManifestSaveIntervalMinutes);
                var manifestSaveTaskA = Task.Run(async () =>
                {
                    using var timer = new PeriodicTimer(manifestSaveIntervalA);
                    while (await timer.WaitForNextTickAsync(fullScanCtsA.Token))
                    {
                        try
                        {
                            await manifestStore.SaveAsync(cancellationToken: CancellationToken.None);
                            hashCacheStore.Cleanup(manifestStore.CurrentIndex);
                            await hashCacheStore.SaveAsync(CancellationToken.None);
                        }
                        catch (OperationCanceledException) { break; }
                        catch (Exception ex)
                        {
                            _logger.Log(BackupLogLevel.Error, $"Periodic manifest save error: {ex.Message}");
                        }
                    }
                }, fullScanCtsA.Token);

                try
                {
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                catch (OperationCanceledException) { }

                coordinator.Stop();
                changeDetectorAdaptive.Stop();
                debouncerAdaptive.Dispose();
                eventQueueAdaptive.Complete();
                taskChannel.CompleteAll();

                await eventConsumerTaskAdaptive.ConfigureAwait(false);
                await workerPoolAdaptive.WaitForCompletionAsync();

                fullScanCtsA.Cancel();
                try { await fullScanTaskA; } catch { }
                try { await manifestSaveTaskA; } catch { }

                var finishA = DateTime.UtcNow;
                var statsA = workerPoolAdaptive.GetStatistics();

                await manifestStore.SaveAsync(cancellationToken: CancellationToken.None);
                hashCacheStore.Cleanup(manifestStore.CurrentIndex);
                await hashCacheStore.SaveAsync(CancellationToken.None);

                var reportA = BuildReport(startAdaptive, finishA, sourceRoot, targetRoot, options, statsA);

                await SaveReportAsync(reportPath, reportA, CancellationToken.None);
                _logger.Log(BackupLogLevel.Info, $"Event-driven backup stopped. Completed={statsA.CompletedCount} Failed={statsA.FailedCount} Bytes={statsA.TotalBytesCopied} Time={reportA.Summary.TotalSeconds:F2}s");

                coordinator.Dispose();
                fileLock.Dispose();
                return reportA;
            }

            var fileCopier = new Copying.FileCopier(options.LargeFileThresholdBytes, options.AsyncCopyBufferSize, _logger, null, options.EnableAsyncPipeline);
            var scanner = new Scanning.StreamScanner(_logger);
            var smbParallel = options.EnableSMBParallel ? new Copying.SMBParallelTransfer(options.SMBMaxConnections, _logger) : null;

            var workerPool = new Workers.WorkerPool(
                options.MaxConcurrency, taskChannel, fileCopier, fileLock,
                manifestStore, options.CompareMode, hashCacheStore, _logger, smbParallel);

            if (_onProgress != null) workerPool.SetProgressCallback(_onProgress);

            var eventQueue = new EventQueue.EventQueue(options.EventQueueCapacity, _logger);
            var debouncer = new Debouncing.EventDebouncer(options.DebounceWindowMs, _logger);
            debouncer.SetPaths(sourceRoot, targetRoot);
            debouncer.SetBackpressureCheck(() => taskChannel.IsBackpressured);
            taskChannel.SetOnPressureChange(level => debouncer.SetPressureLevel(level));

            var changeDetector = new ChangeDetection.FileSystemWatcherChangeDetector(_logger);
            var fullScanExecutor = new Scanning.FullScanExecutor(_logger);

            var start = DateTime.UtcNow;

            debouncer.Start(task => taskChannel.TryWrite(task));

            var eventConsumerTask = Task.Run(async () =>
            {
                await foreach (var entry in eventQueue.Reader.ReadAllAsync(cancellationToken))
                {
                    debouncer.OnEvent(new EventQueueEntry
                    {
                        FilePath = entry.FilePath,
                        ChangeType = entry.ChangeType,
                        TimestampUtc = entry.TimestampUtc,
                        SourcePath = entry.SourcePath
                    });
                }
            }, cancellationToken);

            changeDetector.Start(
                new[] { sourceRoot },
                onChange: evt => eventQueue.TryWrite(new EventQueueEntry
                {
                    FilePath = evt.FilePath,
                    ChangeType = evt.ChangeType,
                    TimestampUtc = evt.TimestampUtc,
                    SourcePath = evt.SourcePath
                }),
                onError: err =>
                {
                    _logger.Log(BackupLogLevel.Error, $"ChangeDetector error: {err.Message}");
                    _ = fullScanExecutor.ExecuteAsync(
                        sourceRoot, targetRoot, manifestStore, taskChannel, scanner,
                        options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, CancellationToken.None);
                },
                cancellationToken);

            workerPool.Start(cancellationToken);

            _logger.Log(BackupLogLevel.Info, "Event-driven: Executing initial full scan...");
            try
            {
                var initialResult = await fullScanExecutor.ExecuteAsync(
                    sourceRoot, targetRoot, manifestStore, taskChannel, scanner,
                    options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, cancellationToken);
                _logger.Log(BackupLogLevel.Info, $"Event-driven: Initial scan complete. Total={initialResult.Total} New={initialResult.New} Updated={initialResult.Updated} Skipped={initialResult.Skipped} Queued={initialResult.Queued}");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"Event-driven: Initial scan error: {ex.Message}");
            }

            var fullScanCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var fullScanTask = Task.Run(async () =>
            {
                using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.FullScanIntervalMinutes));
                while (await timer.WaitForNextTickAsync(fullScanCts.Token))
                {
                    try
                    {
                        await fullScanExecutor.ExecuteAsync(
                            sourceRoot, targetRoot, manifestStore, taskChannel, scanner,
                            options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, fullScanCts.Token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        _logger.Log(BackupLogLevel.Error, $"Periodic scan error: {ex.Message}");
                    }
                }
            }, fullScanCts.Token);

            var manifestSaveInterval = TimeSpan.FromMinutes(options.ManifestSaveIntervalMinutes);
            var manifestSaveTask = Task.Run(async () =>
            {
                using var timer = new PeriodicTimer(manifestSaveInterval);
                while (await timer.WaitForNextTickAsync(fullScanCts.Token))
                {
                    try
                    {
                        await manifestStore.SaveAsync(cancellationToken: CancellationToken.None);
                        hashCacheStore.Cleanup(manifestStore.CurrentIndex);
                        await hashCacheStore.SaveAsync(CancellationToken.None);
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        _logger.Log(BackupLogLevel.Error, $"Periodic manifest save error: {ex.Message}");
                    }
                }
            }, fullScanCts.Token);

            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException) { }

            changeDetector.Stop();
            debouncer.Dispose();
            eventQueue.Complete();
            taskChannel.CompleteAll();

            await eventConsumerTask.ConfigureAwait(false);
            await workerPool.WaitForCompletionAsync();

            fullScanCts.Cancel();
            try { await fullScanTask; } catch { }
            try { await manifestSaveTask; } catch { }

            var finish = DateTime.UtcNow;
            var stats = workerPool.GetStatistics();

            await manifestStore.SaveAsync(cancellationToken: CancellationToken.None);
            hashCacheStore.Cleanup(manifestStore.CurrentIndex);
            await hashCacheStore.SaveAsync(CancellationToken.None);

            var report = BuildReport(start, finish, sourceRoot, targetRoot, options, stats);

            await SaveReportAsync(reportPath, report, CancellationToken.None);
            _logger.Log(BackupLogLevel.Info, $"Event-driven backup stopped. Completed={stats.CompletedCount} Failed={stats.FailedCount} Bytes={stats.TotalBytesCopied} Time={report.Summary.TotalSeconds:F2}s");

            fileLock.Dispose();
            return report;
        }

        /// <summary>
        /// v2.3 RunAsync with streaming enumeration, concurrent copy, and hash cache.
        /// </summary>
        public async Task<BackupReport> RunAsyncV2(BackupEngineOptions options, CancellationToken cancellationToken = default)
        {
            ValidateOptions(options);
            var sourceRoot = Path.GetFullPath(options.SourcePath);
            var targetRoot = Path.GetFullPath(options.TargetPath);
            var sourceIsFile = File.Exists(sourceRoot);
            if (!sourceIsFile && !Directory.Exists(sourceRoot))
                throw new DirectoryNotFoundException($"Source path not found: {sourceRoot}");

            Directory.CreateDirectory(targetRoot);

            var manifestPath = options.ManifestPath ?? Path.Combine(targetRoot, ".backup-manifest.json");
            var hashCachePath = options.HashCachePath ?? Path.Combine(targetRoot, ".hashcache.json");
            var reportPath = options.ReportPath ?? Path.Combine(targetRoot, $"backup-report-{DateTime.UtcNow:yyyyMMddHHmmss}.json");

            var manifestStore = new Manifest.ManifestStore(_logger);
            var manifestLoaded = await manifestStore.LoadAsync(manifestPath, cancellationToken);
            manifestStore.SetSourceRoot(sourceRoot);
            manifestStore.SetCompareMode(options.CompareMode);
            var isFull = options.Mode == BackupMode.Full || !manifestLoaded;

            var hashCacheStore = new HashCache.HashCacheStore(_logger);
            await hashCacheStore.LoadAsync(hashCachePath, cancellationToken);
            hashCacheStore.SetSourceRoot(sourceRoot);

            var scanner = new Scanning.StreamScanner(_logger);
            var taskChannel = new Concurrency.IncrementalTaskChannel(
                options.TaskChannelCapacity, options.BackpressureThreshold, _logger);
            var fileLock = new Concurrency.FileLockManager();
            var fileCopier = new Copying.FileCopier(options.LargeFileThresholdBytes, options.AsyncCopyBufferSize, _logger, null, options.EnableAsyncPipeline);
            var smbParallel = options.EnableSMBParallel ? new Copying.SMBParallelTransfer(options.SMBMaxConnections, _logger) : null;
            var workerPool = new Workers.WorkerPool(
                options.MaxConcurrency, taskChannel, fileCopier, fileLock,
                manifestStore, options.CompareMode, hashCacheStore, _logger, smbParallel);

            if (_onProgress != null) workerPool.SetProgressCallback(_onProgress);

            var added = new List<string>();
            var updated = new List<string>();
            var skipped = new List<string>();

            _logger.Log(BackupLogLevel.Info, $"Backup v2 started. Mode={options.Mode} Compare={options.CompareMode} IsFull={isFull} Source={sourceRoot} Target={targetRoot}");
            if (isFull)
                _logger.Log(BackupLogLevel.Info, $"Backup v2: Full backup mode (manifest not loaded or mode=Full). All files will be copied.");
            else
                _logger.Log(BackupLogLevel.Info, $"Backup v2: Incremental mode. Only changed/new files will be copied.");
            var start = DateTime.UtcNow;
            var scanStart = start;

            workerPool.Start(cancellationToken);

            var compareStart = DateTime.UtcNow;
            if (sourceIsFile)
            {
                var relativePath = Path.GetFileName(sourceRoot);
                var targetFile = Path.Combine(targetRoot, relativePath);
                var fileInfo = new FileInfo(sourceRoot);
                var previousEntry = manifestStore.Lookup(relativePath);
                var decision = isFull
                    ? BackupDecision.New
                    : EvaluateIncrementalWithCache(fileInfo, targetFile, previousEntry, options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, out _, options.EnablePartialHash, options.PartialHashThresholdBytes);

                if (decision == BackupDecision.Unchanged)
                {
                    skipped.Add(relativePath);
                }
                else
                {
                    taskChannel.TryWrite(new IncrementalTask
                    {
                        SourceFilePath = sourceRoot,
                        TargetFilePath = targetFile,
                        RelativePath = relativePath,
                        FileSize = fileInfo.Length,
                        Decision = decision
                    });
                    if (decision == BackupDecision.New) added.Add(relativePath);
                    else updated.Add(relativePath);
                }
            }
            else
            {
                await foreach (var sourceFile in scanner.EnumerateFilesAsync(sourceRoot, cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var relativePath = BackupEngineHelpers.GetRelativePath(sourceRoot, sourceFile);
                    var targetFile = Path.Combine(targetRoot, relativePath);
                    var sourceInfo = new FileInfo(sourceFile);
                    var previousEntry = manifestStore.Lookup(relativePath);
                    var targetExists = File.Exists(targetFile);

                    var decision = isFull
                        ? (targetExists ? BackupDecision.Updated : BackupDecision.New)
                        : EvaluateIncrementalWithCache(sourceInfo, targetFile, previousEntry, options.CompareMode, options.EnableHashWhenUncertain, hashCacheStore, out _, options.EnablePartialHash, options.PartialHashThresholdBytes);

                    if (decision == BackupDecision.Unchanged)
                    {
                        skipped.Add(relativePath);
                        var entry = BuildEntry(relativePath, sourceInfo, previousEntry, options.CompareMode, decision, null);
                        manifestStore.MarkCompleted(relativePath, entry);
                        continue;
                    }

                    taskChannel.TryWrite(new IncrementalTask
                    {
                        SourceFilePath = sourceFile,
                        TargetFilePath = targetFile,
                        RelativePath = relativePath,
                        FileSize = sourceInfo.Length,
                        Decision = decision
                    });

                    if (decision == BackupDecision.New) added.Add(relativePath);
                    else updated.Add(relativePath);
                }
            }

            var compareEnd = DateTime.UtcNow;
            taskChannel.CompleteAll();
            await workerPool.WaitForCompletionAsync();

            var finish = DateTime.UtcNow;
            var stats = workerPool.GetStatistics();

            var manifestSaveStart = DateTime.UtcNow;
            await manifestStore.SaveAsync(cancellationToken: cancellationToken);
            hashCacheStore.Cleanup(manifestStore.CurrentIndex);
            await hashCacheStore.SaveAsync(cancellationToken);
            var manifestSaveEnd = DateTime.UtcNow;

            var report = new BackupReport
            {
                StartedAtUtc = start,
                FinishedAtUtc = finish,
                SourceRoot = sourceRoot,
                TargetRoot = targetRoot,
                Mode = options.Mode.ToString(),
                CompareStrategy = options.CompareMode.ToString(),
                Summary = new BackupReportSummary
                {
                    Total = added.Count + updated.Count + skipped.Count + stats.FailedCount,
                    Copied = stats.CompletedCount,
                    NewCount = added.Count,
                    UpdatedCount = updated.Count,
                    Skipped = skipped.Count,
                    Failed = stats.FailedCount,
                    TotalSeconds = (finish - start).TotalSeconds
                },
                Details = new BackupReportDetails
                {
                    Added = added,
                    Updated = updated,
                    Skipped = skipped,
                    Failed = stats.Failures
                },
                Breakdown = new BackupTiming
                {
                    ScanSeconds = (compareStart - scanStart).TotalSeconds,
                    CompareSeconds = (compareEnd - compareStart).TotalSeconds,
                    CopySeconds = (finish - compareEnd).TotalSeconds - (manifestSaveEnd - manifestSaveStart).TotalSeconds,
                    HashSeconds = 0,
                    ManifestSaveSeconds = (manifestSaveEnd - manifestSaveStart).TotalSeconds
                }
            };

            await SaveReportAsync(reportPath, report, cancellationToken);
            _logger.Log(BackupLogLevel.Info, $"Backup v2 finished. Total={added.Count + updated.Count + skipped.Count + stats.FailedCount} New={added.Count} Updated={updated.Count} Skipped={skipped.Count} Failed={stats.FailedCount} Time={report.Summary.TotalSeconds:F2}s");

            fileLock.Dispose();
            return report;
        }

        /// <summary>
        /// Original RunAsync preserved for backward compatibility.
        /// </summary>
        public async Task<BackupReport> RunAsync(BackupEngineOptions options, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(options.SourcePath)) throw new ArgumentException("SourcePath is required.");
            if (string.IsNullOrWhiteSpace(options.TargetPath)) throw new ArgumentException("TargetPath is required.");

            var sourceRoot = Path.GetFullPath(options.SourcePath);
            var targetRoot = Path.GetFullPath(options.TargetPath);
            var sourceIsFile = File.Exists(sourceRoot);
            if (!sourceIsFile && !Directory.Exists(sourceRoot))
            {
                throw new DirectoryNotFoundException($"Source path not found: {sourceRoot}");
            }

            Directory.CreateDirectory(targetRoot);

            var manifestPath = options.ManifestPath ?? Path.Combine(targetRoot, ".backup-manifest.json");
            var reportPath = options.ReportPath ?? Path.Combine(targetRoot, $"backup-report-{DateTime.UtcNow:yyyyMMddHHmmss}.json");

            var previousManifest = await LoadManifestAsync(manifestPath, cancellationToken);
            var isFull = options.Mode == BackupMode.Full || previousManifest == null;

            var mapComparer = BackupEngineHelpers.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var previousMap = new Dictionary<string, BackupFileEntry>(mapComparer);
            if (previousManifest?.Files != null)
            {
                foreach (var entry in previousManifest.Files)
                {
                    previousMap[entry.RelativePath] = entry;
                }
            }

            var added = new List<string>();
            var updated = new List<string>();
            var skipped = new List<string>();
            var failures = new List<BackupFailure>();
            var newEntries = new Dictionary<string, BackupFileEntry>(mapComparer);

            _logger.Log(BackupLogLevel.Info, $"Backup started. Mode={options.Mode} Compare={options.CompareMode} Source={sourceRoot} Target={targetRoot}");

            var start = DateTime.UtcNow;

            foreach (var sourceFile in EnumerateSourceFiles(sourceRoot, sourceIsFile))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var relativePath = sourceIsFile ? Path.GetFileName(sourceFile) : BackupEngineHelpers.GetRelativePath(sourceRoot, sourceFile);
                var targetFile = Path.Combine(targetRoot, relativePath);
                var sourceInfo = new FileInfo(sourceFile);
                previousMap.TryGetValue(relativePath, out var previousEntry);
                var targetExists = File.Exists(targetFile);
                string? computedSourceHash = null;

                var decision = isFull
                    ? (targetExists ? BackupDecision.Updated : BackupDecision.New)
                    : EvaluateIncremental(sourceInfo, targetFile, previousEntry, options.CompareMode, options.EnableHashWhenUncertain, out computedSourceHash);

                if (!isFull && decision == BackupDecision.Unchanged)
                {
                    skipped.Add(relativePath);
                    newEntries[relativePath] = BuildEntry(relativePath, sourceInfo, previousEntry, options.CompareMode, decision, computedSourceHash);
                    continue;
                }

                try
                {
                    var dir = Path.GetDirectoryName(targetFile);
                    if (!string.IsNullOrWhiteSpace(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.Copy(sourceFile, targetFile, true);

                    if (decision == BackupDecision.New)
                    {
                        added.Add(relativePath);
                    }
                    else
                    {
                        updated.Add(relativePath);
                    }

                    newEntries[relativePath] = BuildEntry(relativePath, sourceInfo, previousEntry, options.CompareMode, decision, computedSourceHash);
                }
                catch (Exception ex)
                {
                    failures.Add(new BackupFailure(relativePath, ex.Message));
                    _logger.Log(BackupLogLevel.Error, $"Copy failed: {relativePath} {ex.Message}");
                    if (previousEntry != null)
                    {
                        newEntries[relativePath] = previousEntry;
                    }
                }
            }

            var finish = DateTime.UtcNow;
            var report = new BackupReport
            {
                StartedAtUtc = start,
                FinishedAtUtc = finish,
                SourceRoot = sourceRoot,
                TargetRoot = targetRoot,
                Mode = options.Mode.ToString(),
                CompareStrategy = options.CompareMode.ToString(),
                Summary = new BackupReportSummary
                {
                    Total = added.Count + updated.Count + skipped.Count + failures.Count,
                    Copied = added.Count + updated.Count,
                    Skipped = skipped.Count,
                    Failed = failures.Count,
                    TotalSeconds = (finish - start).TotalSeconds
                },
                Details = new BackupReportDetails
                {
                    Added = added,
                    Updated = updated,
                    Skipped = skipped,
                    Failed = failures
                }
            };

            var manifest = new BackupManifest
            {
                SourceRoot = sourceRoot,
                LastBackupUtc = finish,
                CompareMode = options.CompareMode,
                Files = newEntries.Values.OrderBy(e => e.RelativePath, mapComparer).ToList()
            };

            await SaveManifestAsync(manifestPath, manifest, cancellationToken);
            await SaveReportAsync(reportPath, report, cancellationToken);

            _logger.Log(BackupLogLevel.Info, $"Backup finished. Added={added.Count} Updated={updated.Count} Skipped={skipped.Count} Failed={failures.Count} Time={report.Summary.TotalSeconds:F2}s");
            _logger.Log(BackupLogLevel.Info, $"Report saved: {reportPath}");

            return report;
        }

        private BackupDecision EvaluateIncrementalWithCache(
            FileInfo sourceInfo,
            string targetFile,
            BackupFileEntry? previousEntry,
            CompareMode compareMode,
            bool enableHashWhenUncertain,
            HashCache.HashCacheStore? hashCacheStore,
            out string? computedSourceHash,
            bool enablePartialHash = false,
            long partialHashThresholdBytes = 10 * 1024 * 1024)
        {
            return IncrementalEvaluator.Evaluate(sourceInfo, targetFile, previousEntry,
                compareMode, enableHashWhenUncertain, hashCacheStore, out computedSourceHash, enablePartialHash, partialHashThresholdBytes);
        }

        private static void ValidateOptions(BackupEngineOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.SourcePath)) throw new ArgumentException("SourcePath is required.");
            if (string.IsNullOrWhiteSpace(options.TargetPath)) throw new ArgumentException("TargetPath is required.");
        }

        private static BackupReport BuildReport(
            DateTime start, DateTime finish,
            string sourceRoot, string targetRoot,
            BackupEngineOptions options,
            WorkerPoolStatistics stats)
        {
            return new BackupReport
            {
                StartedAtUtc = start,
                FinishedAtUtc = finish,
                SourceRoot = sourceRoot,
                TargetRoot = targetRoot,
                Mode = options.Mode.ToString(),
                CompareStrategy = options.CompareMode.ToString(),
                Summary = new BackupReportSummary
                {
                    Total = stats.CompletedCount + stats.FailedCount,
                    Copied = stats.CompletedCount,
                    Skipped = 0,
                    Failed = stats.FailedCount,
                    TotalSeconds = (finish - start).TotalSeconds
                },
                Details = new BackupReportDetails
                {
                    Added = new List<string>(),
                    Updated = new List<string>(),
                    Skipped = new List<string>(),
                    Failed = stats.Failures
                }
            };
        }

        /// <summary>
        private BackupDecision EvaluateIncremental(
            FileInfo sourceInfo,
            string targetFile,
            BackupFileEntry? previousEntry,
            CompareMode compareMode,
            bool enableHashWhenUncertain,
            out string? computedSourceHash)
        {
            computedSourceHash = null;

            if (previousEntry == null)
            {
                return File.Exists(targetFile) ? BackupDecision.Updated : BackupDecision.New;
            }

            var metadataChanged = IsMetadataChanged(sourceInfo, previousEntry);

            if (compareMode == CompareMode.TimeSize)
            {
                return metadataChanged ? BackupDecision.Updated : BackupDecision.Unchanged;
            }

            if (compareMode == CompareMode.Hash)
            {
                computedSourceHash = ComputeHash(sourceInfo.FullName);
                if (!string.IsNullOrWhiteSpace(previousEntry.Hash))
                {
                    return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                        ? BackupDecision.Unchanged
                        : BackupDecision.Updated;
                }

                return BackupDecision.Updated;
            }

            if (!metadataChanged)
            {
                return BackupDecision.Unchanged;
            }

            if (!enableHashWhenUncertain || string.IsNullOrWhiteSpace(previousEntry.Hash))
            {
                return BackupDecision.Updated;
            }

            computedSourceHash = ComputeHash(sourceInfo.FullName);
            return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                ? BackupDecision.Unchanged
                : BackupDecision.Updated;
        }

        /// <summary>
        /// Build manifest entry with optional hash.
        /// </summary>
        private BackupFileEntry BuildEntry(
            string relativePath,
            FileInfo sourceInfo,
            BackupFileEntry? previousEntry,
            CompareMode compareMode,
            BackupDecision decision,
            string? computedSourceHash)
        {
            var entry = new BackupFileEntry
            {
                RelativePath = relativePath,
                Size = sourceInfo.Length,
                LastWriteUtc = sourceInfo.LastWriteTimeUtc,
                Hash = previousEntry?.Hash
            };

            if (compareMode == CompareMode.Hash)
            {
                entry.Hash = computedSourceHash ?? ComputeHash(sourceInfo.FullName);
            }
            else if (compareMode == CompareMode.Auto && decision != BackupDecision.Unchanged)
            {
                entry.Hash = computedSourceHash ?? previousEntry?.Hash;
            }

            return entry;
        }

        private static bool IsMetadataChanged(FileInfo sourceInfo, BackupFileEntry previousEntry)
        {
            return sourceInfo.Length != previousEntry.Size || sourceInfo.LastWriteTimeUtc != previousEntry.LastWriteUtc;
        }

        private static IEnumerable<string> EnumerateSourceFiles(string sourceRoot, bool sourceIsFile)
        {
            if (sourceIsFile)
            {
                return new[] { sourceRoot };
            }
            return Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories);
        }

        private static string ComputeHash(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha.ComputeHash(stream);
            return BackupEngineHelpers.ToHexString(hash);
        }

        private static async Task<BackupManifest?> LoadManifestAsync(string path, CancellationToken cancellationToken)
        {
            if (!File.Exists(path)) return null;
            var json = await BackupEngineHelpers.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken);
            return JsonSerializer.Deserialize<BackupManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }

        private static async Task SaveManifestAsync(string path, BackupManifest manifest, CancellationToken cancellationToken)
        {
            var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await BackupEngineHelpers.WriteAllTextAsync(path, json, Encoding.UTF8, cancellationToken);
        }

        private static async Task SaveReportAsync(string path, BackupReport report, CancellationToken cancellationToken)
        {
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await BackupEngineHelpers.WriteAllTextAsync(path, json, Encoding.UTF8, cancellationToken);
        }
    }

    /// <summary>
    /// Backward-compatible compare helper for tests.
    /// </summary>
    public static class BackupComparer
    {
        public static BackupDecision Evaluate(BackupFileEntry source, BackupFileEntry? previous, CompareMode mode)
        {
            if (previous == null) return BackupDecision.New;
            if (mode == CompareMode.Hash)
            {
                if (string.IsNullOrWhiteSpace(source.Hash) || string.IsNullOrWhiteSpace(previous.Hash))
                {
                    return BackupDecision.Updated;
                }
                return source.Hash == previous.Hash ? BackupDecision.Unchanged : BackupDecision.Updated;
            }
            if (source.Size == previous.Size && source.LastWriteUtc == previous.LastWriteUtc)
            {
                return BackupDecision.Unchanged;
            }
            if (mode == CompareMode.Auto && !string.IsNullOrWhiteSpace(source.Hash) && !string.IsNullOrWhiteSpace(previous.Hash))
            {
                return source.Hash == previous.Hash ? BackupDecision.Unchanged : BackupDecision.Updated;
            }
            return BackupDecision.Updated;
        }
    }

    /// <summary>
    /// Netstandard2.0 helper methods for platform and IO operations.
    /// </summary>
    internal static class BackupEngineHelpers
    {
        public static bool IsWindows()
        {
            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        }

        public static string GetRelativePath(string relativeTo, string path)
        {
            if (string.IsNullOrWhiteSpace(relativeTo)) return path;
            if (!relativeTo.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                relativeTo += Path.DirectorySeparatorChar;
            }

            var fromUri = new Uri(relativeTo);
            var toUri = new Uri(path);
            var relativeUri = fromUri.MakeRelativeUri(toUri);
            var relativePath = Uri.UnescapeDataString(relativeUri.ToString());
            return relativePath.Replace('/', Path.DirectorySeparatorChar);
        }

        public static string ToHexString(byte[] bytes)
        {
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }
            return builder.ToString().ToUpperInvariant();
        }

        public static async Task<string> ReadAllTextAsync(string path, Encoding encoding, CancellationToken cancellationToken)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new StreamReader(stream, encoding);
            var text = await reader.ReadToEndAsync();
            cancellationToken.ThrowIfCancellationRequested();
            return text;
        }

        public static async Task WriteAllTextAsync(string path, string content, Encoding encoding, CancellationToken cancellationToken)
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream, encoding);
            await writer.WriteAsync(content);
            await writer.FlushAsync();
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
