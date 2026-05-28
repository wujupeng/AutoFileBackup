using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Copying
{
    public sealed class AsyncCopyPipeline
    {
        private readonly int _bufferSize;
        private readonly int _channelCapacity;
        private readonly IBackupLogger _logger;

        public AsyncCopyPipeline(int bufferSize = 4 * 1024 * 1024, int channelCapacity = 4, IBackupLogger? logger = null)
        {
            _bufferSize = bufferSize;
            _channelCapacity = channelCapacity > 0 ? channelCapacity : 4;
            _logger = logger ?? new NullBackupLogger();
        }

        public async Task<FileCopyResult> CopyFilePipelinedAsync(
            string source,
            string target,
            long fileSize,
            bool computeHash,
            CancellationToken ct)
        {
            try
            {
                var dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var readChannel = Channel.CreateBounded<Memory<byte>>(new BoundedChannelOptions(_channelCapacity)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleWriter = true,
                    SingleReader = true
                });

                var writeChannel = Channel.CreateBounded<Memory<byte>>(new BoundedChannelOptions(_channelCapacity)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleWriter = true,
                    SingleReader = true
                });

                var readTask = ReadStageAsync(source, readChannel, ct);
                var hashTask = computeHash
                    ? HashStageAsync(readChannel, writeChannel, ct)
                    : PassThroughStageAsync(readChannel, writeChannel, ct);
                var writeTask = WriteStageAsync(target, writeChannel, ct);

                await Task.WhenAll(readTask, hashTask, writeTask);

                var bytesCopied = await writeTask;
                var computedHash = computeHash ? await hashTask : null;

                return new FileCopyResult
                {
                    Success = true,
                    BytesCopied = bytesCopied,
                    HashComputed = computeHash,
                    ComputedHash = computedHash,
                    ErrorMessage = null
                };
            }
            catch (OperationCanceledException)
            {
                TryDeleteFile(target);
                return new FileCopyResult { Success = false, ErrorMessage = "Cancelled" };
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"AsyncCopyPipeline: Copy failed: {source} -> {target}: {ex.Message}");
                TryDeleteFile(target);
                return new FileCopyResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        private async Task ReadStageAsync(
            string source,
            Channel<Memory<byte>> readChannel,
            CancellationToken ct)
        {
            try
            {
                var sourceOptions = FileOptions.SequentialScan | FileOptions.Asynchronous;
                using var sourceStream = new FileStream(
                    source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, _bufferSize, sourceOptions);

                var buffer = new byte[_bufferSize];
                int bytesRead;

                while ((bytesRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
                {
                    var chunk = new byte[bytesRead];
                    Buffer.BlockCopy(buffer, 0, chunk, 0, bytesRead);
                    await readChannel.Writer.WriteAsync(new Memory<byte>(chunk), ct);
                }
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"AsyncCopyPipeline: ReadStage error: {ex.Message}");
                throw;
            }
            finally
            {
                readChannel.Writer.TryComplete();
            }
        }

        private async Task<string?> HashStageAsync(
            Channel<Memory<byte>> readChannel,
            Channel<Memory<byte>> writeChannel,
            CancellationToken ct)
        {
            using var sha = SHA256.Create();

            try
            {
                await foreach (var chunk in readChannel.Reader.ReadAllAsync(ct))
                {
                    sha.TransformBlock(chunk.ToArray(), 0, chunk.Length, null, 0);
                    await writeChannel.Writer.WriteAsync(chunk, ct);
                }

                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return BackupEngineHelpers.ToHexString(sha.Hash!);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"AsyncCopyPipeline: HashStage error: {ex.Message}");
                throw;
            }
            finally
            {
                writeChannel.Writer.TryComplete();
            }
        }

        private async Task<string?> PassThroughStageAsync(
            Channel<Memory<byte>> readChannel,
            Channel<Memory<byte>> writeChannel,
            CancellationToken ct)
        {
            try
            {
                await foreach (var chunk in readChannel.Reader.ReadAllAsync(ct))
                {
                    await writeChannel.Writer.WriteAsync(chunk, ct);
                }
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"AsyncCopyPipeline: PassThroughStage error: {ex.Message}");
                throw;
            }
            finally
            {
                writeChannel.Writer.TryComplete();
            }

            return null;
        }

        private async Task<long> WriteStageAsync(
            string target,
            Channel<Memory<byte>> writeChannel,
            CancellationToken ct)
        {
            long bytesCopied = 0;
            var targetOptions = FileOptions.Asynchronous;
            using var targetStream = new FileStream(
                target, FileMode.Create, FileAccess.Write, FileShare.None, _bufferSize, targetOptions);

            try
            {
                await foreach (var data in writeChannel.Reader.ReadAllAsync(ct))
                {
                    await targetStream.WriteAsync(data, ct);
                    bytesCopied += data.Length;
                }

                await targetStream.FlushAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.Log(BackupLogLevel.Error, $"AsyncCopyPipeline: WriteStage error: {ex.Message}");
                throw;
            }

            return bytesCopied;
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
