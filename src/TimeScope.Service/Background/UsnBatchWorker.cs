using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TimeScope.Core.Indexing;
using TimeScope.Core.Indexing.Usn;
using TimeScope.Core.Storage;

namespace TimeScope.Service.Background
{
    public sealed class UsnBatchWorker : BackgroundService
    {
        private readonly ILogger<UsnBatchWorker> logger;
        private readonly IUsnWatcher watcher;
        private readonly IBackgroundTaskQueue queue;
        private readonly IServiceProvider serviceProvider;
        private readonly TimeSpan debounce = TimeSpan.FromSeconds(2);
        private DateTime lastActivity = DateTime.MinValue;
        private readonly string volumeRoot;
        private readonly ConcurrentQueue<UsnParsedRecord> pendingRecords = new();

        public UsnBatchWorker(ILogger<UsnBatchWorker> logger, IUsnWatcher watcher, IBackgroundTaskQueue queue, IServiceProvider serviceProvider)
        {
            this.logger = logger;
            this.watcher = watcher;
            this.queue = queue;
            this.serviceProvider = serviceProvider;
            this.volumeRoot = Path.GetPathRoot(Environment.SystemDirectory)!; // 占位：后续从配置/Roots 推断
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            watcher.Activity += OnActivity;
            watcher.RecordReceived += OnRecordReceived;
            _ = watcher.StartAsync(volumeRoot, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                if (lastActivity != DateTime.MinValue && DateTime.UtcNow - lastActivity > debounce)
                {
                    var captured = lastActivity;
                    lastActivity = DateTime.MinValue;
                    await queue.QueueAsync(async ct =>
                    {
                        await ProcessPendingRecordsAsync(captured, ct);
                    });
                }
                await Task.Delay(500, stoppingToken);
            }
        }

        private async Task ProcessPendingRecordsAsync(DateTime when, CancellationToken ct)
        {
            if (pendingRecords.IsEmpty) return;

            var records = new List<UsnParsedRecord>();
            while (pendingRecords.TryDequeue(out var record))
            {
                records.Add(record);
            }

            if (records.Count == 0) return;

            logger.LogInformation("Processing {Count} USN records at {When}", records.Count, when);

            using var scope = serviceProvider.CreateScope();
            var tracker = new UsnChangeTracker(
                scope.ServiceProvider.GetRequiredService<IFilesRepository>(),
                scope.ServiceProvider.GetRequiredService<IVersionsRepository>(),
                scope.ServiceProvider.GetRequiredService<IContentsRepository>(),
                scope.ServiceProvider.GetRequiredService<IContentStore>());

            // 占位：这里需要根据记录确定对应的 rootId 和 rootPath
            // 暂时使用硬编码，后续从配置或数据库查询
            var rootId = 1L; // 占位
            var rootPath = @"C:\"; // 占位

            try
            {
                await tracker.ProcessChangesAsync(rootId, rootPath, records, ct);
                logger.LogInformation("Successfully processed {Count} USN records", records.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to process USN records");
            }
        }

        private void OnActivity(DateTime when)
        {
            lastActivity = when;
        }

        private void OnRecordReceived(UsnParsedRecord record)
        {
            AddRecord(record);
        }

        // 供 UsnWatcher 调用的方法，用于收集记录
        private void AddRecord(UsnParsedRecord record)
        {
            pendingRecords.Enqueue(record);
        }
    }
}


