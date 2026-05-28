using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using AutoFileSystem.Server.Hubs;
using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AutoFileSystem.Server.Services
{
    public class ServerTUI : BackgroundService
    {
        private readonly ILogger<ServerTUI> _logger;
        private readonly IHubContext<BackupHub> _hubContext;
        private readonly AgentStateService _agentState;
        private readonly int _port = 50000;
        private TcpListener? _listener;

        // Simple RBAC
        private static readonly Dictionary<string, (string Password, string Role)> _users = new()
        {
            { "admin", ("admin123", "admin") },
            { "operator", ("op123", "operator") },
            { "viewer", ("view123", "viewer") }
        };

        public ServerTUI(ILogger<ServerTUI> logger, IHubContext<BackupHub> hubContext, AgentStateService agentState)
        {
            _logger = logger;
            _hubContext = hubContext;
            _agentState = agentState;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                _listener = new TcpListener(IPAddress.Any, _port);
                _listener.Start();
                _logger.LogInformation($"Server TUI listening on port {_port}");
            }
            catch (SocketException ex)
            {
                _logger.LogError(ex, $"Server TUI failed to bind on port {_port}");
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (_listener == null) break;
                    var client = await _listener.AcceptTcpClientAsync(stoppingToken);
                    _ = HandleClientAsync(client, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error accepting TUI client");
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            string username = null;
            string role = null;

            try
            {
                await writer.WriteLineAsync("Welcome to AutoFileSystem Admin Console");

                // Auth
                while (username == null)
                {
                    await writer.WriteAsync("Username: ");
                    var user = await reader.ReadLineAsync();
                    await writer.WriteAsync("Password: ");
                    var pass = await reader.ReadLineAsync();

                    if (_users.TryGetValue(user ?? "", out var creds) && creds.Password == pass)
                    {
                        username = user;
                        role = creds.Role;
                        await writer.WriteLineAsync($"Logged in as {role}");
                        _logger.LogInformation($"User {username} logged in from {client.Client.RemoteEndPoint}");
                    }
                    else
                    {
                        await writer.WriteLineAsync("Invalid credentials.");
                    }
                }

                // Command Loop
                while (client.Connected && !token.IsCancellationRequested)
                {
                    await writer.WriteAsync($"{username}> ");
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    string[] parts = line.Split(' ', 2);
                    string cmd = parts[0].ToLower();
                    string args = parts.Length > 1 ? parts[1] : "";

                    // Audit Log
                    _logger.LogInformation($"AUDIT: {username} executed '{line}'");

                    if (cmd == "exit") break;

                    if (cmd == "clients")
                    {
                        var agents = _agentState.GetAllAgents();
                        foreach (var a in agents)
                        {
                            await writer.WriteLineAsync($"{a.ConnectionId} - {a.MachineName} ({a.IpAddress}) [{a.Status}]");
                        }
                    }
                    else if (cmd == "list" || cmd == "search" || cmd == "get" || cmd == "cd")
                    {
                        // Syntax: cmd <client-id> <args>
                        string[] subParts = args.Split(' ', 2);
                        if (subParts.Length < 1 || string.IsNullOrWhiteSpace(subParts[0]))
                        {
                            await writer.WriteLineAsync($"Usage: {cmd} <client-id> [args]");
                            continue;
                        }

                        string clientId = subParts[0];
                        string remoteArgs = subParts.Length > 1 ? subParts[1] : "";

                        // Check Permissions
                        if (role == "viewer" && cmd == "get")
                        {
                            await writer.WriteLineAsync("Access Denied: Viewers cannot download files.");
                            continue;
                        }

                        // Send to Agent
                        var tcs = new TaskCompletionSource<string>();

                        // We need a way to correlate response. For simplicity, we assume AgentStateService handles correlation via an event.
                        // However, AgentStateService is singleton. We need a transient correlation.
                        // Let's hook event temporarily or use a correlation ID pattern if supported.
                        // Current Architecture uses global events. We'll hook, verify ID, and unhook.

                        void HandleResult(string cid, string command, string output)
                        {
                            if (cid == clientId) // Simple check, ideally verify command too
                            {
                                tcs.TrySetResult(output);
                            }
                        }

                        _agentState.OnCommandResultReceived += HandleResult;

                        try
                        {
                            await _hubContext.Clients.Client(clientId).SendAsync("ExecuteCommand", cmd, remoteArgs);

                            // Wait with timeout
                            var task = await Task.WhenAny(tcs.Task, Task.Delay(10000));
                            if (task == tcs.Task)
                            {
                                await writer.WriteLineAsync(await tcs.Task);
                            }
                            else
                            {
                                await writer.WriteLineAsync("Timeout waiting for client response.");
                            }
                        }
                        finally
                        {
                            _agentState.OnCommandResultReceived -= HandleResult;
                        }
                    }
                    else if (cmd == "help")
                    {
                        await writer.WriteLineAsync("Available commands:");
                        await writer.WriteLineAsync("  clients - List connected clients");
                        await writer.WriteLineAsync("  list <id> <path> - List directory");
                        await writer.WriteLineAsync("  search <id> <pattern> - Search files");
                        await writer.WriteLineAsync("  get <id> <path> - Get file content");
                        await writer.WriteLineAsync("  cd <id> <path> - Change directory");
                        await writer.WriteLineAsync("  exit - Disconnect");
                    }
                    else
                    {
                        await writer.WriteLineAsync("Unknown command.");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in TUI session");
            }
            finally
            {
                client.Close();
            }
        }
    }
}
