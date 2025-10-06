using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TimeScope.Core.Indexing;
using TimeScope.Core.Diff;
using TimeScope.Core.Storage;
using TimeScope.Core.Storage.Sqlite;
using TimeScope.Service.Background;
using TimeScope.Core.Indexing.Usn;
using TimeScope.Core.Restore;

namespace TimeScope.Service.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddTimeScopePersistence(this IServiceCollection services, IConfiguration config)
        {
            var dbPath = config["Store:DbPath"] ?? "timescope.db";
            var contentRoot = config["Store:ContentRoot"] ?? "store";

            services.AddSingleton<ISqliteConnectionFactory>(_ => new SqliteConnectionFactory(dbPath));
            services.AddSingleton<IContentStore>(_ => new FileSystemContentStore(contentRoot));
            services.AddScoped<IRootsRepository, RootsRepository>();
            services.AddScoped<ISnapshotsRepository, SnapshotsRepository>();
            services.AddScoped<IFilesRepository, FilesRepository>();
            services.AddScoped<IVersionsRepository, VersionsRepository>();
            services.AddScoped<IContentsRepository, ContentsRepository>();
            services.AddScoped<IFullScanner, FullScanner>();
            services.AddScoped<IDiffEngine, SqliteDiffEngine>();
            services.AddSingleton<IBackgroundTaskQueue>(_ => new BackgroundTaskQueue());
            services.AddHostedService<QueuedHostedService>();
            services.AddSingleton<IUsnWatcher, UsnWatcherSkeleton>();
            services.AddHostedService<UsnBatchWorker>();
            services.AddScoped<UsnChangeTracker>();
            services.AddScoped<IVssSnapshotProvider, TimeScope.Core.Indexing.Vss.VssSnapshotProvider>();
            services.AddScoped<IRestoreEngine, RestoreEngine>();
            return services;
        }
    }
}


