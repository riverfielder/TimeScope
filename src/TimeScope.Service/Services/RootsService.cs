using Grpc.Core;

namespace TimeScope.Service.Services
{
    // 生成代码命名空间默认与 proto.package 一致（timescope）
    public sealed class RootsService : Timescope.Roots.RootsBase
    {
        private readonly TimeScope.Core.Storage.IRootsRepository rootsRepo;

        public RootsService(TimeScope.Core.Storage.IRootsRepository rootsRepo)
        {
            this.rootsRepo = rootsRepo;
        }

        public override Task<Timescope.AddRootReply> AddRoot(Timescope.AddRootRequest request, ServerCallContext context)
        {
            return AddAsyncImpl(request, context);
        }

        public override Task<Timescope.ListRootsReply> ListRoots(Timescope.ListRootsRequest request, ServerCallContext context)
        {
            return ListAsyncImpl(context);
        }

        public override Task<Timescope.RemoveRootReply> RemoveRoot(Timescope.RemoveRootRequest request, ServerCallContext context)
        {
            return RemoveAsyncImpl(request, context);
        }

        private async Task<Timescope.AddRootReply> AddAsyncImpl(Timescope.AddRootRequest request, ServerCallContext context)
        {
            var model = new TimeScope.Core.Models.Root
            {
                Path = request.Path,
                CreatedAt = DateTime.UtcNow,
                IsVssEnabled = request.VssEnabled,
                IncludePatterns = request.IncludePatterns,
                ExcludePatterns = request.ExcludePatterns
            };
            var id = await rootsRepo.AddAsync(model, context.CancellationToken);
            return new Timescope.AddRootReply { RootId = id };
        }

        private async Task<Timescope.ListRootsReply> ListAsyncImpl(ServerCallContext context)
        {
            var list = await rootsRepo.ListAsync(context.CancellationToken);
            var reply = new Timescope.ListRootsReply();
            foreach (var r in list)
            {
                reply.Roots.Add(new Timescope.RootInfo
                {
                    RootId = r.RootId,
                    Path = r.Path,
                    CreatedAt = r.CreatedAt.ToString("O"),
                    VssEnabled = r.IsVssEnabled
                });
            }
            return reply;
        }

        private async Task<Timescope.RemoveRootReply> RemoveAsyncImpl(Timescope.RemoveRootRequest request, ServerCallContext context)
        {
            var ok = await rootsRepo.RemoveAsync(request.RootId, context.CancellationToken);
            return new Timescope.RemoveRootReply { Ok = ok };
        }
    }
}


