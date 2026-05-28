using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Scanning
{
    public sealed class StreamScanner
    {
        private readonly IBackupLogger _logger;
        private readonly int _maxParallelism;

        public StreamScanner(IBackupLogger? logger = null)
        {
            _logger = logger ?? new NullBackupLogger();
            _maxParallelism = Math.Clamp(Environment.ProcessorCount, 2, 16);
        }

        public async IAsyncEnumerable<string> EnumerateFilesAsync(
            string sourceRoot,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            if (!Directory.Exists(sourceRoot))
            {
                _logger.Log(BackupLogLevel.Warn, $"StreamScanner: Source directory does not exist: {sourceRoot}");
                yield break;
            }

            foreach (var file in SafeEnumerateFiles(sourceRoot, SearchOption.TopDirectoryOnly))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return file;
            }

            var subDirs = new List<string>();
            foreach (var dir in SafeEnumerateDirectories(sourceRoot, SearchOption.TopDirectoryOnly))
            {
                cancellationToken.ThrowIfCancellationRequested();
                subDirs.Add(dir);
            }

            if (subDirs.Count > 0)
            {
                var results = new List<string>[subDirs.Count];
                await Parallel.ForAsync(0, subDirs.Count, new ParallelOptions
                {
                    MaxDegreeOfParallelism = _maxParallelism,
                    CancellationToken = cancellationToken
                }, async (i, ct) =>
                {
                    results[i] = new List<string>();
                    foreach (var file in SafeEnumerateFiles(subDirs[i], SearchOption.AllDirectories))
                    {
                        ct.ThrowIfCancellationRequested();
                        results[i].Add(file);
                    }
                    await Task.CompletedTask;
                });

                for (var i = 0; i < results.Length; i++)
                {
                    foreach (var file in results[i])
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        yield return file;
                    }
                }
            }
        }

        private IEnumerable<string> SafeEnumerateFiles(string path, SearchOption option)
        {
            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(path, "*", option);
            }
            catch (UnauthorizedAccessException)
            {
                _logger.Log(BackupLogLevel.Warn, $"StreamScanner: Access denied to directory: {path}");
                yield break;
            }
            catch (DirectoryNotFoundException)
            {
                _logger.Log(BackupLogLevel.Warn, $"StreamScanner: Directory not found: {path}");
                yield break;
            }

            foreach (var file in files)
            {
                try
                {
                    var attrs = File.GetAttributes(file);
                    if ((attrs & FileAttributes.ReparsePoint) != 0)
                        continue;
                }
                catch
                {
                    continue;
                }
                yield return file;
            }
        }

        private IEnumerable<string> SafeEnumerateDirectories(string path, SearchOption option)
        {
            IEnumerable<string> dirs;
            try
            {
                dirs = Directory.EnumerateDirectories(path, "*", option);
            }
            catch (UnauthorizedAccessException)
            {
                _logger.Log(BackupLogLevel.Warn, $"StreamScanner: Access denied to directory: {path}");
                yield break;
            }
            catch (DirectoryNotFoundException)
            {
                _logger.Log(BackupLogLevel.Warn, $"StreamScanner: Directory not found: {path}");
                yield break;
            }

            foreach (var dir in dirs)
            {
                try
                {
                    var attrs = File.GetAttributes(dir);
                    if ((attrs & FileAttributes.ReparsePoint) != 0)
                        continue;
                }
                catch
                {
                    continue;
                }
                yield return dir;
            }
        }
    }
}
