using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TimeScope.Core.Models;
using TimeScope.Core.Storage;

namespace TimeScope.Core.Indexing.Usn
{
    public sealed class UsnChangeTracker
    {
        private readonly IFilesRepository filesRepo;
        private readonly IVersionsRepository versionsRepo;
        private readonly IContentsRepository contentsRepo;
        private readonly IContentStore contentStore;

        public UsnChangeTracker(IFilesRepository filesRepo, IVersionsRepository versionsRepo, IContentsRepository contentsRepo, IContentStore contentStore)
        {
            this.filesRepo = filesRepo;
            this.versionsRepo = versionsRepo;
            this.contentsRepo = contentsRepo;
            this.contentStore = contentStore;
        }

        public async Task ProcessChangesAsync(long rootId, string rootPath, IEnumerable<UsnParsedRecord> records, CancellationToken ct)
        {
            var changes = new List<FileChange>();
            var frnToPath = new Dictionary<ulong, string>();

            // 第一遍：收集重命名对，建立 FRN -> 路径映射
            foreach (var rec in records)
            {
                if (rec.Reason.HasFlag(UsnReason.RenameOldName))
                {
                    // 旧名记录，暂存 FRN
                    frnToPath[rec.FileReferenceNumber] = rec.FileName;
                }
                else if (rec.Reason.HasFlag(UsnReason.RenameNewName))
                {
                    // 新名记录，与旧名配对
                    if (frnToPath.TryGetValue(rec.FileReferenceNumber, out var oldName))
                    {
                        changes.Add(new FileChange
                        {
                            Type = ChangeType.Renamed,
                            OldPath = oldName,
                            NewPath = rec.FileName,
                            FileReferenceNumber = rec.FileReferenceNumber,
                            Reason = rec.Reason,
                            Timestamp = rec.TimestampUtc
                        });
                        frnToPath.Remove(rec.FileReferenceNumber);
                    }
                }
                else
                {
                    // 其他变更
                    var changeType = DetermineChangeType(rec.Reason);
                    changes.Add(new FileChange
                    {
                        Type = changeType,
                        NewPath = rec.FileName,
                        FileReferenceNumber = rec.FileReferenceNumber,
                        Reason = rec.Reason,
                        Timestamp = rec.TimestampUtc
                    });
                }
            }

            // 第二遍：处理变更，更新数据库
            foreach (var change in changes)
            {
                await ProcessChangeAsync(rootId, rootPath, change, ct);
            }
        }

        private static ChangeType DetermineChangeType(UsnReason reason)
        {
            if (reason.HasFlag(UsnReason.FileCreate)) return ChangeType.Added;
            if (reason.HasFlag(UsnReason.FileDelete)) return ChangeType.Deleted;
            if (reason.HasFlag(UsnReason.DataOverwrite) || reason.HasFlag(UsnReason.DataExtend) || 
                reason.HasFlag(UsnReason.NamedDataOverwrite) || reason.HasFlag(UsnReason.NamedDataExtend))
                return ChangeType.Modified;
            return ChangeType.Meta;
        }

        private async Task ProcessChangeAsync(long rootId, string rootPath, FileChange change, CancellationToken ct)
        {
            var fullPath = Path.Combine(rootPath, change.NewPath);
            var relPath = Path.GetRelativePath(rootPath, fullPath);

            switch (change.Type)
            {
                case ChangeType.Added:
                case ChangeType.Modified:
                    await ProcessFileUpdateAsync(rootId, relPath, fullPath, change.Timestamp, ct);
                    break;
                case ChangeType.Deleted:
                    await ProcessFileDeleteAsync(rootId, relPath, ct);
                    break;
                case ChangeType.Renamed:
                    await ProcessFileRenameAsync(rootId, change.OldPath!, change.NewPath, ct);
                    break;
                case ChangeType.Meta:
                    await ProcessMetaChangeAsync(rootId, relPath, change.Timestamp, ct);
                    break;
            }
        }

