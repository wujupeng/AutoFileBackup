using System;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class PerformancePolicy
    {
        private readonly AdaptivePolicyConfig _config;
        private readonly IBackupLogger _logger;

        private Action<int, string>? _onWorkerChange;
        private Action<int, string>? _onBufferChange;
        private Action<int, string>? _onDebounceChange;

        private int _currentWorkerCount;
        private int _currentBufferBytes;
        private int _currentDebounceMs;

        private int _cpuOverloadConsecutiveWindows;
        private int _lowLoadConsecutiveWindows;

        private DateTime _lastWorkerAdjustUtc = DateTime.MinValue;
        private DateTime _lastBufferAdjustUtc = DateTime.MinValue;
        private DateTime _lastDebounceAdjustUtc = DateTime.MinValue;

        public PerformancePolicy(AdaptivePolicyConfig config, IBackupLogger? logger = null)
        {
            _config = config;
            _logger = logger ?? new NullBackupLogger();
            _currentWorkerCount = config.Bounds.MinWorker;
            _currentBufferBytes = config.Bounds.MinBufferBytes;
            _currentDebounceMs = config.Bounds.MinDebounceMs;
        }

        public void Initialize(Action<int, string> onWorkerChange, Action<int, string> onBufferChange, Action<int, string> onDebounceChange)
        {
            _onWorkerChange = onWorkerChange;
            _onBufferChange = onBufferChange;
            _onDebounceChange = onDebounceChange;
        }

        public void SetCurrentState(int workerCount, int bufferBytes, int debounceMs)
        {
            _currentWorkerCount = workerCount;
            _currentBufferBytes = bufferBytes;
            _currentDebounceMs = debounceMs;
        }

        public void Evaluate(LoadMetrics metrics)
        {
            try
            {
                var bounds = _config.Bounds;
                var maxWorker = _config.EcoMode ? Math.Min(bounds.MaxWorker, 2) : bounds.MaxWorker;
                var maxBuffer = _config.EcoMode ? Math.Min(bounds.MaxBufferBytes, 1024 * 1024) : bounds.MaxBufferBytes;
                var now = DateTime.UtcNow;

                var hasCpuOverload = metrics.Hotspots.Contains("CpuOverload");
                var hasQueueBacklog = metrics.Hotspots.Contains("QueueBacklog");
                var hasIoHighLatency = metrics.Hotspots.Contains("IoHighLatency");
                var hasMemoryHigh = metrics.Hotspots.Contains("MemoryHigh");

                if (hasCpuOverload)
                {
                    _cpuOverloadConsecutiveWindows++;
                }
                else
                {
                    _cpuOverloadConsecutiveWindows = 0;
                }

                if (hasCpuOverload && _cpuOverloadConsecutiveWindows >= _config.CpuOverloadPersistWindows)
                {
                    if ((now - _lastWorkerAdjustUtc).TotalMilliseconds >= _config.Cooldown.WorkerCountCooldownMs)
                    {
                        var newCount = Math.Clamp(_currentWorkerCount - 1, bounds.MinWorker, maxWorker);
                        if (newCount != _currentWorkerCount)
                        {
                            _currentWorkerCount = newCount;
                            _lastWorkerAdjustUtc = now;
                            _cpuOverloadConsecutiveWindows = 0;
                            try { _onWorkerChange?.Invoke(newCount, "CpuOverload:缩容Worker"); } catch { }
                            _logger.Log(BackupLogLevel.Info, $"[PerformancePolicy] CpuOverload persist: Worker→{newCount}");
                        }
                    }
                }

                if (hasQueueBacklog)
                {
                    if ((now - _lastWorkerAdjustUtc).TotalMilliseconds >= _config.Cooldown.WorkerCountCooldownMs)
                    {
                        var newCount = Math.Clamp(_currentWorkerCount + 1, bounds.MinWorker, maxWorker);
                        if (newCount != _currentWorkerCount)
                        {
                            _currentWorkerCount = newCount;
                            _lastWorkerAdjustUtc = now;
                            try { _onWorkerChange?.Invoke(newCount, "QueueBacklog:扩容Worker"); } catch { }
                            _logger.Log(BackupLogLevel.Info, $"[PerformancePolicy] QueueBacklog: Worker→{newCount}");
                        }
                    }
                }

                if (hasIoHighLatency)
                {
                    if ((now - _lastBufferAdjustUtc).TotalMilliseconds >= _config.Cooldown.BufferSizeCooldownMs)
                    {
                        var newBuffer = Math.Clamp(_currentBufferBytes / 2, bounds.MinBufferBytes, maxBuffer);
                        if (newBuffer != _currentBufferBytes)
                        {
                            _currentBufferBytes = newBuffer;
                            _lastBufferAdjustUtc = now;
                            try { _onBufferChange?.Invoke(newBuffer, "IoHighLatency:缩小Buffer"); } catch { }
                            _logger.Log(BackupLogLevel.Info, $"[PerformancePolicy] IoHighLatency: Buffer→{newBuffer}");
                        }
                    }
                }

                var isLowLoad = metrics.WorkerCompletedRate >= 0
                    && metrics.WorkerCompletedRate < _config.LowLoadThresholdRatio
                    && !hasCpuOverload
                    && !hasQueueBacklog;

                if (isLowLoad)
                {
                    _lowLoadConsecutiveWindows++;
                }
                else
                {
                    _lowLoadConsecutiveWindows = 0;
                }

                if (isLowLoad && _lowLoadConsecutiveWindows >= _config.LowLoadPersistWindows)
                {
                    var changed = false;

                    if ((now - _lastWorkerAdjustUtc).TotalMilliseconds >= _config.Cooldown.WorkerCountCooldownMs)
                    {
                        var newCount = Math.Clamp(_currentWorkerCount - 1, bounds.MinWorker, maxWorker);
                        if (newCount != _currentWorkerCount)
                        {
                            _currentWorkerCount = newCount;
                            _lastWorkerAdjustUtc = now;
                            changed = true;
                            try { _onWorkerChange?.Invoke(newCount, "LowLoad:缩容Worker"); } catch { }
                        }
                    }

                    if ((now - _lastDebounceAdjustUtc).TotalMilliseconds >= _config.Cooldown.DebounceCooldownMs)
                    {
                        var step = Math.Max(500, (bounds.MaxDebounceMs - bounds.MinDebounceMs) / 4);
                        var newDebounce = Math.Clamp(_currentDebounceMs + step, bounds.MinDebounceMs, bounds.MaxDebounceMs);
                        if (newDebounce != _currentDebounceMs)
                        {
                            _currentDebounceMs = newDebounce;
                            _lastDebounceAdjustUtc = now;
                            changed = true;
                            try { _onDebounceChange?.Invoke(newDebounce, "LowLoad:增大DebounceWindow"); } catch { }
                        }
                    }

                    if (changed)
                    {
                        _lowLoadConsecutiveWindows = 0;
                        _logger.Log(BackupLogLevel.Info, $"[PerformancePolicy] LowLoad: Worker→{_currentWorkerCount} Debounce→{_currentDebounceMs}ms");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[PerformancePolicy] Evaluate error: {ex.Message}");
            }
        }
    }
}
