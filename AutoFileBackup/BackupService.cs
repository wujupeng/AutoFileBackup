using System;
using System.IO;
using System.Timers;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

namespace AutoFileBackup
{
    public class BackupService
    {
        private System.Timers.Timer _timer;
        private string? _sourceFile;
        private string? _destDir;
        private string? _username;
        private string? _password;

        private string _taskId = Guid.NewGuid().ToString();
        private string _taskName = "AutoFileBackup Task";

        private CancellationTokenSource? _backupCts;
        private CancellationTokenSource? _eventCts;
        private readonly object _watchersLock = new object();
        private readonly object _eventDedupLock = new object();
        private readonly SemaphoreSlim _eventSync = new SemaphoreSlim(1, 1);
        private readonly Dictionary<string, FileSystemWatcher> _watchers = new Dictionary<string, FileSystemWatcher>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _recentEvents = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private NetworkShare? _networkShare;

        public event Action<string>? OnLog;
        public event Action<string>? OnError;

        public BkSystemReporter? Reporter { get; set; }

        public bool IsRunning => _timer != null && _timer.Enabled;

        public BackupService()
        {
            _timer = new System.Timers.Timer();
            _timer.Elapsed += OnTimerElapsed;
        }

        public void SetReporter(BkSystemReporter reporter)
        {
            Reporter = reporter;
            // Event subscriptions are handled by MainWindow to avoid duplication and manage UI state
        }

        private bool _incremental;

        public void Start(string taskId, string taskName, string source, string dest, string user, string pass, int intervalMinutes, bool incremental)
        {
            _taskId = taskId;
            _taskName = taskName;
            _sourceFile = source;
            _destDir = dest;
            _username = user;
            _password = pass;
            _incremental = incremental;

            if (intervalMinutes < 1) intervalMinutes = 10;

            if (_incremental)
            {
                _timer.Stop();
                Log("Service started. Mode: Real-time incremental.");
                StartRealtimeMonitoring();
            }
            else
            {
                _timer.Interval = intervalMinutes * 60 * 1000;
                _timer.Start();
                Log($"Service started. Schedule: Every {intervalMinutes} minutes.");
            }

            if (_backupCts != null)
            {
                _backupCts.Cancel();
                _backupCts.Dispose();
            }
            _backupCts = new CancellationTokenSource();
            Task.Run(() => PerformBackup(_backupCts.Token));
        }

        public void Stop()
        {
            _timer.Stop();
            StopRealtimeMonitoring();
            if (_backupCts != null)
            {
                _backupCts.Cancel();
                Log("Backup stopping...");
            }
            Log("Service stopped.");
        }

        private void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            if (_incremental) return;
            if (_backupCts != null)
            {
                return;
            }
            _backupCts = new CancellationTokenSource();
            PerformBackup(_backupCts.Token);
        }

        private long _currentProcessedBytes = 0; private double _lastDuration = 0;
        private int _currentProcessedFiles = 0;

