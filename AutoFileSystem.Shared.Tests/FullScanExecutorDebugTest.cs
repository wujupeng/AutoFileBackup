using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Manifest;
using AutoFileSystem.Shared.Scanning;
using AutoFileSystem.Shared.Concurrency;
using AutoFileSystem.Shared.HashCache;
using Xunit;

namespace AutoFileSystem.Shared.Tests;

public class FullScanExecutorDebugTest : IDisposable
{
    private readonly string _testRoot = Path.Combine(Path.GetTempPath(), "FSEDbg_" + Guid.NewGuid().ToString("N"));

    public FullScanExecutorDebugTest() { Directory.CreateDirectory(_testRoot); }
    public void Dispose() { try { Directory.Delete(_testRoot, true); } catch { } }

    [Fact]
    public async Task FullScan_FirstBackup_ReturnsNew()
    {
        var src = Path.Combine(_testRoot, "src");
        var tgt = Path.Combine(_testRoot, "tgt");
        Directory.CreateDirectory(src);
        Directory.CreateDirectory(tgt);
        File.WriteAllText(Path.Combine(src, "a.txt"), "aaa");
        File.WriteAllText(Path.Combine(src, "b.txt"), "bbb");
        Directory.CreateDirectory(Path.Combine(src, "sub"));
        File.WriteAllText(Path.Combine(src, "sub", "c.txt"), "ccc");

        var logger = new TestLogger();
        var manifestStore = new ManifestStore(logger);
        await manifestStore.LoadAsync(Path.Combine(tgt, ".backup-manifest.json"));
        manifestStore.SetSourceRoot(src);
        manifestStore.SetCompareMode(CompareMode.Auto);

        var hashCacheStore = new HashCacheStore(logger);
        await hashCacheStore.LoadAsync(Path.Combine(tgt, ".hashcache.json"));
        hashCacheStore.SetSourceRoot(src);

        var taskChannel = new IncrementalTaskChannel(1000, 0, logger);
        var scanner = new StreamScanner(logger);
        var executor = new FullScanExecutor(logger);

        var result = await executor.ExecuteAsync(src, tgt, manifestStore, taskChannel, scanner,
            CompareMode.Auto, true, hashCacheStore);

        Assert.Equal(3, result.Total);
        Assert.Equal(3, result.New);
        Assert.Equal(0, result.Updated);
        Assert.Equal(0, result.Skipped);
        Assert.Equal(3, result.Queued);
    }

    private sealed class TestLogger : IBackupLogger
    {
        public readonly List<string> Messages = new();
        public void Log(BackupLogLevel level, string message)
        {
            Messages.Add($"[{level}] {message}");
            System.Diagnostics.Debug.WriteLine($"[{level}] {message}");
        }
    }
}
