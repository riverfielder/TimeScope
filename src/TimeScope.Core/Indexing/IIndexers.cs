using System;
using System.Threading;
using System.Threading.Tasks;

namespace TimeScope.Core.Indexing
{
    public interface IFullScanner
    {
        Task ScanAsync(long rootId, string rootPath, long snapId, CancellationToken ct);
    }

    public interface IUsnWatcher : IAsyncDisposable
    {
        // 当检测到 USN 活动时触发（实现方可节流/合并），参数为活动时间
        event Action<DateTime>? Activity;
        
        // 当解析到 USN 记录时触发
        event Action<Usn.UsnParsedRecord>? RecordReceived;

        Task StartAsync(string volumeRoot, CancellationToken ct);
    }

    public interface IVssSnapshotProvider : IAsyncDisposable
    {
        Task<(bool ok, string? snapshotRoot)> CreateSnapshotAsync(string volumeRoot, CancellationToken ct);
    }
}


