using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Concurrency;

namespace AutoFileSystem.Shared.Debouncing
{
    internal sealed class DebounceEntry
    {
        public EventQueueEntry Entry { get; set; } = new();
        public DateTime LastEventUtc { get; set; }
    }

    public sealed class EventDebouncer : IDisposable
    {
        private int _debounceWindowMs;
        private readonly int _originalDebounceWindowMs;
        private readonly IBackupLogger _logger;
        private readonly object _gate = new();
        private readonly Dictionary<string, DebounceEntry> _pending = new(StringComparer.OrdinalIgnoreCase);
        private Timer? _timer;
        private Action<IncrementalTask>? _onFlushed;
        private string _sourceRoot = "";
        private string _targetRoot = "";
        private volatile bool _disposed;
        private Func<bool>? _isBackpressured;
        private DateTime _lastBackpressureLogUtc = DateTime.MinValue;
        private PressureLevel _currentPressureLevel;

        public EventDebouncer(int debounceWindowMs = 2000, IBackupLogger? logger = null)
        {
            _debounceWindowMs = Math.Clamp(debounceWindowMs, 1000, 3000);
            _originalDebounceWindowMs = _debounceWindowMs;
            _logger = logger ?? new NullBackupLogger();
        }

        public void SetPaths(string sourceRoot, string targetRoot)
        {
            _sourceRoot = sourceRoot;
            _targetRoot = targetRoot;
        }

        public void SetBackpressureCheck(Func<bool> isBackpressured)
        {
            _isBackpressured = isBackpressured;
        }

        public void SetPressureLevel(PressureLevel level)
        {
            var prev = _currentPressureLevel;
            _currentPressureLevel = level;

            if (level == PressureLevel.Warning)
            {
                _debounceWindowMs = Math.Clamp(_originalDebounceWindowMs * 2, 1000, 30000);
                _logger.Log(BackupLogLevel.Info, $"Debouncer: Warning pressure, debounce window => {_debounceWindowMs}ms");
                RestartTimer();
            }
            else if (level == PressureLevel.Critical)
            {
                _debounceWindowMs = Math.Clamp(_originalDebounceWindowMs * 2, 1000, 30000);
                _logger.Log(BackupLogLevel.Info, $"Debouncer: Critical pressure, pausing flush + dropping Created events");
                RestartTimer();
            }
            else if (prev != PressureLevel.Normal)
            {
                _debounceWindowMs = _originalDebounceWindowMs;
                _logger.Log(BackupLogLevel.Info, $"Debouncer: Pressure relieved, debounce window => {_debounceWindowMs}ms");
                RestartTimer();
            }
        }

        public void SetDebounceWindowMs(int ms)
        {
            _debounceWindowMs = Math.Clamp(ms, 1000, 30000);
            _logger.Log(BackupLogLevel.Info, $"Debouncer: Window adjusted to {_debounceWindowMs}ms");
        }

        public void Start(Action<IncrementalTask> onFlushed)
        {
            _onFlushed = onFlushed;
            _timer = new Timer(OnTimerTick, null, _debounceWindowMs / 2, _debounceWindowMs / 2);
        }

        private void RestartTimer()
        {
            _timer?.Change(_debounceWindowMs / 2, _debounceWindowMs / 2);
        }

        public void OnEvent(EventQueueEntry entry)
        {
            if (_disposed) return;

            if (_currentPressureLevel == PressureLevel.Critical && entry.ChangeType == FileChangeType.Created)
            {
                lock (_gate)
                {
                    if (_pending.ContainsKey(entry.FilePath)) return;
                }
            }

            lock (_gate)
            {
                if (_pending.TryGetValue(entry.FilePath, out var existing))
                {
                    existing.Entry.ChangeType = MergeChangeType(existing.Entry.ChangeType, entry.ChangeType);
                    existing.Entry.TimestampUtc = entry.TimestampUtc;
                    existing.Entry.SourcePath = entry.SourcePath;
                    existing.LastEventUtc = DateTime.UtcNow;
                }
                else
                {
                    _pending[entry.FilePath] = new DebounceEntry
                    {
                        Entry = entry,
                        LastEventUtc = DateTime.UtcNow
                    };
                }
            }
        }

        public List<IncrementalTask> FlushAll()
        {
            var tasks = new List<IncrementalTask>();
            lock (_gate)
            {
                foreach (var kvp in _pending)
                {
                    var task = ConvertToIncrementalTask(kvp.Value.Entry);
                    if (task != null) tasks.Add(task);
                }
                _pending.Clear();
            }
            return tasks;
        }

        private void OnTimerTick(object? state)
        {
            if (_disposed) return;
            if (_currentPressureLevel == PressureLevel.Critical)
            {
                if ((DateTime.UtcNow - _lastBackpressureLogUtc).TotalSeconds >= 30)
                {
                    _lastBackpressureLogUtc = DateTime.UtcNow;
                    _logger.Log(BackupLogLevel.Info, "Debouncer: Critical pressure, pausing flush.");
                }
                return;
            }

            if (_isBackpressured?.Invoke() == true)
            {
                if ((DateTime.UtcNow - _lastBackpressureLogUtc).TotalSeconds >= 30)
                {
                    _lastBackpressureLogUtc = DateTime.UtcNow;
                    _logger.Log(BackupLogLevel.Info, "Debouncer: Backpressure active, delaying flush.");
                }
                return;
            }

            var now = DateTime.UtcNow;
            var toFlush = new List<DebounceEntry>();

            lock (_gate)
            {
                var keysToRemove = new List<string>();
                foreach (var kvp in _pending)
                {
                    if ((now - kvp.Value.LastEventUtc).TotalMilliseconds >= _debounceWindowMs)
                    {
                        toFlush.Add(kvp.Value);
                        keysToRemove.Add(kvp.Key);
                    }
                }
                foreach (var key in keysToRemove)
                {
                    _pending.Remove(key);
                }
            }

            foreach (var entry in toFlush)
            {
                var task = ConvertToIncrementalTask(entry.Entry);
                if (task != null)
                {
                    try { _onFlushed?.Invoke(task); } catch { }
                }
            }
        }

        private FileChangeType MergeChangeType(FileChangeType existing, FileChangeType incoming)
        {
            if (existing == FileChangeType.Created && incoming == FileChangeType.Changed)
                return FileChangeType.Created;
            if (existing == FileChangeType.Deleted && incoming == FileChangeType.Created)
                return FileChangeType.Changed;
            if (existing == FileChangeType.Created && incoming == FileChangeType.Deleted)
                return FileChangeType.Deleted;
            return incoming;
        }

        private IncrementalTask? ConvertToIncrementalTask(EventQueueEntry entry)
        {
            if (entry.ChangeType == FileChangeType.Deleted)
                return null;

            var relativePath = BackupEngineHelpers.GetRelativePath(_sourceRoot, entry.FilePath);
            var targetFilePath = System.IO.Path.Combine(_targetRoot, relativePath);
            var fileSize = 0L;
            try
            {
                if (System.IO.File.Exists(entry.FilePath))
                    fileSize = new System.IO.FileInfo(entry.FilePath).Length;
            }
            catch { }

            return new IncrementalTask
            {
                SourceFilePath = entry.FilePath,
                TargetFilePath = targetFilePath,
                RelativePath = relativePath,
                FileSize = fileSize,
                Decision = System.IO.File.Exists(targetFilePath) ? BackupDecision.Updated : BackupDecision.New
            };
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
