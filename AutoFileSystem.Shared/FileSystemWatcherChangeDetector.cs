using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.ChangeDetection
{
    public sealed class FileSystemWatcherChangeDetector : IChangeDetector
    {
        private readonly IBackupLogger _logger;
        private readonly List<FileSystemWatcher> _watchers = new();
        private Action<FileChangeEvent>? _onChange;
        private Action<ChangeDetectorError>? _onError;
        private volatile bool _stopped;

        public FileSystemWatcherChangeDetector(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
        }

        public void Start(
            IReadOnlyList<string> sourcePaths,
            Action<FileChangeEvent> onChange,
            Action<ChangeDetectorError> onError,
            CancellationToken cancellationToken)
        {
            _onChange = onChange;
            _onError = onError;
            _stopped = false;

            cancellationToken.Register(() => Stop());

            foreach (var sourcePath in sourcePaths)
            {
                if (!Directory.Exists(sourcePath))
                {
                    _logger.Log(BackupLogLevel.Warn, $"FSW: Source directory does not exist, skipping: {sourcePath}");
                    continue;
                }

                var watcher = new FileSystemWatcher(sourcePath)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName
                                 | NotifyFilters.DirectoryName
                                 | NotifyFilters.LastWrite
                                 | NotifyFilters.CreationTime
                                 | NotifyFilters.Size,
                    InternalBufferSize = 65536
                };

                watcher.Changed += OnFileSystemEvent;
                watcher.Created += OnFileSystemEvent;
                watcher.Deleted += OnFileSystemEvent;
                watcher.Renamed += OnRenamedEvent;
                watcher.Error += OnWatcherError;

                watcher.EnableRaisingEvents = true;
                _watchers.Add(watcher);

                _logger.Log(BackupLogLevel.Info, $"FSW: Monitoring started for: {sourcePath}");
            }
        }

        public void Stop()
        {
            if (_stopped) return;
            _stopped = true;

            foreach (var watcher in _watchers)
            {
                try
                {
                    watcher.EnableRaisingEvents = false;
                    watcher.Changed -= OnFileSystemEvent;
                    watcher.Created -= OnFileSystemEvent;
                    watcher.Deleted -= OnFileSystemEvent;
                    watcher.Renamed -= OnRenamedEvent;
                    watcher.Error -= OnWatcherError;
                    watcher.Dispose();
                }
                catch (ObjectDisposedException) { }
            }
            _watchers.Clear();
            _logger.Log(BackupLogLevel.Info, "FSW: All watchers stopped.");
        }

        private void OnFileSystemEvent(object sender, FileSystemEventArgs e)
        {
            if (_stopped) return;
            try
            {
                if (Directory.Exists(e.FullPath)) return;
            }
            catch { }
            var changeType = e.ChangeType switch
            {
                WatcherChangeTypes.Created => FileChangeType.Created,
                WatcherChangeTypes.Changed => FileChangeType.Changed,
                WatcherChangeTypes.Deleted => FileChangeType.Deleted,
                _ => FileChangeType.Changed
            };
            var evt = new FileChangeEvent
            {
                FilePath = e.FullPath,
                ChangeType = changeType,
                TimestampUtc = DateTime.UtcNow,
                SourcePath = (sender as FileSystemWatcher)?.Path ?? ""
            };
            try { _onChange?.Invoke(evt); } catch { }
        }

        private void OnRenamedEvent(object sender, RenamedEventArgs e)
        {
            if (_stopped) return;
            var deleteEvt = new FileChangeEvent
            {
                FilePath = e.OldFullPath,
                ChangeType = FileChangeType.Deleted,
                TimestampUtc = DateTime.UtcNow,
                SourcePath = (sender as FileSystemWatcher)?.Path ?? ""
            };
            var createEvt = new FileChangeEvent
            {
                FilePath = e.FullPath,
                ChangeType = FileChangeType.Created,
                TimestampUtc = DateTime.UtcNow,
                SourcePath = (sender as FileSystemWatcher)?.Path ?? ""
            };
            try { _onChange?.Invoke(deleteEvt); } catch { }
            try
            {
                if (!Directory.Exists(e.FullPath))
                    _onChange?.Invoke(createEvt);
            }
            catch { try { _onChange?.Invoke(createEvt); } catch { } }
        }

        private void OnWatcherError(object sender, ErrorEventArgs e)
        {
            if (_stopped) return;
            var error = new ChangeDetectorError
            {
                Message = "FileSystemWatcher internal buffer overflow or error.",
                Exception = e.GetException()
            };
            try { _onError?.Invoke(error); } catch { }
            _logger.Log(BackupLogLevel.Error, $"FSW: Watcher error: {error.Message}");
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
