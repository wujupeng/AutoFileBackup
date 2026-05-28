using System;
using System.IO;
using System.Timers;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using AutoFileSystem.Shared;
using AutoFileSystem.Shared.Backup;

namespace AutoFileBackup
{
    public class BackupService
    {
        private System.Timers.Timer _timer;
        private string? _sourceFile;
        private string? _destDir;
        private string? _username;
        private string? _password;
        private string? _srcUsername;
        private string? _srcPassword;
        private bool _ecoMode;

        private string _taskId = Guid.NewGuid().ToString();
        private string _taskName = "AutoFileBackup Task";

        private CancellationTokenSource? _backupCts;
        private CancellationTokenSource? _eventDrivenCts;
        private NetworkShare? _networkShare;

        public event Action<string>? OnLog;
        public event Action<string>? OnError;

        public BkSystemReporter? Reporter { get; set; }

        public bool IsRunning => _timer != null && _timer.Enabled || _eventDrivenCts != null;

        public BackupService()
        {
            _timer = new System.Timers.Timer();
            _timer.Elapsed += OnTimerElapsed;
        }

        public void SetReporter(BkSystemReporter reporter)
        {
            Reporter = reporter;
        }

        private bool _incremental;
        public void Start(string taskId, string taskName, string source, string dest, string user, string pass, int intervalMinutes, bool incremental, string srcUser = "", string srcPass = "", bool ecoMode = false)
        {
            _taskId = taskId;
            _taskName = taskName;
            _sourceFile = source;
            _destDir = dest;
            _username = user;
            _password = pass;
            _srcUsername = srcUser;
            _srcPassword = srcPass;
            _incremental = incremental;
            _ecoMode = ecoMode;

            if (intervalMinutes < 1) intervalMinutes = 10;

            Log($"Start() called: source='{source}', dest='{dest}', incremental={incremental}");
            Log($"AutoFileBackup v2.3.3 - BackupEngine Incremental Lifecycle Hardened");

            StopEventDrivenBackup();

            if (_incremental)
            {
                _timer.Stop();
                Log("Service started. Mode: Real-time incremental (v2.3 event-driven).");
                if (!EnsureNetworkConnection())
                {
                    Error("Network connection failed. Backup not started. Please check network paths and credentials.");
                    return;
                }
                StartEventDrivenBackup();
            }
            else
            {
                _timer.Interval = intervalMinutes * 60 * 1000;
                _timer.Start();
                Log($"Service started. Schedule: Every {intervalMinutes} minutes (v2.3 concurrent).");

                if (!EnsureNetworkConnection())
                {
                    Error("Network connection failed. Backup not started. Please check network paths and credentials.");
                    return;
                }

                if (_backupCts != null)
                {
                    _backupCts.Cancel();
                    _backupCts.Dispose();
                }
                _backupCts = new CancellationTokenSource();
                Task.Run(() => PerformBackup(_backupCts.Token));
            }
        }

        public void Stop()
        {
            _timer.Stop();
            StopEventDrivenBackup();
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
            if (_backupCts != null) return;
            _backupCts = new CancellationTokenSource();
            PerformBackup(_backupCts.Token);
        }

        private long _currentProcessedBytes = 0;
        private double _lastDuration = 0;
        private int _currentProcessedFiles = 0;

