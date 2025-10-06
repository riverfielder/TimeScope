using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Diff
{
    public enum ChangeType { Added, Deleted, Modified, Renamed, Meta }

    public sealed class DiffItem
    {
        public string RelativePath { get; init; } = string.Empty;
        public ChangeType Type { get; init; }
        public string? Extra { get; init; }
    }

    public interface IDiffEngine
    {
        Task<IAsyncEnumerable<DiffItem>> DiffAsync(long rootId, long aSnapId, long bSnapId, CancellationToken ct);
    }
}


