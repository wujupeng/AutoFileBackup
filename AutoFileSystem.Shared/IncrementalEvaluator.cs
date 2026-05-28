using System;
using System.IO;
using System.Security.Cryptography;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.HashCache;
using AutoFileSystem.Shared.Adaptive;

namespace AutoFileSystem.Shared.Backup
{
    public sealed class FullScanResult
    {
        public int Total { get; set; }
        public int New { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
        public int Queued { get; set; }
    }

    public static class IncrementalEvaluator
    {
        public static BackupDecision Evaluate(
            FileInfo sourceInfo,
            string targetFile,
            BackupFileEntry? previousEntry,
            CompareMode compareMode,
            bool enableHashWhenUncertain,
            HashCacheStore? hashCacheStore,
            out string? computedSourceHash,
            bool enablePartialHash = false,
            long partialHashThresholdBytes = 10 * 1024 * 1024)
        {
            computedSourceHash = null;

            if (previousEntry == null)
            {
                return File.Exists(targetFile) ? BackupDecision.Updated : BackupDecision.New;
            }

            if (enablePartialHash && compareMode == CompareMode.Auto && sourceInfo.Length > partialHashThresholdBytes)
            {
                var partialHash = PartialHash.ComputePartialHash(sourceInfo.FullName, sourceInfo.Length);
                if (!string.IsNullOrEmpty(partialHash) && !string.IsNullOrEmpty(previousEntry.Hash))
                {
                    if (string.Equals(partialHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase))
                    {
                        computedSourceHash = partialHash;
                        return BackupDecision.Unchanged;
                    }
                }
            }

            var metadataChanged = IsMetadataChanged(sourceInfo, previousEntry);

            if (compareMode == CompareMode.TimeSize)
            {
                return metadataChanged ? BackupDecision.Updated : BackupDecision.Unchanged;
            }

            if (compareMode == CompareMode.Hash)
            {
                if (hashCacheStore != null)
                {
                    var cached = hashCacheStore.Lookup(previousEntry.RelativePath, sourceInfo.Length, sourceInfo.LastWriteTimeUtc);
                    if (cached != null)
                    {
                        computedSourceHash = cached.Hash;
                        if (!string.IsNullOrWhiteSpace(previousEntry.Hash))
                        {
                            return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                                ? BackupDecision.Unchanged
                                : BackupDecision.Updated;
                        }
                        return BackupDecision.Updated;
                    }
                }

                computedSourceHash = ComputeHash(sourceInfo.FullName);

                if (hashCacheStore != null && computedSourceHash != null)
                {
                    hashCacheStore.Update(previousEntry.RelativePath, new HashCacheEntry
                    {
                        RelativePath = previousEntry.RelativePath,
                        Size = sourceInfo.Length,
                        LastWriteUtc = sourceInfo.LastWriteTimeUtc,
                        Hash = computedSourceHash
                    });
                }

                if (!string.IsNullOrWhiteSpace(previousEntry.Hash))
                {
                    return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                        ? BackupDecision.Unchanged
                        : BackupDecision.Updated;
                }
                return BackupDecision.Updated;
            }

            if (!metadataChanged)
            {
                return BackupDecision.Unchanged;
            }

            if (!enableHashWhenUncertain || string.IsNullOrWhiteSpace(previousEntry.Hash))
            {
                return BackupDecision.Updated;
            }

            if (hashCacheStore != null)
            {
                var cached2 = hashCacheStore.Lookup(previousEntry.RelativePath, sourceInfo.Length, sourceInfo.LastWriteTimeUtc);
                if (cached2 != null)
                {
                    computedSourceHash = cached2.Hash;
                    return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                        ? BackupDecision.Unchanged
                        : BackupDecision.Updated;
                }
            }

            computedSourceHash = ComputeHash(sourceInfo.FullName);

            if (hashCacheStore != null && computedSourceHash != null)
            {
                hashCacheStore.Update(previousEntry.RelativePath, new HashCacheEntry
                {
                    RelativePath = previousEntry.RelativePath,
                    Size = sourceInfo.Length,
                    LastWriteUtc = sourceInfo.LastWriteTimeUtc,
                    Hash = computedSourceHash
                });
            }

            return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                ? BackupDecision.Unchanged
                : BackupDecision.Updated;
        }

        public static bool IsMetadataChanged(FileInfo sourceInfo, BackupFileEntry previousEntry)
        {
            return sourceInfo.Length != previousEntry.Size || sourceInfo.LastWriteTimeUtc != previousEntry.LastWriteUtc;
        }

        public static string ComputeHash(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha.ComputeHash(stream);
            return BackupEngineHelpers.ToHexString(hash);
        }
    }
}
