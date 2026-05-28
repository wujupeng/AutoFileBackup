using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Linq;
using System.Threading;
using AutoFileSystem.Server.Controllers;
using AutoFileSystem.Server.Services;
using AutoFileSystem.Server.Data;
using AutoFileSystem.Server.Data.Entities;
using AutoFileSystem.Server.Hubs;
using AutoFileSystem.Shared;

namespace AutoFileSystem.Server.Tests
{
    public class BackupsControllerTests
    {
        private static (BackupsController controller, AgentStateService agentState, AppDbContext dbContext, Mock<ISingleClientProxy> clientProxy) CreateController(string dbName)
        {
            var services = new ServiceCollection();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
            var provider = services.BuildServiceProvider();
            var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
            var dbContext = provider.GetRequiredService<AppDbContext>();

            var mockHubContext = new Mock<IHubContext<BackupHub>>();
            var mockClients = new Mock<IHubClients>();
            var mockClientProxy = new Mock<ISingleClientProxy>();
            mockClientProxy
                .Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            mockClients.Setup(c => c.Client(It.IsAny<string>())).Returns(mockClientProxy.Object);
            var mockGroupProxy = new Mock<IClientProxy>();
            mockGroupProxy
                .Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockGroupProxy.Object);
            mockHubContext.SetupGet(h => h.Clients).Returns(mockClients.Object);

            var agentState = new AgentStateService(mockHubContext.Object, scopeFactory);
            var controller = new BackupsController(agentState, dbContext, mockHubContext.Object);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            return (controller, agentState, dbContext, mockClientProxy);
        }

