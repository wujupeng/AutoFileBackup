using System;
using System.Collections.Generic;

namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class LoadMetrics
    {
        public double CpuUsagePercent { get; init; } = -1;
        public double MemoryUsagePercent { get; init; } = -1;
        public long IoReadThroughputBytesPerSec { get; init; } = -1;
        public long IoWriteThroughputBytesPerSec { get; init; } = -1;
        public double IoLatencyMs { get; init; } = -1;
        public int QueueDepth { get; init; }
        public bool IsBackpressured { get; init; }
        public double WorkerCompletedRate { get; init; }
        public long CopyThroughputBytesPerSec { get; init; } = -1;
        public List<string> Hotspots { get; set; } = new();
        public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
        public int SampleWindowMs { get; init; } = 5000;
    }
}
