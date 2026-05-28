using Xunit;
using Moq;
using AutoFileSystem.Server.Hubs;
using AutoFileSystem.Server.Services;
using AutoFileSystem.Server.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using AutoFileSystem.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace AutoFileSystem.Server.Tests
{
    public class BackupHubTests
    {
        [Fact]
        public async Task RegisterAgent_ShouldAddToAgentsGroup_AndNotifyAdmins()
        {
            // Arrange
            var mockHubContext = new Mock<IHubContext<BackupHub>>();
            var mockScopeFactory = new Mock<IServiceScopeFactory>();
            var agentState = new AgentStateService(mockHubContext.Object, mockScopeFactory.Object);

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: "TestDb")
                .Options;
            var dbContext = new AppDbContext(options);

            var hub = new BackupHub(agentState, dbContext);
            
            var mockClients = new Mock<IHubCallerClients>();
            var mockGroups = new Mock<IGroupManager>();
            var mockContext = new Mock<HubCallerContext>();
            var mockClientProxy = new Mock<IClientProxy>();

            hub.Clients = mockClients.Object;
            hub.Groups = mockGroups.Object;
            hub.Context = mockContext.Object;

            mockContext.Setup(c => c.ConnectionId).Returns("test-connection-id");
            mockClients.Setup(c => c.Group("Admins")).Returns(mockClientProxy.Object);

            var agentInfo = new AgentInfo { MachineName = "TestMachine" };

            // Act
            await hub.RegisterAgent(agentInfo);

            // Assert
            mockGroups.Verify(g => g.AddToGroupAsync("test-connection-id", "Agents", default), Times.Once);
            mockClientProxy.Verify(c => c.SendCoreAsync("AgentRegistered", It.Is<object[]>(o => o[0] == agentInfo), default), Times.Once);
        }
    }
}
