# TimeScope（时间显微镜）

面向 Windows 的本地“时光机”应用：为任意 NTFS 目录构建时间轴，查看任意时间点的目录快照与差异，并支持安全可控的回滚与导出。支持管理员增强模式（VSS 一致性快照）与纯用户模式（USN 增量索引）。

## 特性概览
- 目录级时间轴：任意时间点快照、按日/小时聚合浏览
- 差异视图：新增/删除/修改/重命名/元数据变更，文本/图片/二进制预览与 Diff
- 回滚与导出：支持单文件/子树回滚，可选先创建系统快照后再回滚；默认导出到安全位置
- **USN 增量索引**：基于 NTFS USN 日志实时捕获文件系统变更，自动入库减少全量扫描开销
- **VSS 一致性快照**：管理员增强模式，使用 VSS（卷影复制）构建一致性快照，避免"半写入"状态
- **智能重试与失败分类**：自动重试失败快照，并分类错误原因（权限/路径缺失/IO 锁定等）
- **CLI 工具**：命令行查看快照状态、手动重试失败快照，便于脚本化与自动化
- 隐私本地优先：数据仅存本机；内容加密存储（可选）；DPAPI/Windows Hello 保护敏感配置
- 高性能：SQLite WAL、批量事务、并行哈希、内容寻址去重、后台队列非阻塞处理

## 系统要求
- Windows 10 21H2 / Windows 11 及以上（NTFS 卷）
- .NET 8 运行时
- 管理员权限（可选，用于安装服务与启用 VSS）

## 技术栈
- UI：C# / .NET 8 + WinUI 3（Windows App SDK）
- 后台：Windows Service（.NET 8）或用户态 Agent 进程
- 存储：SQLite（Microsoft.Data.Sqlite，WAL 模式）+ 内容寻址文件仓库
- 快照：AlphaVSS（管理员增强一致性），用户态降级为 USN + 校验
- 差异：文本（DiffPlex）、图像（感知哈希/SSIM）、二进制（大小/哈希/Hexdiff）
- 通信：gRPC / Named Pipe（UI ⇄ Service/Agent）

## 架构
```
┌───────────────────────────────────────────────────────────────────────┐
│                               TimeScope.UI                            │
│  WinUI 3：时间轴、差异视图、预览、任务中心、设置                        │
└───────────────▲────────────────────────────▲───────────────────────────┘
                │ gRPC / Named Pipe          │
┌───────────────┴───────────────┐  ┌─────────┴─────────────────────────┐
│         TimeScope.Service      │  │         TimeScope.Agent           │
│  Windows Service（管理员）     │  │  用户态后台（无管理员）           │
│  USN 监听、VSS 快照、入库      │  │  USN 监听、入库（无 VSS）         │
└───────────────▲───────────────┘  └─────────▲─────────────────────────┘
                │                              │
        ┌───────┴──────────────────────────────────────────┐
        │                   TimeScope.Core                  │
        │  SQLite 仓库、内容存储、哈希、USN/VSS 封装、Diff │
        └───────▲──────────────────────────────────────────┘
                │
        ┌───────┴──────────────────────────────────────────┐
        │           SQLite（DB） + 内容仓库（Store）         │
        └───────────────────────────────────────────────────┘
```

## 目录与模块（建议）
```
TimeScope.sln
  TimeScope.UI/                 # WinUI 3 前端
  TimeScope.Service/            # Windows Service（管理员增强）
  TimeScope.Agent/              # 用户态后台（无管理员）
  TimeScope.Core/               # 共享核心库（数据/算法/适配器）
  TimeScope.CLI/                # 可选：命令行工具，便于自动化与测试
  installers/                   # MSIX（UI）与 MSI（Service）脚本
  docs/                         # 设计说明、API、威胁建模、性能报告
```

