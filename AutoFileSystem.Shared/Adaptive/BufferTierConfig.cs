namespace AutoFileSystem.Shared.Adaptive
{
    public sealed class BufferTierConfig
    {
        public int SmallFileBufferBytes { get; init; } = 128 * 1024;
        public int MediumFileBufferBytes { get; init; } = 2 * 1024 * 1024;
        public int LargeFileBufferBytes { get; init; } = 4 * 1024 * 1024;
        public long SmallFileThresholdBytes { get; init; } = 1 * 1024 * 1024;
        public long LargeFileThresholdBytes { get; init; } = 64 * 1024 * 1024;
    }
}
