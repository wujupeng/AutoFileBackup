using System.Threading.Tasks;
using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR;

namespace AutoFileSystem.Server.Hubs
{
    /// <summary>
    /// SignalR hub for dispatching commands to agents.
    /// </summary>
    public class CommandHub : Hub
    {
        /// <summary>
        /// Send a command to a specific agent or broadcast if AgentId is empty.
        /// </summary>
        public async Task SendCommand(CommandEnvelope envelope)
        {
            if (string.IsNullOrWhiteSpace(envelope.AgentId))
            {
                await Clients.All.SendAsync("Command", envelope);
                return;
            }

            await Clients.Client(envelope.AgentId).SendAsync("Command", envelope);
        }
    }
}
