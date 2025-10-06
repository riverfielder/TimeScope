using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace TimeScope.Service.Services
{
    public sealed class SnapshotsService : Timescope.Snapshots.SnapshotsBase
    {
        private readonly TimeScope.Core.Storage.ISnapshotsRepository snapsRepo;
        private readonly TimeScope.Core.Storage.IRootsRepository rootsRepo;
        private readonly TimeScope.Core.Indexing.IFullScanner scanner;
        private readonly TimeScope.Core.Diff.IDiffEngine diffEngine;
        private readonly TimeScope.Core.Indexing.IVssSnapshotProvider vssProvider;

        private readonly ILogger<SnapshotsService> logger;
        private readonly IConfiguration config;

        public SnapshotsService(TimeScope.Core.Storage.ISnapshotsRepository snapsRepo,
                                 TimeScope.Core.Storage.IRootsRepository rootsRepo,
                                 TimeScope.Core.Indexing.IFullScanner scanner,
                                 TimeScope.Core.Diff.IDiffEngine diffEngine,
                                 TimeScope.Core.Indexing.IVssSnapshotProvider vssProvider,
                                 ILogger<SnapshotsService> logger,
                                 IConfiguration config)
        {
            this.snapsRepo = snapsRepo;
            this.rootsRepo = rootsRepo;
            this.scanner = scanner;
            this.diffEngine = diffEngine;
            this.vssProvider = vssProvider;
            this.logger = logger;
            this.config = config;
        }

        public override async Task<Timescope.SnapshotInfo> CreateSnapshot(Timescope.CreateSnapshotRequest request, ServerCallContext context)
        {
            // 先查询 root 配置以确定是否使用 VSS
            var root = await rootsRepo.GetAsync(request.RootId, context.CancellationToken);
            var useVss = root?.IsVssEnabled ?? false;
            
            var snap = new TimeScope.Core.Models.Snapshot
            {
                RootId = request.RootId,
                CreatedAt = DateTime.UtcNow,
                Method = useVss ? "vss" : "live",
                Note = request.Note,
                State = "partial" // 入队后台扫描，完成后置 complete
            };
            var id = await snapsRepo.AddAsync(snap, context.CancellationToken);

            // 入队后台扫描任务
            var queue = context.GetHttpContext().RequestServices.GetRequiredService<TimeScope.Service.Background.IBackgroundTaskQueue>();
            _ = queue.QueueAsync(async ct =>
            {
                try
                {
                    var retry = 0;
                    var maxRetries = config.GetValue<int>("Snapshot:MaxRetries", 3);
                    var baseDelay = config.GetValue<int>("Snapshot:BaseDelayMs", 1000);
                    for (;;)
                    {
                        try
                        {
                            var root = await rootsRepo.GetAsync(request.RootId, ct);
                            if (root != null)
                            {
                                string scanPath = root.Path;
                                if (useVss)
                                {
                                    // 创建 VSS 快照
                                    var (vssOk, vssPath) = await vssProvider.CreateSnapshotAsync(root.Path, ct);
                                    if (vssOk && !string.IsNullOrEmpty(vssPath))
                                    {
                                        scanPath = vssPath;
                                        logger.LogInformation("VSS snapshot created for root {RootId}: {Path}", root.RootId, vssPath);
                                    }
                                    else
                                    {
                                        // VSS 失败，降级为 live 扫描
                                        logger.LogWarning("VSS snapshot failed for root {RootId}, falling back to live scan", root.RootId);
                                        await snapsRepo.UpdateNoteAsync(id, $"vss_failed: {vssPath ?? "unknown"}, fallback to live", ct);
                                    }
                                }
                                
                                await scanner.ScanAsync(root.RootId, scanPath, id, ct);
                                await snapsRepo.UpdateStateAsync(id, "complete", ct);
                                
                                if (useVss)
                                {
                                    // 清理 VSS 快照资源
                                    await vssProvider.DisposeAsync();
                                }
                            }
                            break;
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            retry++;
                            logger.LogWarning(ex, "Snapshot {SnapId} failed attempt {Retry}", id, retry);
                            var note = BuildErrorNote(ex);
                            await snapsRepo.UpdateNoteAsync(id, note, CancellationToken.None);
                            if (retry > maxRetries)
                            {
                                await snapsRepo.UpdateStateAsync(id, "failed", CancellationToken.None);
                                throw;
                            }
                            var delay = TimeSpan.FromMilliseconds(baseDelay * Math.Pow(2, retry - 1));
                            await Task.Delay(delay, ct);
                        }
                    }
                }
                catch
                {
                    // 若到达这里，说明超过最大重试仍失败
                    throw;
                }
            });
            return new Timescope.SnapshotInfo
            {
                SnapId = id,
                RootId = snap.RootId,
                CreatedAt = snap.CreatedAt.ToString("O"),
                Method = snap.Method,
                State = snap.State,
                Note = snap.Note ?? string.Empty
            };
        }

        public override async Task<Timescope.ListSnapshotsReply> ListSnapshots(Timescope.ListSnapshotsRequest request, ServerCallContext context)
        {
            var list = await snapsRepo.ListAsync(request.RootId, context.CancellationToken);
            var reply = new Timescope.ListSnapshotsReply();
            foreach (var s in list)
            {
                reply.Snapshots.Add(new Timescope.SnapshotInfo
                {
                    SnapId = s.SnapId,
                    RootId = s.RootId,
                    CreatedAt = s.CreatedAt.ToString("O"),
                    Method = s.Method,
                    State = s.State,
                    Note = s.Note ?? string.Empty
                });
            }
            return reply;
        }

        public override async Task Diff(Timescope.DiffRequest request, IServerStreamWriter<Timescope.DiffEvent> responseStream, ServerCallContext context)
        {
            await foreach (var item in await diffEngine.DiffAsync(request.RootId, request.ASnapId, request.BSnapId, context.CancellationToken))
            {
                var ev = new Timescope.DiffEvent
                {
                    RelPath = item.RelativePath,
                    ChangeType = item.Type.ToString().ToLowerInvariant(),
                    Extra = item.Extra ?? string.Empty
                };
                await responseStream.WriteAsync(ev, context.CancellationToken);
            }
        }

        private static string BuildErrorNote(Exception ex)
        {
            return ex switch
            {
                UnauthorizedAccessException ua => $"permission_denied: {ua.Message}",
                DirectoryNotFoundException dn => $"path_missing: {dn.Message}",
                FileNotFoundException fn => $"file_missing: {fn.Message}",
                IOException io when io.HResult == unchecked((int)0x80070020) => $"io_lock_conflict: {io.Message}",
                IOException io => $"io_error: {io.Message}",
                _ => $"unknown_error: {ex.GetType().Name}: {ex.Message}"
            };
        }
    }
}



