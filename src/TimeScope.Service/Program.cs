using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TimeScope.Core.Storage.Sqlite;
using TimeScope.Service.Extensions;

var builder = WebApplication.CreateBuilder(args);

// gRPC
builder.Services.AddGrpc();

// 注册持久化与内容存储
builder.Services.AddTimeScopePersistence(builder.Configuration);

var app = builder.Build();

// 初始化数据库 Schema（一次性）
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<ISqliteConnectionFactory>();
    await using var conn = await factory.OpenAsync(CancellationToken.None);
    var schemaPath = Path.Combine(AppContext.BaseDirectory, "schema.sql");
    if (File.Exists(schemaPath))
    {
        await SchemaInitializer.EnsureCreatedAsync(conn, schemaPath, CancellationToken.None);
    }
}

app.MapGet("/", () => "TimeScope.Service is running. Use gRPC client to connect.");

app.MapGrpcService<TimeScope.Service.Services.RootsService>();
app.MapGrpcService<TimeScope.Service.Services.SnapshotsService>();
app.MapGrpcService<TimeScope.Service.Services.RestoreService>();

app.Run();


