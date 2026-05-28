using System;
using System.ComponentModel.DataAnnotations;

namespace AutoFileSystem.Server.Data.Entities
{
    public class DiskUsageRecord
    {
        [Key]
        public int Id { get; set; }

        public string ClientId { get; set; } = string.Empty;
        public string MachineName { get; set; } = string.Empty;

        public string DriveName { get; set; } = string.Empty; // C:\
        public string VolumeLabel { get; set; } = string.Empty;

        public long TotalBytes { get; set; }
        public long FreeBytes { get; set; }
        public long UsedBytes => TotalBytes - FreeBytes;

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
