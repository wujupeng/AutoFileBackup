using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;

namespace AutoFileBackup
{
    /// <summary>
    /// Task definition for scheduled backup jobs.
    /// </summary>
    public sealed class BackupTaskDefinition
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "Backup Task";
        public string SourcePath { get; set; } = "";
        public string TargetPath { get; set; } = "";
        public BackupMode Mode { get; set; } = BackupMode.Incremental;
        public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
        public int IntervalMinutes { get; set; } = 10;
        public bool Enabled { get; set; } = true;
    }

    /// <summary>
    /// Executes a backup task definition.
    /// </summary>
    public interface IBackupTaskExecutor
    {
        Task<BackupReport> ExecuteAsync(BackupTaskDefinition task, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Backup task executor based on BackupEngine.
    /// </summary>
    public sealed class BackupEngineTaskExecutor : IBackupTaskExecutor
    {
        private readonly BackupEngine _engine;

        /// <summary>
        /// Create executor with provided logger.
        /// </summary>
        public BackupEngineTaskExecutor(IBackupLogger logger)
        {
            _engine = new BackupEngine(logger);
        }

        /// <summary>
        /// Execute one backup task.
        /// </summary>
        public Task<BackupReport> ExecuteAsync(BackupTaskDefinition task, CancellationToken cancellationToken)
        {
            var options = new BackupEngineOptions
            {
                SourcePath = task.SourcePath,
                TargetPath = task.TargetPath,
                Mode = task.Mode,
                CompareMode = task.CompareMode
            };
            return _engine.RunAsync(options, cancellationToken);
        }
    }

    /// <summary>
    /// Scheduler for periodic backup tasks.
    /// </summary>
    public sealed class BackupTaskScheduler : IDisposable
    {
        private readonly IBackupTaskExecutor _executor;
        private readonly Dictionary<string, System.Threading.Timer> _timers = new();
        private readonly Dictionary<string, SemaphoreSlim> _locks = new();
        private readonly object _gate = new();

        public event Action<BackupTaskDefinition>? TaskStarted;
        public event Action<BackupTaskDefinition, BackupReport>? TaskCompleted;
        public event Action<BackupTaskDefinition, Exception>? TaskFailed;

        /// <summary>
        /// Create scheduler with task executor.
        /// </summary>
        public BackupTaskScheduler(IBackupTaskExecutor executor)
        {
            _executor = executor;
        }

        /// <summary>
        /// Register or update a scheduled task.
        /// </summary>
        public void AddOrUpdateTask(BackupTaskDefinition task)
        {
            if (!task.Enabled) return;

            lock (_gate)
            {
                if (_timers.TryGetValue(task.Id, out var existing))
                {
                    existing.Change(TimeSpan.Zero, TimeSpan.FromMinutes(task.IntervalMinutes));
                }
                else
                {
                    var timer = new System.Threading.Timer(async _ => await ExecuteTaskAsync(task), null, TimeSpan.Zero, TimeSpan.FromMinutes(task.IntervalMinutes));
                    _timers[task.Id] = timer;
                    _locks[task.Id] = new SemaphoreSlim(1, 1);
                }
            }
        }

        /// <summary>
        /// Remove an existing task and stop scheduling.
        /// </summary>
        public void RemoveTask(string taskId)
        {
            lock (_gate)
            {
                if (_timers.TryGetValue(taskId, out var timer))
                {
                    timer.Dispose();
                    _timers.Remove(taskId);
                }
                if (_locks.TryGetValue(taskId, out var taskLock))
                {
                    taskLock.Dispose();
                    _locks.Remove(taskId);
                }
            }
        }

        /// <summary>
        /// Execute a task immediately without scheduling.
        /// </summary>
        public async Task RunOnceAsync(BackupTaskDefinition task, CancellationToken cancellationToken)
        {
            await ExecuteTaskAsync(task, cancellationToken);
        }

        /// <summary>
        /// Execute a task with per-task lock to avoid overlap.
        /// </summary>
        private async Task ExecuteTaskAsync(BackupTaskDefinition task, CancellationToken cancellationToken = default)
        {
            if (!task.Enabled) return;

            SemaphoreSlim? taskLock;
            lock (_gate)
            {
                if (!_locks.TryGetValue(task.Id, out taskLock))
                {
                    taskLock = new SemaphoreSlim(1, 1);
                    _locks[task.Id] = taskLock;
                }
            }

            if (!await taskLock!.WaitAsync(0, cancellationToken))
            {
                return;
            }

            try
            {
                TaskStarted?.Invoke(task);
                var report = await _executor.ExecuteAsync(task, cancellationToken);
                TaskCompleted?.Invoke(task, report);
            }
            catch (Exception ex)
            {
                TaskFailed?.Invoke(task, ex);
            }
            finally
            {
                taskLock.Release();
            }
        }

        /// <summary>
        /// Dispose timers and locks.
        /// </summary>
        public void Dispose()
        {
            lock (_gate)
            {
                foreach (var timer in _timers.Values)
                {
                    timer.Dispose();
                }
                foreach (var taskLock in _locks.Values)
                {
                    taskLock.Dispose();
                }
                _timers.Clear();
                _locks.Clear();
            }
        }
    }
}
