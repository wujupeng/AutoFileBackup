using System;
using System.Threading;
using System.Threading.Channels;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Concurrency
{
    public enum PressureLevel
    {
        Normal,
        Warning,
        Critical
    }

    public sealed class IncrementalTaskChannel : IDisposable
    {
        private readonly Channel<IncrementalTask> _smallFileChannel;
        private readonly Channel<IncrementalTask> _largeFileChannel;
        private readonly IBackupLogger _logger;
        private readonly int _backpressureThreshold;
        private long _pendingCount;

        private PressureLevel _currentPressureLevel;
        private Action<PressureLevel>? _onPressureChange;

        private int _maxTasksPerSecond;
        private double _tokenBucket;
        private long _lastRefillTimeTicks;

        private const long SmallFileThreshold = 1024 * 1024;

        public ChannelReader<IncrementalTask> SmallFileReader => _smallFileChannel.Reader;
        public ChannelReader<IncrementalTask> LargeFileReader => _largeFileChannel.Reader;

        public long PendingCount => Volatile.Read(ref _pendingCount);
        public bool IsBackpressured => _backpressureThreshold > 0 && Volatile.Read(ref _pendingCount) >= _backpressureThreshold;

        public IncrementalTaskChannel(int capacity = 0, int backpressureThreshold = 0, IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
            _backpressureThreshold = backpressureThreshold > 0 ? backpressureThreshold : 2 * Environment.ProcessorCount;

            var cap = capacity > 0 ? capacity : 10000;
            _smallFileChannel = Channel.CreateBounded<IncrementalTask>(new BoundedChannelOptions(cap)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            });
            _largeFileChannel = Channel.CreateBounded<IncrementalTask>(new BoundedChannelOptions(cap / 2 + 1)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            });

            _currentPressureLevel = PressureLevel.Normal;
            _maxTasksPerSecond = 0;
            _tokenBucket = double.MaxValue;
            _lastRefillTimeTicks = DateTime.UtcNow.Ticks;
        }

        public PressureLevel GetPressureLevel()
        {
            var pending = Volatile.Read(ref _pendingCount);
            if (_backpressureThreshold <= 0) return PressureLevel.Normal;

            if (pending >= _backpressureThreshold) return PressureLevel.Critical;
            if (pending >= _backpressureThreshold * 0.5) return PressureLevel.Warning;
            return PressureLevel.Normal;
        }

        public void SetOnPressureChange(Action<PressureLevel> callback)
        {
            _onPressureChange = callback;
        }

        public void SetRateLimiter(int maxTasksPerSecond)
        {
            _maxTasksPerSecond = maxTasksPerSecond;
            if (maxTasksPerSecond > 0)
            {
                _tokenBucket = maxTasksPerSecond;
                _lastRefillTimeTicks = DateTime.UtcNow.Ticks;
            }
            else
            {
                _tokenBucket = double.MaxValue;
            }
        }

        private bool TryConsumeToken()
        {
            if (_maxTasksPerSecond <= 0) return true;

            var nowTicks = DateTime.UtcNow.Ticks;
            var lastTicks = Volatile.Read(ref _lastRefillTimeTicks);
            var elapsedSeconds = (double)(nowTicks - lastTicks) / TimeSpan.TicksPerSecond;

            if (elapsedSeconds > 0)
            {
                var refill = elapsedSeconds * _maxTasksPerSecond;
                var newBucket = Math.Min(_tokenBucket + refill, _maxTasksPerSecond * 1.5);
                Interlocked.Exchange(ref _lastRefillTimeTicks, nowTicks);
                _tokenBucket = newBucket;
            }

            if (_tokenBucket >= 1.0)
            {
                _tokenBucket -= 1.0;
                return true;
            }

            return false;
        }

        public bool TryWrite(IncrementalTask task)
        {
            if (!TryConsumeToken()) return false;

            var channel = task.FileSize < SmallFileThreshold ? _smallFileChannel : _largeFileChannel;
            if (channel.Writer.TryWrite(task))
            {
                Interlocked.Increment(ref _pendingCount);
                CheckPressureChange();
                return true;
            }
            return false;
        }

        private void CheckPressureChange()
        {
            var newLevel = GetPressureLevel();
            var oldLevel = _currentPressureLevel;
            if (newLevel != oldLevel)
            {
                _currentPressureLevel = newLevel;
                try { _onPressureChange?.Invoke(newLevel); } catch { }
            }
        }

        public async System.Threading.Tasks.ValueTask<bool> WaitToWriteAsync(System.Threading.CancellationToken ct)
        {
            return await _smallFileChannel.Writer.WaitToWriteAsync(ct);
        }

        public void NotifyTaskConsumed()
        {
            Interlocked.Decrement(ref _pendingCount);
            CheckPressureChange();
        }

        public void CompleteSmall() => _smallFileChannel.Writer.TryComplete();
        public void CompleteLarge() => _largeFileChannel.Writer.TryComplete();
        public void CompleteAll()
        {
            CompleteSmall();
            CompleteLarge();
        }

        public void Dispose()
        {
            CompleteAll();
        }
    }
}
