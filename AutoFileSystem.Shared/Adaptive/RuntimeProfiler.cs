using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Concurrency;

namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class RuntimeProfiler : IDisposable
    {
        private readonly IncrementalTaskChannel _taskChannel;
        private readonly AdaptivePolicyConfig _config;
        private readonly IBackupLogger _logger;
        private Timer? _timer;
        private Action<LoadMetrics>? _onSample;
        private volatile bool _disposed;

        private TimeSpan _lastCpuTime;
        private long _lastReadOps;
        private long _lastWriteOps;
        private DateTime _lastSampleTime;
        private long _bytesCopiedInWindow;
        private int _tasksCompletedInWindow;

        private readonly List<double> _cpuWindow = new();
        private readonly List<double> _memWindow = new();
        private readonly object _windowLock = new();

        public RuntimeProfiler(IncrementalTaskChannel taskChannel, AdaptivePolicyConfig config, IBackupLogger? logger = null)
        {
            _taskChannel = taskChannel;
            _config = config;
            _logger = logger ?? new NullBackupLogger();

            try
            {
                var proc = Process.GetCurrentProcess();
                _lastCpuTime = proc.TotalProcessorTime;
                _lastSampleTime = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[RuntimeProfiler] Init sampling failed: {ex.Message}");
            }
        }

        public void NotifyTaskCompleted(long bytesCopied)
        {
            Interlocked.Add(ref _bytesCopiedInWindow, bytesCopied);
            Interlocked.Increment(ref _tasksCompletedInWindow);
        }

        public void Start(Action<LoadMetrics> onSample)
        {
            _onSample = onSample;
            var interval = Math.Max(100, _config.SampleWindowMs / 5);
            _timer = new Timer(OnTick, null, interval, interval);
        }

        public void Stop()
        {
            if (_disposed) return;
            _timer?.Dispose();
            _timer = null;
            try
            {
                var metrics = AggregateMetrics();
                _onSample?.Invoke(metrics);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[RuntimeProfiler] Final aggregation failed: {ex.Message}");
            }
        }

        private void OnTick(object? state)
        {
            if (_disposed) return;
            try
            {
                CollectSample();
                var metrics = AggregateMetrics();
                _onSample?.Invoke(metrics);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[RuntimeProfiler] Tick error: {ex.Message}");
            }
        }

        private void CollectSample()
        {
            double cpu = -1, mem = -1;
            try
            {
                var proc = Process.GetCurrentProcess();
                var now = DateTime.UtcNow;
                var elapsed = now - _lastSampleTime;
                if (elapsed.TotalMilliseconds > 0)
                {
                    var cpuDelta = proc.TotalProcessorTime - _lastCpuTime;
                    cpu = cpuDelta.TotalMilliseconds / elapsed.TotalMilliseconds / Environment.ProcessorCount * 100.0;
                    _lastCpuTime = proc.TotalProcessorTime;
                    _lastSampleTime = now;
                }

                try
                {
                    var workingSet = proc.WorkingSet64;
                    var totalMem = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
                    if (totalMem > 0) mem = (double)workingSet / totalMem * 100.0;
                }
                catch { }
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[RuntimeProfiler] CPU/MEM sample failed: {ex.Message}");
            }

            lock (_windowLock)
            {
                _cpuWindow.Add(cpu);
                _memWindow.Add(mem);
                var maxSamples = Math.Max(1, _config.SampleWindowMs / Math.Max(100, _config.SampleWindowMs / 5));
                while (_cpuWindow.Count > maxSamples) _cpuWindow.RemoveAt(0);
                while (_memWindow.Count > maxSamples) _memWindow.RemoveAt(0);
            }
        }

        private LoadMetrics AggregateMetrics()
        {
            double cpu = -1, mem = -1;
            long readThroughput = -1, writeThroughput = -1;
            double ioLatency = -1;

            lock (_windowLock)
            {
                if (_cpuWindow.Count > 0)
                {
                    double sum = 0;
                    int valid = 0;
                    foreach (var v in _cpuWindow) { if (v >= 0) { sum += v; valid++; } }
                    if (valid > 0) cpu = sum / valid;
                }
                if (_memWindow.Count > 0)
                {
                    double sum = 0;
                    int valid = 0;
                    foreach (var v in _memWindow) { if (v >= 0) { sum += v; valid++; } }
                    if (valid > 0) mem = sum / valid;
                }
            }

            try
            {
                var proc = Process.GetCurrentProcess();
                var now = DateTime.UtcNow;
                var elapsedSec = (now - _lastSampleTime).TotalSeconds;
                if (elapsedSec > 0)
                {
                    try
                    {
                        var readOpsProp = typeof(Process).GetProperty("ReadOperationCount");
                        if (readOpsProp != null)
                        {
                            var currentReadOps = (long)readOpsProp.GetValue(proc)!;
                            if (_lastReadOps >= 0)
                            {
                                var delta = currentReadOps - _lastReadOps;
                                readThroughput = (long)(delta / elapsedSec);
                            }
                            _lastReadOps = currentReadOps;
                        }
                    }
                    catch { readThroughput = -1; _lastReadOps = -1; }

                    try
                    {
                        var writeOpsProp = typeof(Process).GetProperty("WriteOperationCount");
                        if (writeOpsProp != null)
                        {
                            var currentWriteOps = (long)writeOpsProp.GetValue(proc)!;
                            if (_lastWriteOps >= 0)
                            {
                                var delta = currentWriteOps - _lastWriteOps;
                                writeThroughput = (long)(delta / elapsedSec);
                            }
                            _lastWriteOps = currentWriteOps;
                        }
                    }
                    catch { writeThroughput = -1; _lastWriteOps = -1; }

                    if (readThroughput >= 0 && readThroughput > 0)
                    {
                        ioLatency = 1000.0 / readThroughput;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"[RuntimeProfiler] IO sample failed: {ex.Message}");
            }

            var bytesCopied = Interlocked.Exchange(ref _bytesCopiedInWindow, 0);
            var tasksCompleted = Interlocked.Exchange(ref _tasksCompletedInWindow, 0);
            long copyThroughput = -1;
            var windowSec = _config.SampleWindowMs / 1000.0;
            if (windowSec > 0 && bytesCopied > 0)
            {
                copyThroughput = (long)(bytesCopied / windowSec);
            }

            var queueDepth = (int)_taskChannel.PendingCount;
            var isBackpressured = _taskChannel.IsBackpressured;

            double workerCompletedRate = 0;
            if (queueDepth > 0 && tasksCompleted > 0)
            {
                workerCompletedRate = (double)tasksCompleted / (tasksCompleted + queueDepth);
            }
            else if (tasksCompleted > 0)
            {
                workerCompletedRate = 1.0;
            }

            var metrics = new LoadMetrics
            {
                CpuUsagePercent = cpu,
                MemoryUsagePercent = mem,
                IoReadThroughputBytesPerSec = readThroughput,
                IoWriteThroughputBytesPerSec = writeThroughput,
                IoLatencyMs = ioLatency,
                QueueDepth = queueDepth,
                IsBackpressured = isBackpressured,
                WorkerCompletedRate = workerCompletedRate,
                CopyThroughputBytesPerSec = copyThroughput,
                SampleWindowMs = _config.SampleWindowMs
            };

            IdentifyHotspots(metrics);

            _logger.Log(BackupLogLevel.Info,
                $"[RuntimeProfiler] Window={_config.SampleWindowMs}ms CPU={cpu:F1}% MEM={mem:F1}% QueueDepth={queueDepth} Backpressured={isBackpressured}");

            return metrics;
        }

        private void IdentifyHotspots(LoadMetrics metrics)
        {
            var hotspots = new List<string>();

            if (metrics.CpuUsagePercent >= _config.CpuThresholdPercent)
                hotspots.Add("CpuOverload");

            if (metrics.IoLatencyMs >= 0 && metrics.IoLatencyMs >= _config.IoLatencyThresholdMs)
                hotspots.Add("IoHighLatency");

            var backpressureThreshold = _taskChannel.IsBackpressured
                ? 1.0
                : 0.0;
            if (metrics.QueueDepth > 0 && metrics.IsBackpressured)
            {
                hotspots.Add("QueueBacklog");
            }

            if (metrics.MemoryUsagePercent >= _config.MemoryThresholdPercent)
                hotspots.Add("MemoryHigh");

            metrics.Hotspots = hotspots;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
        }
    }
}
