using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Adaptive;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Copying
{
    public sealed class FileCopier
    {
        private readonly long _largeFileThreshold;
        private readonly int _bufferSize;
        private readonly IBackupLogger _logger;
        private readonly DynamicBufferManager? _dynamicBufferManager;
        private readonly AsyncCopyPipeline? _pipeline;
        private Action<long, long, string>? _onProgress;

        public FileCopier(long largeFileThreshold = 64 * 1024 * 1024, int bufferSize = 4 * 1024 * 1024, IBackupLogger? logger = null, DynamicBufferManager? dynamicBufferManager = null, bool enablePipeline = false)
        {
            _largeFileThreshold = largeFileThreshold;
            _bufferSize = bufferSize;
            _logger = logger ?? new NullBackupLogger();
            _dynamicBufferManager = dynamicBufferManager;
            if (enablePipeline)
            {
                _pipeline = new AsyncCopyPipeline(bufferSize, 4, logger);
            }
        }

        public void SetProgressCallback(Action<long, long, string> onProgress)
        {
            _onProgress = onProgress;
        }

        public async Task<FileCopyResult> CopyFileAsync(
            string sourcePath,
            string targetPath,
            long fileSize,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var dir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                if (fileSize < _largeFileThreshold)
                {
                    File.Copy(sourcePath, targetPath, true);
                    return new FileCopyResult
                    {
                        Success = true,
                        BytesCopied = fileSize,
                        HashComputed = false
                    };
                }

                if (_pipeline != null)
                {
                    return await _pipeline.CopyFilePipelinedAsync(sourcePath, targetPath, fileSize, false, cancellationToken);
                }

                return await CopyLargeFileAsync(sourcePath, targetPath, fileSize, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                TryDeleteFile(targetPath);
                return new FileCopyResult { Success = false, ErrorMessage = "Cancelled" };
            }
            catch (UnauthorizedAccessException ex)
            {
                return new FileCopyResult { Success = false, ErrorMessage = $"Sharing violation: {ex.Message}" };
            }
            catch (IOException ex) when (IsSharingViolation(ex))
            {
                return new FileCopyResult { Success = false, ErrorMessage = $"File locked: {ex.Message}" };
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"FileCopier: Copy failed: {sourcePath} -> {targetPath}: {ex.Message}");
                return new FileCopyResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        private async Task<FileCopyResult> CopyLargeFileAsync(
            string sourcePath,
            string targetPath,
            long fileSize,
            CancellationToken cancellationToken)
        {
            long bytesCopied = 0;
            var progressInterval = 64 * 1024 * 1024;
            var lastProgressReport = 0L;

            var effectiveBufferSize = _dynamicBufferManager?.GetBufferSize(fileSize) ?? _bufferSize;

            var sourceOptions = FileOptions.SequentialScan | FileOptions.Asynchronous;
            var targetOptions = FileOptions.Asynchronous;

            using var sourceStream = new FileStream(
                sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, effectiveBufferSize, sourceOptions);
            using var targetStream = new FileStream(
                targetPath, FileMode.Create, FileAccess.Write, FileShare.None, effectiveBufferSize, targetOptions);

            var buffer = new byte[effectiveBufferSize];
            int bytesRead;

            while ((bytesRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                await targetStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                bytesCopied += bytesRead;

                if (_onProgress != null && bytesCopied - lastProgressReport >= progressInterval)
                {
                    lastProgressReport = bytesCopied;
                    try { _onProgress(bytesCopied, fileSize, sourcePath); } catch { }
                }
            }

            await targetStream.FlushAsync(cancellationToken);

            return new FileCopyResult
            {
                Success = true,
                BytesCopied = bytesCopied,
                HashComputed = false
            };
        }

        private static bool IsSharingViolation(IOException ex)
        {
            return ex.HResult == -2147024891 || (ex.InnerException as IOException)?.HResult == -2147024891;
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