        private async Task ProcessFileUpdateAsync(long rootId, string relPath, string fullPath, DateTime timestamp, CancellationToken ct)
        {
            if (!File.Exists(fullPath)) return;

            var info = new FileInfo(fullPath);
            var fileEntry = new FileEntry
            {
                RootId = rootId,
                RelativePath = relPath,
                FirstSeenAt = DateTime.UtcNow,
                IsDirectory = false,
                IsSymlink = false,
                Attributes = (int)info.Attributes,
                Created = info.CreationTimeUtc,
                Modified = info.LastWriteTimeUtc
            };
            var fileId = await filesRepo.UpsertAsync(fileEntry, ct);

            // 计算内容哈希
            await using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 64, useAsync: true);
            var put = await contentStore.PutAsync(fs, ct);
            var contentId = await contentsRepo.AddOrRefAsync(new ContentEntry
            {
                Size = put.size,
                HashSha256 = put.sha256,
                StoragePath = put.storagePath
            }, ct);

            // 创建版本记录（无快照ID，表示增量变更）
            await versionsRepo.AddAsync(new VersionEntry
            {
                FileId = fileId,
                SnapId = null,
                ContentId = contentId,
                Size = put.size,
                HashSha256 = put.sha256,
                Modified = timestamp,
                IsDeleted = false
            }, ct);
        }

        private async Task ProcessFileDeleteAsync(long rootId, string relPath, CancellationToken ct)
        {
            var file = await filesRepo.GetByPathAsync(rootId, relPath, ct);
            if (file == null) return;

            await versionsRepo.AddAsync(new VersionEntry
            {
                FileId = file.FileId,
                SnapId = null,
                ContentId = null,
                Size = null,
                HashSha256 = null,
                Modified = DateTime.UtcNow,
                IsDeleted = true
            }, ct);
        }

        private async Task ProcessFileRenameAsync(long rootId, string oldPath, string newPath, CancellationToken ct)
        {
            var file = await filesRepo.GetByPathAsync(rootId, oldPath, ct);
            if (file == null) return;

            // 更新文件路径
            var updatedFile = new FileEntry
            {
                FileId = file.FileId,
                RootId = file.RootId,
                RelativePath = newPath,
                FirstSeenAt = file.FirstSeenAt,
                IsDirectory = file.IsDirectory,
                IsSymlink = file.IsSymlink,
                Attributes = file.Attributes,
                Created = file.Created,
                Modified = file.Modified
            };
            await filesRepo.UpsertAsync(updatedFile, ct);

            // 记录重命名
            await versionsRepo.AddAsync(new VersionEntry
            {
                FileId = file.FileId,
                SnapId = null,
                ContentId = null,
                Size = null,
                HashSha256 = null,
                Modified = DateTime.UtcNow,
                IsDeleted = false,
                IsRenamedFrom = oldPath
            }, ct);
        }

        private async Task ProcessMetaChangeAsync(long rootId, string relPath, DateTime timestamp, CancellationToken ct)
        {
            var file = await filesRepo.GetByPathAsync(rootId, relPath, ct);
            if (file == null) return;

            await versionsRepo.AddAsync(new VersionEntry
            {
                FileId = file.FileId,
                SnapId = null,
                ContentId = null,
                Size = null,
                HashSha256 = null,
                Modified = timestamp,
                IsDeleted = false
            }, ct);
        }
    }

    public enum ChangeType
    {
        Added,
        Modified,
        Deleted,
        Renamed,
        Meta
    }

    public sealed class FileChange
    {
        public ChangeType Type { get; init; }
        public string? OldPath { get; init; }
        public string NewPath { get; init; } = string.Empty;
        public ulong FileReferenceNumber { get; init; }
        public UsnReason Reason { get; init; }
        public DateTime Timestamp { get; init; }
    }
}
