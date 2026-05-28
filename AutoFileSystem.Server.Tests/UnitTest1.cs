using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Server.Tests;

public class BackupComparerTests
{
    [Fact]
    public void Evaluate_ReturnsNew_WhenPreviousMissing()
    {
        var source = new BackupFileEntry
        {
            RelativePath = "a.txt",
            Size = 10,
            LastWriteUtc = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var decision = BackupComparer.Evaluate(source, null, CompareMode.Auto);

        Assert.Equal(BackupDecision.New, decision);
    }

    [Fact]
    public void Evaluate_ReturnsUnchanged_ForTimeSizeMatch()
    {
        var time = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var source = new BackupFileEntry
        {
            RelativePath = "b.txt",
            Size = 20,
            LastWriteUtc = time
        };
        var previous = new BackupFileEntry
        {
            RelativePath = "b.txt",
            Size = 20,
            LastWriteUtc = time
        };

        var decision = BackupComparer.Evaluate(source, previous, CompareMode.TimeSize);

        Assert.Equal(BackupDecision.Unchanged, decision);
    }

    [Fact]
    public void Evaluate_ReturnsUnchanged_WhenAutoHashMatches()
    {
        var source = new BackupFileEntry
        {
            RelativePath = "c.txt",
            Size = 20,
            LastWriteUtc = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            Hash = "AAA"
        };
        var previous = new BackupFileEntry
        {
            RelativePath = "c.txt",
            Size = 18,
            LastWriteUtc = new DateTime(2025, 2, 28, 0, 0, 0, DateTimeKind.Utc),
            Hash = "AAA"
        };

        var decision = BackupComparer.Evaluate(source, previous, CompareMode.Auto);

        Assert.Equal(BackupDecision.Unchanged, decision);
    }

    [Fact]
    public void Evaluate_ReturnsUpdated_WhenHashDiffers()
    {
        var source = new BackupFileEntry
        {
            RelativePath = "d.txt",
            Size = 30,
            LastWriteUtc = new DateTime(2025, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            Hash = "AAA"
        };
        var previous = new BackupFileEntry
        {
            RelativePath = "d.txt",
            Size = 30,
            LastWriteUtc = new DateTime(2025, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            Hash = "BBB"
        };

        var decision = BackupComparer.Evaluate(source, previous, CompareMode.Hash);

        Assert.Equal(BackupDecision.Updated, decision);
    }
}
