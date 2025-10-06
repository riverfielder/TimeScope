using System;
using System.Buffers;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Storage
{
    public sealed class FileSystemContentStore : IContentStore
    {
        private readonly string root;

        public FileSystemContentStore(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("rootDirectory is null or empty", nameof(rootDirectory));
            root = Path.GetFullPath(rootDirectory);
            Directory.CreateDirectory(root);
        }

        public async Task<(long contentId, string storagePath, string sha256, long size)> PutAsync(Stream content, CancellationToken ct)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));

            // 计算 SHA256 并写入临时文件
            string tempDir = Path.Combine(root, "tmp");
            Directory.CreateDirectory(tempDir);
            string tempFile = Path.Combine(tempDir, Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));

            long total = 0;
            string sha256Hex;

            using (var sha = SHA256.Create())
            using (var fs = new FileStream(tempFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 64, useAsync: true))
            {
                byte[] buffer = ArrayPool<byte>.Shared.Rent(1024 * 1024);
                try
                {
                    int read;
                    while ((read = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
                    {
                        sha.TransformBlock(buffer, 0, read, null, 0);
                        await fs.WriteAsync(buffer.AsMemory(0, read), ct);
                        total += read;
                    }
                    sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                    sha256Hex = Convert.ToHexString(sha.Hash!);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                    await fs.FlushAsync(ct);
                }
            }

            // 依据哈希生成目标路径（aa/bb/fullhash）
            string dirA = sha256Hex.Substring(0, 2);
            string dirB = sha256Hex.Substring(2, 2);
            string destDir = Path.Combine(root, "sha256", dirA, dirB);
            Directory.CreateDirectory(destDir);
            string destPath = Path.Combine(destDir, sha256Hex);

            if (!File.Exists(destPath))
            {
                // 原子移动
                File.Move(tempFile, destPath);
            }
            else
            {
                // 已存在内容，删除临时文件
                File.Delete(tempFile);
            }

            // contentId 由上层 DB 分配/查询，这里返回 0 作为占位；调用方应使用 IContentsRepository 进行映射
            return (0, destPath, sha256Hex, total);
        }

        public Task<(long contentId, string storagePath, long size)?> TryGetByHashAsync(string sha256, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(sha256) || sha256.Length < 4)
                return Task.FromResult< (long, string, long)? >(null);

            string dirA = sha256.Substring(0, 2);
            string dirB = sha256.Substring(2, 2);
            string path = Path.Combine(root, "sha256", dirA, dirB, sha256);
            if (!File.Exists(path))
                return Task.FromResult< (long, string, long)? >(null);

            var info = new FileInfo(path);
            return Task.FromResult< (long, string, long)? >((0, path, info.Length));
        }

        public async Task CopyToAsync(long contentId, Stream destination, CancellationToken ct)
        {
            // 实际实现依赖于 IContentsRepository 获取 storage_path，这里要求上层先解析出路径传递进来更合适。
            // 为保持接口契约，我们提供基于路径的辅助重载。
            throw new NotSupportedException("Use CopyToAsync(string storagePath, ...) overload in your repository/service layer.");
        }

        public static async Task CopyToAsync(string storagePath, Stream destination, CancellationToken ct)
        {
            await using var fs = new FileStream(storagePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 64, useAsync: true);
            await fs.CopyToAsync(destination, 1024 * 64, ct);
        }
    }
}