        [Fact]
        public async Task GetJobDetail_ReturnsNotFound_WhenMissing()
        {
            var (controller, _, _, _) = CreateController(nameof(GetJobDetail_ReturnsNotFound_WhenMissing));
            var result = await controller.GetJobDetail("missing");
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetJobDetail_ReturnsDetail_WhenExists()
        {
            var (controller, agentState, dbContext, _) = CreateController(nameof(GetJobDetail_ReturnsDetail_WhenExists));
            var job = new BackupJob
            {
                Id = "job-1",
                Name = "Job A",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 10,
                SourceType = 0,
                LastRun = DateTime.Now.AddMinutes(-5),
                LastResult = "Success",
                IsRunning = false
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-1",
                MachineName = "Agent A",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { job }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            dbContext.BackupRecords.Add(new BackupRecord
            {
                ClientId = "agent-1",
                JobId = "job-1",
                ClientName = "Agent A",
                ClientIp = "127.0.0.1",
                TaskType = "Full",
                StartTime = DateTime.Now.AddMinutes(-5),
                EndTime = DateTime.Now.AddMinutes(-4),
                Status = "Success",
                FilePath = "D:\\dest",
                FileSize = 123,
                ErrorMessage = ""
            });
            await dbContext.SaveChangesAsync();

            var result = await controller.GetJobDetail("job-1");
            var ok = Assert.IsType<OkObjectResult>(result);
            var doc = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
            Assert.Equal("job-1", doc.RootElement.GetProperty("JobId").GetString());
            Assert.Equal("Job A", doc.RootElement.GetProperty("JobName").GetString());
        }

        [Fact]
        public async Task StartJob_ReturnsInstanceId_WhenAccepted()
        {
            var (controller, agentState, _, _) = CreateController(nameof(StartJob_ReturnsInstanceId_WhenAccepted));
            var job = new BackupJob
            {
                Id = "job-2",
                Name = "Job B",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 1,
                IsRunning = false
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-2",
                MachineName = "Agent B",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { job }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            var result = await controller.StartJob("job-2");
            var accepted = Assert.IsType<AcceptedResult>(result);
            var doc = JsonDocument.Parse(JsonSerializer.Serialize(accepted.Value));
            Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("InstanceId").GetString()));
            Assert.False(job.IsRunning);
        }

        [Fact]
        public async Task StartJob_ReturnsConflict_WhenAlreadyRunning()
        {
            var (controller, agentState, _, _) = CreateController(nameof(StartJob_ReturnsConflict_WhenAlreadyRunning));
            var job = new BackupJob
            {
                Id = "job-2b",
                Name = "Job B2",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 1,
                IsRunning = true
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-2b",
                MachineName = "Agent B2",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { job }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            var result = await controller.StartJob("job-2b");
            var conflict = Assert.IsType<ConflictObjectResult>(result);
            Assert.Equal("Task already running", conflict.Value);
        }

        [Fact]
        public async Task StopJob_ReturnsConflict_WhenNotRunning()
        {
            var (controller, agentState, _, _) = CreateController(nameof(StopJob_ReturnsConflict_WhenNotRunning));
            var job = new BackupJob
            {
                Id = "job-3",
                Name = "Job C",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 0,
                IsRunning = false
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-3",
                MachineName = "Agent C",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { job }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            var result = await controller.StopJob("job-3");
            Assert.IsType<ConflictObjectResult>(result);
        }

        [Fact]
        public async Task StopJob_ReturnsInstanceId_WhenAccepted()
        {
            var (controller, agentState, _, _) = CreateController(nameof(StopJob_ReturnsInstanceId_WhenAccepted));
            var job = new BackupJob
            {
                Id = "job-3b",
                Name = "Job C2",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 0,
                IsRunning = true
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-3b",
                MachineName = "Agent C2",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { job }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            var result = await controller.StopJob("job-3b");
            var accepted = Assert.IsType<AcceptedResult>(result);
            var doc = JsonDocument.Parse(JsonSerializer.Serialize(accepted.Value));
            Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("InstanceId").GetString()));
            Assert.True(job.IsRunning);
        }

        [Fact]
        public async Task DeleteJob_RemovesJob_WhenAllowed()
        {
            var (controller, agentState, _, _) = CreateController(nameof(DeleteJob_RemovesJob_WhenAllowed));
            var job = new BackupJob
            {
                Id = "job-4",
                Name = "Job D",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 0,
                IsRunning = false,
                LastResult = "Success"
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-4",
                MachineName = "Agent D",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { job }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            var result = await controller.DeleteJob("job-4");
            Assert.IsType<OkResult>(result);
            Assert.DoesNotContain(agent.Jobs, j => j.Id == "job-4");
        }

        [Fact]
        public async Task BatchDelete_ReturnsDeletedAndFailed()
        {
            var (controller, agentState, _, _) = CreateController(nameof(BatchDelete_ReturnsDeletedAndFailed));
            var deletable = new BackupJob
            {
                Id = "job-5",
                Name = "Job E",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 0,
                IsRunning = false,
                LastResult = "Success"
            };
            var running = new BackupJob
            {
                Id = "job-6",
                Name = "Job F",
                SourcePath = "C:\\source",
                DestinationPath = "D:\\dest",
                FrequencyMinutes = 5,
                SourceType = 0,
                IsRunning = true,
                LastResult = "Running"
            };
            var agent = new AgentInfo
            {
                ConnectionId = "agent-5",
                MachineName = "Agent E",
                Status = AgentStatus.Online,
                Jobs = new List<BackupJob> { deletable, running }
            };
            agentState.AddOrUpdateAgent(agent.ConnectionId, agent);

            var result = await controller.BatchDelete(new BackupsController.BatchDeleteRequest
            {
                JobIds = new List<string> { "job-5", "job-6" }
            });

            var ok = Assert.IsType<OkObjectResult>(result);
            var doc = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
            var deleted = doc.RootElement.GetProperty("Deleted").EnumerateArray().Select(e => e.GetString()).ToList();
            var failed = doc.RootElement.GetProperty("Failed").EnumerateArray().Select(e => e.GetString()).ToList();
            Assert.Contains("job-5", deleted);
            Assert.Contains("job-6", failed);
        }
    }
}
