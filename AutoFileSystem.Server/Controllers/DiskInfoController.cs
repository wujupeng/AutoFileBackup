using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AutoFileSystem.Server.Data;
using AutoFileSystem.Server.Data.Entities;
using System.Collections.Concurrent;

namespace AutoFileSystem.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DiskInfoController : ControllerBase
    {
        private readonly AppDbContext _dbContext;

        // Simple Rate Limiting: IP -> LastRequestTime
        private static readonly ConcurrentDictionary<string, DateTime> _rateLimit = new();
        private const int RATE_LIMIT_MS = 1000; // 1 sec

        public DiskInfoController(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet("{clientId}")]
        public async Task<IActionResult> GetClientDiskInfo(string clientId)
        {
            // Rate Limiting
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (_rateLimit.TryGetValue(ip, out var last) && (DateTime.Now - last).TotalMilliseconds < RATE_LIMIT_MS)
            {
                return StatusCode(429, "Too Many Requests");
            }
            _rateLimit[ip] = DateTime.Now;

            // Fetch latest record per drive for this client
            // Group by DriveName, Select Max Timestamp
            var latestDisks = await _dbContext.DiskUsageRecords
                .Where(d => d.ClientId == clientId)
                .GroupBy(d => d.DriveName)
                .Select(g => g.OrderByDescending(d => d.Timestamp).FirstOrDefault())
                .ToListAsync();

            if (latestDisks == null || latestDisks.Count == 0)
            {
                return NotFound("No disk info found for this client.");
            }

            return Ok(latestDisks);
        }

        [HttpGet("{clientId}/history")]
        public async Task<IActionResult> GetClientDiskHistory(string clientId, [FromQuery] int days = 30)
        {
            var cutoff = DateTime.Now.AddDays(-days);
            var history = await _dbContext.DiskUsageRecords
                .Where(d => d.ClientId == clientId && d.Timestamp >= cutoff)
                .OrderBy(d => d.Timestamp)
                .ToListAsync();

            return Ok(history);
        }
    }
}
