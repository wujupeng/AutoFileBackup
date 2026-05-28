using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using AutoFileSystem.Shared;
using System.Windows;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace AutoFileBackup
{
    public class BkSystemReporter
    {
        private HubConnection? _connection;
        private string _machineName;
        private string _agentUniqueId;
        private System.Threading.Timer? _heartbeatTimer;
        private DateTime _lastHeartbeat = DateTime.MinValue;
        public string ServerUrl { get; set; } = "http://192.168.2.80:35000/backuphub";
        public string? LatestUpdateUrl { get; private set; }
        public string? LatestVersion { get; private set; }
        public string? LatestReleaseNotes { get; private set; }
        public event Action<BackupJob>? OnStopRequested;
        public event Action<BackupJob>? OnStartRequested;
        public event Action<BackupJob>? OnDeleteRequested;
        public event Action<BackupCommand>? OnCommandReceived;
        public event Action<RemoteControlCommand>? OnRemoteControlCommand;

        // Handlers for remote requests that return data
        public Func<List<RemoteDriveInfo>>? OnGetDrives;
        public Func<string, List<RemoteFileSystemEntry>>? OnGetDirectory;
        public Func<string, string, Task<string>>? OnExecuteCommand;
        public Func<BackupJob, bool>? OnUpdateTask;
        public Func<BackupJob, bool>? OnCreateTask;

        public event Action<string>? OnLog;
        public event Action<string>? OnError;

        public BackupJob? CurrentConfig { get; set; } // Legacy: Stores current client config
        public List<BackupJob> CurrentConfigs { get; set; } = new List<BackupJob>(); // Stores all tasks

        public bool IsConnected => _connection?.State == HubConnectionState.Connected;
        public string? ConnectionId => _connection?.ConnectionId;

        public BkSystemReporter()
        {
            _machineName = $"{Environment.MachineName} (AutoFileBackup)";
            _agentUniqueId = GetAgentUniqueId();
        }

        public void UpdateConfig(BackupJob job)
        {
            CurrentConfig = job;
            // Also update the list if it's empty or contains this job
            if (CurrentConfigs.Count == 0) CurrentConfigs.Add(job);

            if (IsConnected)
            {
                Task.Run(async () => await RegisterAgentAsync());
            }
        }

        public void UpdateConfigs(List<BackupJob> jobs)
        {
            CurrentConfigs = jobs;
            if (jobs.Count > 0) CurrentConfig = jobs[0]; // Sync legacy

            if (IsConnected)
            {
                Task.Run(async () => await RegisterAgentAsync());
            }
        }

        public async Task ConnectAsync()
        {
            if (string.IsNullOrEmpty(ServerUrl)) return;
            if (IsConnected) return;

            try
            {
                _connection = new HubConnectionBuilder()
                    .WithUrl(ServerUrl)
                    .WithAutomaticReconnect()
                    .Build();
                _connection.KeepAliveInterval = TimeSpan.FromSeconds(10);
                _connection.ServerTimeout = TimeSpan.FromSeconds(120);

                _connection.Closed += async (error) =>
                {
                    await Task.Delay(new Random().Next(2, 5) * 1000);
                    try
                    {
                        await _connection.StartAsync();
                        await RegisterAgentAsync();
                    }
                    catch { }
                };

                _connection.Reconnected += async (connectionId) =>
                {
                    await RegisterAgentAsync();
                };

                _connection.On<BackupCommand>("ReceiveCommand", (cmd) =>
                {
                    OnCommandReceived?.Invoke(cmd);
                    if (cmd.CommandType == "Stop")
                    {
                        OnStopRequested?.Invoke(cmd.Job);
                    }
                    if (cmd.CommandType == "DeleteTask")
                    {
                        OnDeleteRequested?.Invoke(cmd.Job);
                    }
                });

                _connection.On<RemoteControlCommand>("RemoteControl", (cmd) =>
                {
                    OnRemoteControlCommand?.Invoke(cmd);
                });

                // RPC Handlers
                _connection.On("GetDrives", async () =>
                {
                    var result = OnGetDrives?.Invoke() ?? new List<RemoteDriveInfo>();
                    if (IsConnected) await _connection.InvokeAsync("ReportDrives", result);
                });

                _connection.On<string>("GetDirectory", async (path) =>
                {
                    var result = OnGetDirectory?.Invoke(path) ?? new List<RemoteFileSystemEntry>();
                    if (IsConnected) await _connection.InvokeAsync("ReportDirectory", path, result);
                });

                _connection.On<string, string>("ExecuteCommand", async (cmd, args) =>
                {
                    string result;
                    if (OnExecuteCommand != null)
                    {
                        result = await OnExecuteCommand.Invoke(cmd, args);
                    }
                    else
                    {
                        result = "Agent not configured for commands.";
                    }

                    if (IsConnected)
                    {
                        var commandLine = string.IsNullOrWhiteSpace(args) ? cmd : $"{cmd} {args}";
                        await _connection.InvokeAsync("ReportCommandResult", commandLine, result);
                    }
                });

                _connection.On<BackupJob>("UpdateTask", async (job) =>
                {
                    var result = OnUpdateTask?.Invoke(job) ?? false;
                    // Could report result back if needed
                    await Task.CompletedTask;
                });

                _connection.On<BackupJob>("CreateTask", async (job) =>
                {
                    var result = OnCreateTask?.Invoke(job) ?? false;
                    // Could report result back if needed
                    await Task.CompletedTask;
                });

                // Listen for StartBackup
                _connection.On<BackupJob>("StartBackup", (job) =>
                {
                    // Trigger start. The job param might be empty or override.
                    // If Admin sends empty job, use local config.
                    OnStartRequested?.Invoke(job);
                });

                await _connection.StartAsync();
                await RegisterAgentAsync();
                await ReportSystemStats(); // Report immediately on connect
                StartHeartbeat();

                OnLog?.Invoke("Connected to BKSystem Server.");
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"SignalR Connection Error: {ex.Message}");
            }
        }

        private async Task RegisterAgentAsync()
        {
            if (!IsConnected) return;

            try
            {
                // Register as Agent
                var agentInfo = new AgentInfo
                {
                    AgentUniqueId = _agentUniqueId,
                    MachineName = _machineName,
                    OSVersion = Environment.OSVersion.ToString(),
                    IpAddress = GetLocalIPAddress(),
                    Status = AgentStatus.Online,
                    LastSeen = DateTime.Now,
                    CurrentJob = CurrentConfig, // Legacy
                    Jobs = CurrentConfigs // Send all configs
                };

                await _connection.InvokeAsync("RegisterAgent", agentInfo);
                // ReportStatus is redundant as RegisterAgent sets it to Online
                // await _connection.InvokeAsync("ReportStatus", AgentStatus.Online.ToString());
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"RegisterAgent failed: {ex.Message}");
            }
        }

        private string GetAgentUniqueId()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                var raw = key?.GetValue("MachineGuid")?.ToString();
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    return $"afbk-{raw.Trim()}";
                }
            }
            catch
            {
            }
            var fallback = $"{Environment.MachineName}|{Environment.OSVersion.VersionString}|AutoFileBackup";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(fallback));
            return $"afbk-{Convert.ToHexString(bytes)}";
        }

        private void StartHeartbeat()
        {
            if (_heartbeatTimer != null) return;
            _heartbeatTimer = new System.Threading.Timer(async _ => await SendHeartbeatAsync(), null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30));
        }

        private async Task SendHeartbeatAsync()
        {
            if (!IsConnected || _connection == null) return;
            if (DateTime.UtcNow - _lastHeartbeat < TimeSpan.FromSeconds(20)) return;
            try
            {
                _lastHeartbeat = DateTime.UtcNow;
                await _connection.InvokeAsync("Heartbeat", DateTime.Now);
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Heartbeat failed: {ex.Message}");
            }
        }

        public async Task ReportProgressAsync(string jobId, long processedBytes, long totalBytes, int processedFiles, int totalFiles, string currentFile)
        {
            if (!IsConnected || _connection == null) return;

            var progress = new BackupProgress
            {
                JobId = jobId,
                ProcessedBytes = processedBytes,
                TotalBytes = totalBytes,
                ProcessedFiles = processedFiles,
                TotalFiles = totalFiles,
                CurrentFile = currentFile
            };

            try
            {
                await _connection.InvokeAsync("ReportProgress", progress);
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"SignalR Report Error: {ex.Message}");
            }
        }

        public async Task ReportBackupStartAsync(string jobId, string name, string sourcePath, string destPath)
        {
            if (!IsConnected || _connection == null) return;

            var job = new BackupJob
            {
                Id = jobId,
                Name = name,
                SourcePath = sourcePath,
                DestinationPath = destPath,
                LastRun = DateTime.Now,
                IsRunning = true
            };

            // Update local config state to ensure consistency on reconnection
            if (CurrentConfig != null)
            {
                CurrentConfig.IsRunning = true;
                CurrentConfig.LastRun = DateTime.Now;
            }

            try
            {
                await _connection.InvokeAsync("ReportBackupStart", job);
            }
            catch { }
        }

        public async Task ReportBackupFinishedAsync(BackupJob job)
        {
            if (!IsConnected || _connection == null) return;

            // Update local config state
            if (CurrentConfig != null)
            {
                CurrentConfig.IsRunning = false;
                CurrentConfig.LastResult = job.LastResult;
                CurrentConfig.LastRun = job.LastRun;
            }

            try
            {
                await _connection.InvokeAsync("ReportBackupFinished", job);
            }
            catch { }
        }

        public async Task ReportAlarmAsync(BackupAlarm alarm)
        {
            if (!IsConnected || _connection == null) return;
            try
            {
                await _connection.InvokeAsync("ReportAlarm", alarm);
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Failed to report alarm: {ex.Message}");
            }
        }

        public async Task<bool> CheckForUpdates(string currentVersion)
        {
            try
            {
                LatestUpdateUrl = null;
                LatestVersion = null;
                LatestReleaseNotes = null;
                var baseUrl = ServerUrl;
                if (baseUrl.EndsWith("/backupHub", StringComparison.OrdinalIgnoreCase))
                {
                    baseUrl = baseUrl.Substring(0, baseUrl.Length - "/backupHub".Length);
                }
                var latestUrl = $"{baseUrl}/download/latest.json";
                using var client = new System.Net.Http.HttpClient();
                var json = await client.GetStringAsync(latestUrl);
                var info = JsonSerializer.Deserialize<UpdateInfo>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (info == null || string.IsNullOrWhiteSpace(info.Version))
                {
                    return false;
                }
                LatestVersion = info.Version.Trim();
                LatestUpdateUrl = string.IsNullOrWhiteSpace(info.Url) ? $"{baseUrl}/download/client.zip" : info.Url.Trim();
                LatestReleaseNotes = info.Notes;
                if (Version.TryParse(LatestVersion, out Version vServer) && Version.TryParse(currentVersion, out Version vLocal))
                {
                    return vServer > vLocal;
                }
            }
            catch
            {
                // Ignore update check errors
            }
            return false;
        }

        private sealed class UpdateInfo
        {
            public string? Version { get; set; }
            public string? Url { get; set; }
            public string? Notes { get; set; }
        }

        private string GetLocalIPAddress()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch { }
            return "127.0.0.1";
        }

        public async Task ReportSystemStats()
        {
            if (!IsConnected || _connection == null) return;

            try
            {
                var drives = System.IO.DriveInfo.GetDrives()
                    .Where(d => d.IsReady)
                    .Select(d => new RemoteDriveInfo
                    {
                        Name = d.Name,
                        VolumeLabel = d.VolumeLabel,
                        DriveType = d.DriveType.ToString(),
                        TotalSize = FormatSize(d.TotalSize),
                        FreeSpace = FormatSize(d.TotalFreeSpace),
                        TotalBytes = d.TotalSize,
                        FreeBytes = d.TotalFreeSpace
                    })
                    .ToList();

                await _connection.InvokeAsync("ReportDiskUsage", drives);
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"Error reporting system stats: {ex.Message}");
            }
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}
