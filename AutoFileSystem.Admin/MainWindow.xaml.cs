using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using AutoFileSystem.Admin.Views;
using AutoFileSystem.Shared;
using Microsoft.AspNetCore.SignalR.Client;

namespace AutoFileSystem.Admin
{
    public partial class MainWindow : Window
    {
        private HubConnection? _hubConnection;
        
        // Data Context Properties
        public ObservableCollection<AgentInfo> Agents { get; set; } = new();
        public ObservableCollection<BackupJob> Jobs { get; set; } = new();

        // Views
        private HomeView? _homeView;
        private CreateBackupView? _createBackupView;
        private RestoreView? _restoreView;
        private AddBackupWizardView? _addBackupWizardView;
        private RestoreWizardView? _restoreWizardView;
        private SettingsView? _settingsView;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            
            AgentList.ItemsSource = Agents;

            // Jobs.Add(...) - Removed dummy job, waiting for agent to report

            // Initialize Views
            _homeView = new HomeView();
            // Important: Set DataContext of views to this window so they can bind to Jobs/Agents
            _homeView.DataContext = this;

            NavigateTo("Home");

            InitializeSignalR();
        }

        public void NavigateTo(string viewName)
        {
            switch (viewName)
            {
                case "Home":
                    if (_homeView == null) 
                    {
                        _homeView = new HomeView();
                        _homeView.DataContext = this;
                    }
                    MainContent.Content = _homeView;
                    break;
                case "CreateBackup":
                    if (_createBackupView == null)
                    {
                        _createBackupView = new CreateBackupView();
                        _createBackupView.DataContext = this;
                    }
                    MainContent.Content = _createBackupView;
                    break;
                case "AddBackupWizard":
                    // Always create new instance for wizard to reset state
                    _addBackupWizardView = new AddBackupWizardView();
                    _addBackupWizardView.DataContext = this;
                    MainContent.Content = _addBackupWizardView;
                    break;
                case "RestoreWizard":
                    _restoreWizardView = new RestoreWizardView();
                    _restoreWizardView.DataContext = this;
                    MainContent.Content = _restoreWizardView;
                    break;
                case "Restore":
                    if (_restoreView == null)
                    {
                        _restoreView = new RestoreView();
                        _restoreView.DataContext = this;
                    }
                    MainContent.Content = _restoreView;
                    break;
                case "Settings":
                    if (_settingsView == null)
                    {
                        _settingsView = new SettingsView();
                        _settingsView.DataContext = this;
                    }
                    MainContent.Content = _settingsView;
                    break;
            }
        }

        public void AddJob(BackupJob job)
        {
            Jobs.Add(job);
        }

        public async void TriggerBackup(BackupJob job)
        {
            if (Agents.Count == 0)
            {
                MessageBox.Show("No agents connected!");
                return;
            }

            // For demo, pick first agent
            var agent = Agents[0];
            Log($"Starting backup '{job.Name}' on {agent.MachineName}...");

            try
            {
                if (_hubConnection != null)
                {
                    // Pass the job info, but the agent might ignore it if it uses local config
                    // Ideally we should match the Job ID or Name
                    await _hubConnection.InvokeAsync("StartBackup", agent.ConnectionId, job);
                }
            }
            catch (Exception ex)
            {
                Log($"Error sending command: {ex.Message}");
            }
        }

        public async void StopBackup(BackupJob job)
        {
            if (Agents.Count == 0) return;
            var agent = Agents[0];
            
            try
            {
                if (_hubConnection != null)
                {
                    var cmd = new BackupCommand { CommandType = "Stop", Job = job };
                    await _hubConnection.InvokeAsync("SendCommand", agent.ConnectionId, cmd);
                    Log($"Stopping backup '{job.Name}'...");
                }
            }
            catch (Exception ex)
            {
                Log($"Error stopping backup: {ex.Message}");
            }
        }

        private async void InitializeSignalR()
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl("http://localhost:5000/backuphub")
                .WithAutomaticReconnect()
                .Build();

