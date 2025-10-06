using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TimeScope.Core.Storage;

namespace TimeScope.Core.Restore
{
    public sealed class RestoreEngine : IRestoreEngine
    {
        private readonly IFilesRepository filesRepo;
        private readonly IVersionsRepository versionsRepo;
        private readonly IContentsRepository contentsRepo;
        private readonly IRootsRepository rootsRepo;

        public RestoreEngine(IFilesRepository filesRepo, IVersionsRepository versionsRepo, IContentsRepository contentsRepo, IRootsRepository rootsRepo)
        {
            this.filesRepo = filesRepo;
            this.versionsRepo = versionsRepo;
            this.contentsRepo = contentsRepo;
            this.rootsRepo = rootsRepo;
        }

        public async Task<RestoreResult> ExportAsync(long rootId, long targetSnapId, IEnumerable<string> relPaths, string destDir, RestoreOptions options, CancellationToken ct)
        {
            if (!Directory.Exists(destDir))
                Directory.CreateDirectory(destDir);

            int successCount = 0;
            int failedCount = 0;
            var failedPaths = new List<string>();

            foreach (var relPath in relPaths)
            {
                try
                {
                    var file = await filesRepo.GetByPathAsync(rootId, relPath, ct);
                    if (file == null)
                    {
                        failedPaths.Add($"{relPath}: file not found");
                        failedCount++;
                        continue;
                    }

                    // 获取该快照时的版本
                    var version = await GetVersionAtSnapshotAsync(file.FileId, targetSnapId, ct);
                    if (version == null || version.IsDeleted)
                    {
                        failedPaths.Add($"{relPath}: no version at snapshot");
                        failedCount++;
                        continue;
                    }

                    var destPath = Path.Combine(destDir, relPath);
                    var destDirPath = Path.GetDirectoryName(destPath);
                    if (!string.IsNullOrEmpty(destDirPath))
                        Directory.CreateDirectory(destDirPath);

                    if (version.ContentId.HasValue)
                    {
                        var content = await contentsRepo.GetByHashAsync(version.HashSha256 ?? string.Empty, ct);
                        if (content != null && File.Exists(content.StoragePath))
                        {
                            File.Copy(content.StoragePath, destPath, options.OverwriteExisting);
                            
                            if (options.PreserveMeta && version.Modified.HasValue)
                            {
                                File.SetLastWriteTimeUtc(destPath, version.Modified.Value);
                            }
                            
                            successCount++;
                        }
                        else
                        {
                            failedPaths.Add($"{relPath}: content not found");
                            failedCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    failedPaths.Add($"{relPath}: {ex.Message}");
                    failedCount++;
                }
            }

            return new RestoreResult
            {
                Success = failedCount == 0,
                SuccessCount = successCount,
                FailedCount = failedCount,
                Message = $"Exported {successCount} files, {failedCount} failed",
                FailedPaths = failedPaths
            };
        }

        public async Task<RestoreResult> RestoreInPlaceAsync(long rootId, long targetSnapId, IEnumerable<string> relPaths, RestoreOptions options, CancellationToken ct)
        {
            var root = await rootsRepo.GetAsync(rootId, ct);
            if (root == null)
                return new RestoreResult { Success = false, Message = "Root not found" };

            string? backupDir = null;
            if (options.CreateBackup)
            {
                backupDir = Path.Combine(Path.GetTempPath(), $"TimeScope_Backup_{DateTime.UtcNow:yyyyMMddHHmmss}");
                Directory.CreateDirectory(backupDir);
            }

            int successCount = 0;
            int failedCount = 0;
            var failedPaths = new List<string>();

            foreach (var relPath in relPaths)
            {
                try
                {
                    var file = await filesRepo.GetByPathAsync(rootId, relPath, ct);
                    if (file == null)
                    {
                        failedPaths.Add($"{relPath}: file not found");
                        failedCount++;
                        continue;
                    }

                    var version = await GetVersionAtSnapshotAsync(file.FileId, targetSnapId, ct);
                    if (version == null || version.IsDeleted)
                    {
                        failedPaths.Add($"{relPath}: no version at snapshot or deleted");
                        failedCount++;
                        continue;
                    }

                    var targetPath = Path.Combine(root.Path, relPath);
                    
                    // 备份当前文件
                    if (options.CreateBackup && File.Exists(targetPath) && !string.IsNullOrEmpty(backupDir))
                    {
                        var backupPath = Path.Combine(backupDir, relPath);
                        var backupDirPath = Path.GetDirectoryName(backupPath);
                        if (!string.IsNullOrEmpty(backupDirPath))
                            Directory.CreateDirectory(backupDirPath);
                        File.Copy(targetPath, backupPath, true);
                    }

                    // 恢复文件
                    if (version.ContentId.HasValue)
                    {
                        var content = await contentsRepo.GetByHashAsync(version.HashSha256 ?? string.Empty, ct);
                        if (content != null && File.Exists(content.StoragePath))
                        {
                            var targetDirPath = Path.GetDirectoryName(targetPath);
                            if (!string.IsNullOrEmpty(targetDirPath))
                                Directory.CreateDirectory(targetDirPath);
                            
                            File.Copy(content.StoragePath, targetPath, true);
                            
                            if (options.PreserveMeta && version.Modified.HasValue)
                            {
                                File.SetLastWriteTimeUtc(targetPath, version.Modified.Value);
                            }
                            
                            successCount++;
                        }
                        else
                        {
                            failedPaths.Add($"{relPath}: content not found");
                            failedCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    failedPaths.Add($"{relPath}: {ex.Message}");
                    failedCount++;
                }
            }

            var message = $"Restored {successCount} files, {failedCount} failed";
            if (options.CreateBackup && !string.IsNullOrEmpty(backupDir))
            {
                message += $". Backup at: {backupDir}";
            }

            return new RestoreResult
            {
                Success = failedCount == 0,
                SuccessCount = successCount,
                FailedCount = failedCount,
                Message = message,
                FailedPaths = failedPaths
            };
        }

        private async Task<Models.VersionEntry?> GetVersionAtSnapshotAsync(long fileId, long snapId, CancellationToken ct)
        {
            return await versionsRepo.GetAtSnapshotAsync(fileId, snapId, ct);
        }
    }
}

