using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace TimeScope.Core.Storage.Sqlite
{
    public interface ISqliteConnectionFactory
    {
        Task<SqliteConnection> OpenAsync(CancellationToken ct);
        string DbPath { get; }
    }

    public sealed class SqliteConnectionFactory : ISqliteConnectionFactory
    {
        public string DbPath { get; }

        public SqliteConnectionFactory(string dbPath)
        {
            if (string.IsNullOrWhiteSpace(dbPath)) throw new ArgumentException("dbPath is null or empty", nameof(dbPath));
            var expanded = Environment.ExpandEnvironmentVariables(dbPath);
            var full = Path.GetFullPath(expanded);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            DbPath = full;
        }

        public async Task<SqliteConnection> OpenAsync(CancellationToken ct)
        {
            var cs = new SqliteConnectionStringBuilder
            {
                DataSource = DbPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Default
            }.ToString();
            var conn = new SqliteConnection(cs);
            await conn.OpenAsync(ct).ConfigureAwait(false);
            // WAL 推荐
            var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;";
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            return conn;
        }
    }
}