        private void StartEventDrivenBackup()
        {
            Log("StartEventDrivenBackup() entered.");
            Log($"  _sourceFile='{_sourceFile}', _destDir='{_destDir}'");

            if (string.IsNullOrEmpty(_sourceFile) || string.IsNullOrEmpty(_destDir))
            {
                Error("StartEventDrivenBackup: Source or Dest is empty.");
                return;
            }

            _eventDrivenCts = new CancellationTokenSource();
            var ct = _eventDrivenCts.Token;

            var sources = _sourceFile.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            Log($"  Split sources: count={sources.Length}");

            if (sources.Length == 0)
            {
                Error("StartEventDrivenBackup: No sources after split.");
                return;
            }

            Log($"Starting event-driven backup for {sources.Length} source(s)...");

            // Capture variables for lambda
            var capturedSources = sources.Select(s => s.Trim()).Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
            var capturedSourceFile = _sourceFile;
            var capturedDestDir = _destDir;
            var capturedTaskId = _taskId;
            var capturedTaskName = _taskName;
            var capturedReporter = Reporter;
            var capturedEcoMode = _ecoMode;

            Task.Run(async () =>
            {
                try
                {
                    Log($"ED: Entered Task.Run, sources=[{string.Join(",", capturedSources)}]");

                    var jobId = capturedTaskId;

                    if (capturedReporter != null)
                    {
                        try
                        {
                            await capturedReporter.ReportBackupStartAsync(jobId, capturedTaskName, capturedSourceFile, capturedDestDir);
                            await capturedReporter.ReportProgressAsync(jobId, 0, 0, 0, 0, "Initializing v2.3 event-driven...");
                        }
                        catch (Exception ex)
                        {
                            Log($"ED: Reporter failed (non-fatal): {ex.Message}");
                        }
                    }

                    var sourceTasks = new List<Task>();

                    foreach (var src in capturedSources)
                    {
                        if (ct.IsCancellationRequested) break;

                        var currentSrc = src;
                        Log($"ED: Checking source: {currentSrc}");
                        bool srcIsDir = Directory.Exists(currentSrc);
                        bool srcIsFile = File.Exists(currentSrc);
                        Log($"ED: Directory.Exists={srcIsDir}, File.Exists={srcIsFile}");

                        if (!srcIsDir && !srcIsFile)
                        {
                            Error($"ED: Source not accessible: {currentSrc}");
                            continue;
                        }

                        string destRoot;
                        if (srcIsDir)
                        {
                            var dirName = new DirectoryInfo(currentSrc).Name;
                            destRoot = Path.Combine(capturedDestDir, dirName);
                        }
                        else
                        {
                            destRoot = capturedDestDir;
                        }

                        Log($"ED: {currentSrc} -> {destRoot}");

                        var options = new BackupEngineOptions
                        {
                            SourcePath = currentSrc,
                            TargetPath = destRoot,
                            Mode = BackupMode.Incremental,
                            CompareMode = CompareMode.Auto,
                            EnableHashWhenUncertain = true
                        };

                        if (capturedEcoMode)
                        {
                            options.MaxConcurrency = 1;
                            options.FullScanIntervalMinutes = 5;
                            options.AsyncCopyBufferSize = 256 * 1024;
                            options.EventQueueCapacity = 1000;
                            options.DebounceWindowMs = 5000;
                            Log($"ED: Eco Mode ON for {currentSrc}");
                        }

                        var engineLogger = new ServiceLogger(this);
                        var engine = new BackupEngine(engineLogger);

                        engine.SetProgressCallback((completed, failed, bytes) =>
                        {
                            if (capturedReporter != null)
                            {
                                _ = Task.Run(async () =>
                                {
                                    try
                                    {
                                        await capturedReporter.ReportProgressAsync(jobId, bytes, 0, completed, completed + failed + 50, $"Copied {completed} files, {bytes / 1024.0 / 1024.0:F1} MB");
                                    }
                                    catch { }
                                });
                            }
                            if (completed % 10 == 0 || completed < 10)
                            {
                                Log($"ED [{currentSrc}]: Progress - {completed} copied, {failed} failed, {bytes / 1024.0 / 1024.0:F1} MB");
                            }
                        });

                        Log($"ED: Starting event-driven loop for {currentSrc} (concurrent with other sources)");
                        sourceTasks.Add(Task.Run(async () =>
                        {
                            try
                            {
                                await engine.RunEventDrivenAsync(options, ct);
                                Log($"ED: RunEventDrivenAsync returned for {currentSrc}");
                            }
                            catch (OperationCanceledException)
                            {
                                Log($"ED: Cancelled for {currentSrc}");
                            }
                            catch (Exception ex)
                            {
                                Error($"ED: Error for {currentSrc}: {ex.Message}");
                            }
                        }, ct));
                    }

                    if (sourceTasks.Count > 0)
                    {
                        Log($"ED: {sourceTasks.Count} source(s) running concurrently. Waiting for cancellation...");
                        try
                        {
                            await Task.WhenAll(sourceTasks);
                        }
                        catch (OperationCanceledException) { }
                    }
                }
                catch (OperationCanceledException)
                {
                    Log("ED: Cancelled.");
                }
                catch (Exception ex)
                {
                    Error($"ED: Fatal error: {ex.Message}\n{ex.StackTrace}");
                }
            }, ct);

            Log("Event-driven backup started (v2.3).");
        }

