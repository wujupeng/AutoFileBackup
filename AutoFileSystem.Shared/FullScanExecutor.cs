using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;
using AutoFileSystem.Shared.Concurrency;
using AutoFileSystem.Shared.Manifest;
using AutoFileSystem.Shared.Scanning;

namespace AutoFileSystem.Shared.Scanning
{
    public sealed class FullScanExecutor
    {
        private readonly IBackupLogger _logger;

        public FullScanExecutor(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
        }

        public async Task<FullScanResult> ExecuteAsync(
            string sourceRoot,
            string targetRoot,
            ManifestStore manifestStore,
            IncrementalTaskChannel taskChannel,
            StreamScanner streamScanner,
            CompareMode compareMode = CompareMode.Auto,
            bool enableHashWhenUncertain = true,
            HashCache.HashCacheStore? hashCacheStore = null,
            CancellationToken cancellationToken = default)
        {
            var result = new FullScanResult();

            try
            {
                await foreach (var sourceFile in streamScanner.EnumerateFilesAsync(sourceRoot, cancellationToken))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var relativePath = BackupEngineHelpers.GetRelativePath(sourceRoot, sourceFile);
                    var previousEntry = manifestStore.Lookup(relativePath);
                    var sourceInfo = new FileInfo(sourceFile);
                    var targetFilePath = Path.Combine(targetRoot, relativePath);
                    result.Total++;

                    var decision = IncrementalEvaluator.Evaluate(
                        sourceInfo, targetFilePath, previousEntry,
                        compareMode, enableHashWhenUncertain, hashCacheStore,
                        out _);

                    switch (decision)
                    {
                        case BackupDecision.New:
                            result.New++;
                            result.Queued++;
                            taskChannel.TryWrite(new IncrementalTask
                            {
                                SourceFilePath = sourceFile,
                                TargetFilePath = targetFilePath,
                                RelativePath = relativePath,
                                FileSize = sourceInfo.Exists ? sourceInfo.Length : 0,
                                Decision = BackupDecision.New
                            });
                            break;

                        case BackupDecision.Updated:
                            result.Updated++;
                            result.Queued++;
                            taskChannel.TryWrite(new IncrementalTask
                            {
                                SourceFilePath = sourceFile,
                                TargetFilePath = targetFilePath,
                                RelativePath = relativePath,
                                FileSize = sourceInfo.Exists ? sourceInfo.Length : 0,
                                Decision = BackupDecision.Updated
                            });
                            break;

                        case BackupDecision.Unchanged:
                            result.Skipped++;
                            if (previousEntry != null)
                            {
                                manifestStore.MarkCompleted(relativePath, previousEntry);
                            }
                            break;
                    }
                }

                _logger.Log(BackupLogLevel.Info, $"FullScanExecutor: Scan complete. Total={result.Total} New={result.New} Updated={result.Updated} Skipped={result.Skipped} Queued={result.Queued}");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.Log(BackupLogLevel.Error, $"FullScanExecutor: Source directory inaccessible: {ex.Message}");
            }
            catch (DirectoryNotFoundException ex)
            {
                _logger.Log(BackupLogLevel.Error, $"FullScanExecutor: Source directory not found: {ex.Message}");
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"FullScanExecutor: Unexpected error: {ex.Message}");
            }

            return result;
        }
    }
}
