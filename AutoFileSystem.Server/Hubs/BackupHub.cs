using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Linq;
using AutoFileSystem.Server.Services;
using Microsoft.AspNetCore.Authorization;
using AutoFileSystem.Server.Data;
using AutoFileSystem.Server.Data.Entities;

namespace AutoFileSystem.Server.Hubs
{
    // [Authorize] - Removed to allow Agent connections without complex auth flow
    public class BackupHub : Hub
    {
        private readonly AgentStateService _agentState;
        private readonly AppDbContext _dbContext;

        public BackupHub(AgentStateService agentState, AppDbContext dbContext)
        {
            _agentState = agentState;
            _dbContext = dbContext;
        }

        private AgentInfo? TouchAgent()
        {
            var agent = _agentState.GetAgent(Context.ConnectionId);
            if (agent != null)
            {
                agent.LastSeen = DateTime.Now;
                agent.Status = AgentStatus.Online;
            }
            return agent;
        }

        private BackupJob? FindJob(AgentInfo agent, string? jobId, string? jobName)
        {
            if (agent.Jobs == null || agent.Jobs.Count == 0) return null;
            if (!string.IsNullOrWhiteSpace(jobId))
            {
                var matchById = agent.Jobs.FirstOrDefault(j => j.Id == jobId);
                if (matchById != null) return matchById;
            }
            if (!string.IsNullOrWhiteSpace(jobName))
            {
                var matchByName = agent.Jobs.FirstOrDefault(j => j.Name == jobName);
                if (matchByName != null) return matchByName;
            }
            return null;
        }

        private void UpdateAgentJob(AgentInfo agent, BackupJob job)
        {
            var target = FindJob(agent, job.Id, job.Name);
            if (target == null)
            {
                agent.Jobs ??= new List<BackupJob>();
                agent.Jobs.Add(job);
                return;
            }

            target.Name = job.Name;
            target.SourcePath = job.SourcePath;
            target.DestinationPath = job.DestinationPath;
            target.Username = job.Username;
            target.Password = job.Password;
            target.FrequencyMinutes = job.FrequencyMinutes;
            target.Incremental = job.Incremental;
            target.AutoStart = job.AutoStart;
            target.SourceType = job.SourceType;
            target.Schedule = job.Schedule;
            target.IsRunning = job.IsRunning;
            target.LastRun = job.LastRun;
            target.NextRun = job.NextRun;
            target.Duration = job.Duration;
            target.LastResult = job.LastResult;
            target.Progress = job.Progress;
        }

