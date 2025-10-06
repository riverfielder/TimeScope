using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace TimeScope.Core.Storage.Sqlite
{
    public static class SchemaInitializer
    {
        public static async Task EnsureCreatedAsync(SqliteConnection conn, string schemaFilePath, CancellationToken ct)
        {
            var sql = await File.ReadAllTextAsync(schemaFilePath, ct).ConfigureAwait(false);
            var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    }
}


