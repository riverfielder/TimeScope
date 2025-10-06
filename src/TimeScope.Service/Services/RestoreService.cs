using Grpc.Core;
using TimeScope.Core.Restore;

namespace TimeScope.Service.Services
{
    public sealed class RestoreService : Timescope.Restore.RestoreBase
    {
        private readonly IRestoreEngine restoreEngine;

        public RestoreService(IRestoreEngine restoreEngine)
        {
            this.restoreEngine = restoreEngine;
        }

        public override async Task<Timescope.ExportReply> Export(Timescope.ExportRequest request, ServerCallContext context)
        {
            var options = new RestoreOptions
            {
                PreserveMeta = request.PreserveMeta,
                CreateBackup = false,
                OverwriteExisting = true
            };

            var result = await restoreEngine.ExportAsync(
                request.RootId,
                request.TargetSnapId,
                request.RelPaths,
                request.Dest,
                options,
                context.CancellationToken);

            return new Timescope.ExportReply
            {
                Ok = result.Success,
                Message = result.Message ?? string.Empty
            };
        }

        public override async Task<Timescope.OperationReply> RestoreInPlace(Timescope.RestoreRequest request, ServerCallContext context)
        {
            var options = new RestoreOptions
            {
                PreserveMeta = true,
                CreateBackup = request.CreateBackup,
                OverwriteExisting = true
            };

            var result = await restoreEngine.RestoreInPlaceAsync(
                request.RootId,
                request.TargetSnapId,
                request.RelPaths,
                options,
                context.CancellationToken);

            return new Timescope.OperationReply
            {
                Ok = result.Success,
                Message = result.Message ?? string.Empty
            };
        }
    }
}