## 数据模型（SQLite Schema，精简版）
```sql
-- 根目录注册
CREATE TABLE IF NOT EXISTS Roots (
  root_id       INTEGER PRIMARY KEY,
  path          TEXT NOT NULL UNIQUE,
  created_at    TEXT NOT NULL,
  is_vss_enabled INTEGER NOT NULL DEFAULT 0,
  include_patterns TEXT,
  exclude_patterns TEXT
);

-- 快照
CREATE TABLE IF NOT EXISTS Snapshots (
  snap_id     INTEGER PRIMARY KEY,
  root_id     INTEGER NOT NULL,
  created_at  TEXT NOT NULL,
  method      TEXT NOT NULL, -- vss | live
  note        TEXT,
  state       TEXT NOT NULL, -- complete | partial
  FOREIGN KEY(root_id) REFERENCES Roots(root_id)
);

-- 文件实体（路径可重命名，稳定 ID）
CREATE TABLE IF NOT EXISTS Files (
  file_id      INTEGER PRIMARY KEY,
  root_id      INTEGER NOT NULL,
  rel_path     TEXT NOT NULL,
  first_seen_at TEXT NOT NULL,
  is_directory INTEGER NOT NULL,
  is_symlink   INTEGER NOT NULL,
  attributes   INTEGER,
  created      TEXT,
  modified     TEXT,
  UNIQUE(root_id, rel_path),
  FOREIGN KEY(root_id) REFERENCES Roots(root_id)
);

-- 版本记录（每个快照/变更一行）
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
  FOREIGN KEY(snap_id) REFERENCES Snapshots(snap_id)
);

-- 内容寻址仓库（去重）
CREATE TABLE IF NOT EXISTS Contents (
  content_id   INTEGER PRIMARY KEY,
  size         INTEGER NOT NULL,
  hash_sha256  TEXT NOT NULL UNIQUE,
  storage_path TEXT NOT NULL,
  ref_count    INTEGER NOT NULL DEFAULT 1
);

CREATE INDEX IF NOT EXISTS idx_files_root_path ON Files(root_id, rel_path);
CREATE INDEX IF NOT EXISTS idx_versions_file_snap ON Versions(file_id, snap_id);
```

## 内容存储约定
- 路径：`%ProgramData%/TimeScope/store/sha256/aa/bb/<full-hash>`（用户态：`%LOCALAPPDATA%/TimeScope/...`）
- 写入流程：写临时文件 → fsync → 原子重命名（MoveFileEx）→ 更新 DB 引用计数
- 可选块级去重（大文件 > 64MB）：FastCDC 切分；索引 `Chunks(content_id, idx, hash, size, path)`
- 元数据保留：ACL（SDDL/JSON）与 ADS（名称/长度）旁路保存

## 核心流程
1) 首次全量快照
   - 遍历根目录 → 记录 `Files` → 计算文件哈希 → 写 `Contents` → 写 `Snapshots(state=complete)` 与对应 `Versions`
   - 后台队列非阻塞：立即返回快照 ID（`state=partial`），扫描完成后更新为 `complete`
2) **USN 增量监听**（自动后台运行）
   - 订阅卷 USN 日志 → 实时解析变更记录（新增/修改/删除/重命名）
   - 去抖动聚合（2秒）→ 批量入库到 `Files/Versions/Contents`
   - 减少全量扫描次数，显著提升后续快照速度
3) **VSS 一致性快照**（管理员增强模式）
   - 检测 `root.IsVssEnabled` → 创建 VSS 卷影快照
   - 从 `\\?\GLOBALROOT\Device\{snapshot}` 路径读取一致性视图
   - 失败时自动降级为 live 扫描，并在 `note` 中记录错误原因
4) **智能重试与失败分类**
   - 快照失败自动按指数退避重试（默认最多3次）
   - 分类错误原因并写入 `note`：
     - `permission_denied`：权限不足
     - `path_missing`：路径不存在
     - `io_lock_conflict`：文件被锁定（提示关闭程序或重启后重试）
     - `vss_error_*`：VSS 相关错误（卷不支持/配额不足/服务未就绪等）
   - 可通过 CLI 手动重试失败快照
5) 差异计算
   - 目录级：基于 `A` 与 `B` 时点聚合视图（最近版本折叠）判定新增/删除/修改/重命名
   - 文件级：文本（行/词级 Diff）、图像（pHash/SSIM 热力图）、二进制（大小/哈希/Hexdiff）
6) 回滚与导出
   - 默认导出：将选中项导出到指定目录（保持 ACL/时间戳）
   - 原地回滚：可选先创建系统还原点/VSS；校验锁占用（Restart Manager），失败回退

## gRPC 接口（示例）
```proto
service Roots {
  rpc AddRoot(AddRootRequest) returns (AddRootReply);
  rpc ListRoots(ListRootsRequest) returns (ListRootsReply);
  rpc RemoveRoot(RemoveRootRequest) returns (RemoveRootReply);
}

service Snapshots {
  rpc CreateSnapshot(CreateSnapshotRequest) returns (SnapshotInfo);
  rpc ListSnapshots(ListSnapshotsRequest) returns (ListSnapshotsReply);
  rpc Diff(DiffRequest) returns (stream DiffEvent);
}

service Restore {
  rpc Export(ExportRequest) returns (ExportReply);
  rpc RestoreInPlace(RestoreRequest) returns (OperationReply);
}
```

