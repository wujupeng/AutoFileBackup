using System.Collections.Concurrent;
using System.Text.Json;
using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR;
using AutoFileSystem.Server.Hubs;
using Microsoft.Extensions.DependencyInjection;
using AutoFileSystem.Server.Data;
using AutoFileSystem.Server.Data.Entities;

namespace AutoFileSystem.Server.Services
{
    public class AgentStateService
    {
        private readonly IHubContext<BackupHub> _hubContext;
        private readonly IServiceScopeFactory _scopeFactory;
        private Timer _offlineCheckTimer;

        // Store agents by ConnectionId
        private readonly ConcurrentDictionary<string, AgentInfo> _agents = new();

        // Store group assignments: MachineName -> GroupName
        private ConcurrentDictionary<string, string> _machineGroups = new();
        private readonly string _groupConfigPath;

        // Store persistent groups (to keep them even if empty)
        private HashSet<string> _persistentGroups = new();
        private readonly string _persistentGroupsPath;

        private ConcurrentDictionary<string, string> _machineRemarks = new();
        private readonly string _remarkConfigPath;

        public event Action? OnChange;

        // Remote Interaction Events
        public event Action<string, List<RemoteDriveInfo>>? OnDrivesReceived;
        public event Action<string, string, List<RemoteFileSystemEntry>>? OnDirectoryReceived;
        public event Action<string, string, string>? OnCommandResultReceived;

