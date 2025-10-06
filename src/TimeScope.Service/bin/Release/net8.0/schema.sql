PRAGMA journal_mode=WAL;
PRAGMA synchronous=NORMAL;
PRAGMA foreign_keys=ON;

CREATE TABLE IF NOT EXISTS Roots (
  root_id        INTEGER PRIMARY KEY,
  path           TEXT NOT NULL UNIQUE,
  created_at     TEXT NOT NULL,
  is_vss_enabled INTEGER NOT NULL DEFAULT 0,
  include_patterns TEXT,
  exclude_patterns TEXT
);

CREATE TABLE IF NOT EXISTS Snapshots (
  snap_id     INTEGER PRIMARY KEY,
  root_id     INTEGER NOT NULL,
  created_at  TEXT NOT NULL,
  method      TEXT NOT NULL,
  note        TEXT,
  state       TEXT NOT NULL,
  FOREIGN KEY(root_id) REFERENCES Roots(root_id)
);

CREATE TABLE IF NOT EXISTS Files (
  file_id       INTEGER PRIMARY KEY,
  root_id       INTEGER NOT NULL,
  rel_path      TEXT NOT NULL,
  first_seen_at TEXT NOT NULL,
  is_directory  INTEGER NOT NULL,
  is_symlink    INTEGER NOT NULL,
  attributes    INTEGER,
  created       TEXT,
  modified      TEXT,
  UNIQUE(root_id, rel_path),
  FOREIGN KEY(root_id) REFERENCES Roots(root_id)
);

CREATE TABLE IF NOT EXISTS Contents (
  content_id   INTEGER PRIMARY KEY,
  size         INTEGER NOT NULL,
  hash_sha256  TEXT NOT NULL UNIQUE,
  storage_path TEXT NOT NULL,
  ref_count    INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Versions (
  version_id    INTEGER PRIMARY KEY,
  file_id       INTEGER NOT NULL,
  snap_id       INTEGER,
  content_id    INTEGER,
  size          INTEGER,
  hash_sha256   TEXT,
  modified      TEXT,
  is_deleted    INTEGER NOT NULL DEFAULT 0,
  is_renamed_from TEXT,
  FOREIGN KEY(file_id) REFERENCES Files(file_id),
  FOREIGN KEY(snap_id) REFERENCES Snapshots(snap_id),
  FOREIGN KEY(content_id) REFERENCES Contents(content_id)
);

CREATE INDEX IF NOT EXISTS idx_files_root_path ON Files(root_id, rel_path);
CREATE INDEX IF NOT EXISTS idx_versions_file_snap ON Versions(file_id, snap_id);


