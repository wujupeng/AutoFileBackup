using System;
using System.ComponentModel.DataAnnotations;

namespace AutoFileSystem.Server.Data.Entities
{
    public class BackupRecord
    {
        [Key]
        public int Id { get; set; }

        public string JobId { get; set; } // Added JobId
        public string ClientId { get; set; }
        public string ClientName { get; set; }
        public string ClientIp { get; set; }

        /// <summary>
        /// Full or Incremental
        /// </summary>
        public string TaskType { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }

        /// <summary>
        /// Success, Failed, InProgress
        /// </summary>
        public string Status { get; set; }

        public string FilePath { get; set; }
        public long FileSize { get; set; }
        public string ErrorMessage { get; set; }
    }
}
