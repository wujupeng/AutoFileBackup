using System;
using System.IO;
using System.Security.Cryptography;
using AutoFileSystem.Shared.Backup;

namespace AutoFileSystem.Shared.Adaptive
{
    public static class PartialHash
    {
        public static string ComputePartialHash(
            string filePath,
            long fileSize,
            int headBytes = 1024 * 1024,
            int tailBytes = 1024 * 1024)
        {
            try
            {
                if (fileSize <= headBytes)
                {
                    return ComputeFullHash(filePath);
                }

                using var sha = SHA256.Create();
                using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 64 * 1024, FileOptions.SequentialScan);

                var headBuffer = new byte[Math.Min(headBytes, fileSize)];
                var actualHead = stream.Read(headBuffer, 0, headBuffer.Length);
                sha.TransformBlock(headBuffer, 0, actualHead, null, 0);

                var tailOffset = Math.Max(0, fileSize - tailBytes);
                if (tailOffset > actualHead)
                {
                    stream.Seek(tailOffset, SeekOrigin.Begin);
                    var tailBuffer = new byte[Math.Min(tailBytes, fileSize - tailOffset)];
                    var actualTail = stream.Read(tailBuffer, 0, tailBuffer.Length);
                    sha.TransformBlock(tailBuffer, 0, actualTail, null, 0);
                }

                var sizeBytes = BitConverter.GetBytes(fileSize);
                sha.TransformBlock(sizeBytes, 0, sizeBytes.Length, null, 0);

                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return BackupEngineHelpers.ToHexString(sha.Hash!);
            }
            catch (Exception)
            {
                return "";
            }
        }

        public static string ComputeFullHash(string filePath)
        {
            try
            {
                using var sha = SHA256.Create();
                using var stream = File.OpenRead(filePath);
                var hash = sha.ComputeHash(stream);
                return BackupEngineHelpers.ToHexString(hash);
            }
            catch (Exception)
            {
                return "";
            }
        }
    }
}
