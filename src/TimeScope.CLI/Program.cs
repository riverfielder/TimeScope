using System.CommandLine;
using Grpc.Net.Client;

var server = new Option<string>("--server", () => "http://localhost:5151", "gRPC 服务地址");

// list-roots 命令
var listRootsCmd = new Command("list-roots", "列出所有监控的根目录");
listRootsCmd.SetHandler(async (serverUrl) =>
{
    using var channel = GrpcChannel.ForAddress(serverUrl);
    var client = new Timescope.Roots.RootsClient(channel);
    var reply = await client.ListRootsAsync(new Timescope.ListRootsRequest());
    Console.WriteLine($"共 {reply.Roots.Count} 个根目录：");
    foreach (var r in reply.Roots)
    {
        Console.WriteLine($"  Root #{r.RootId}: {r.Path}");
        Console.WriteLine($"    创建时间: {r.CreatedAt}");
        Console.WriteLine($"    VSS: {(r.VssEnabled ? "已启用" : "未启用")}");
        Console.WriteLine();
    }
}, server);

// list-snapshots 命令
var listCmd = new Command("list-snapshots", "列出指定 root 的快照与状态")
{
    new Option<long>("--root", description: "Root Id") { IsRequired = true }
};
listCmd.SetHandler(async (rootId, serverUrl) =>
{
    using var channel = GrpcChannel.ForAddress(serverUrl);
    var client = new Timescope.Snapshots.SnapshotsClient(channel);
    var reply = await client.ListSnapshotsAsync(new Timescope.ListSnapshotsRequest { RootId = rootId });
    foreach (var s in reply.Snapshots)
    {
        Console.WriteLine($"#{s.SnapId} {s.CreatedAt} [{s.State}] {s.Note}");
    }
}, listCmd.Options[0] as Option<long>, server);

var retryCmd = new Command("retry-snapshot", "对失败/部分完成快照进行重试（创建新快照）")
{
    new Option<long>("--root", description: "Root Id") { IsRequired = true },
    new Option<string>("--hint", () => string.Empty, "可选提示，如遇 io_lock_conflict 请关闭相关程序或重启后再试")
};
retryCmd.SetHandler(async (rootId, hint, serverUrl) =>
{
    if (!string.IsNullOrWhiteSpace(hint))
    {
        Console.WriteLine($"Hint: {hint}");
    }
    using var channel = GrpcChannel.ForAddress(serverUrl);
    var client = new Timescope.Snapshots.SnapshotsClient(channel);
    var info = await client.CreateSnapshotAsync(new Timescope.CreateSnapshotRequest { RootId = rootId, Note = "retry by CLI" });
    Console.WriteLine($"Enqueued snapshot #{info.SnapId} for root {rootId}, state={info.State}");
}, retryCmd.Options[0] as Option<long>, retryCmd.Options[1] as Option<string>, server);

// create-snapshot 命令
var createSnapshotCmd = new Command("create-snapshot", "创建新快照")
{
    new Option<long>("--root", description: "Root Id") { IsRequired = true },
    new Option<string>("--note", () => "手动创建", "快照备注")
};
createSnapshotCmd.SetHandler(async (rootId, note, serverUrl) =>
{
    using var channel = GrpcChannel.ForAddress(serverUrl);
    var client = new Timescope.Snapshots.SnapshotsClient(channel);
    var info = await client.CreateSnapshotAsync(new Timescope.CreateSnapshotRequest 
    { 
        RootId = rootId, 
        Note = note 
    });
    Console.WriteLine($"✓ 快照已创建: #{info.SnapId}");
    Console.WriteLine($"  状态: {info.State}");
    Console.WriteLine($"  方法: {info.Method}");
    Console.WriteLine($"  备注: {info.Note}");
}, createSnapshotCmd.Options[0] as Option<long>, createSnapshotCmd.Options[1] as Option<string>, server);

// add-root 命令
var addRootCmd = new Command("add-root", "添加新的监控目录")
{
    new Option<string>("--path", description: "要监控的目录路径") { IsRequired = true },
    new Option<bool>("--vss", () => true, "是否启用 VSS 快照")
};
addRootCmd.SetHandler(async (path, vssEnabled, serverUrl) =>
{
    using var channel = GrpcChannel.ForAddress(serverUrl);
    var client = new Timescope.Roots.RootsClient(channel);
    var reply = await client.AddRootAsync(new Timescope.AddRootRequest 
    { 
        Path = path,
        VssEnabled = vssEnabled 
    });
    Console.WriteLine($"✓ 根目录已添加: #{reply.RootId}");
    Console.WriteLine($"  路径: {path}");
    Console.WriteLine($"  VSS: {(vssEnabled ? "已启用" : "未启用")}");
}, addRootCmd.Options[0] as Option<string>, addRootCmd.Options[1] as Option<bool>, server);

var root = new RootCommand("TimeScope CLI - 时间显微镜命令行工具");
root.AddGlobalOption(server);
root.AddCommand(listRootsCmd);
root.AddCommand(addRootCmd);
root.AddCommand(listCmd);
root.AddCommand(createSnapshotCmd);
root.AddCommand(retryCmd);

return await root.InvokeAsync(args);


