using System;
using System.Threading;
using System.Threading.Channels;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.EventQueue
{
    public sealed class EventQueue : IDisposable
    {
        private readonly Channel<EventQueueEntry> _channel;
        private readonly IBackupLogger _logger;
        private int _droppedCount;

        public ChannelReader<EventQueueEntry> Reader => _channel.Reader;

        public int DroppedCount => Volatile.Read(ref _droppedCount);

        public EventQueue(int capacity = 10000, IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
            _channel = Channel.CreateBounded<EventQueueEntry>(new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = false,
                SingleWriter = false
            });
        }

        public bool TryWrite(EventQueueEntry entry)
        {
            if (_channel.Writer.TryWrite(entry))
                return true;

            Interlocked.Increment(ref _droppedCount);
            _logger.Log(BackupLogLevel.Warn, $"EventQueue: Dropped event for {entry.FilePath}, total dropped: {Volatile.Read(ref _droppedCount)}");
            return false;
        }

        public void Complete()
        {
            _channel.Writer.TryComplete();
        }

        public void Dispose()
        {
            Complete();
        }
    }
}
