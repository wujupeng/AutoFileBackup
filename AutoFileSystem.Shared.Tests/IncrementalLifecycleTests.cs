using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Manifest;
using AutoFileSystem.Shared.Scanning;
using AutoFileSystem.Shared.Concurrency;
using AutoFileSystem.Shared.HashCache;
using Xunit;

namespace AutoFileSystem.Shared.Tests;

public class IncrementalLifecycleTests : IDisposable
{
    private readonly string _testRoot;
    private readonly string _src;
    private readonly string _tgt;

    public IncrementalLifecycleTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), "IncrTest_" + Guid.NewGuid().ToString("N"));
        _src = Path.Combine(_testRoot, "src");
        _tgt = Path.Combine(_testRoot, "tgt");
        Directory.CreateDirectory(_src);
        Directory.CreateDirectory(_tgt);
    }

    public void Dispose()
    {
        try { Directory.Delete(_testRoot, true); } catch { }
    }

    private void WriteFile(string rel, string content)
    {
        var full = Path.Combine(_src, rel);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(full, content);
    }

    private async Task<(ManifestStore ms, HashCacheStore hc, FullScanExecutor ex, StreamScanner sc)> InitAsync()
    {
        var logger = new NullBackupLogger();
        var ms = new ManifestStore(logger);
        await ms.LoadAsync(Path.Combine(_tgt, ".backup-manifest.json"));
        ms.SetSourceRoot(_src);
        ms.SetCompareMode(CompareMode.Auto);
        var hc = new HashCacheStore(logger);
        await hc.LoadAsync(Path.Combine(_tgt, ".hashcache.json"));
        hc.SetSourceRoot(_src);
        return (ms, hc, new FullScanExecutor(logger), new StreamScanner(logger));
    }

    private ManifestStore CloneManifest(ManifestStore src)
    {
        var logger = new NullBackupLogger();
        var ms = new ManifestStore(logger);
        foreach (var kvp in src.CurrentIndex) ms.MarkCompleted(kvp.Key, kvp.Value);
        ms.SetSourceRoot(src.CurrentIndex.Count > 0 ? _src : _src);
        ms.SetCompareMode(CompareMode.Auto);
        return ms;
    }

    [Fact]
    public async Task S1_FirstBackup_AllNew()
    {
        WriteFile("a.txt", "aaa");
        WriteFile("b.txt", "bbb");
        WriteFile("sub\\c.txt", "ccc");

        var (ms, hc, ex, sc) = await InitAsync();
        var tc = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        var r = await ex.ExecuteAsync(_src, _tgt, ms, tc, sc, CompareMode.Auto, true, hc);

        Assert.Equal(3, r.Total);
        Assert.Equal(3, r.New);
        Assert.Equal(0, r.Updated);
        Assert.Equal(0, r.Skipped);
        Assert.Equal(3, r.Queued);
    }

    [Fact]
    public async Task S2_NoChange_AllSkipped()
    {
        WriteFile("a.txt", "aaa");
        WriteFile("b.txt", "bbb");

        var (ms, hc, ex, sc) = await InitAsync();
        var tc1 = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        var r1 = await ex.ExecuteAsync(_src, _tgt, ms, tc1, sc, CompareMode.Auto, true, hc);
        Assert.Equal(2, r1.New);

        var ms2 = CloneManifest(ms);
        var tc2 = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        var r2 = await ex.ExecuteAsync(_src, _tgt, ms2, tc2, sc, CompareMode.Auto, true, hc);

        Assert.Equal(2, r2.Total);
        Assert.Equal(2, r2.Skipped);
        Assert.Equal(0, r2.Queued);
    }

    [Fact]
    public async Task S3_NewFile_OnlyNewBackedUp()
    {
        WriteFile("a.txt", "aaa");

        var (ms, hc, ex, sc) = await InitAsync();
        var tc1 = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        await ex.ExecuteAsync(_src, _tgt, ms, tc1, sc, CompareMode.Auto, true, hc);

        WriteFile("b.txt", "bbb");

        var ms2 = CloneManifest(ms);
        var tc2 = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        var r = await ex.ExecuteAsync(_src, _tgt, ms2, tc2, sc, CompareMode.Auto, true, hc);

        Assert.Equal(2, r.Total);
        Assert.Equal(1, r.New);
        Assert.Equal(1, r.Skipped);
    }

    [Fact]
    public async Task S4_ModifiedFile_OnlyUpdated()
    {
        WriteFile("a.txt", "aaa");
        WriteFile("b.txt", "bbb");

        var (ms, hc, ex, sc) = await InitAsync();
        var tc1 = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        await ex.ExecuteAsync(_src, _tgt, ms, tc1, sc, CompareMode.Auto, true, hc);

        Thread.Sleep(100);
        WriteFile("a.txt", "aaa-modified");

        var ms2 = CloneManifest(ms);
        var tc2 = new IncrementalTaskChannel(1000, 0, new NullBackupLogger());
        var r = await ex.ExecuteAsync(_src, _tgt, ms2, tc2, sc, CompareMode.TimeSize, true, hc);

        Assert.Equal(2, r.Total);
        Assert.Equal(1, r.Updated);
        Assert.Equal(1, r.Skipped);
    }

    [Fact]
    public async Task S5_CorruptManifest_DegradesToFull()
    {
        WriteFile("a.txt", "aaa");
        await File.WriteAllTextAsync(Path.Combine(_tgt, ".backup-manifest.json"), "{CORRUPT");

        var ms = new ManifestStore(new NullBackupLogger());
        var loaded = await ms.LoadAsync(Path.Combine(_tgt, ".backup-manifest.json"));
        Assert.False(loaded);
    }

    [Fact]
    public async Task S6_ManifestAtomicWrite()
    {
        var (ms, _, _, _) = await InitAsync();
        ms.MarkCompleted("test.txt", new BackupFileEntry
        {
            RelativePath = "test.txt",
            Size = 100,
            LastWriteUtc = DateTime.UtcNow,
            Hash = "abc"
        });
        await ms.SaveAsync();

        var p = Path.Combine(_tgt, ".backup-manifest.json");
        Assert.True(File.Exists(p));
        Assert.False(File.Exists(p + ".tmp"));
    }

    [Fact]
    public async Task S7_ManifestBakRecovery()
    {
        var (ms, _, _, _) = await InitAsync();
        ms.MarkCompleted("a.txt", new BackupFileEntry
        {
            RelativePath = "a.txt",
            Size = 3,
            LastWriteUtc = DateTime.UtcNow,
            Hash = "hash1"
        });
        await ms.SaveAsync();

        var p = Path.Combine(_tgt, ".backup-manifest.json");
        Assert.True(File.Exists(p + ".bak"));

        await File.WriteAllTextAsync(p, "{CORRUPT");

        var ms2 = new ManifestStore(new NullBackupLogger());
        var loaded = await ms2.LoadAsync(p);

        Assert.True(loaded);
        Assert.True(ms2.CurrentIndex.ContainsKey("a.txt"));
    }
}
