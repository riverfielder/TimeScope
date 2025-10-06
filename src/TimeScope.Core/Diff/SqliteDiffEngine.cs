using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace TimeScope.Core.Diff
{
    public sealed class SqliteDiffEngine : IDiffEngine
    {
        private readonly Storage.Sqlite.ISqliteConnectionFactory factory;

        public SqliteDiffEngine(Storage.Sqlite.ISqliteConnectionFactory factory)
        {
            this.factory = factory;
        }

        public async Task<IAsyncEnumerable<DiffItem>> DiffAsync(long rootId, long aSnapId, long bSnapId, CancellationToken ct)
        {
            // 计算两个快照下每个路径对应的 content/hash 视图，然后比较
            var channel = System.Threading.Channels.Channel.CreateUnbounded<DiffItem>();

            _ = Task.Run(async () =>
            {
                await using var conn = await factory.OpenAsync(ct);

                var sql = @"
WITH a AS (
  SELECT f.rel_path, v.content_id, v.hash_sha256
  FROM Files f
  JOIN Versions v ON v.file_id = f.file_id
  WHERE f.root_id = $r AND v.snap_id = $a AND v.is_deleted = 0
),
b AS (
  SELECT f.rel_path, v.content_id, v.hash_sha256
  FROM Files f
  JOIN Versions v ON v.file_id = f.file_id
  WHERE f.root_id = $r AND v.snap_id = $b AND v.is_deleted = 0
),
allp AS (
  SELECT rel_path FROM a
  UNION
  SELECT rel_path FROM b
)
SELECT allp.rel_path,
       a.content_id AS a_id, b.content_id AS b_id,
       a.hash_sha256 AS a_hash, b.hash_sha256 AS b_hash
FROM allp
LEFT JOIN a ON a.rel_path = allp.rel_path
LEFT JOIN b ON b.rel_path = allp.rel_path;";

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                cmd.Parameters.AddWithValue("$r", rootId);
                cmd.Parameters.AddWithValue("$a", aSnapId);
                cmd.Parameters.AddWithValue("$b", bSnapId);

                await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await reader.ReadAsync(ct).ConfigureAwait(false))
                {
                    var path = reader.GetString(0);
                    var aNull = reader.IsDBNull(1);
                    var bNull = reader.IsDBNull(2);

                    if (aNull && !bNull)
                    {
                        await channel.Writer.WriteAsync(new DiffItem { RelativePath = path, Type = ChangeType.Added }, ct);
                    }
                    else if (!aNull && bNull)
                    {
                        await channel.Writer.WriteAsync(new DiffItem { RelativePath = path, Type = ChangeType.Deleted }, ct);
                    }
                    else if (!aNull && !bNull)
                    {
                        var aHash = reader.IsDBNull(3) ? null : reader.GetString(3);
                        var bHash = reader.IsDBNull(4) ? null : reader.GetString(4);
                        if (aHash != bHash)
                        {
                            await channel.Writer.WriteAsync(new DiffItem { RelativePath = path, Type = ChangeType.Modified }, ct);
                        }
                    }
                }

                channel.Writer.TryComplete();
            }, ct);

            return channel.Reader.ReadAllAsync(ct);
        }
    }
}