            _hubConnection.On<AgentInfo>("AgentRegistered", (agent) =>
            {
                Dispatcher.Invoke(() => 
                {
                    Log($"Agent Registered: {agent.MachineName}");
                    // Remove existing agent with same MachineName to avoid duplicates
                    var existing = System.Linq.Enumerable.FirstOrDefault(Agents, a => a.MachineName == agent.MachineName);
                    if (existing != null) Agents.Remove(existing);
                    Agents.Add(agent);
                    
                    // Add Agent's job to the list if available
                    if (agent.CurrentJob != null)
                    {
                         // Scope Job Name by MachineName
                         agent.CurrentJob.Name = $"{agent.CurrentJob.Name} ({agent.MachineName})";

                         // Check if job exists
                         var existingJob = System.Linq.Enumerable.FirstOrDefault(Jobs, j => j.Name == agent.CurrentJob.Name);
                         if (existingJob == null)
                         {
                             Jobs.Add(agent.CurrentJob);
                         }
                         else 
                         {
                             // Update existing
                             existingJob.SourcePath = agent.CurrentJob.SourcePath;
                             existingJob.DestinationPath = agent.CurrentJob.DestinationPath;
                             existingJob.Schedule = agent.CurrentJob.Schedule;
                             existingJob.IsRunning = agent.CurrentJob.IsRunning;
                             existingJob.NextRun = agent.CurrentJob.NextRun;
                             existingJob.Duration = agent.CurrentJob.Duration;
                             existingJob.LastRun = agent.CurrentJob.LastRun;
                             existingJob.LastResult = agent.CurrentJob.LastResult;
                         }
                    }
                });
            });

            _hubConnection.On<string, BackupJob>("BackupFinished", (connectionId, job) =>
            {
                Dispatcher.Invoke(() => 
                {
                    // Find the agent
                    var agent = System.Linq.Enumerable.FirstOrDefault(Agents, a => a.ConnectionId == connectionId);
                    if (agent != null)
                    {
                        // Update agent's current job if it matches
                        // Note: Job name from server won't have MachineName appended yet
                        // But we know it's for this agent.
                        if (agent.CurrentJob != null)
                        {
                            agent.CurrentJob.LastRun = job.LastRun;
                            agent.CurrentJob.LastResult = job.LastResult;
                            agent.CurrentJob.IsRunning = false;
                            agent.CurrentJob.Duration = job.Duration;
                            agent.CurrentJob.NextRun = job.NextRun;
                            agent.CurrentJob.SourcePath = job.SourcePath;
                            agent.CurrentJob.DestinationPath = job.DestinationPath;
                            agent.CurrentJob.Progress = 100;
                        }
                    }

                    // Update the global Jobs list
                    // We need to reconstruct the scoped name to find it
                    string scopedName = job.Name;
                    if (agent != null)
                    {
                        scopedName = $"{job.Name} ({agent.MachineName})";
                    }

                    var existingJob = System.Linq.Enumerable.FirstOrDefault(Jobs, j => j.Name == scopedName);
                    if (existingJob != null)
                    {
                        existingJob.LastRun = job.LastRun;
                        existingJob.LastResult = job.LastResult;
                        existingJob.IsRunning = false;
                        existingJob.Duration = job.Duration;
                        existingJob.NextRun = job.NextRun;
                        existingJob.SourcePath = job.SourcePath;
                        existingJob.DestinationPath = job.DestinationPath;
                        existingJob.Progress = 100;
                    }
                });
            });

            _hubConnection.On<AgentInfo>("AgentDisconnected", (agent) =>
            {
                Dispatcher.Invoke(() => 
                {
                    Log($"Agent Disconnected: {agent.MachineName}");
                     var existing = System.Linq.Enumerable.FirstOrDefault(Agents, a => a.MachineName == agent.MachineName);
                    if (existing != null) existing.Status = AgentStatus.Offline;
                });
            });

