using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AutoFileSystem.Server.Services;
using AutoFileSystem.Server.Data;
using AutoFileSystem.Server.Data.Entities;
using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR;
using AutoFileSystem.Server.Hubs;

namespace AutoFileSystem.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BackupsController : ControllerBase
    {
        private readonly AgentStateService _agentState;
        private readonly AppDbContext _dbContext;
        private readonly IHubContext<BackupHub> _hubContext;

        public BackupsController(AgentStateService agentState, AppDbContext dbContext, IHubContext<BackupHub> hubContext)
        {
            _agentState = agentState;
            _dbContext = dbContext;
            _hubContext = hubContext;
        }

        [HttpGet("{jobId}")]
        public async Task<IActionResult> GetJobDetail(string jobId)
        {
            try
            {
                var (agent, job) = FindJob(jobId);
                if (agent == null || job == null)
                {
                    await LogAsync("Warning", $"Task detail not found: {jobId}", "User", "Unknown");
                    return NotFound();
                }

                var lastRecord = await _dbContext.BackupRecords
                    .Where(r => r.JobId == jobId)
                    .OrderByDescending(r => r.StartTime)
                    .FirstOrDefaultAsync();

                var firstRecord = await _dbContext.BackupRecords
                    .Where(r => r.JobId == jobId)
                    .OrderBy(r => r.StartTime)
                    .FirstOrDefaultAsync();

                await LogAsync("Info", $"Task detail accessed: {job.Name} ({job.Id})", "User", agent.ConnectionId);

                return Ok(new
                {
                    JobId = job.Id,
                    JobName = job.Name,
                    Status = job.IsRunning ? "Running" : (lastRecord?.Status ?? "Idle"),
                    CreatedTime = ResolveCreatedTime(job, firstRecord),
                    LastRun = job.LastRun,
                    NextRun = job.NextRun,
                    Duration = job.Duration,
                    LastResult = job.LastResult,
                    AgentId = agent.ConnectionId,
                    AgentName = BuildAgentDisplayName(agent),
                    Parameters = new
                    {
                        job.SourcePath,
                        job.DestinationPath,
                        job.Username,
                        job.FrequencyMinutes,
                        job.Incremental,
                        job.AutoStart,
                        job.SourceType,
                        job.Schedule
                    },
                    Execution = lastRecord == null ? null : new
                    {
                        lastRecord.StartTime,
                        lastRecord.EndTime,
                        lastRecord.Status,
                        lastRecord.FilePath,
                        lastRecord.FileSize,
                        lastRecord.ErrorMessage
                    }
                });
            }
            catch (Exception ex)
            {
                await LogAsync("Error", $"Task detail failed: {jobId} | {ex.Message}", "System", "Server");
                return StatusCode(500, "Internal Server Error");
            }
        }

        private static string BuildAgentDisplayName(AgentInfo agent)
        {
            var name = agent.MachineName ?? "";
            var remark = agent.Remark?.Trim();
            if (string.IsNullOrWhiteSpace(remark)) return name;
            return $"{name} ({remark})";
        }

        [HttpPost("{jobId}/start")]
        public async Task<IActionResult> StartJob(string jobId)
        {
            try
            {
                var (agent, job) = FindJob(jobId);
                if (agent == null || job == null)
                {
                    await LogAsync("Warning", $"Task start not found: {jobId}", "User", "Unknown");
                    return NotFound();
                }
                if (!ValidateStart(agent, job, out var startError))
                {
                    await LogAsync("Warning", $"Task start rejected: {job.Name} ({job.Id}) | {startError}", "User", agent.ConnectionId);
                    return Conflict(startError);
                }

                var instanceId = Guid.NewGuid().ToString();
                await _hubContext.Clients.Client(agent.ConnectionId).SendAsync("StartBackup", job);
                await LogAsync("Info", $"Task start requested: {job.Name} ({job.Id}) [{instanceId}]", "User", agent.ConnectionId);

                Response.Headers["X-Trace-Id"] = instanceId;
                return Accepted(new { InstanceId = instanceId, Status = "Accepted" });
            }
            catch (Exception ex)
            {
                await LogAsync("Error", $"Task start failed: {jobId} | {ex.Message}", "System", "Server");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [HttpPost("{jobId}/stop")]
        public async Task<IActionResult> StopJob(string jobId)
        {
            try
            {
                var (agent, job) = FindJob(jobId);
                if (agent == null || job == null)
                {
                    await LogAsync("Warning", $"Task stop not found: {jobId}", "User", "Unknown");
                    return NotFound();
                }
                if (agent.Status != AgentStatus.Online) return Conflict("Agent offline");
                if (!job.IsRunning) return Conflict("Task not running");

                var instanceId = Guid.NewGuid().ToString();
                var cmd = new BackupCommand { CommandType = "Stop", Job = job };
                await _hubContext.Clients.Client(agent.ConnectionId).SendAsync("ReceiveCommand", cmd);
                await LogAsync("Info", $"Task stop requested: {job.Name} ({job.Id}) [{instanceId}]", "User", agent.ConnectionId);

                Response.Headers["X-Trace-Id"] = instanceId;
                return Accepted(new { InstanceId = instanceId, Status = "Accepted" });
            }
            catch (Exception ex)
            {
                await LogAsync("Error", $"Task stop failed: {jobId} | {ex.Message}", "System", "Server");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [HttpDelete("{jobId}")]
        public async Task<IActionResult> DeleteJob(string jobId)
        {
            try
            {
                var (agent, job) = FindJob(jobId);
                if (agent == null || job == null)
                {
                    await LogAsync("Warning", $"Task delete not found: {jobId}", "User", "Unknown");
                    return NotFound();
                }
                if (agent.Status != AgentStatus.Online) return Conflict("Agent offline");
                if (!IsJobDeletable(job)) return Conflict("Task status not allowed for delete");

                var cmd = new BackupCommand { CommandType = "DeleteTask", Job = job };
                await _hubContext.Clients.Client(agent.ConnectionId).SendAsync("ReceiveCommand", cmd);
                RemoveJobFromAgent(agent, job);

                await LogAsync("Warning", $"Task deleted: {job.Name} ({job.Id})", "User", agent.ConnectionId);
                return Ok();
            }
            catch (Exception ex)
            {
                await LogAsync("Error", $"Task delete failed: {jobId} | {ex.Message}", "System", "Server");
                return StatusCode(500, "Internal Server Error");
            }
        }

        [HttpDelete]
        public async Task<IActionResult> BatchDelete([FromBody] BatchDeleteRequest request)
        {
            if (request == null || request.JobIds.Count == 0) return BadRequest("No job ids provided");

            var deleted = new List<string>();
            var failed = new List<string>();

            foreach (var jobId in request.JobIds)
            {
                var (agent, job) = FindJob(jobId);
                if (agent == null || job == null || agent.Status != AgentStatus.Online || !IsJobDeletable(job))
                {
                    failed.Add(jobId);
                    continue;
                }

                var cmd = new BackupCommand { CommandType = "DeleteTask", Job = job };
                await _hubContext.Clients.Client(agent.ConnectionId).SendAsync("ReceiveCommand", cmd);
                RemoveJobFromAgent(agent, job);
                deleted.Add(jobId);
                await LogAsync("Warning", $"Task deleted: {job.Name} ({job.Id})", "User", agent.ConnectionId);
            }

            return Ok(new { Deleted = deleted, Failed = failed });
        }

        private (AgentInfo? agent, BackupJob? job) FindJob(string jobId)
        {
            foreach (var agent in _agentState.GetAllAgents())
            {
                var job = agent.Jobs.FirstOrDefault(j => j.Id == jobId);
                if (job != null) return (agent, job);
                if (agent.CurrentJob != null && agent.CurrentJob.Id == jobId) return (agent, agent.CurrentJob);
            }
            return (null, null);
        }

        private void RemoveJobFromAgent(AgentInfo agent, BackupJob job)
        {
            if (agent.Jobs.Contains(job)) agent.Jobs.Remove(job);
            if (agent.CurrentJob != null && agent.CurrentJob.Id == job.Id) agent.CurrentJob = null;
        }

        private DateTime? ResolveCreatedTime(BackupJob job, BackupRecord? firstRecord)
        {
            if (firstRecord != null) return firstRecord.StartTime;
            if (job.LastRun != default) return job.LastRun;
            return null;
        }

        private bool ValidateStart(AgentInfo agent, BackupJob job, out string error)
        {
            if (agent.Status != AgentStatus.Online)
            {
                error = "Agent offline";
                return false;
            }
            if (agent.Status == AgentStatus.Busy)
            {
                error = "Agent busy";
                return false;
            }
            if (job.IsRunning)
            {
                error = "Task already running";
                return false;
            }
            if (string.IsNullOrWhiteSpace(job.SourcePath) || string.IsNullOrWhiteSpace(job.DestinationPath))
            {
                error = "Invalid task configuration";
                return false;
            }
            if (job.FrequencyMinutes <= 0)
            {
                error = "Invalid schedule frequency";
                return false;
            }
            if (job.SourceType is < 0 or > 1)
            {
                error = "Invalid source type";
                return false;
            }
            error = "";
            return true;
        }

        private bool IsJobDeletable(BackupJob job)
        {
            if (job.IsRunning) return false;
            var result = job.LastResult ?? "";
            if (string.IsNullOrWhiteSpace(result)) return true;
            if (result.StartsWith("Never", StringComparison.OrdinalIgnoreCase)) return true;
            if (result.StartsWith("Ready", StringComparison.OrdinalIgnoreCase)) return true;
            if (result.StartsWith("Success", StringComparison.OrdinalIgnoreCase)) return true;
            if (result.StartsWith("Failed", StringComparison.OrdinalIgnoreCase)) return true;
            if (result.StartsWith("Cancelled", StringComparison.OrdinalIgnoreCase)) return true;
            if (result.StartsWith("Stopped", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private async Task LogAsync(string level, string message, string source, string clientId)
        {
            try
            {
                var user = User?.Identity?.Name ?? "Unknown";
                _dbContext.SystemLogs.Add(new SystemLog
                {
                    Timestamp = DateTime.Now,
                    Level = level,
                    Message = message,
                    Source = source,
                    ClientId = clientId,
                    UserName = user
                });
                await _dbContext.SaveChangesAsync();
            }
            catch
            {
            }
        }

        public class BatchDeleteRequest
        {
            public List<string> JobIds { get; set; } = new();
        }
    }
}
