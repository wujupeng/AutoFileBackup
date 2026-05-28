namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class CooldownConfig
    {
        public int WorkerCountCooldownMs { get; init; } = 30000;
        public int BufferSizeCooldownMs { get; init; } = 15000;
        public int DebounceCooldownMs { get; init; } = 60000;
    }
}