        private void UpdateAgentJobProgress(AgentInfo agent, BackupProgress progress)
        {
            var target = FindJob(agent, progress.JobId, null);
            if (target == null) return;
            target.Progress = progress.Percentage;
            target.IsRunning = progress.Percentage < 100;
        }

        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"Client Connected: {Context.ConnectionId}");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"Client Disconnected: {Context.ConnectionId}. Error: {exception?.Message}");
            var agent = _agentState.RemoveAgent(Context.ConnectionId);
            if (agent != null)
            {
                agent.Status = AgentStatus.Offline;
                await Clients.Group("Admins").SendAsync("AgentDisconnected", agent);

                // Log to DB
                try
                {
                    _dbContext.SystemLogs.Add(new SystemLog
                    {
                        Timestamp = DateTime.Now,
                        Level = "Warning",
                        Message = $"Agent {agent.MachineName} disconnected.",
                        Source = "System",
                        ClientId = Context.ConnectionId,
                        UserName = "System"
                    });
                    await _dbContext.SaveChangesAsync();
                }
                catch (Exception ex) { Console.WriteLine($"Error logging disconnect: {ex.Message}"); }
            }
            await base.OnDisconnectedAsync(exception);
        }

        // Called by Agent to register
        public async Task RegisterAgent(AgentInfo info)
        {
            Console.WriteLine($"RegisterAgent called by {Context.ConnectionId}. Machine: {info.MachineName}");
            info.ConnectionId = Context.ConnectionId;
            info.Status = AgentStatus.Online;
            info.LastSeen = DateTime.Now;

            _agentState.AddOrUpdateAgent(Context.ConnectionId, info);

            await Groups.AddToGroupAsync(Context.ConnectionId, "Agents");
            await Clients.Group("Admins").SendAsync("AgentRegistered", info);
        }

        // Called by Agent to update progress
        public async Task ReportProgress(BackupProgress progress)
        {
            // Update the state service as well so Web UI can see it
            var agent = TouchAgent();
            if (agent != null)
            {
                if (agent.CurrentJob != null)
                {
                    agent.CurrentJob.Progress = progress.Percentage;
                    agent.CurrentJob.IsRunning = true;
                    if (progress.Percentage >= 100) agent.CurrentJob.IsRunning = false;
                }

                UpdateAgentJobProgress(agent, progress);
                _agentState.NotifyStateChanged();
            }

            await Clients.Group("Admins").SendAsync("ProgressUpdated", Context.ConnectionId, progress);
        }

        public async Task ReportStatus(string status)
        {
            var agent = TouchAgent();
            if (agent != null)
            {
                // Update status logic if needed
                agent.Status = Enum.Parse<AgentStatus>(status);
                _agentState.NotifyStateChanged();
            }
        }

        public async Task ReportBackupStart(BackupJob job)
        {
            var agent = TouchAgent();
            if (agent != null)
            {
                agent.CurrentJob = job;
                agent.CurrentJob.IsRunning = true;
                UpdateAgentJob(agent, agent.CurrentJob);
                _agentState.NotifyStateChanged();

                // Log to DB
                try
                {
                    var record = new BackupRecord
                    {
                        ClientId = Context.ConnectionId,
                        JobId = job.Id,
                        ClientName = agent.MachineName,
                        ClientIp = agent.IpAddress,
                        TaskType = job.Incremental ? "Incremental" : "Full",
                        StartTime = DateTime.Now,
                        Status = "InProgress",
                        FilePath = job.DestinationPath,
                        FileSize = 0,
                        ErrorMessage = ""
                    };
                    _dbContext.BackupRecords.Add(record);
                    await _dbContext.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error logging backup start: {ex.Message}");
                }
            }
            await Clients.Group("Admins").SendAsync("BackupStarted", Context.ConnectionId, job);
        }

        public async Task SendRemoteControl(string agentId, RemoteControlCommand command)
        {
            if (string.IsNullOrWhiteSpace(agentId)) return;
            await Clients.Client(agentId).SendAsync("RemoteControl", command);
        }

        public async Task ReportBackupFinished(BackupJob job)
        {
            var agent = TouchAgent();
            if (agent != null)
            {
                agent.CurrentJob = job;
                agent.CurrentJob.IsRunning = false;
                agent.CurrentJob.Progress = 100;
                UpdateAgentJob(agent, agent.CurrentJob);
                _agentState.NotifyStateChanged();

                // Update DB
                try
                {
                    var record = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(_dbContext.BackupRecords,
                        r => r.JobId == job.Id && r.ClientId == Context.ConnectionId && r.Status == "InProgress");

                    if (record == null)
                    {
                        // Create new if not found
                        record = new BackupRecord
                        {
                            ClientId = Context.ConnectionId,
                            JobId = job.Id,
                            ClientName = agent.MachineName,
                            ClientIp = agent.IpAddress,
                            TaskType = job.Incremental ? "Incremental" : "Full",
                            StartTime = DateTime.Now,
                            FilePath = job.DestinationPath
                        };
                        _dbContext.BackupRecords.Add(record);
                    }

                    record.EndTime = DateTime.Now;
                    record.Status = job.LastResult == "Success" ? "Success" : "Failed";
                    record.ErrorMessage = job.LastResult == "Success" ? "" : job.LastResult;

                    await _dbContext.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error logging backup finish: {ex.Message}");
                }
            }
            await Clients.Group("Admins").SendAsync("BackupFinished", Context.ConnectionId, job);
        }

        // Called by Admin to join admin group
        public async Task RegisterAdmin()
        {
            var agents = _agentState.GetAllAgents();
            Console.WriteLine($"RegisterAdmin called by {Context.ConnectionId}. Sending {agents.Count()} agents.");
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            // Send current list of agents
            await Clients.Caller.SendAsync("AgentList", agents.ToList());
        }

        // Called by Admin to start backup on an agent
        public async Task StartBackup(string agentConnectionId, BackupJob job)
        {
            Console.WriteLine($"[Server] Sending StartBackup to {agentConnectionId}");
            // Send to specific agent
            await Clients.Client(agentConnectionId).SendAsync("StartBackup", job);
        }

        public async Task SendCommand(string agentConnectionId, BackupCommand command)
        {
            Console.WriteLine($"[Server] Sending Command {command.CommandType} to {agentConnectionId}");
            await Clients.Client(agentConnectionId).SendAsync("ReceiveCommand", command);
        }

        public async Task ReportAlarm(BackupAlarm alarm)
        {
            Console.WriteLine($"[ALARM] From {Context.ConnectionId}: {alarm.Message}");
            TouchAgent();

            // Log to DB
            try
            {
                var log = new SystemLog
                {
                    Timestamp = DateTime.Now,
                    Level = "Error",
                    Message = $"{alarm.Message} (Code: {alarm.ErrorCode})",
                    Source = "Client",
                    ClientId = Context.ConnectionId,
                    UserName = "System"
                };
                _dbContext.SystemLogs.Add(log);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error logging alarm: {ex.Message}");
            }

            await Clients.Group("Admins").SendAsync("AlarmReceived", Context.ConnectionId, alarm);
        }

        // Remote Desktop Callbacks
        public async Task ReportDrives(List<RemoteDriveInfo> drives)
        {
            TouchAgent();
            _agentState.TriggerDrivesReceived(Context.ConnectionId, drives);
            await Task.CompletedTask;
        }

        public async Task ReportDirectory(string path, List<RemoteFileSystemEntry> entries)
        {
            TouchAgent();
            _agentState.TriggerDirectoryReceived(Context.ConnectionId, path, entries);
            await Task.CompletedTask;
        }

        public async Task ReportCommandResult(string command, string output)
        {
            TouchAgent();
            _agentState.TriggerCommandResultReceived(Context.ConnectionId, command, output);
            await Task.CompletedTask;
        }

        public async Task ReportDiskUsage(List<RemoteDriveInfo> drives)
        {
            var agent = TouchAgent();
            if (agent == null) return;

            try
            {
                // Save to DB
                foreach (var drive in drives)
                {
                    _dbContext.DiskUsageRecords.Add(new DiskUsageRecord
                    {
                        ClientId = Context.ConnectionId,
                        MachineName = agent.MachineName,
                        DriveName = drive.Name,
                        VolumeLabel = drive.VolumeLabel,
                        TotalBytes = drive.TotalBytes,
                        FreeBytes = drive.FreeBytes,
                        Timestamp = DateTime.Now
                    });
                }
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving disk usage: {ex.Message}");
            }
        }

        public async Task Heartbeat(DateTime clientTime)
        {
            var agent = TouchAgent();
            if (agent != null)
            {
                _agentState.NotifyStateChanged();
            }
            await Task.CompletedTask;
        }
    }
}