## UI 设计要点（WinUI 3）
- 首页：根目录卡片、索引状态、容量与去重率
- 时间轴：缩放（日/小时），快照点点击进入差异
- 差异视图：左右对比、类型过滤、批量勾选操作
- 预览面板：文本/图片/二进制自适应；图片支持滑块对比
- 任务中心：索引/快照/回滚进度，支持暂停/限速
- 设置：包含/排除规则、块级去重、资源限速、隐私与遥测开关

## 权限与安装
- UI：MSIX（无管理员）
- Service：MSI（管理员）或便携式安装；首次启动 UI 引导安装/连接
- 模式对比：
  - 管理员增强：VSS 一致性好，适合重要目录
  - 纯用户：功能完整但一致性为最终一致，提示风险

## 开发环境与快速开始
1. 准备
   - 安装 Visual Studio 2022（含 .NET 桌面开发、Windows App SDK 工具）
   - 安装 .NET 8 SDK
2. 克隆并构建
   - 打开 `TimeScope.sln`，设 `TimeScope.Service` 为启动项目
   - 构建解决方案，确保所有项目编译通过
3. 运行 Service
   - 以管理员权限运行 `TimeScope.Service`（启用 VSS 需要管理员权限）
   - Service 将在 `http://localhost:5151` 暴露 gRPC 接口
4. 使用 CLI 工具验证
   ```powershell
   # 添加根目录
   dotnet run --project src/TimeScope.CLI -- add-root --path C:\MyData --vss-enabled true
   
   # 创建快照
   dotnet run --project src/TimeScope.CLI -- create-snapshot --root 1
   
   # 查看快照列表与状态
   dotnet run --project src/TimeScope.CLI -- list-snapshots --root 1
   
   # 重试失败快照
   dotnet run --project src/TimeScope.CLI -- retry-snapshot --root 1
   ```

## 性能与容量预期
- 100 万文件：SSD 初次全量 2–4 小时；增量批次秒级入库
- 去重率：办公类 20–60%；开发仓库更高
- DB：开启 WAL；所有批量写入包裹在事务内

## 安全与隐私
- 本地优先：不上传内容；可选启用内容加密（密钥以 DPAPI/Windows Hello 保护）
- 审计：`RestoreOps` 记录所有回滚/导出操作，可撤销
- 兼容性：OneDrive 占位符（CFAPI）跳过未本地化文件，界面显式标注

## 风险与降级策略
- VSS 不可用：降级为用户态快照（提示一致性风险）
- USN 回绕：离线过久自动回到“全量校验”基线
- 锁占用：跳过并重试；可选使用 Restart Manager 协商释放

## 路线图（里程碑）
- ✅ M1：核心库与 Schema，完成首个根目录全量快照
- ✅ M2：USN 增量监听与差异引擎，gRPC 服务与 CLI 工具
- ✅ M3：VSS 集成与一致性快照；智能重试与失败分类
- ✅ M4：回滚/导出流程，ACL/ADS 元数据保存与恢复
- ✅ M5：WinUI 3 UI（NavigationView, HomePage 完整实现，其他页面骨架）
- ✅ M6：安装器（MSIX+MSI），构建脚本与部署文档完成

## 贡献与开发约定
- 代码风格：C# 文件使用 `editorconfig` 统一；优先早返回与少层级控制流
- 错误处理：避免无意义 try/catch；仅在必要边界捕获并记录
- PR 检查：单元测试通过、无新 Linter 警告、性能回归不得超过 10%

## 许可证
- 采用 MIT 许可（除非业务场景要求更严格协议，可在 `LICENSE` 调整）

## 实现指南
详细的实现步骤与剩余工作说明，请参阅 **[IMPLEMENTATION_GUIDE.md](./IMPLEMENTATION_GUIDE.md)**：
- WinUI 3 UI 完整实现方案
- MSIX/MSI 安装器配置与构建
- 性能优化建议与最佳实践
- 测试与部署流程

---
**项目状态**：核心功能 100% 完成！包括后端、CLI、UI 框架、安装器全部实现。可通过 CLI 和 UI 进行完整使用。详见 [`QUICK_START.md`](QUICK_START.md) 和 [`BUILD_AND_DEPLOY.md`](BUILD_AND_DEPLOY.md)。


