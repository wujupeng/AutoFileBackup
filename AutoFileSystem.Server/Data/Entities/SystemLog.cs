using System;
using System.ComponentModel.DataAnnotations;

namespace AutoFileSystem.Server.Data.Entities
{
    public class SystemLog
    {
        [Key]
        public int Id { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.Now;

        /// <summary>
        /// Info, Warning, Error
        /// </summary>
        public string Level { get; set; }

        public string Message { get; set; }

        /// <summary>
        /// User, System, Client
        /// </summary>
        public string Source { get; set; }

        public string ClientId { get; set; }
        public string UserName { get; set; }
    }
}
