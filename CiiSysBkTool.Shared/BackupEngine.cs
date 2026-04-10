using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace CiiSysBkTool.Shared.Backup
{
    /// <summary>
    /// Backup execution mode.
    /// </summary>
    public enum BackupMode
    {
        Full,
        Incremental
    }

    /// <summary>
    /// File compare strategy selector.
    /// </summary>
    public enum CompareMode
    {
        Auto,
        TimeSize,
        Hash
    }

    /// <summary>
    /// Compare decision for a file.
    /// </summary>
    public enum BackupDecision
    {
        New,
        Updated,
        Unchanged
    }

    /// <summary>
    /// Log level for backup pipeline.
    /// </summary>
    public enum BackupLogLevel
    {
        Trace = 0,
        Info = 1,
        Warn = 2,
        Error = 3
    }

    /// <summary>
    /// Minimal logging interface for backup engine.
    /// </summary>
    public interface IBackupLogger
    {
        void Log(BackupLogLevel level, string message);
    }

    /// <summary>
    /// No-op logger implementation.
    /// </summary>
    public sealed class NullBackupLogger : IBackupLogger
    {
        public void Log(BackupLogLevel level, string message)
        {
        }
    }

    /// <summary>
    /// Basic file logger for backup engine.
    /// </summary>
    public sealed class FileBackupLogger : IBackupLogger
    {
        private readonly BackupLogLevel _minLevel;
        private readonly string _filePath;
        private readonly object _gate = new();

        public FileBackupLogger(string filePath, BackupLogLevel minLevel = BackupLogLevel.Info)
        {
            _filePath = filePath;
            _minLevel = minLevel;
        }

        public void Log(BackupLogLevel level, string message)
        {
            if (level < _minLevel) return;
            var line = $"{DateTime.UtcNow:O} [{level}] {message}";
            lock (_gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_filePath))!);
                File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }
    }

    /// <summary>
    /// Strategy interface for file comparison.
    /// </summary>
    public interface IFileCompareStrategy
    {
        bool IsChanged(FileInfo source, FileInfo target);
    }

    /// <summary>
    /// Compare by last write time and size.
    /// </summary>
    public sealed class TimeSizeCompareStrategy : IFileCompareStrategy
    {
        public bool IsChanged(FileInfo source, FileInfo target)
        {
            return source.Length != target.Length || source.LastWriteTimeUtc != target.LastWriteTimeUtc;
        }
    }

    /// <summary>
    /// Compare by SHA256 hash.
    /// </summary>
    public sealed class HashCompareStrategy : IFileCompareStrategy
    {
        public bool IsChanged(FileInfo source, FileInfo target)
        {
            var sourceHash = ComputeHash(source.FullName);
            var targetHash = ComputeHash(target.FullName);
            return !string.Equals(sourceHash, targetHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string ComputeHash(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha.ComputeHash(stream);
            return BackupEngineHelpers.ToHexString(hash);
        }
    }

    /// <summary>
    /// Manifest entry for a single file.
    /// </summary>
    public sealed class BackupFileEntry
    {
        public string RelativePath { get; set; } = "";
        public long Size { get; set; }
        public DateTime LastWriteUtc { get; set; }
        public string? Hash { get; set; }
    }

    /// <summary>
    /// Manifest saved in target directory.
    /// </summary>
    public sealed class BackupManifest
    {
        public string Version { get; set; } = "1.0";
        public string SourceRoot { get; set; } = "";
        public DateTime LastBackupUtc { get; set; }
        public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
        public List<BackupFileEntry> Files { get; set; } = new();
    }

    /// <summary>
    /// Backup execution report.
    /// </summary>
    public sealed class BackupReport
    {
        public DateTime StartedAtUtc { get; set; }
        public DateTime FinishedAtUtc { get; set; }
        public string SourceRoot { get; set; } = "";
        public string TargetRoot { get; set; } = "";
        public string Mode { get; set; } = "";
        public string CompareStrategy { get; set; } = "";
        public BackupReportSummary Summary { get; set; } = new();
        public BackupReportDetails Details { get; set; } = new();
    }

    /// <summary>
    /// Summary section of report.
    /// </summary>
    public sealed class BackupReportSummary
    {
        public int Total { get; set; }
        public int Copied { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public double TotalSeconds { get; set; }
    }

    /// <summary>
    /// Details section of report.
    /// </summary>
    public sealed class BackupReportDetails
    {
        public List<string> Added { get; set; } = new();
        public List<string> Updated { get; set; } = new();
        public List<string> Skipped { get; set; } = new();
        public List<BackupFailure> Failed { get; set; } = new();
    }

    /// <summary>
    /// Failure record for a specific file.
    /// </summary>
    public sealed class BackupFailure
    {
        public BackupFailure(string path, string error)
        {
            Path = path;
            Error = error;
        }

        public string Path { get; }
        public string Error { get; }
    }

    /// <summary>
    /// Options for backup engine.
    /// </summary>
    public sealed class BackupEngineOptions
    {
        public string SourcePath { get; set; } = "";
        public string TargetPath { get; set; } = "";
        public BackupMode Mode { get; set; } = BackupMode.Incremental;
        public CompareMode CompareMode { get; set; } = CompareMode.TimeSize;
        public string? ManifestPath { get; set; }
        public string? ReportPath { get; set; }
        public bool EnableHashWhenUncertain { get; set; } = true;
    }

    /// <summary>
    /// Backup engine with scan/compare/execute/report pipeline.
    /// </summary>
    public sealed class BackupEngine
    {
        private readonly IBackupLogger _logger;

        public BackupEngine(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
        }

        /// <summary>
        /// Execute one backup run based on provided options.
        /// </summary>
        public async Task<BackupReport> RunAsync(BackupEngineOptions options, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(options.SourcePath)) throw new ArgumentException("SourcePath is required.");
            if (string.IsNullOrWhiteSpace(options.TargetPath)) throw new ArgumentException("TargetPath is required.");

            var sourceRoot = Path.GetFullPath(options.SourcePath);
            var targetRoot = Path.GetFullPath(options.TargetPath);
            var sourceIsFile = File.Exists(sourceRoot);
            if (!sourceIsFile && !Directory.Exists(sourceRoot))
            {
                throw new DirectoryNotFoundException($"Source path not found: {sourceRoot}");
            }

            Directory.CreateDirectory(targetRoot);

            var manifestPath = options.ManifestPath ?? Path.Combine(targetRoot, ".backup-manifest.json");
            var reportPath = options.ReportPath ?? Path.Combine(targetRoot, $"backup-report-{DateTime.UtcNow:yyyyMMddHHmmss}.json");

            var previousManifest = await LoadManifestAsync(manifestPath, cancellationToken);
            var isFull = options.Mode == BackupMode.Full || previousManifest == null;

            var mapComparer = BackupEngineHelpers.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var previousMap = new Dictionary<string, BackupFileEntry>(mapComparer);
            if (previousManifest?.Files != null)
            {
                foreach (var entry in previousManifest.Files)
                {
                    previousMap[entry.RelativePath] = entry;
                }
            }

            var added = new List<string>();
            var updated = new List<string>();
            var skipped = new List<string>();
            var failures = new List<BackupFailure>();
            var newEntries = new Dictionary<string, BackupFileEntry>(mapComparer);

            _logger.Log(BackupLogLevel.Info, $"Backup started. Mode={options.Mode} Compare={options.CompareMode} Source={sourceRoot} Target={targetRoot}");

            var start = DateTime.UtcNow;

            foreach (var sourceFile in EnumerateSourceFiles(sourceRoot, sourceIsFile))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var relativePath = sourceIsFile ? Path.GetFileName(sourceFile) : BackupEngineHelpers.GetRelativePath(sourceRoot, sourceFile);
                var targetFile = Path.Combine(targetRoot, relativePath);
                var sourceInfo = new FileInfo(sourceFile);
                previousMap.TryGetValue(relativePath, out var previousEntry);
                var targetExists = File.Exists(targetFile);
                string? computedSourceHash = null;

                var decision = isFull
                    ? (targetExists ? BackupDecision.Updated : BackupDecision.New)
                    : EvaluateIncremental(sourceInfo, targetFile, previousEntry, options.CompareMode, options.EnableHashWhenUncertain, out computedSourceHash);

                if (!isFull && decision == BackupDecision.Unchanged)
                {
                    skipped.Add(relativePath);
                    newEntries[relativePath] = BuildEntry(relativePath, sourceInfo, previousEntry, options.CompareMode, decision, computedSourceHash);
                    continue;
                }

                try
                {
                    var dir = Path.GetDirectoryName(targetFile);
                    if (!string.IsNullOrWhiteSpace(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.Copy(sourceFile, targetFile, true);

                    if (decision == BackupDecision.New)
                    {
                        added.Add(relativePath);
                    }
                    else
                    {
                        updated.Add(relativePath);
                    }

                    newEntries[relativePath] = BuildEntry(relativePath, sourceInfo, previousEntry, options.CompareMode, decision, computedSourceHash);
                }
                catch (Exception ex)
                {
                    failures.Add(new BackupFailure(relativePath, ex.Message));
                    _logger.Log(BackupLogLevel.Error, $"Copy failed: {relativePath} {ex.Message}");
                    if (previousEntry != null)
                    {
                        newEntries[relativePath] = previousEntry;
                    }
                }
            }

            var finish = DateTime.UtcNow;
            var report = new BackupReport
            {
                StartedAtUtc = start,
                FinishedAtUtc = finish,
                SourceRoot = sourceRoot,
                TargetRoot = targetRoot,
                Mode = options.Mode.ToString(),
                CompareStrategy = options.CompareMode.ToString(),
                Summary = new BackupReportSummary
                {
                    Total = added.Count + updated.Count + skipped.Count + failures.Count,
                    Copied = added.Count + updated.Count,
                    Skipped = skipped.Count,
                    Failed = failures.Count,
                    TotalSeconds = (finish - start).TotalSeconds
                },
                Details = new BackupReportDetails
                {
                    Added = added,
                    Updated = updated,
                    Skipped = skipped,
                    Failed = failures
                }
            };

            var manifest = new BackupManifest
            {
                SourceRoot = sourceRoot,
                LastBackupUtc = finish,
                CompareMode = options.CompareMode,
                Files = newEntries.Values.OrderBy(e => e.RelativePath, mapComparer).ToList()
            };

            await SaveManifestAsync(manifestPath, manifest, cancellationToken);
            await SaveReportAsync(reportPath, report, cancellationToken);

            _logger.Log(BackupLogLevel.Info, $"Backup finished. Added={added.Count} Updated={updated.Count} Skipped={skipped.Count} Failed={failures.Count} Time={report.Summary.TotalSeconds:F2}s");
            _logger.Log(BackupLogLevel.Info, $"Report saved: {reportPath}");

            return report;
        }

        /// <summary>
        /// Incremental decision based on compare strategy.
        /// </summary>
        private BackupDecision EvaluateIncremental(
            FileInfo sourceInfo,
            string targetFile,
            BackupFileEntry? previousEntry,
            CompareMode compareMode,
            bool enableHashWhenUncertain,
            out string? computedSourceHash)
        {
            computedSourceHash = null;

            if (previousEntry == null)
            {
                return File.Exists(targetFile) ? BackupDecision.Updated : BackupDecision.New;
            }

            var metadataChanged = IsMetadataChanged(sourceInfo, previousEntry);

            if (compareMode == CompareMode.TimeSize)
            {
                return metadataChanged ? BackupDecision.Updated : BackupDecision.Unchanged;
            }

            if (compareMode == CompareMode.Hash)
            {
                computedSourceHash = ComputeHash(sourceInfo.FullName);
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

            computedSourceHash = ComputeHash(sourceInfo.FullName);
            return string.Equals(computedSourceHash, previousEntry.Hash, StringComparison.OrdinalIgnoreCase)
                ? BackupDecision.Unchanged
                : BackupDecision.Updated;
        }

        /// <summary>
        /// Build manifest entry with optional hash.
        /// </summary>
        private BackupFileEntry BuildEntry(
            string relativePath,
            FileInfo sourceInfo,
            BackupFileEntry? previousEntry,
            CompareMode compareMode,
            BackupDecision decision,
            string? computedSourceHash)
        {
            var entry = new BackupFileEntry
            {
                RelativePath = relativePath,
                Size = sourceInfo.Length,
                LastWriteUtc = sourceInfo.LastWriteTimeUtc,
                Hash = previousEntry?.Hash
            };

            if (compareMode == CompareMode.Hash)
            {
                entry.Hash = computedSourceHash ?? ComputeHash(sourceInfo.FullName);
            }
            else if (compareMode == CompareMode.Auto && decision != BackupDecision.Unchanged)
            {
                entry.Hash = computedSourceHash ?? previousEntry?.Hash;
            }

            return entry;
        }

        private static bool IsMetadataChanged(FileInfo sourceInfo, BackupFileEntry previousEntry)
        {
            return sourceInfo.Length != previousEntry.Size || sourceInfo.LastWriteTimeUtc != previousEntry.LastWriteUtc;
        }

        private static IEnumerable<string> EnumerateSourceFiles(string sourceRoot, bool sourceIsFile)
        {
            if (sourceIsFile)
            {
                return new[] { sourceRoot };
            }
            return Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories);
        }

        private static string ComputeHash(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = sha.ComputeHash(stream);
            return BackupEngineHelpers.ToHexString(hash);
        }

        private static async Task<BackupManifest?> LoadManifestAsync(string path, CancellationToken cancellationToken)
        {
            if (!File.Exists(path)) return null;
            var json = await BackupEngineHelpers.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken);
            return JsonSerializer.Deserialize<BackupManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }

        private static async Task SaveManifestAsync(string path, BackupManifest manifest, CancellationToken cancellationToken)
        {
            var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await BackupEngineHelpers.WriteAllTextAsync(path, json, Encoding.UTF8, cancellationToken);
        }

        private static async Task SaveReportAsync(string path, BackupReport report, CancellationToken cancellationToken)
        {
            var json = JsonSerializer.Serialize(report, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await BackupEngineHelpers.WriteAllTextAsync(path, json, Encoding.UTF8, cancellationToken);
        }
    }

    /// <summary>
    /// Backward-compatible compare helper for tests.
    /// </summary>
    public static class BackupComparer
    {
        public static BackupDecision Evaluate(BackupFileEntry source, BackupFileEntry? previous, CompareMode mode)
        {
            if (previous == null) return BackupDecision.New;
            if (mode == CompareMode.Hash)
            {
                if (string.IsNullOrWhiteSpace(source.Hash) || string.IsNullOrWhiteSpace(previous.Hash))
                {
                    return BackupDecision.Updated;
                }
                return source.Hash == previous.Hash ? BackupDecision.Unchanged : BackupDecision.Updated;
            }
            if (source.Size == previous.Size && source.LastWriteUtc == previous.LastWriteUtc)
            {
                return BackupDecision.Unchanged;
            }
            if (mode == CompareMode.Auto && !string.IsNullOrWhiteSpace(source.Hash) && !string.IsNullOrWhiteSpace(previous.Hash))
            {
                return source.Hash == previous.Hash ? BackupDecision.Unchanged : BackupDecision.Updated;
            }
            return BackupDecision.Updated;
        }
    }

    /// <summary>
    /// Netstandard2.0 helper methods for platform and IO operations.
    /// </summary>
    internal static class BackupEngineHelpers
    {
        public static bool IsWindows()
        {
            return RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        }

        public static string GetRelativePath(string relativeTo, string path)
        {
            if (string.IsNullOrWhiteSpace(relativeTo)) return path;
            if (!relativeTo.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                relativeTo += Path.DirectorySeparatorChar;
            }

            var fromUri = new Uri(relativeTo);
            var toUri = new Uri(path);
            var relativeUri = fromUri.MakeRelativeUri(toUri);
            var relativePath = Uri.UnescapeDataString(relativeUri.ToString());
            return relativePath.Replace('/', Path.DirectorySeparatorChar);
        }

        public static string ToHexString(byte[] bytes)
        {
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }
            return builder.ToString().ToUpperInvariant();
        }

        public static async Task<string> ReadAllTextAsync(string path, Encoding encoding, CancellationToken cancellationToken)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new StreamReader(stream, encoding);
            var text = await reader.ReadToEndAsync();
            cancellationToken.ThrowIfCancellationRequested();
            return text;
        }

        public static async Task WriteAllTextAsync(string path, string content, Encoding encoding, CancellationToken cancellationToken)
        {
            using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream, encoding);
            await writer.WriteAsync(content);
            await writer.FlushAsync();
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
