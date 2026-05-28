namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class AdaptiveBounds
    {
        public int MinWorker { get; init; } = 1;
        public int MaxWorker { get; init; } = Math.Clamp(Environment.ProcessorCount * 2, 4, 32);
        public int MinBufferBytes { get; init; } = 64 * 1024;
        public int MaxBufferBytes { get; init; } = 16 * 1024 * 1024;
        public int MinDebounceMs { get; init; } = 500;
        public int MaxDebounceMs { get; init; } = 10000;
    }
}
