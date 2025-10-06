using System;

namespace TimeScope.Core.Models
{
    public sealed class Root
    {
        public long RootId { get; init; }
        public string Path { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public bool IsVssEnabled { get; init; }
        public string? IncludePatterns { get; init; }
        public string? ExcludePatterns { get; init; }
    }

    public sealed class Snapshot
    {
        public long SnapId { get; init; }
        public long RootId { get; init; }
        public DateTime CreatedAt { get; init; }
        public string Method { get; init; } = "live"; // vss | live
        public string? Note { get; init; }
        public string State { get; init; } = "complete"; // complete | partial
    }

    public sealed class FileEntry
    {
        public long FileId { get; init; }
        public long RootId { get; init; }
        public string RelativePath { get; init; } = string.Empty;
        public DateTime FirstSeenAt { get; init; }
        public bool IsDirectory { get; init; }
        public bool IsSymlink { get; init; }
        public int? Attributes { get; init; }
        public DateTime? Created { get; init; }
        public DateTime? Modified { get; init; }
    }

    public sealed class VersionEntry
    {
        public long VersionId { get; init; }
        public long FileId { get; init; }
        public long? SnapId { get; init; }
        public long? ContentId { get; init; }
        public long? Size { get; init; }
        public string? HashSha256 { get; init; }
        public DateTime? Modified { get; init; }
        public bool IsDeleted { get; init; }
        public string? IsRenamedFrom { get; init; }
    }

    public sealed class ContentEntry
    {
        public long ContentId { get; init; }
        public long Size { get; init; }
        public string HashSha256 { get; init; } = string.Empty;
        public string StoragePath { get; init; } = string.Empty;
        public int RefCount { get; init; }
    }
}


