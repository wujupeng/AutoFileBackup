using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Copying
{
    public sealed class SMBParallelTransfer
    {
        private readonly int _maxConnections;
        private readonly IBackupLogger _logger;
        private const long SMBParallelThreshold = 10 * 1024 * 1024;

        public SMBParallelTransfer(int maxConnections = 2, IBackupLogger? logger = null)
        {
            _maxConnections = maxConnections > 0 ? maxConnections : 2;
            _logger = logger ?? new NullBackupLogger();
        }

        public async Task<FileCopyResult> TransferAsync(
            string sourcePath,
            string targetPath,
            long fileSize,
            string? destUser,
            string? destPass,
            CancellationToken ct)
        {
            try
            {
                var dir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                if (!IsUncPath(targetPath) || fileSize <= SMBParallelThreshold || _maxConnections <= 1)
                {
                    return await FallbackCopyAsync(sourcePath, targetPath, fileSize, ct);
                }

                return await ParallelWriteAsync(sourcePath, targetPath, fileSize, ct);
            }
            catch (OperationCanceledException)
            {
                TryDeleteFile(targetPath);
                return new FileCopyResult { Success = false, ErrorMessage = "Cancelled" };
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"SMBParallelTransfer: Transfer failed: {sourcePath} -> {targetPath}: {ex.Message}");
                TryDeleteFile(targetPath);
                return new FileCopyResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        private async Task<FileCopyResult> ParallelWriteAsync(
            string sourcePath,
            string targetPath,
            long fileSize,
            CancellationToken ct)
        {
            using var targetStream = new FileStream(
                targetPath, FileMode.Create, FileAccess.Write, FileShare.Write, 64 * 1024, FileOptions.Asynchronous);
            targetStream.SetLength(fileSize);
            await targetStream.FlushAsync(ct);
            targetStream.Close();

            var segmentSize = fileSize / _maxConnections;
            var tasks = new List<Task<(long Offset, long BytesWritten)>>(_maxConnections);
            var totalWritten = 0L;

            for (int i = 0; i < _maxConnections; i++)
            {
                var offset = i * segmentSize;
                var length = (i == _maxConnections - 1) ? fileSize - offset : segmentSize;
                var segIdx = i;

                tasks.Add(WriteSegmentAsync(sourcePath, targetPath, offset, length, ct));
            }

            var results = await Task.WhenAll(tasks);

            foreach (var r in results)
            {
                totalWritten += r.BytesWritten;
            }

            return new FileCopyResult
            {
                Success = true,
                BytesCopied = totalWritten,
                HashComputed = false
            };
        }

        private async Task<(long Offset, long BytesWritten)> WriteSegmentAsync(
            string sourcePath,
            string targetPath,
            long offset,
            long length,
            CancellationToken ct)
        {
            var bufferSize = 4 * 1024 * 1024;
            var buffer = new byte[bufferSize];
            long bytesWritten = 0;

            var sourceOptions = FileOptions.SequentialScan | FileOptions.Asynchronous;
            var targetOptions = FileOptions.Asynchronous;

            using var sourceStream = new FileStream(
                sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, sourceOptions);
            using var targetStream = new FileStream(
                targetPath, FileMode.Open, FileAccess.Write, FileShare.Write, bufferSize, targetOptions);

            sourceStream.Seek(offset, SeekOrigin.Begin);
            targetStream.Seek(offset, SeekOrigin.Begin);

            long remaining = length;
            while (remaining > 0)
            {
                ct.ThrowIfCancellationRequested();

                var toRead = (int)Math.Min(remaining, buffer.Length);
                var bytesRead = await sourceStream.ReadAsync(buffer, 0, toRead, ct);
                if (bytesRead == 0) break;

                await targetStream.WriteAsync(buffer, 0, bytesRead, ct);
                bytesWritten += bytesRead;
                remaining -= bytesRead;
            }

            return (offset, bytesWritten);
        }

        private async Task<FileCopyResult> FallbackCopyAsync(
            string sourcePath,
            string targetPath,
            long fileSize,
            CancellationToken ct)
        {
            var bufferSize = 4 * 1024 * 1024;
            var buffer = new byte[bufferSize];
            long bytesCopied = 0;

            var sourceOptions = FileOptions.SequentialScan | FileOptions.Asynchronous;
            using var sourceStream = new FileStream(
                sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize, sourceOptions);
            using var targetStream = new FileStream(
                targetPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, FileOptions.Asynchronous);

            int bytesRead;
            while ((bytesRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
            {
                await targetStream.WriteAsync(buffer, 0, bytesRead, ct);
                bytesCopied += bytesRead;
            }

            await targetStream.FlushAsync(ct);

            return new FileCopyResult
            {
                Success = true,
                BytesCopied = bytesCopied,
                HashComputed = false
            };
        }

        private static bool IsUncPath(string path)
        {
            return path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase) || path.StartsWith("//", StringComparison.OrdinalIgnoreCase);
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
