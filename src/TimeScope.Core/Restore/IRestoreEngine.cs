using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Restore
{
    public sealed class RestoreItem
    {
        public string RelativePath { get; init; } = string.Empty;
        public long? ContentId { get; init; }
        public long? Size { get; init; }
        public string? HashSha256 { get; init; }
    }

    public sealed class RestoreOptions
    {
        public bool PreserveMeta { get; init; } = true;
        public bool CreateBackup { get; init; } = true;
        public bool OverwriteExisting { get; init; } = false;
    }

    public sealed class RestoreResult
    {
        public bool Success { get; init; }
        public int SuccessCount { get; init; }
        public int FailedCount { get; init; }
        public string? Message { get; init; }
        public List<string> FailedPaths { get; init; } = new();
    }

    public interface IRestoreEngine
    {
        Task<RestoreResult> ExportAsync(long rootId, long targetSnapId, IEnumerable<string> relPaths, string destDir, RestoreOptions options, CancellationToken ct);
        Task<RestoreResult> RestoreInPlaceAsync(long rootId, long targetSnapId, IEnumerable<string> relPaths, RestoreOptions options, CancellationToken ct);
    }
}

