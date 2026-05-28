using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR.Client;

namespace AutoFileSystem.Agent
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private HubConnection? _hubConnection;
        private readonly string _serverUrl = "http://localhost:5000/backuphub"; // Config this
        private CancellationTokenSource? _backupCts;
        private DateTime _lastHeartbeat = DateTime.MinValue;

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_serverUrl)
                .WithAutomaticReconnect()
                .Build();
            _hubConnection.KeepAliveInterval = TimeSpan.FromSeconds(10);
            _hubConnection.ServerTimeout = TimeSpan.FromSeconds(120);

            _hubConnection.On<BackupJob>("StartBackup", (job) =>
            {
                _logger.LogInformation($"Received backup job: {job.Name}");
                if (_backupCts != null)
                {
                    _backupCts.Cancel();
                    _backupCts.Dispose();
                }
                _backupCts = new CancellationTokenSource();
                // Fire and forget
                _ = Task.Run(() => PerformBackupAsync(job, _backupCts.Token));
                return Task.CompletedTask;
            });

            _hubConnection.On<BackupCommand>("ReceiveCommand", (cmd) =>
            {
                if (cmd.CommandType == "Stop")
                {
                    _logger.LogInformation("Received Stop command.");
                    _backupCts?.Cancel();
                }
                return Task.CompletedTask;
            });

            _hubConnection.On<string, string>("ExecuteCommand", async (cmd, args) => 
            {
                try
                {
                    string commandLine = string.IsNullOrEmpty(args) ? cmd : $"{cmd} {args}";
                    _logger.LogInformation($"Executing command: {commandLine}");
                    
                    var result = await TerminalService.ExecuteCommandAsync(commandLine);
                    
                    string output;
                    if (result.Success)
                    {
                        if (result.Data != null)
                        {
                            output = System.Text.Json.JsonSerializer.Serialize(result.Data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                        }
                        else
                        {
                            output = result.Output;
                        }
                    }
                    else
                    {
                        output = $"Error: {result.Error}\n{result.Output}";
                    }

                    if (_hubConnection.State == HubConnectionState.Connected)
                    {
                        await _hubConnection.InvokeAsync("ReportCommandResult", commandLine, output);
                    }
                }
                catch (Exception ex)
                {
                     _logger.LogError(ex, "Error executing command");
                     if (_hubConnection.State == HubConnectionState.Connected)
                     {
                         await _hubConnection.InvokeAsync("ReportCommandResult", $"{cmd} {args}", $"Execution Exception: {ex.Message}");
                     }
                }
            });

            try
            {
                await _hubConnection.StartAsync(cancellationToken);
                _logger.LogInformation("Connected to Server.");

                // Register
                var info = new AgentInfo
                {
                    MachineName = Environment.MachineName,
                    OSVersion = Environment.OSVersion.ToString(),
                    IpAddress = "127.0.0.1", // Logic to get real IP needed
                    Status = AgentStatus.Online,
                    CurrentJob = new BackupJob 
                    { 
                        Name = "Default Test Job", 
                        SourcePath = @"C:\Test\Source", 
                        DestinationPath = @"C:\Test\Dest",
                        LastResult = "Ready"
                    }
                };
                await _hubConnection.InvokeAsync("RegisterAgent", info, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to server.");
            }

            await base.StartAsync(cancellationToken);
        }

        private async Task PerformBackupAsync(BackupJob job, CancellationToken token)
        {
            if (_hubConnection == null) return;

            try
            {
                _logger.LogInformation($"Starting backup of {job.SourcePath}");
                await _hubConnection.InvokeAsync("ReportBackupStart", job, token);
                
                // Mock Backup Logic
                // In real life: Traverse directory, copy files to server (via HTTP Upload or Stream)
                // Here we just simulate progress
                
                var totalFiles = 100; // Mock
                for (int i = 0; i <= totalFiles; i++)
                {
                    if (token.IsCancellationRequested)
                    {
                        _logger.LogInformation("Backup cancelled.");
                        job.LastResult = "Cancelled";
                        await _hubConnection.InvokeAsync("ReportBackupFinished", job, CancellationToken.None);
                        return;
                    }

                    await Task.Delay(50, token); // Simulate work
                    
                    if (i % 10 == 0)
                    {
                        var progress = new BackupProgress
                        {
                            JobId = job.Id,
                            ProcessedFiles = i,
                            TotalFiles = totalFiles,
                            ProcessedBytes = i * 1024,
                            TotalBytes = totalFiles * 1024,
                            CurrentFile = $"file_{i}.dat"
                        };
                        if (_hubConnection.State == HubConnectionState.Connected)
                        {
                            await _hubConnection.InvokeAsync("ReportProgress", progress, token);
                        }
                    }
                }

                _logger.LogInformation("Backup completed.");
                job.LastResult = "Success";
                job.LastRun = DateTime.Now;
                await _hubConnection.InvokeAsync("ReportBackupFinished", job, token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Backup operation cancelled.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Backup failed.");
                job.LastResult = $"Failed: {ex.Message}";
                if (_hubConnection.State == HubConnectionState.Connected)
                    await _hubConnection.InvokeAsync("ReportBackupFinished", job, CancellationToken.None);
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Heartbeat or keep-alive check if needed
                if (_hubConnection?.State != HubConnectionState.Connected)
                {
                     _logger.LogWarning("Disconnected. Trying to reconnect...");
                     try 
                     {
                        await _hubConnection!.StartAsync(stoppingToken);
                     }
                     catch { /* Ignore */ }
                }
                else
                {
                    if (DateTime.UtcNow - _lastHeartbeat > TimeSpan.FromSeconds(30))
                    {
                        try
                        {
                            await _hubConnection.InvokeAsync("Heartbeat", DateTime.Now, stoppingToken);
                            _lastHeartbeat = DateTime.UtcNow;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Heartbeat failed.");
                        }
                    }
                }
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
}
