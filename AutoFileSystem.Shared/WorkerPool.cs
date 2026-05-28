using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Concurrency;
using AutoFileSystem.Shared.Copying;
using AutoFileSystem.Shared.HashCache;
using AutoFileSystem.Shared.Manifest;

namespace AutoFileSystem.Shared.Workers
{
    public sealed class WorkerPool : IDisposable
    {
        private readonly int _workerCount;
        private readonly IncrementalTaskChannel _taskChannel;
        private readonly FileCopier _fileCopier;
        private readonly FileLockManager _fileLock;
        private readonly ManifestStore _manifestStore;
        private readonly HashCacheStore? _hashCacheStore;
        private readonly IBackupLogger _logger;
        private readonly CompareMode _compareMode;
        private readonly SMBParallelTransfer? _smbParallel;
        private Action<int, int, long>? _onProgress;

        private int _completedCount;
        private int _failedCount;
        private long _totalBytesCopied;
        private readonly List<BackupFailure> _failures = new();
        private readonly object _failuresLock = new();
        private List<Task>? _workers;

        public WorkerPool(
            int workerCount,
            IncrementalTaskChannel taskChannel,
            FileCopier fileCopier,
            FileLockManager fileLock,
            ManifestStore manifestStore,
            CompareMode compareMode,
            HashCacheStore? hashCacheStore = null,
            IBackupLogger? logger = null,
            SMBParallelTransfer? smbParallel = null)
        {
            _workerCount = workerCount;
            _taskChannel = taskChannel;
            _fileCopier = fileCopier;
            _fileLock = fileLock;
            _manifestStore = manifestStore;
            _hashCacheStore = hashCacheStore;
            _compareMode = compareMode;
            _logger = logger ?? new NullBackupLogger();
            _smbParallel = smbParallel;
        }

        public void SetProgressCallback(Action<int, int, long> onProgress)
        {
            _onProgress = onProgress;
        }

        public void Start(CancellationToken cancellationToken)
        {
            _workers = new List<Task>(_workerCount * 2);

            for (int i = 0; i < _workerCount; i++)
            {
                _workers.Add(Task.Run(() => WorkerLoop(_taskChannel.SmallFileReader, cancellationToken), cancellationToken));
                _workers.Add(Task.Run(() => WorkerLoop(_taskChannel.LargeFileReader, cancellationToken), cancellationToken));
            }
        }

        private async Task WorkerLoop(ChannelReader<IncrementalTask> reader, CancellationToken cancellationToken)
        {
            try
            {
                await foreach (var task in reader.ReadAllAsync(cancellationToken))
                {
                    _taskChannel.NotifyTaskConsumed();
                    await ProcessTaskAsync(task, cancellationToken);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"WorkerPool: Worker exited unexpectedly: {ex.Message}");
            }
        }

        private async Task ProcessTaskAsync(IncrementalTask task, CancellationToken cancellationToken)
        {
            try
            {
                if (!File.Exists(task.SourceFilePath))
                {
                    _logger.Log(BackupLogLevel.Warn, $"WorkerPool: Skipping non-file path: {task.SourceFilePath}");
                    return;
                }

                await _fileLock.WaitAsync(task.TargetFilePath, cancellationToken);
                try
                {
                    FileCopyResult result;

                    if (_smbParallel != null && IsUncPath(task.TargetFilePath) && task.FileSize > 10 * 1024 * 1024)
                    {
                        result = await _smbParallel.TransferAsync(
                            task.SourceFilePath, task.TargetFilePath, task.FileSize, null, null, cancellationToken);
                    }
                    else
                    {
                        result = await _fileCopier.CopyFileAsync(
                            task.SourceFilePath, task.TargetFilePath, task.FileSize, cancellationToken);
                    }

                    if (result.Success)
                    {
                        Interlocked.Increment(ref _completedCount);
                        Interlocked.Add(ref _totalBytesCopied, task.FileSize);

                        string? hash = null;
                        if (_compareMode == CompareMode.Hash)
                        {
                            hash = ComputeSourceHash(task.SourceFilePath);
                        }
                        else if (_compareMode == CompareMode.Auto)
                        {
                            hash = ComputeSourceHash(task.SourceFilePath);
                        }

                        if (hash == null && (_compareMode == CompareMode.Hash || _compareMode == CompareMode.Auto))
                        {
                            _logger.Log(BackupLogLevel.Warn, $"WorkerPool: Hash computation failed for {task.RelativePath}, manifest entry will lack hash.");
                        }

                        if (hash != null && _hashCacheStore != null)
                        {
                            _hashCacheStore.Update(task.RelativePath, new HashCacheEntry
                            {
                                RelativePath = task.RelativePath,
                                Size = task.FileSize,
                                LastWriteUtc = File.GetLastWriteTimeUtc(task.SourceFilePath),
                                Hash = hash
                            });
                        }

                        var entry = new BackupFileEntry
                        {
                            RelativePath = task.RelativePath,
                            Size = task.FileSize,
                            LastWriteUtc = File.GetLastWriteTimeUtc(task.SourceFilePath),
                            Hash = hash
                        };
                        _manifestStore.MarkCompleted(task.RelativePath, entry);

                        try { _onProgress?.Invoke(Volatile.Read(ref _completedCount), Volatile.Read(ref _failedCount), Volatile.Read(ref _totalBytesCopied)); } catch { }
                    }
                    else
                    {
                        RecordFailure(task.RelativePath, result.ErrorMessage ?? "Unknown error");
                    }
                }
                finally
                {
                    _fileLock.Release(task.TargetFilePath);
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                RecordFailure(task.RelativePath, ex.Message);
            }
        }

        private void RecordFailure(string relativePath, string errorMessage)
        {
            Interlocked.Increment(ref _failedCount);
            lock (_failuresLock)
            {
                _failures.Add(new BackupFailure(relativePath, errorMessage));
            }
            _logger.Log(BackupLogLevel.Error, $"WorkerPool: Task failed: {relativePath}: {errorMessage}");
        }

        public async Task WaitForCompletionAsync()
        {
            if (_workers != null)
            {
                try
                {
                    await Task.WhenAll(_workers);
                }
                catch { }
            }
        }

        public WorkerPoolStatistics GetStatistics()
        {
            lock (_failuresLock)
            {
                return new WorkerPoolStatistics
                {
                    CompletedCount = Volatile.Read(ref _completedCount),
                    FailedCount = Volatile.Read(ref _failedCount),
                    TotalBytesCopied = Volatile.Read(ref _totalBytesCopied),
                    Failures = new List<BackupFailure>(_failures)
                };
            }
        }

        public void Dispose()
        {
        }

        private static string? ComputeSourceHash(string filePath)
        {
            try
            {
                using var sha = SHA256.Create();
                using var stream = File.OpenRead(filePath);
                var hash = sha.ComputeHash(stream);
                return BackupEngineHelpers.ToHexString(hash);
            }
            catch
            {
                return null;
            }
        }

        private static bool IsUncPath(string path)
        {
            return path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase) || path.StartsWith("//", StringComparison.OrdinalIgnoreCase);
        }
    }
}