        private void StopEventDrivenBackup()
        {
            if (_eventDrivenCts != null)
            {
                _eventDrivenCts.Cancel();
                _eventDrivenCts.Dispose();
                _eventDrivenCts = null;
            }
            _networkShare?.Dispose();
            _networkShare = null;
        }

        private bool EnsureNetworkConnection()
        {
            var srcUser = string.IsNullOrWhiteSpace(_srcUsername) ? _username : _srcUsername;
            var srcPass = string.IsNullOrWhiteSpace(_srcUsername) ? _password : _srcPassword;
            bool allSuccess = true;

            if (!string.IsNullOrWhiteSpace(_sourceFile))
            {
                foreach (var src in _sourceFile.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var s = src.Trim();
                    if (!s.StartsWith(@"\\")) continue;

                    Log($"Connecting source share: {s} (user={srcUser})");
                    if (!PreCheckNetworkShare(s)) { allSuccess = false; continue; }
                    var share = new NetworkShare();
                    if (share.Connect(s, srcUser, srcPass))
                    {
                        Log($"Source share connected: {s}");
                    }
                    else
                    {
                        Error($"Source share connection failed for {s}: {share.LastError}");
                        allSuccess = false;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(_destDir) && _destDir.StartsWith(@"\\"))
            {
                Log($"Connecting dest share: {_destDir} (user={_username})");
                if (!PreCheckNetworkShare(_destDir)) { allSuccess = false; }
                else
                {
                    _networkShare?.Dispose();
                    _networkShare = new NetworkShare();
                    if (_networkShare.Connect(_destDir, _username, _password))
                    {
                        Log($"Dest share connected: {_destDir}");
                    }
                    else
                    {
                        Error($"Dest share connection failed: {_networkShare.LastError}");
                        allSuccess = false;
                    }
                }
            }

            return allSuccess;
        }

        private bool PreCheckNetworkShare(string uncPath)
        {
            var parts = uncPath.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 1) return true;
            var host = parts[0];

            try
            {
                using var ping = new System.Net.NetworkInformation.Ping();
                var reachable = ping.Send(host, 3000).Status;
                if (reachable != System.Net.NetworkInformation.IPStatus.Success)
                {
                    Error($"Host {host} is NOT reachable (ping: {reachable}). Please check network connectivity.");
                    return false;
                }
                Log($"Host {host} is reachable (ping OK).");
            }
            catch (Exception ex)
            {
                Error($"Cannot ping host {host}: {ex.Message}. Please check if the host exists and is reachable.");
                return false;
            }

            return true;
        }

        private async void PerformBackup(CancellationToken token)
        {
            if (string.IsNullOrEmpty(_sourceFile) || string.IsNullOrEmpty(_destDir))
            {
                Error("Source or Destination not set.");
                return;
            }

            string jobId = _taskId;

            if (Reporter != null)
            {
                await Reporter.ReportBackupStartAsync(jobId, _taskName, _sourceFile, _destDir);
                await Reporter.ReportProgressAsync(jobId, 0, 0, 0, 0, "Initializing v2.3...");
            }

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
                    }
                    else
                    {
                        Log($"Global search failed for '{targetName}'.");
                        Error($"Critical: Path not found and search failed: {path}");

                        if (Reporter != null)
                        {
                            await Reporter.ReportAlarmAsync(new BackupAlarm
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
                if (Reporter != null)
                {
                    await Reporter.ReportBackupStartAsync(jobId, _taskName, _sourceFile, _destDir);
                }
            }

            bool isNetwork = _destDir.StartsWith(@"\\");
            NetworkShare? share = null;

            if (isNetwork && !string.IsNullOrWhiteSpace(_username))
            {
                share = new NetworkShare();
                if (!share.Connect(_destDir, _username, _password))
                {
                    Error($"Network connection failed: {share.LastError}");
                    if (Reporter != null)
                    {
                        var failJob = new BackupJob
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

            _currentProcessedBytes = 0;
            _currentProcessedFiles = 0;

            try
            {
                if (token.IsCancellationRequested) throw new OperationCanceledException();

                if (!Directory.Exists(_destDir))
                {
                    Directory.CreateDirectory(_destDir);
                }

                string[] finalSources = _sourceFile.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

                var backupEngine = new BackupEngine(new ServiceLogger(this));
                var totalSw = System.Diagnostics.Stopwatch.StartNew();

                foreach (var path in finalSources)
                {
                    if (string.IsNullOrWhiteSpace(path)) continue;

                    string sourceRoot, destRoot;
                    if (Directory.Exists(path))
                    {
                        sourceRoot = path;
                        var dirName = new DirectoryInfo(path).Name;
                        destRoot = Path.Combine(_destDir, dirName);
                    }
                    else if (File.Exists(path))
                    {
                        sourceRoot = path;
                        destRoot = _destDir;
                    }
                    else
                    {
                        Error($"Source not found: {path}");
                        continue;
                    }

                    if (Reporter != null)
                        await Reporter.ReportProgressAsync(jobId, 0, 0, 0, 0, $"Backing up {path}...");

                    var options = new BackupEngineOptions
                    {
                        SourcePath = sourceRoot,
                        TargetPath = destRoot,
                        Mode = _incremental ? BackupMode.Incremental : BackupMode.Full,
                        CompareMode = CompareMode.Auto,
                        EnableHashWhenUncertain = true
                    };

                    var report = await backupEngine.RunAsyncV2(options, token);

                    _currentProcessedFiles += report.Summary.Total;
                    _currentProcessedBytes += report.Summary.Copied;

                    var duration = totalSw.Elapsed.TotalMilliseconds;
                    _lastDuration = duration;

                    Log($"Backup v2.3: {path} -> {destRoot} | Total={report.Summary.Total} New={report.Summary.NewCount} Updated={report.Summary.UpdatedCount} Skipped={report.Summary.Skipped} Failed={report.Summary.Failed} Time={report.Summary.TotalSeconds:F2}s" +
                        (report.Breakdown != null ? $" [Scan={report.Breakdown.ScanSeconds:F2}s Compare={report.Breakdown.CompareSeconds:F2}s Copy={report.Breakdown.CopySeconds:F2}s]" : ""));

                    if (Reporter != null)
                        await Reporter.ReportProgressAsync(jobId, _currentProcessedBytes, _currentProcessedBytes, _currentProcessedFiles, _currentProcessedFiles, "Finished");
                }

                totalSw.Stop();
                _lastDuration = totalSw.Elapsed.TotalMilliseconds;

                if (Reporter != null)
                {
                    var finishedJob = new BackupJob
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
                    var cancelledJob = new BackupJob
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
                    var failJob = new BackupJob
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
                share?.Dispose();
                if (_backupCts != null && _backupCts.Token == token)
                {
                    _backupCts.Dispose();
                    _backupCts = null;
                }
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
            if (depth > 5) return null;

            try
            {
                if (dir.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return dir.FullName;

                foreach (var file in dir.GetFiles())
                {
                    if (file.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return file.FullName;
                }

                foreach (var subDir in dir.GetDirectories())
                {
                    if ((subDir.Attributes & FileAttributes.Hidden) != 0 || (subDir.Attributes & FileAttributes.System) != 0) continue;

                    var res = RecursiveSearch(subDir, targetName, depth + 1);
                    if (res != null) return res;
                }
            }
            catch { }
            return null;
        }

        private void Log(string msg)
        {
            WriteDebugLog(msg);
            OnLog?.Invoke(msg);
        }
        private void Error(string msg)
        {
            WriteDebugLog($"ERROR: {msg}");
            OnError?.Invoke(msg);
        }

        private static readonly object _debugLogLock = new object();
        private void WriteDebugLog(string msg)
        {
            try
            {
                lock (_debugLogLock)
                {
                    var path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs", "backup_debug.txt");
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
                    System.IO.File.AppendAllText(path, $"[{DateTime.UtcNow:HH:mm:ss.fff}] [T{Environment.CurrentManagedThreadId}] {msg}{Environment.NewLine}");
                }
            }
            catch { }
        }

        private sealed class ServiceLogger : IBackupLogger
        {
            private readonly BackupService _svc;
            public ServiceLogger(BackupService svc) => _svc = svc;
            public void Log(BackupLogLevel level, string message)
            {
                if (level >= BackupLogLevel.Error)
                    _svc.Error($"[BackupEngine:{level}] {message}");
                else
                    _svc.Log($"[BackupEngine:{level}] {message}");
            }
        }
    }
}
