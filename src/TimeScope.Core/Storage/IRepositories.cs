using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TimeScope.Core.Models;

namespace TimeScope.Core.Storage
{
    public interface IRootsRepository
    {
        Task<long> AddAsync(Root root, CancellationToken ct);
        Task<IReadOnlyList<Root>> ListAsync(CancellationToken ct);
        Task<bool> RemoveAsync(long rootId, CancellationToken ct);
        Task<Root?> GetAsync(long rootId, CancellationToken ct);
    }

    public interface ISnapshotsRepository
    {
        Task<long> AddAsync(Snapshot snapshot, CancellationToken ct);
        Task<IReadOnlyList<Snapshot>> ListAsync(long rootId, CancellationToken ct);
        Task UpdateStateAsync(long snapId, string state, CancellationToken ct);
        Task UpdateNoteAsync(long snapId, string? note, CancellationToken ct);
    }

    public interface IFilesRepository
    {
        Task<long> UpsertAsync(FileEntry file, CancellationToken ct);
        Task<FileEntry?> GetByPathAsync(long rootId, string relPath, CancellationToken ct);
    }

    public interface IVersionsRepository
    {
        Task<long> AddAsync(VersionEntry version, CancellationToken ct);
        Task<VersionEntry?> GetAtSnapshotAsync(long fileId, long snapId, CancellationToken ct);
    }

    public interface IContentsRepository
    {
        Task<long> AddOrRefAsync(ContentEntry content, CancellationToken ct);
        Task<ContentEntry?> GetByHashAsync(string sha256, CancellationToken ct);
        Task<bool> DeRefAsync(long contentId, CancellationToken ct);
    }
}


