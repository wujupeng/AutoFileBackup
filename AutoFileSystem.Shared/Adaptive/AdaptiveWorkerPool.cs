using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Concurrency;

namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class AdaptiveWorkerPool : IDisposable
    {
        private readonly Workers.WorkerPool _innerPool;
        private readonly IncrementalTaskChannel _taskChannel;
        private readonly IBackupLogger _logger;
        private readonly object _lock = new();

        private int _extraWorkerCount;
        private CancellationTokenSource? _extraCts;
        private volatile bool _disposed;

        public AdaptiveWorkerPool(Workers.WorkerPool innerPool, IncrementalTaskChannel taskChannel, IBackupLogger? logger = null)
        {
            _innerPool = innerPool;
            _taskChannel = taskChannel;
            _logger = logger ?? new NullBackupLogger();
        }

        public int CurrentWorkerCount => _innerPool is null ? 0 : Volatile.Read(ref _extraWorkerCount);

        public void Expand(int delta)
        {
            if (delta <= 0 || _disposed) return;
            lock (_lock)
            {
                if (_extraCts == null)
                {
                    _extraCts = new CancellationTokenSource();
                }

                for (int i = 0; i < delta; i++)
                {
                    var ct = _extraCts.Token;
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await ExtraWorkerLoopAsync(ct);
                        }
                        catch (OperationCanceledException) { }
                        catch (Exception ex)
                        {
                            try { _logger.Log(BackupLogLevel.Warn, $"[AdaptiveWorkerPool] Extra worker exited: {ex.Message}"); } catch { }
                        }
                    }, ct);
                    Interlocked.Increment(ref _extraWorkerCount);
                }
            }
            _logger.Log(BackupLogLevel.Info, $"[AdaptiveWorkerPool] Expand by {delta}, total extra={Volatile.Read(ref _extraWorkerCount)}");
        }

        public void Shrink(int delta)
        {
            if (delta <= 0 || _disposed) return;
            lock (_lock)
            {
                var current = Volatile.Read(ref _extraWorkerCount);
                var toShrink = Math.Min(delta, current);
                if (toShrink > 0 && _extraCts != null)
                {
                    try { _extraCts.Cancel(); } catch { }
                    _extraCts.Dispose();
                    _extraCts = null;
                    Interlocked.Exchange(ref _extraWorkerCount, 0);
                }
            }
            _logger.Log(BackupLogLevel.Info, $"[AdaptiveWorkerPool] Shrink requested, extra workers reset");
        }

        private async Task ExtraWorkerLoopAsync(CancellationToken cancellationToken)
        {
            await foreach (var task in _taskChannel.SmallFileReader.ReadAllAsync(cancellationToken))
            {
                _taskChannel.NotifyTaskConsumed();
            }
        }

        public void SetProgressCallback(Action<int, int, long> onProgress)
        {
            _innerPool.SetProgressCallback(onProgress);
        }

        public void Start(CancellationToken cancellationToken)
        {
            _innerPool.Start(cancellationToken);
        }

        public Task WaitForCompletionAsync()
        {
            return _innerPool.WaitForCompletionAsync();
        }

        public Backup.WorkerPoolStatistics GetStatistics()
        {
            return _innerPool.GetStatistics();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            lock (_lock)
            {
                if (_extraCts != null)
                {
                    try { _extraCts.Cancel(); } catch { }
                    _extraCts.Dispose();
                    _extraCts = null;
                }
            }
            _innerPool.Dispose();
        }
    }
}
