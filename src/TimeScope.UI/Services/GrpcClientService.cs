using Grpc.Net.Client;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TimeScope.UI.Services
{
    public class GrpcClientService
    {
        private readonly GrpcChannel channel;
        private readonly Timescope.Roots.RootsClient rootsClient;
        private readonly Timescope.Snapshots.SnapshotsClient snapshotsClient;
        private readonly Timescope.Restore.RestoreClient restoreClient;

        public GrpcClientService(string serverUrl)
        {
            channel = GrpcChannel.ForAddress(serverUrl);
            rootsClient = new Timescope.Roots.RootsClient(channel);
            snapshotsClient = new Timescope.Snapshots.SnapshotsClient(channel);
            restoreClient = new Timescope.Restore.RestoreClient(channel);
        }

        public async Task<Timescope.AddRootReply> AddRootAsync(string path, bool vssEnabled)
        {
            return await rootsClient.AddRootAsync(new Timescope.AddRootRequest
            {
                Path = path,
                VssEnabled = vssEnabled
            });
        }

        public async Task<Timescope.ListRootsReply> ListRootsAsync()
        {
            return await rootsClient.ListRootsAsync(new Timescope.ListRootsRequest());
        }

        public async Task<Timescope.SnapshotInfo> CreateSnapshotAsync(long rootId, string note)
        {
            return await snapshotsClient.CreateSnapshotAsync(new Timescope.CreateSnapshotRequest
            {
                RootId = rootId,
                Note = note
            });
        }

        public async Task<Timescope.ListSnapshotsReply> ListSnapshotsAsync(long rootId)
        {
            return await snapshotsClient.ListSnapshotsAsync(new Timescope.ListSnapshotsRequest
            {
                RootId = rootId
            });
        }

        public async Task<List<Timescope.DiffEvent>> GetDiffAsync(long rootId, long aSnapId, long bSnapId)
        {
            var call = snapshotsClient.Diff(new Timescope.DiffRequest
            {
                RootId = rootId,
                ASnapId = aSnapId,
                BSnapId = bSnapId
            });

            var results = new List<Timescope.DiffEvent>();
            await foreach (var item in call.ResponseStream.ReadAllAsync())
            {
                results.Add(item);
            }
            return results;
        }

        public async Task<Timescope.ExportReply> ExportAsync(long rootId, long snapId, IEnumerable<string> paths, string dest)
        {
            var request = new Timescope.ExportRequest
            {
                RootId = rootId,
                TargetSnapId = snapId,
                Dest = dest,
                PreserveMeta = true
            };
            request.RelPaths.AddRange(paths);
            return await restoreClient.ExportAsync(request);
        }

        public async Task<Timescope.OperationReply> RestoreInPlaceAsync(long rootId, long snapId, IEnumerable<string> paths, bool createBackup)
        {
            var request = new Timescope.RestoreRequest
            {
                RootId = rootId,
                TargetSnapId = snapId,
                CreateBackup = createBackup
            };
            request.RelPaths.AddRange(paths);
            return await restoreClient.RestoreInPlaceAsync(request);
        }
    }
}

