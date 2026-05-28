namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class AdaptivePolicyConfig
    {
        public bool EcoMode { get; init; }
        public AdaptiveBounds Bounds { get; init; } = new();
        public CooldownConfig Cooldown { get; init; } = new();
        public double CpuThresholdPercent { get; init; } = 85;
        public double MemoryThresholdPercent { get; init; } = 90;
        public double IoLatencyThresholdMs { get; init; } = 50;
        public double QueueThresholdRatio { get; init; } = 0.8;
        public int SampleWindowMs { get; init; } = 5000;
        public double LowLoadThresholdRatio { get; init; } = 0.5;
        public int LowLoadPersistWindows { get; init; } = 3;
        public int CpuOverloadPersistWindows { get; init; } = 2;
    }
}
