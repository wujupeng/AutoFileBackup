using System;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Concurrency;
using AutoFileSystem.Shared.Debouncing;
using AutoFileSystem.Shared.Workers;

namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class AdaptiveRuntimeCoordinator : IDisposable
    {
        private readonly IncrementalTaskChannel _taskChannel;
        private readonly AdaptivePolicyConfig _policyConfig;
        private readonly BufferTierConfig _bufferTierConfig;
        private readonly IBackupLogger _logger;
        private volatile bool _disposed;

        public RuntimeProfiler Profiler { get; }
        public PerformancePolicy Policy { get; }
        public AdaptiveWorkerPool? WorkerPool { get; private set; }
        public DynamicBufferManager BufferManager { get; }

        private int _initialWorkerCount;

        public AdaptiveRuntimeCoordinator(
            IncrementalTaskChannel taskChannel,
            AdaptivePolicyConfig policyConfig,
            BufferTierConfig bufferTierConfig,
            IBackupLogger? logger = null)
        {
            _taskChannel = taskChannel;
            _policyConfig = policyConfig;
            _bufferTierConfig = bufferTierConfig;
            _logger = logger ?? new NullBackupLogger();

            Profiler = new RuntimeProfiler(taskChannel, policyConfig, _logger);
            Policy = new PerformancePolicy(policyConfig, _logger);
            BufferManager = new DynamicBufferManager(bufferTierConfig, policyConfig, _logger);
        }

        public void Initialize(WorkerPool workerPool, EventDebouncer debouncer)
        {
            WorkerPool = new AdaptiveWorkerPool(workerPool, _taskChannel, _logger);
            _initialWorkerCount = _policyConfig.Bounds.MinWorker;

            Policy.Initialize(
                onWorkerChange: (newCount, reason) =>
                {
                    try
                    {
                        if (WorkerPool == null) return;
                        var current = _initialWorkerCount + WorkerPool.CurrentWorkerCount;
                        var delta = newCount - current;
                        if (delta > 0)
                            WorkerPool.Expand(delta);
                        else if (delta < 0)
                            WorkerPool.Shrink(-delta);
                        _logger.Log(BackupLogLevel.Info, $"[AdaptiveCoordinator] Worker adjust: {reason}, target={newCount}");
                    }
                    catch (Exception ex)
                    {
                        _logger.Log(BackupLogLevel.Warn, $"[AdaptiveCoordinator] Worker change callback error: {ex.Message}");
                    }
                },
                onBufferChange: (newBuffer, reason) =>
                {
                    try
                    {
                        var currentSize = BufferManager.CurrentBufferSize;
                        if (currentSize > 0)
                        {
                            var ratio = (double)newBuffer / currentSize;
                            BufferManager.AdjustBaseMultiplier(ratio);
                        }
                        _logger.Log(BackupLogLevel.Info, $"[AdaptiveCoordinator] Buffer adjust: {reason}, target={newBuffer}");
                    }
                    catch (Exception ex)
                    {
                        _logger.Log(BackupLogLevel.Warn, $"[AdaptiveCoordinator] Buffer change callback error: {ex.Message}");
                    }
                },
                onDebounceChange: (newDebounce, reason) =>
                {
                    try
                    {
                        debouncer.SetDebounceWindowMs(newDebounce);
                        _logger.Log(BackupLogLevel.Info, $"[AdaptiveCoordinator] Debounce adjust: {reason}, target={newDebounce}ms");
                    }
                    catch (Exception ex)
                    {
                        _logger.Log(BackupLogLevel.Warn, $"[AdaptiveCoordinator] Debounce change callback error: {ex.Message}");
                    }
                });

            Policy.SetCurrentState(
                _initialWorkerCount,
                BufferManager.CurrentBufferSize,
                _policyConfig.Bounds.MinDebounceMs);
        }

        public void Start()
        {
            Profiler.Start(metrics =>
            {
                try
                {
                    Policy.SetCurrentState(
                        _initialWorkerCount + (WorkerPool?.CurrentWorkerCount ?? 0),
                        BufferManager.CurrentBufferSize,
                        _policyConfig.Bounds.MinDebounceMs);
                    Policy.Evaluate(metrics);
                }
                catch (Exception ex)
                {
                    _logger.Log(BackupLogLevel.Warn, $"[AdaptiveCoordinator] Policy evaluation error: {ex.Message}");
                }
            });
            _logger.Log(BackupLogLevel.Info, "[AdaptiveCoordinator] Started");
        }

        public void Stop()
        {
            try
            {
                Profiler.Stop();
                _logger.Log(BackupLogLevel.Info, "[AdaptiveCoordinator] Stopped");
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[AdaptiveCoordinator] Stop error: {ex.Message}");
            }
        }

        public void NotifyTaskCompleted(long bytesCopied)
        {
            Profiler.NotifyTaskCompleted(bytesCopied);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { Profiler.Dispose(); } catch { }
            try { WorkerPool?.Dispose(); } catch { }
        }
    }
}