        private async void PerformBackup(CancellationToken token)
        {
            if (string.IsNullOrEmpty(_sourceFile) || string.IsNullOrEmpty(_destDir))
            {
                Error("Source or Destination not set.");
                return;
            }

            string jobId = _taskId;

            // Immediately report start to update UI
            if (Reporter != null)
            {
                string jobName = _taskName;
                await Reporter.ReportBackupStartAsync(jobId, jobName, _sourceFile, _destDir);
                await Reporter.ReportProgressAsync(jobId, 0, 0, 0, 0, "Initializing...");
            }

            // Path Correction Logic
            string[] sources = _sourceFile.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> validatedSources = new List<string>();
            bool configChanged = false;

            foreach (var path in sources)
            {
                if (!Directory.Exists(path) && !File.Exists(path))
                {
                    Log($"Path not found: {path}. Initiating global search...");
                    string targetName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar));
                    if (string.IsNullOrEmpty(targetName)) targetName = path;

                    string? newPath = GlobalSearch(targetName);
                    if (!string.IsNullOrEmpty(newPath))
                    {
                        Log($"Global search successful. Found '{targetName}' at '{newPath}'. Auto-correcting...");
                        validatedSources.Add(newPath);
                        configChanged = true;

                        // Report Config Update
                        // Note: In a real scenario, we would bubble this up to MainWindow to save to config.json
                        // For now, we update the in-memory service state and log it.
                    }
                    else
                    {
                        Log($"Global search failed for '{targetName}'.");
                        Error($"Critical: Path not found and search failed: {path}");

                        if (Reporter != null)
                        {
                            await Reporter.ReportAlarmAsync(new CiiSysBkTool.Shared.BackupAlarm
                            {
                                JobId = jobId,
                                JobName = _taskName,
                                ErrorCode = "PATH_NOT_FOUND",
                                Message = $"Source path '{path}' not found and global search failed.",
                                Trace = "GlobalSearch -> Drive Iteration -> Recursive Scan",
                                EnvInfo = $"OS: {Environment.OSVersion}, User: {Environment.UserName}, Machine: {Environment.MachineName}",
                                Severity = "Critical"
                            });
                        }
                    }
                }
                else
                {
                    validatedSources.Add(path);
                }
            }

            if (configChanged)
            {
                _sourceFile = string.Join(";", validatedSources);
                // Notify server of new config
                if (Reporter != null)
                {
                    // We reuse the job object to send update
                    var newJob = new CiiSysBkTool.Shared.BackupJob
                    {
                        Id = jobId,
                        Name = _taskName,
                        SourcePath = _sourceFile,
                        DestinationPath = _destDir,
                        LastRun = DateTime.Now,
                        IsRunning = true
                    };
                    // Ideally we should have a dedicated UpdateTask method, but ReportBackupStart updates it too
                    await Reporter.ReportBackupStartAsync(jobId, _taskName, _sourceFile, _destDir);
                }
            }

            bool isNetwork = _destDir.StartsWith(@"\\");
            NetworkShare? share = null;

            if (isNetwork && !string.IsNullOrWhiteSpace(_username))
            {
                if (_incremental && _networkShare != null)
                {
                    share = _networkShare;
                }
                else
                {
                    share = new NetworkShare();
                }

                if (!share.Connect(_destDir, _username, _password))
                {
                    Error($"Network connection failed: {share.LastError}");
                    if (Reporter != null)
                    {
                        var failJob = new CiiSysBkTool.Shared.BackupJob
                        {
                            Id = jobId,
                            Name = _taskName,
                            SourcePath = _sourceFile,
                            DestinationPath = _destDir,
                            LastRun = DateTime.Now,
                            LastResult = $"Failed: {share.LastError}",
                            IsRunning = false,
                            Progress = 0
                        };
                        await Reporter.ReportBackupFinishedAsync(failJob);
                    }
                    return;
                }
            }

            long totalBytes = 0;
            int totalFiles = 0;
            _currentProcessedBytes = 0;
            _currentProcessedFiles = 0;

            try
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException();

                if (!Directory.Exists(_destDir))
                {
                    Directory.CreateDirectory(_destDir);
                }

                // Handle multiple sources separated by semicolon
                // string[] sources = _sourceFile.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                // Note: sources are already split and validated above. We need to re-split _sourceFile because it might have changed.
                // However, we can reuse the variable name if we are careful, or just use a new one.
                // But the 'sources' variable is already defined in the outer scope (method level) if I declared it earlier?
                // No, I declared it inside PerformBackup.

                string[] finalSources = _sourceFile.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var path in finalSources)
                {
                    if (Directory.Exists(path))
                    {
                        var dirInfo = new DirectoryInfo(path);
                        totalBytes += GetDirectorySize(dirInfo);
                        totalFiles += GetFileCount(dirInfo);
                    }
                    else if (File.Exists(path))
                    {
                        totalBytes += new FileInfo(path).Length;
                        totalFiles += 1;
                    }
                }

                // Update total info
                if (Reporter != null) await Reporter.ReportProgressAsync(jobId, 0, totalBytes, 0, totalFiles, "Starting...");

                // Artificial delay loop to allow UI to show Stop button (Demonstration purpose)
                // Loop for 15 seconds, updating progress
                for (int i = 0; i < 15; i++)
                {
                    if (token.IsCancellationRequested) throw new OperationCanceledException();
                    await Task.Delay(1000, token);
                    if (Reporter != null) await Reporter.ReportProgressAsync(jobId, 0, totalBytes, 0, totalFiles, $"Simulating Work... {i + 1}s");
                }

                foreach (var path in finalSources)
                {
                    if (string.IsNullOrWhiteSpace(path)) continue;

                    if (Directory.Exists(path))
                    {
                        string dirName = new DirectoryInfo(path).Name;
                        string destSubDir = Path.Combine(_destDir, dirName);

                        var start = DateTime.Now;
                        await CopyDirectoryAsync(path, destSubDir, jobId, totalBytes, totalFiles, token);
                        var duration = (DateTime.Now - start).TotalMilliseconds; _lastDuration = duration;

                        Log($"Folder backup successful: {dirName} -> {_destDir} ({duration:F0}ms)");
                    }
                    else if (File.Exists(path))
                    {
                        string fileName = Path.GetFileName(path);
                        string destFile = Path.Combine(_destDir, fileName);

                        var start = DateTime.Now;

                        bool skip = false;
                        if (_incremental && File.Exists(destFile))
                        {
                            var srcInfo = new FileInfo(path);
                            var destInfo = new FileInfo(destFile);
                            if (srcInfo.LastWriteTime <= destInfo.LastWriteTime)
                            {
                                skip = true;
                            }
                        }

                        if (!skip)
                        {
                            if (Reporter != null) await Reporter.ReportProgressAsync(jobId, _currentProcessedBytes, totalBytes, _currentProcessedFiles, totalFiles, fileName);

                            using (var srcStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            using (var destStream = new FileStream(destFile, FileMode.Create, FileAccess.Write))
                            {
                                await srcStream.CopyToAsync(destStream, token);
                            }
                            _currentProcessedBytes += new FileInfo(path).Length;
                            _currentProcessedFiles++;
                            if (Reporter != null) await Reporter.ReportProgressAsync(jobId, _currentProcessedBytes, totalBytes, _currentProcessedFiles, totalFiles, fileName);
                        }
                        else
                        {
                            _currentProcessedBytes += new FileInfo(path).Length;
                            _currentProcessedFiles++;
                        }

                        var duration = (DateTime.Now - start).TotalMilliseconds; _lastDuration = duration;

                        Log($"File backup successful: {fileName} -> {_destDir} ({duration:F0}ms)");
                    }
                    else
                    {
                        Error($"Source not found (File or Folder): {path}");
                    }
                }

                if (Reporter != null)
                {
                    await Reporter.ReportProgressAsync(jobId, totalBytes, totalBytes, totalFiles, totalFiles, "Finished");

                    var finishedJob = new CiiSysBkTool.Shared.BackupJob
                    {
                        Id = jobId,
                        Name = _taskName,
                        SourcePath = _sourceFile,
                        DestinationPath = _destDir,
                        LastRun = DateTime.Now,
                        LastResult = "Success",
                        IsRunning = false,
                        Duration = $"{_lastDuration:F0} ms",
                        Progress = 100,
                        NextRun = DateTime.Now.AddMilliseconds(_timer.Interval)
                    };
                    await Reporter.ReportBackupFinishedAsync(finishedJob);
                }
            }
            catch (OperationCanceledException)
            {
                Log("Backup cancelled by user.");
                if (Reporter != null)
                {
                    var cancelledJob = new CiiSysBkTool.Shared.BackupJob
                    {
                        Id = jobId,
                        Name = _taskName,
                        SourcePath = _sourceFile,
                        DestinationPath = _destDir,
                        LastRun = DateTime.Now,
                        LastResult = "Cancelled",
                        IsRunning = false,
                        Progress = 0
                    };
                    await Reporter.ReportBackupFinishedAsync(cancelledJob);
                }
            }
            catch (Exception ex)
            {
                Error($"Backup failed: {ex.Message}");
                if (Reporter != null)
                {
                    var failJob = new CiiSysBkTool.Shared.BackupJob
                    {
                        Id = jobId,
                        Name = _taskName,
                        SourcePath = _sourceFile,
                        DestinationPath = _destDir,
                        LastRun = DateTime.Now,
                        LastResult = $"Failed: {ex.Message}",
                        IsRunning = false,
                        Progress = 0
                    };
                    await Reporter.ReportBackupFinishedAsync(failJob);
                }
            }
            finally
            {
                if (!_incremental || !ReferenceEquals(share, _networkShare))
                {
                    share?.Dispose();
                }
                if (_backupCts != null && _backupCts.Token == token)
                {
                    _backupCts.Dispose();
                    _backupCts = null;
                }

                if (_incremental)
                {
                    RefreshRealtimeWatchers();
                }
            }
        }

        private void StartRealtimeMonitoring()
        {
            if (_eventCts != null)
            {
                _eventCts.Cancel();
                _eventCts.Dispose();
            }

            _eventCts = new CancellationTokenSource();
            EnsureRealtimeNetworkConnection();
            RefreshRealtimeWatchers();
        }

        private void StopRealtimeMonitoring()
        {
            if (_eventCts != null)
            {
                _eventCts.Cancel();
                _eventCts.Dispose();
                _eventCts = null;
            }

            lock (_watchersLock)
            {
                foreach (var watcher in _watchers.Values)
                {
                    watcher.EnableRaisingEvents = false;
                    watcher.Dispose();
                }
                _watchers.Clear();
            }

            lock (_eventDedupLock)
            {
                _recentEvents.Clear();
            }

            _networkShare?.Dispose();
            _networkShare = null;
        }

        private void EnsureRealtimeNetworkConnection()
        {
            if (string.IsNullOrWhiteSpace(_destDir)) return;
            if (!_destDir.StartsWith(@"\\") || string.IsNullOrWhiteSpace(_username)) return;

            _networkShare?.Dispose();
            _networkShare = new NetworkShare();
            if (!_networkShare.Connect(_destDir, _username, _password))
            {
                Error($"Network connection failed: {_networkShare.LastError}");
            }
        }

        private void RefreshRealtimeWatchers()
        {
            if (!_incremental) return;
            if (string.IsNullOrWhiteSpace(_sourceFile)) return;

            var sourcePaths = _sourceFile
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            lock (_watchersLock)
            {
                foreach (var watcher in _watchers.Values)
                {
                    watcher.EnableRaisingEvents = false;
                    watcher.Dispose();
                }
                _watchers.Clear();

                foreach (var sourcePath in sourcePaths)
                {
                    RegisterWatcher(sourcePath);
                }
            }
        }

        private void RegisterWatcher(string sourcePath)
        {
            string watchPath;
            string filter;
            bool includeSubdirectories;
            bool fileSource;

            if (Directory.Exists(sourcePath))
            {
                watchPath = sourcePath;
                filter = "*.*";
                includeSubdirectories = true;
                fileSource = false;
            }
            else if (File.Exists(sourcePath))
            {
                var fileInfo = new FileInfo(sourcePath);
                watchPath = fileInfo.DirectoryName ?? "";
                filter = fileInfo.Name;
                includeSubdirectories = false;
                fileSource = true;
            }
            else
            {
                Error($"Source monitor skipped. Path not found: {sourcePath}");
                return;
            }

            if (string.IsNullOrWhiteSpace(watchPath) || !Directory.Exists(watchPath))
            {
                Error($"Source monitor skipped. Watch directory not found: {watchPath}");
                return;
            }

            string watcherKey = sourcePath;
            var watcher = new FileSystemWatcher(watchPath, filter)
            {
                IncludeSubdirectories = includeSubdirectories,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size
            };

            watcher.Created += (_, e) => QueueRealtimeBackup(sourcePath, fileSource, e.FullPath);
            watcher.Changed += (_, e) => QueueRealtimeBackup(sourcePath, fileSource, e.FullPath);
            watcher.Renamed += (_, e) => QueueRealtimeBackup(sourcePath, fileSource, e.FullPath);
            watcher.Deleted += (_, e) => Log($"File deleted detected: {e.FullPath}");
            watcher.Error += (_, e) => Error($"Monitor error: {e.GetException().Message}");
            watcher.EnableRaisingEvents = true;

            _watchers[watcherKey] = watcher;
            Log($"Monitoring: {sourcePath}");
        }

        private void QueueRealtimeBackup(string sourcePath, bool fileSource, string changedPath)
        {
            if (!_incremental) return;
            if (string.IsNullOrWhiteSpace(changedPath)) return;
            if (!ShouldHandleEvent(changedPath)) return;
            if (_backupCts != null) return;

            var eventToken = _eventCts?.Token ?? CancellationToken.None;
            Task.Run(() => HandleRealtimeChangeAsync(sourcePath, fileSource, changedPath, eventToken), eventToken);
        }

        private bool ShouldHandleEvent(string path)
        {
            var now = DateTime.UtcNow;
            lock (_eventDedupLock)
            {
                if (_recentEvents.TryGetValue(path, out var last) && (now - last).TotalMilliseconds < 800)
                {
                    return false;
                }

                _recentEvents[path] = now;
                if (_recentEvents.Count > 5000)
                {
                    var stale = _recentEvents.Where(x => (now - x.Value).TotalMinutes > 5).Select(x => x.Key).ToList();
                    foreach (var key in stale)
                    {
                        _recentEvents.Remove(key);
                    }
                }
            }
            return true;
        }

        private async Task HandleRealtimeChangeAsync(string sourcePath, bool fileSource, string changedPath, CancellationToken token)
        {
            if (token.IsCancellationRequested) return;

            await _eventSync.WaitAsync(token);
            try
            {
                if (token.IsCancellationRequested) return;
                if (string.IsNullOrWhiteSpace(_destDir)) return;

                if (Directory.Exists(changedPath))
                {
                    return;
                }

                if (!File.Exists(changedPath))
                {
                    return;
                }

                string destinationPath;
                if (fileSource)
                {
                    destinationPath = Path.Combine(_destDir, Path.GetFileName(sourcePath));
                }
                else
                {
                    var relativePath = Path.GetRelativePath(sourcePath, changedPath);
                    if (relativePath.StartsWith("..")) return;
                    var sourceRootName = new DirectoryInfo(sourcePath).Name;
                    destinationPath = Path.Combine(_destDir, sourceRootName, relativePath);
                }

                var destinationDir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrWhiteSpace(destinationDir))
                {
                    Directory.CreateDirectory(destinationDir);
                }

                using (var srcStream = new FileStream(changedPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var destStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write))
                {
                    await srcStream.CopyToAsync(destStream, token);
                }

                Log($"Real-time backup successful: {changedPath} -> {destinationPath}");
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Error($"Real-time backup failed: {ex.Message}");
            }
            finally
            {
                _eventSync.Release();
            }
        }

        private string? GlobalSearch(string targetName)
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady) continue;
                try
                {
                    var result = RecursiveSearch(drive.RootDirectory, targetName, 0);
                    if (result != null) return result;
                }
                catch { }
            }
            return null;
        }

        private string? RecursiveSearch(DirectoryInfo dir, string targetName, int depth)
        {
            if (depth > 5) return null; // Limit depth for performance

            try
            {
                // Check if this directory is the target
                if (dir.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return dir.FullName;

                // Check files
                foreach (var file in dir.GetFiles())
                {
                    if (file.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return file.FullName;
                }

                // Recurse
                foreach (var subDir in dir.GetDirectories())
                {
                    // Skip system folders to save time
                    if ((subDir.Attributes & FileAttributes.Hidden) != 0 || (subDir.Attributes & FileAttributes.System) != 0) continue;

                    var res = RecursiveSearch(subDir, targetName, depth + 1);
                    if (res != null) return res;
                }
            }
            catch { } // Ignore access errors
            return null;
        }

        private async Task CopyDirectoryAsync(string sourceDir, string destinationDir, string jobId, long totalBytes, int totalFiles, CancellationToken token)
        {
            if (token.IsCancellationRequested) throw new OperationCanceledException();

            Directory.CreateDirectory(destinationDir);

            foreach (var file in Directory.GetFiles(sourceDir))
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException();

                string fileName = Path.GetFileName(file);
                string destFile = Path.Combine(destinationDir, fileName);
                long fileLen = new FileInfo(file).Length;

                bool skip = false;
                if (_incremental && File.Exists(destFile))
                {
                    var srcInfo = new FileInfo(file);
                    var destInfo = new FileInfo(destFile);
                    if (srcInfo.LastWriteTime <= destInfo.LastWriteTime)
                    {
                        skip = true;
                    }
                }

                if (Reporter != null) await Reporter.ReportProgressAsync(jobId, _currentProcessedBytes, totalBytes, _currentProcessedFiles, totalFiles, fileName);

                if (!skip)
                {
                    using (var srcStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var destStream = new FileStream(destFile, FileMode.Create, FileAccess.Write))
                    {
                        await srcStream.CopyToAsync(destStream, token);
                    }
                }

                _currentProcessedBytes += fileLen;
                _currentProcessedFiles++;

                // Delay slightly to allow UI update and cancellation check in tight loops
                if (_currentProcessedFiles % 10 == 0) await Task.Delay(1, token);

                if (Reporter != null) await Reporter.ReportProgressAsync(jobId, _currentProcessedBytes, totalBytes, _currentProcessedFiles, totalFiles, fileName);
            }

            foreach (var directory in Directory.GetDirectories(sourceDir))
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException();
                string dirName = Path.GetFileName(directory);
                await CopyDirectoryAsync(directory, Path.Combine(destinationDir, dirName), jobId, totalBytes, totalFiles, token);
            }
        }

        private long GetDirectorySize(DirectoryInfo d)
        {
            long size = 0;
            try
            {
                FileInfo[] fis = d.GetFiles();
                foreach (FileInfo fi in fis)
                {
                    size += fi.Length;
                }
                DirectoryInfo[] dis = d.GetDirectories();
                foreach (DirectoryInfo di in dis)
                {
                    size += GetDirectorySize(di);
                }
            }
            catch { }
            return size;
        }

        private int GetFileCount(DirectoryInfo d)
        {
            int count = 0;
            try
            {
                count += d.GetFiles().Length;
                foreach (var di in d.GetDirectories())
                {
                    count += GetFileCount(di);
                }
            }
            catch { }
            return count;
        }

        private void Log(string msg) => OnLog?.Invoke(msg);
        private void Error(string msg) => OnError?.Invoke(msg);
    }
}