            _hubConnection.On<List<AgentInfo>>("AgentList", (list) =>
            {
                Dispatcher.Invoke(() =>
                {
                    Agents.Clear();
                    foreach (var a in list) 
                    {
                        Agents.Add(a);
                        // Add Agent's job to the list if available
                        if (a.CurrentJob != null)
                        {
                             // Scope Job Name by MachineName
                             a.CurrentJob.Name = $"{a.CurrentJob.Name} ({a.MachineName})";

                             var existingJob = System.Linq.Enumerable.FirstOrDefault(Jobs, j => j.Name == a.CurrentJob.Name);
                             if (existingJob == null)
                             {
                                 Jobs.Add(a.CurrentJob);
                             }
                             else
                             {
                                 // Update existing
                                 existingJob.SourcePath = a.CurrentJob.SourcePath;
                                 existingJob.DestinationPath = a.CurrentJob.DestinationPath;
                                 existingJob.Schedule = a.CurrentJob.Schedule;
                                 existingJob.IsRunning = a.CurrentJob.IsRunning;
                                 existingJob.NextRun = a.CurrentJob.NextRun;
                                 existingJob.Duration = a.CurrentJob.Duration;
                                 existingJob.LastRun = a.CurrentJob.LastRun;
                                 existingJob.LastResult = a.CurrentJob.LastResult;
                             }
                        }
                    }
                    Log($"Loaded {list.Count} agents.");
                });
            });

            _hubConnection.On<string, BackupProgress>("ProgressUpdated", (connId, progress) =>
            {
                Dispatcher.Invoke(() =>
                {
                   Log($"[{connId}] Progress: {progress.Percentage:F1}% - {progress.CurrentFile}");
                   
                   // Find Agent to get MachineName
                   var agent = System.Linq.Enumerable.FirstOrDefault(Agents, a => a.ConnectionId == connId);
                   string machineNameSuffix = agent != null ? $" ({agent.MachineName})" : "";

                   // Match by Job Name + Suffix
                   // Since progress might not have job name, we assume it matches the agent's job
                   var job = System.Linq.Enumerable.FirstOrDefault(Jobs, j => j.Name.EndsWith(machineNameSuffix));
                   
                   if (job != null)
                   {
                       job.Progress = progress.Percentage;
                       job.LastResult = $"Running: {progress.Percentage:F0}%";
                       job.IsRunning = true;

                       if (progress.Percentage >= 100 || progress.CurrentFile == "Finished")
                       {
                           job.IsRunning = false;
                           job.LastResult = "Success";
                           job.Progress = 100;
                       }
                   }
                });
            });

            _hubConnection.On<string, BackupJob>("BackupStarted", (connId, job) =>
            {
                Dispatcher.Invoke(() =>
                {
                    Log($"Backup Started on {connId}: {job.Name}");
                    
                    var agent = System.Linq.Enumerable.FirstOrDefault(Agents, a => a.ConnectionId == connId);
                    string scopedName = agent != null ? $"{job.Name} ({agent.MachineName})" : job.Name;

                    var existing = System.Linq.Enumerable.FirstOrDefault(Jobs, j => j.Name == scopedName);
                    if (existing == null)
                    {
                        job.Name = scopedName; // Update name to scoped
                        job.IsRunning = true;
                        Jobs.Insert(0, job); // Add to top
                    }
                    else
                    {
                        existing.LastRun = job.LastRun;
                        existing.LastResult = "Running...";
                        existing.IsRunning = true;
                    }
                });
            });

            try
            {
                await _hubConnection.StartAsync();
                Log("Connected to Server.");
                await _hubConnection.InvokeAsync("RegisterAdmin");
            }
            catch (Exception ex)
            {
                Log($"Connection failed: {ex.Message}");
            }
        }

        private void Log(string message)
        {
            // If HomeView is active, log to it
            // Ideally we should have a centralized log service, but for now:
            if (_homeView != null)
            {
                _homeView.AppendLog($"{DateTime.Now:HH:mm:ss} - {message}\n");
            }
        }

        // Navigation Handlers
        private void NavHome_Click(object sender, RoutedEventArgs e) => NavigateTo("Home");
        private void NavNewBackup_Click(object sender, RoutedEventArgs e) => NavigateTo("CreateBackup");
        private void NavRestore_Click(object sender, RoutedEventArgs e) => NavigateTo("Restore");
        private void NavSettings_Click(object sender, RoutedEventArgs e) => NavigateTo("Settings");
    }
}
