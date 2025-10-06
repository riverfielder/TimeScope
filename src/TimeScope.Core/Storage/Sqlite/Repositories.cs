using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using TimeScope.Core.Models;

namespace TimeScope.Core.Storage.Sqlite
{
    public sealed class RootsRepository : IRootsRepository
    {
        private readonly ISqliteConnectionFactory factory;
        public RootsRepository(ISqliteConnectionFactory factory) { this.factory = factory; }

        public async Task<long> AddAsync(Root root, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Roots(path, created_at, is_vss_enabled, include_patterns, exclude_patterns) VALUES ($p,$c,$v,$i,$e); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$p", root.Path);
            cmd.Parameters.AddWithValue("$c", root.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$v", root.IsVssEnabled ? 1 : 0);
            cmd.Parameters.AddWithValue("$i", (object?)root.IncludePatterns ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$e", (object?)root.ExcludePatterns ?? DBNull.Value);
            var id = (long)(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
            return id;
        }

        public async Task<IReadOnlyList<Root>> ListAsync(CancellationToken ct)
        {
            var list = new List<Root>();
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT root_id, path, created_at, is_vss_enabled, include_patterns, exclude_patterns FROM Roots ORDER BY root_id";
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                list.Add(new Root
                {
                    RootId = reader.GetInt64(0),
                    Path = reader.GetString(1),
                    CreatedAt = DateTime.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    IsVssEnabled = reader.GetInt32(3) != 0,
                    IncludePatterns = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ExcludePatterns = reader.IsDBNull(5) ? null : reader.GetString(5)
                });
            }
            return list;
        }

        public async Task<bool> RemoveAsync(long rootId, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Roots WHERE root_id=$id";
            cmd.Parameters.AddWithValue("$id", rootId);
            var n = await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            return n > 0;
        }

        public async Task<Root?> GetAsync(long rootId, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT root_id, path, created_at, is_vss_enabled, include_patterns, exclude_patterns FROM Roots WHERE root_id=$id";
            cmd.Parameters.AddWithValue("$id", rootId);
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                return new Root
                {
                    RootId = reader.GetInt64(0),
                    Path = reader.GetString(1),
                    CreatedAt = DateTime.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    IsVssEnabled = reader.GetInt32(3) != 0,
                    IncludePatterns = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ExcludePatterns = reader.IsDBNull(5) ? null : reader.GetString(5)
                };
            }
            return null;
        }
    }

    public sealed class SnapshotsRepository : ISnapshotsRepository
    {
        private readonly ISqliteConnectionFactory factory;
        public SnapshotsRepository(ISqliteConnectionFactory factory) { this.factory = factory; }

