using AutoFileSystem.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoFileSystem.Server.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<BackupRecord> BackupRecords { get; set; }
        public DbSet<SystemLog> SystemLogs { get; set; }
        public DbSet<DiskUsageRecord> DiskUsageRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure BackupRecord
            modelBuilder.Entity<BackupRecord>()
                .HasIndex(b => b.ClientId);
            modelBuilder.Entity<BackupRecord>()
                .HasIndex(b => b.StartTime);

            // Configure SystemLog
            modelBuilder.Entity<SystemLog>()
                .HasIndex(l => l.Timestamp);
            modelBuilder.Entity<SystemLog>()
                .HasIndex(l => l.Level);

            // Configure DiskUsageRecord
            modelBuilder.Entity<DiskUsageRecord>()
                .HasIndex(d => d.ClientId);
            modelBuilder.Entity<DiskUsageRecord>()
                .HasIndex(d => d.Timestamp);
        }
    }
}