        public AgentStateService(IHubContext<BackupHub> hubContext, IServiceScopeFactory scopeFactory)
        {
            _hubContext = hubContext;
            _scopeFactory = scopeFactory;
            _groupConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "machine_groups.json");
            _persistentGroupsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "groups.json");
            _remarkConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "machine_remarks.json");
            LoadGroups();
            LoadPersistentGroups();
            LoadRemarks();

            // Check for offline agents every 1 minute
            _offlineCheckTimer = new Timer(CheckOfflineAgents, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
        }

        private async void CheckOfflineAgents(object? state)
        {
            try
            {
                var threshold = DateTime.Now.AddMinutes(-2); // 2 Minutes Timeout
                bool changed = false;

                foreach (var agent in _agents.Values)
                {
                    if (agent.Status != AgentStatus.Offline && agent.LastSeen < threshold)
                    {
                        agent.Status = AgentStatus.Offline;
                        changed = true;

                        // Notify Admins
                        await _hubContext.Clients.Group("Admins").SendAsync("AgentOffline", new
                        {
                            MachineName = agent.MachineName,
                            OfflineTime = DateTime.Now,
                            Suggestion = "Check network connection or restart client service."
                        });

                        // Log to DB
                        try
                        {
                            using (var scope = _scopeFactory.CreateScope())
                            {
                                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                                db.SystemLogs.Add(new SystemLog
                                {
                                    Timestamp = DateTime.Now,
                                    Level = "Warning",
                                    Message = $"Agent {agent.MachineName} ({agent.IpAddress}) went offline (timeout).",
                                    Source = "System",
                                    ClientId = agent.ConnectionId,
                                    UserName = "System"
                                });
                                await db.SaveChangesAsync();
                            }
                        }
                        catch (Exception logEx)
                        {
                            Console.WriteLine($"Error logging offline event: {logEx.Message}");
                        }
                    }
                }

                if (changed) NotifyStateChanged();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in offline check: {ex.Message}");
            }
        }

        public IEnumerable<AgentInfo> GetAllAgents() => _agents.Values;

        public void AddOrUpdateAgent(string connectionId, AgentInfo agent)
        {
            var duplicateKeys = new List<string>();
            if (!string.IsNullOrWhiteSpace(agent.AgentUniqueId))
            {
                duplicateKeys.AddRange(_agents
                    .Where(kv => kv.Key != connectionId && string.Equals(kv.Value.AgentUniqueId, agent.AgentUniqueId, StringComparison.OrdinalIgnoreCase))
                    .Select(kv => kv.Key));
            }
            else if (!string.IsNullOrWhiteSpace(agent.MachineName))
            {
                duplicateKeys.AddRange(_agents
                    .Where(kv => kv.Key != connectionId && string.Equals(kv.Value.MachineName, agent.MachineName, StringComparison.OrdinalIgnoreCase))
                    .Select(kv => kv.Key));
            }
            foreach (var dupKey in duplicateKeys.Distinct())
            {
                _agents.TryRemove(dupKey, out _);
            }

            // Restore group from persistence
            if (_machineGroups.TryGetValue(agent.MachineName, out var groupName))
            {
                agent.GroupName = groupName;
            }
            else
            {
                // If no group assigned, ensure it has default
                if (string.IsNullOrEmpty(agent.GroupName)) agent.GroupName = "Default";
            }

            if (_machineRemarks.TryGetValue(agent.MachineName, out var remark))
            {
                agent.Remark = remark;
            }
            else if (!string.IsNullOrWhiteSpace(agent.Remark))
            {
                _machineRemarks[agent.MachineName] = agent.Remark.Trim();
                SaveRemarks();
            }

            _agents.AddOrUpdate(connectionId, agent, (key, oldValue) => agent);
            NotifyStateChanged();
        }

        public void SetAgentGroup(string machineName, string groupName)
        {
            _machineGroups[machineName] = groupName;

            // Add to persistent groups if not default
            if (!string.IsNullOrEmpty(groupName) && groupName != "Default")
            {
                if (!_persistentGroups.Contains(groupName))
                {
                    _persistentGroups.Add(groupName);
                    SavePersistentGroups();
                }
            }

            // Update live agents
            foreach (var agent in _agents.Values.Where(a => a.MachineName == machineName))
            {
                agent.GroupName = groupName;
            }

            SaveGroups();
            NotifyStateChanged();
        }

        public void SetAgentRemark(string machineName, string remark)
        {
            if (string.IsNullOrWhiteSpace(machineName)) return;
            var value = remark?.Trim() ?? "";
            if (string.IsNullOrEmpty(value))
            {
                _machineRemarks.TryRemove(machineName, out _);
            }
            else
            {
                _machineRemarks[machineName] = value;
            }

            foreach (var agent in _agents.Values.Where(a => a.MachineName == machineName))
            {
                agent.Remark = value;
            }

            SaveRemarks();
            NotifyStateChanged();
        }

        public void AddGroup(string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName)) return;
            if (!_persistentGroups.Contains(groupName))
            {
                _persistentGroups.Add(groupName);
                SavePersistentGroups();
                NotifyStateChanged();
            }
        }

        public void RemoveGroup(string groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName)) return;
            if (_persistentGroups.Contains(groupName))
            {
                _persistentGroups.Remove(groupName);
                SavePersistentGroups();
                NotifyStateChanged();
            }
        }

        public List<string> GetKnownGroups()
        {
            var groups = new HashSet<string>(_persistentGroups);

            // Add currently used groups
            foreach (var g in _machineGroups.Values)
            {
                groups.Add(g);
            }

            var defaults = new[] { "Default", "宁德时代线", "上汽线", "戴姆勒线", "长安线" };
            foreach (var d in defaults)
            {
                groups.Add(d);
            }
            return groups.OrderBy(g => g).ToList();
        }

        private void LoadGroups()
        {
            try
            {
                if (File.Exists(_groupConfigPath))
                {
                    var json = File.ReadAllText(_groupConfigPath);
                    var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (loaded != null)
                    {
                        _machineGroups = new ConcurrentDictionary<string, string>(loaded);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading groups: {ex.Message}");
            }
        }

        private void SaveGroups()
        {
            try
            {
                var json = JsonSerializer.Serialize(_machineGroups, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_groupConfigPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving groups: {ex.Message}");
            }
        }

        private void LoadRemarks()
        {
            try
            {
                if (File.Exists(_remarkConfigPath))
                {
                    var json = File.ReadAllText(_remarkConfigPath);
                    var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (loaded != null)
                    {
                        _machineRemarks = new ConcurrentDictionary<string, string>(loaded);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading remarks: {ex.Message}");
            }
        }

        private void SaveRemarks()
        {
            try
            {
                var json = JsonSerializer.Serialize(_machineRemarks, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_remarkConfigPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving remarks: {ex.Message}");
            }
        }

        private void LoadPersistentGroups()
        {
            try
            {
                if (File.Exists(_persistentGroupsPath))
                {
                    var json = File.ReadAllText(_persistentGroupsPath);
                    var loaded = JsonSerializer.Deserialize<HashSet<string>>(json);
                    if (loaded != null)
                    {
                        _persistentGroups = loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading persistent groups: {ex.Message}");
            }
        }

        private void SavePersistentGroups()
        {
            try
            {
                var json = JsonSerializer.Serialize(_persistentGroups, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_persistentGroupsPath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving persistent groups: {ex.Message}");
            }
        }

        public AgentInfo? RemoveAgent(string connectionId)
        {
            if (_agents.TryRemove(connectionId, out var agent))
            {
                NotifyStateChanged();
                return agent;
            }
            return null;
        }

        public AgentInfo? GetAgent(string connectionId)
        {
            _agents.TryGetValue(connectionId, out var agent);
            return agent;
        }

        public void NotifyStateChanged() => OnChange?.Invoke();

        public void TriggerDrivesReceived(string connectionId, List<RemoteDriveInfo> drives)
            => OnDrivesReceived?.Invoke(connectionId, drives);

        public void TriggerDirectoryReceived(string connectionId, string path, List<RemoteFileSystemEntry> entries)
            => OnDirectoryReceived?.Invoke(connectionId, path, entries);

        public void TriggerCommandResultReceived(string connectionId, string command, string output)
            => OnCommandResultReceived?.Invoke(connectionId, command, output);
    }
}