        public async Task<long> AddAsync(Snapshot snapshot, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Snapshots(root_id, created_at, method, note, state) VALUES ($r,$c,$m,$n,$s); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$r", snapshot.RootId);
            cmd.Parameters.AddWithValue("$c", snapshot.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$m", snapshot.Method);
            cmd.Parameters.AddWithValue("$n", (object?)snapshot.Note ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$s", snapshot.State);
            var id = (long)(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
            return id;
        }

        public async Task<IReadOnlyList<Snapshot>> ListAsync(long rootId, CancellationToken ct)
        {
            var list = new List<Snapshot>();
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT snap_id, root_id, created_at, method, note, state FROM Snapshots WHERE root_id=$r ORDER BY snap_id";
            cmd.Parameters.AddWithValue("$r", rootId);
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                list.Add(new Snapshot
                {
                    SnapId = reader.GetInt64(0),
                    RootId = reader.GetInt64(1),
                    CreatedAt = DateTime.Parse(reader.GetString(2), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    Method = reader.GetString(3),
                    Note = reader.IsDBNull(4) ? null : reader.GetString(4),
                    State = reader.GetString(5)
                });
            }
            return list;
        }

        public async Task UpdateStateAsync(long snapId, string state, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Snapshots SET state=$s WHERE snap_id=$id";
            cmd.Parameters.AddWithValue("$s", state);
            cmd.Parameters.AddWithValue("$id", snapId);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        public async Task UpdateNoteAsync(long snapId, string? note, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Snapshots SET note=$n WHERE snap_id=$id";
            cmd.Parameters.AddWithValue("$n", (object?)note ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$id", snapId);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    }

    public sealed class FilesRepository : IFilesRepository
    {
        private readonly ISqliteConnectionFactory factory;
        public FilesRepository(ISqliteConnectionFactory factory) { this.factory = factory; }

        public async Task<long> UpsertAsync(FileEntry file, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);
            try
            {
                // 尝试更新
                var update = conn.CreateCommand();
                update.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)tx;
                update.CommandText = @"UPDATE Files SET first_seen_at=$f, is_directory=$d, is_symlink=$s, attributes=$a, created=$c, modified=$m
                                        WHERE root_id=$r AND rel_path=$p";
                update.Parameters.AddWithValue("$f", file.FirstSeenAt.ToString("O"));
                update.Parameters.AddWithValue("$d", file.IsDirectory ? 1 : 0);
                update.Parameters.AddWithValue("$s", file.IsSymlink ? 1 : 0);
                update.Parameters.AddWithValue("$a", (object?)file.Attributes ?? DBNull.Value);
                update.Parameters.AddWithValue("$c", (object?)file.Created?.ToString("O") ?? DBNull.Value);
                update.Parameters.AddWithValue("$m", (object?)file.Modified?.ToString("O") ?? DBNull.Value);
                update.Parameters.AddWithValue("$r", file.RootId);
                update.Parameters.AddWithValue("$p", file.RelativePath);
                var n = await update.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                if (n == 0)
                {
                    // 插入
                    var insert = conn.CreateCommand();
                    insert.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)tx;
                    insert.CommandText = @"INSERT INTO Files(root_id, rel_path, first_seen_at, is_directory, is_symlink, attributes, created, modified)
                                            VALUES ($r,$p,$f,$d,$s,$a,$c,$m); SELECT last_insert_rowid();";
                    insert.Parameters.AddWithValue("$r", file.RootId);
                    insert.Parameters.AddWithValue("$p", file.RelativePath);
                    insert.Parameters.AddWithValue("$f", file.FirstSeenAt.ToString("O"));
                    insert.Parameters.AddWithValue("$d", file.IsDirectory ? 1 : 0);
                    insert.Parameters.AddWithValue("$s", file.IsSymlink ? 1 : 0);
                    insert.Parameters.AddWithValue("$a", (object?)file.Attributes ?? DBNull.Value);
                    insert.Parameters.AddWithValue("$c", (object?)file.Created?.ToString("O") ?? DBNull.Value);
                    insert.Parameters.AddWithValue("$m", (object?)file.Modified?.ToString("O") ?? DBNull.Value);
                    var id = (long)(await insert.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
                    await tx.CommitAsync(ct).ConfigureAwait(false);
                    return id;
                }
                else
                {
                    // 读取 file_id
                    var query = conn.CreateCommand();
                    query.Transaction = (Microsoft.Data.Sqlite.SqliteTransaction)tx;
                    query.CommandText = "SELECT file_id FROM Files WHERE root_id=$r AND rel_path=$p";
                    query.Parameters.AddWithValue("$r", file.RootId);
                    query.Parameters.AddWithValue("$p", file.RelativePath);
                    var id = (long)(await query.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
                    await tx.CommitAsync(ct).ConfigureAwait(false);
                    return id;
                }
            }
            catch
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                throw;
            }
        }

        public async Task<FileEntry?> GetByPathAsync(long rootId, string relPath, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT file_id, root_id, rel_path, first_seen_at, is_directory, is_symlink, attributes, created, modified FROM Files WHERE root_id=$r AND rel_path=$p";
            cmd.Parameters.AddWithValue("$r", rootId);
            cmd.Parameters.AddWithValue("$p", relPath);
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                return new FileEntry
                {
                    FileId = reader.GetInt64(0),
                    RootId = reader.GetInt64(1),
                    RelativePath = reader.GetString(2),
                    FirstSeenAt = DateTime.Parse(reader.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    IsDirectory = reader.GetInt32(4) != 0,
                    IsSymlink = reader.GetInt32(5) != 0,
                    Attributes = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                    Created = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    Modified = reader.IsDBNull(8) ? null : DateTime.Parse(reader.GetString(8), null, System.Globalization.DateTimeStyles.RoundtripKind)
                };
            }
            return null;
        }
    }

    public sealed class VersionsRepository : IVersionsRepository
    {
        private readonly ISqliteConnectionFactory factory;
        public VersionsRepository(ISqliteConnectionFactory factory) { this.factory = factory; }

        public async Task<long> AddAsync(VersionEntry version, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO Versions(file_id, snap_id, content_id, size, hash_sha256, modified, is_deleted, is_renamed_from)
                                VALUES ($f,$s,$c,$z,$h,$m,$d,$r); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$f", version.FileId);
            cmd.Parameters.AddWithValue("$s", (object?)version.SnapId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$c", (object?)version.ContentId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$z", (object?)version.Size ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$h", (object?)version.HashSha256 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$m", (object?)version.Modified?.ToString("O") ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$d", version.IsDeleted ? 1 : 0);
            cmd.Parameters.AddWithValue("$r", (object?)version.IsRenamedFrom ?? DBNull.Value);
            var id = (long)(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
            return id;
        }

        public async Task<VersionEntry?> GetAtSnapshotAsync(long fileId, long snapId, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT version_id, file_id, snap_id, content_id, size, hash_sha256, modified, is_deleted, is_renamed_from
                                FROM Versions
                                WHERE file_id = $fid AND (snap_id IS NULL OR snap_id <= $sid)
                                ORDER BY COALESCE(snap_id, 9999999999) DESC
                                LIMIT 1";
            cmd.Parameters.AddWithValue("$fid", fileId);
            cmd.Parameters.AddWithValue("$sid", snapId);
            await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                return new VersionEntry
                {
                    VersionId = reader.GetInt64(0),
                    FileId = reader.GetInt64(1),
                    SnapId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
                    ContentId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
                    Size = reader.IsDBNull(4) ? null : reader.GetInt64(4),
                    HashSha256 = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Modified = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    IsDeleted = reader.GetInt32(7) != 0,
                    IsRenamedFrom = reader.IsDBNull(8) ? null : reader.GetString(8)
                };
            }
            return null;
        }
    }

    public sealed class ContentsRepository : IContentsRepository
    {
        private readonly ISqliteConnectionFactory factory;
        public ContentsRepository(ISqliteConnectionFactory factory) { this.factory = factory; }

        public async Task<long> AddOrRefAsync(ContentEntry content, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            // 先尝试查找
            await using (var q = conn.CreateCommand())
            {
                q.CommandText = "SELECT content_id FROM Contents WHERE hash_sha256=$h";
                q.Parameters.AddWithValue("$h", content.HashSha256);
                var existing = (long?)await q.ExecuteScalarAsync(ct).ConfigureAwait(false);
                if (existing.HasValue)
                {
                    // 引用计数+1
                    await using var u = conn.CreateCommand();
                    u.CommandText = "UPDATE Contents SET ref_count = ref_count + 1 WHERE content_id=$id";
                    u.Parameters.AddWithValue("$id", existing.Value);
                    await u.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                    return existing.Value;
                }
            }

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Contents(size, hash_sha256, storage_path, ref_count) VALUES ($z,$h,$p,1); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$z", content.Size);
            cmd.Parameters.AddWithValue("$h", content.HashSha256);
            cmd.Parameters.AddWithValue("$p", content.StoragePath);
            var idNew = (long)(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false) ?? 0L);
            return idNew;
        }

        public async Task<ContentEntry?> GetByHashAsync(string sha256, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT content_id, size, hash_sha256, storage_path, ref_count FROM Contents WHERE hash_sha256=$h";
            cmd.Parameters.AddWithValue("$h", sha256);
            await using var r = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
            if (await r.ReadAsync(ct).ConfigureAwait(false))
            {
                return new ContentEntry
                {
                    ContentId = r.GetInt64(0),
                    Size = r.GetInt64(1),
                    HashSha256 = r.GetString(2),
                    StoragePath = r.GetString(3),
                    RefCount = r.GetInt32(4)
                };
            }
            return null;
        }

        public async Task<bool> DeRefAsync(long contentId, CancellationToken ct)
        {
            await using var conn = await factory.OpenAsync(ct);
            await using var u = conn.CreateCommand();
            u.CommandText = "UPDATE Contents SET ref_count = MAX(ref_count - 1, 0) WHERE content_id=$id";
            u.Parameters.AddWithValue("$id", contentId);
            var n = await u.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            return n > 0;
        }
    }
}


