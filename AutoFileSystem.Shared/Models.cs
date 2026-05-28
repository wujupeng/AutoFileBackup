using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AutoFileSystem.Shared
{
    public class UserAccount
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty; // Simple SHA256 for now
        public string Role { get; set; } = "User"; // "Admin", "User"
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class AgentInfo
    {
        public string ConnectionId { get; set; } = string.Empty;
        public string AgentUniqueId { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;
        public string OSVersion { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public DateTime LastSeen { get; set; }
        public AgentStatus Status { get; set; }
        public string GroupName { get; set; } = "Default"; // Default group
        public string Remark { get; set; } = string.Empty;
        public BackupJob? CurrentJob { get; set; } // Deprecated: Use Jobs list
        public List<BackupJob> Jobs { get; set; } = new List<BackupJob>(); // Support multiple jobs
    }

    public enum AgentStatus
    {
        Offline,
        Online,
        Busy
    }

    public class BackupJob : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public string Id { get; set; } = Guid.NewGuid().ToString();

        private string _name = "New Backup";
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        private string _sourcePath = string.Empty;
        public string SourcePath
        {
            get => _sourcePath;
            set { _sourcePath = value; OnPropertyChanged(); }
        }

        private string _destinationPath = string.Empty;
        public string DestinationPath
        {
            get => _destinationPath;
            set { _destinationPath = value; OnPropertyChanged(); }
        }

        private string _schedule = string.Empty;
        public string Schedule
        {
            get => _schedule;
            set { _schedule = value; OnPropertyChanged(); }
        }

        private DateTime _lastRun;
        public DateTime LastRun
        {
            get => _lastRun;
            set { _lastRun = value; OnPropertyChanged(); }
        }

        private string _lastResult = "Never";
        public string LastResult
        {
            get => _lastResult;
            set { _lastResult = value; OnPropertyChanged(); }
        }

        private double _progress = 0;
        public double Progress
        {
            get => _progress;
            set { _progress = value; OnPropertyChanged(); }
        }

        private bool _isRunning = false;
        public bool IsRunning
        {
            get => _isRunning;
            set { _isRunning = value; OnPropertyChanged(); }
        }

        private string _duration = "-";
        public string Duration
        {
            get => _duration;
            set { _duration = value; OnPropertyChanged(); }
        }

        private DateTime? _nextRun;
        public DateTime? NextRun
        {
            get => _nextRun;
            set { _nextRun = value; OnPropertyChanged(); }
        }

        // Configuration Fields
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public int FrequencyMinutes { get; set; } = 10;
        public bool Incremental { get; set; } = false;
        public int SourceType { get; set; } = 1; // 0=File, 1=Folder
        public bool AutoStart { get; set; } = false;
    }

    public class BackupProgress
    {
        public string JobId { get; set; } = string.Empty;
        public long ProcessedBytes { get; set; }
        public long TotalBytes { get; set; }
        public int ProcessedFiles { get; set; }
        public int TotalFiles { get; set; }
        public double Percentage => TotalBytes > 0
            ? (double)ProcessedBytes / TotalBytes * 100
            : TotalFiles > 0
                ? (double)ProcessedFiles / TotalFiles * 100
                : ProcessedFiles > 0
                    ? Math.Min(99.0, ProcessedFiles * 1.0)
                    : 0;
        public string CurrentFile { get; set; } = string.Empty;
    }

    public class BackupAlarm
    {
        public string JobId { get; set; } = string.Empty;
        public string JobName { get; set; } = string.Empty;
        public string ErrorCode { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Trace { get; set; } = string.Empty;
        public string EnvInfo { get; set; } = string.Empty;
        public string Severity { get; set; } = "High";
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }

    // Command from Server to Agent
    public class BackupCommand
    {
        public string CommandType { get; set; } = "Start"; // Start, Stop, UpdateConfig, CreateTask, DeleteTask, GetDrives, GetDirectory, ExecuteCommand
        public BackupJob? Job { get; set; }
        public string? Payload { get; set; } // Generic payload (e.g. path for file browser)
    }

    public class RemoteDriveInfo
    {
        public string Name { get; set; } = string.Empty; // C:\
        public string VolumeLabel { get; set; } = string.Empty;
        public string DriveType { get; set; } = string.Empty;
        public string TotalSize { get; set; } = string.Empty; // Formatted string for display
        public string FreeSpace { get; set; } = string.Empty; // Formatted string for display

        // Added raw bytes for calculations
        public long TotalBytes { get; set; }
        public long FreeBytes { get; set; }
    }

    public class RemoteFileSystemEntry
    {
        public string Name { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public bool IsDirectory { get; set; }
        public long Size { get; set; }
        public DateTime LastModified { get; set; }
    }

    /// <summary>
    /// SignalR command envelope for unified message structure.
    /// </summary>
    public class CommandEnvelope
    {
        public string Type { get; set; } = string.Empty;
        public string AgentId { get; set; } = string.Empty;
        public Dictionary<string, object?> Payload { get; set; } = new();
    }

    public class RemoteControlCommand
    {
        public string Type { get; set; } = string.Empty;
        public string? AgentId { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public string? Text { get; set; }
        public string? Key { get; set; }
        public string? Button { get; set; }
        public List<RemoteControlStep>? Steps { get; set; }
    }

    public class RemoteControlStep
    {
        public string Action { get; set; } = string.Empty;
        public string? Target { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public string? Text { get; set; }
    }

    public class RemoteStreamOptions
    {
        public int Fps { get; set; } = 10;
        public int JpegQuality { get; set; } = 60;
        public int MonitorIndex { get; set; } = 0;
    }
}
