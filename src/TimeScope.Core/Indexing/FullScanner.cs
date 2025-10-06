using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TimeScope.Core.Models;
using TimeScope.Core.Storage;

namespace TimeScope.Core.Indexing
{
    public sealed class FullScanner : IFullScanner
    {
        private readonly IFilesRepository filesRepo;
        private readonly IVersionsRepository versionsRepo;
        private readonly IContentsRepository contentsRepo;
        private readonly IContentStore contentStore;

        public FullScanner(IFilesRepository filesRepo, IVersionsRepository versionsRepo, IContentsRepository contentsRepo, IContentStore contentStore)
        {
            this.filesRepo = filesRepo;
            this.versionsRepo = versionsRepo;
            this.contentsRepo = contentsRepo;
            this.contentStore = contentStore;
        }

        public async Task ScanAsync(long rootId, string rootPath, long snapId, CancellationToken ct)
        {
            var rootFull = Path.GetFullPath(rootPath);
            // 简化：同步枚举，后续可改为并行/管线化
            foreach (var path in Directory.EnumerateFiles(rootFull, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(rootFull, path);
                var info = new FileInfo(path);
                var entry = new FileEntry
                {
                    RootId = rootId,
                    RelativePath = rel,
                    FirstSeenAt = DateTime.UtcNow,
                    IsDirectory = false,
                    IsSymlink = false,
                    Attributes = (int)info.Attributes,
                    Created = info.CreationTimeUtc,
                    Modified = info.LastWriteTimeUtc
                };
                var fileId = await filesRepo.UpsertAsync(entry, ct);

                await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 64, useAsync: true);
                var put = await contentStore.PutAsync(fs, ct);

                var contentId = await contentsRepo.AddOrRefAsync(new ContentEntry
                {
                    Size = put.size,
                    HashSha256 = put.sha256,
                    StoragePath = put.storagePath
                }, ct);

                await versionsRepo.AddAsync(new VersionEntry
                {
                    FileId = fileId,
                    SnapId = snapId,
                    ContentId = contentId,
                    Size = put.size,
                    HashSha256 = put.sha256,
                    Modified = info.LastWriteTimeUtc,
                    IsDeleted = false
                }, ct);
            }
        }
    }
}


