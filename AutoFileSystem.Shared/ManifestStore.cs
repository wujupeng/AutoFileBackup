using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Manifest
{
    public sealed class ManifestStore : IDisposable
    {
        private readonly IBackupLogger _logger;
        private readonly Dictionary<string, BackupFileEntry> _index;
        private string _manifestPath = "";
        private string _sourceRoot = "";
        private CompareMode _compareMode = CompareMode.TimeSize;
        private bool _loaded;

        public IReadOnlyDictionary<string, BackupFileEntry> CurrentIndex => _index;

        public ManifestStore(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
            var comparer = BackupEngineHelpers.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
            _index = new Dictionary<string, BackupFileEntry>(comparer);
        }

        public async Task<bool> LoadAsync(string manifestPath, CancellationToken cancellationToken = default)
        {
            _manifestPath = manifestPath;
            _index.Clear();
            _loaded = false;

            if (!File.Exists(manifestPath))
            {
                _loaded = true;
                _logger.Log(BackupLogLevel.Info, "ManifestStore: No existing manifest, starting fresh.");
                return true;
            }

            try
            {
                var json = await BackupEngineHelpers.ReadAllTextAsync(manifestPath, Encoding.UTF8, cancellationToken);
                var manifest = JsonSerializer.Deserialize<BackupManifest>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (manifest == null)
                {
                    _logger.Log(BackupLogLevel.Warn, "ManifestStore: Manifest file is null/invalid, will fallback to full backup.");
                    return false;
                }

                _sourceRoot = manifest.SourceRoot;
                _compareMode = manifest.CompareMode;

                if (manifest.Files != null)
                {
                    foreach (var entry in manifest.Files)
                    {
                        if (_index.ContainsKey(entry.RelativePath))
                        {
                            _logger.Log(BackupLogLevel.Warn, $"ManifestStore: Duplicate key {entry.RelativePath}, keeping last.");
                        }
                        _index[entry.RelativePath] = entry;
                    }
                }

                _loaded = true;
                _logger.Log(BackupLogLevel.Info, $"ManifestStore: Loaded {_index.Count} entries from manifest.");
                ValidateAndCleanEntries();
                return true;
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"ManifestStore: Failed to load manifest: {ex.Message}");

                var bakPath = manifestPath + ".bak";
                if (File.Exists(bakPath))
                {
                    _logger.Log(BackupLogLevel.Info, "ManifestStore: Attempting to load from .bak file...");
                    try
                    {
                        var bakJson = await BackupEngineHelpers.ReadAllTextAsync(bakPath, Encoding.UTF8, cancellationToken);
                        var bakManifest = JsonSerializer.Deserialize<BackupManifest>(bakJson, new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                        if (bakManifest != null && bakManifest.Files != null)
                        {
                            _sourceRoot = bakManifest.SourceRoot;
                            _compareMode = bakManifest.CompareMode;
                            foreach (var entry in bakManifest.Files)
                            {
                                _index[entry.RelativePath] = entry;
                            }
                            _loaded = true;
                            _logger.Log(BackupLogLevel.Info, $"ManifestStore: Recovered {_index.Count} entries from .bak file.");
                            return true;
                        }
                    }
                    catch (Exception bakEx)
                    {
                        _logger.Log(BackupLogLevel.Error, $"ManifestStore: .bak file also corrupt: {bakEx.Message}");
                    }
                }

                return false;
            }
        }

        public BackupFileEntry? Lookup(string relativePath)
        {
            return _index.TryGetValue(relativePath, out var entry) ? entry : null;
        }

        public void MarkCompleted(string relativePath, BackupFileEntry entry)
        {
            _index[relativePath] = entry;
        }

        public void MarkFailed(string relativePath)
        {
        }

        public async Task SaveAsync(string? manifestPath = null, CancellationToken cancellationToken = default)
        {
            var path = manifestPath ?? _manifestPath;
            if (string.IsNullOrEmpty(path)) return;

            var comparer = BackupEngineHelpers.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;

            var manifest = new BackupManifest
            {
                SourceRoot = _sourceRoot,
                LastBackupUtc = DateTime.UtcNow,
                CompareMode = _compareMode,
                Files = _index.Values.OrderBy(e => e.RelativePath, comparer).ToList()
            };

            var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            var tmpPath = path + ".tmp";
            try
            {
                await BackupEngineHelpers.WriteAllTextAsync(tmpPath, json, Encoding.UTF8, cancellationToken);

                if (File.Exists(path))
                {
                    var bakPath = path + ".bak";
                    try { File.Copy(path, bakPath, overwrite: true); } catch { }
                    File.Delete(path);
                }

                File.Move(tmpPath, path);
                _logger.Log(BackupLogLevel.Info, $"ManifestStore: Saved {_index.Count} entries to manifest (atomic).");
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"ManifestStore: Atomic write failed, falling back to direct write: {ex.Message}");
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                await BackupEngineHelpers.WriteAllTextAsync(path, json, Encoding.UTF8, cancellationToken);
                _logger.Log(BackupLogLevel.Info, $"ManifestStore: Saved {_index.Count} entries to manifest (direct).");
            }
        }

        public void SetSourceRoot(string sourceRoot) => _sourceRoot = sourceRoot;
        public void SetCompareMode(CompareMode mode) => _compareMode = mode;

        public int ValidateAndCleanEntries()
        {
            var invalidKeys = new List<string>();
            foreach (var kvp in _index)
            {
                if (string.IsNullOrWhiteSpace(kvp.Key) || kvp.Value.Size < 0 || kvp.Value.LastWriteUtc == default)
                {
                    invalidKeys.Add(kvp.Key);
                }
            }
            foreach (var key in invalidKeys)
            {
                _index.Remove(key);
                _logger.Log(BackupLogLevel.Warn, $"ManifestStore: Removed invalid entry: {key}");
            }
            if (invalidKeys.Count > 0)
            {
                _logger.Log(BackupLogLevel.Warn, $"ManifestStore: Cleaned {invalidKeys.Count} invalid entries. Remaining: {_index.Count}");
            }
            return invalidKeys.Count;
        }

        public void Dispose()
        {
        }
    }
}
