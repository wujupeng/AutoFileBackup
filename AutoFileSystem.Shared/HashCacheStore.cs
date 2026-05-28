using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.HashCache
{
    public sealed class HashCacheStore : IDisposable
    {
        private readonly IBackupLogger _logger;
        private readonly Dictionary<string, HashCacheEntry> _index;
        private string _cacheFilePath = "";
        private string _sourceRoot = "";
        private long _hitCount;
        private long _missCount;

        public HashCacheStore(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
            var comparer = BackupEngineHelpers.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
            _index = new Dictionary<string, HashCacheEntry>(comparer);
        }

        public async Task<bool> LoadAsync(string cacheFilePath, CancellationToken cancellationToken = default)
        {
            _cacheFilePath = cacheFilePath;
            _index.Clear();
            Interlocked.Exchange(ref _hitCount, 0);
            Interlocked.Exchange(ref _missCount, 0);

            if (!File.Exists(cacheFilePath))
            {
                _logger.Log(BackupLogLevel.Info, "HashCacheStore: No existing cache, starting fresh.");
                return true;
            }

            try
            {
                var json = await BackupEngineHelpers.ReadAllTextAsync(cacheFilePath, Encoding.UTF8, cancellationToken);
                var cacheFile = JsonSerializer.Deserialize<HashCacheFile>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (cacheFile == null || cacheFile.Version != "1.0")
                {
                    _logger.Log(BackupLogLevel.Warn, "HashCacheStore: Incompatible cache version, ignoring.");
                    return false;
                }

                _sourceRoot = cacheFile.SourceRoot;

                if (cacheFile.Entries != null)
                {
                    foreach (var entry in cacheFile.Entries)
                    {
                        _index[entry.RelativePath] = entry;
                    }
                }

                _logger.Log(BackupLogLevel.Info, $"HashCacheStore: Loaded {_index.Count} entries.");
                return true;
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Warn, $"HashCacheStore: Failed to load cache: {ex.Message}, running without cache.");
                return false;
            }
        }

        public HashCacheEntry? Lookup(string relativePath, long size, DateTime lastWriteUtc)
        {
            if (_index.TryGetValue(relativePath, out var entry))
            {
                if (entry.Size == size && entry.LastWriteUtc == lastWriteUtc)
                {
                    Interlocked.Increment(ref _hitCount);
                    return entry;
                }
            }

            Interlocked.Increment(ref _missCount);
            return null;
        }

        public void Update(string relativePath, HashCacheEntry entry)
        {
            _index[relativePath] = entry;
        }

        public void Cleanup(IReadOnlyDictionary<string, BackupFileEntry> currentManifest)
        {
            var keysToRemove = _index.Keys
                .Where(k => !currentManifest.ContainsKey(k))
                .ToList();

            foreach (var key in keysToRemove)
            {
                _index.Remove(key);
            }

            if (keysToRemove.Count > 0)
            {
                _logger.Log(BackupLogLevel.Info, $"HashCacheStore: Cleaned up {keysToRemove.Count} stale entries.");
            }
        }

        public async Task SaveAsync(CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(_cacheFilePath)) return;

            try
            {
                var cacheFile = new HashCacheFile
                {
                    SourceRoot = _sourceRoot,
                    LastUpdatedUtc = DateTime.UtcNow,
                    Entries = _index.Values.ToList()
                };

                var json = JsonSerializer.Serialize(cacheFile, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await BackupEngineHelpers.WriteAllTextAsync(_cacheFilePath, json, Encoding.UTF8, cancellationToken);
                _logger.Log(BackupLogLevel.Info, $"HashCacheStore: Saved {_index.Count} entries.");
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"HashCacheStore: Failed to save cache: {ex.Message}");
            }
        }

        public HashCacheStatistics GetStatistics()
        {
            return new HashCacheStatistics
            {
                TotalEntries = _index.Count,
                HitCount = Volatile.Read(ref _hitCount),
                MissCount = Volatile.Read(ref _missCount)
            };
        }

        public void SetSourceRoot(string sourceRoot) => _sourceRoot = sourceRoot;

        public void Dispose()
        {
        }
    }
}
