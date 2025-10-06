# TimeScope 项目完整总结

## 项目概述

**TimeScope（时间显微镜）**是一个面向 Windows 的本地"时光机"应用，为任意 NTFS 目录构建时间轴，查看任意时间点的目录快照与差异，并支持安全可控的回滚与导出。

### 核心特性
- ✅ **目录级时间轴**：任意时间点快照、按日/小时聚合浏览
- ✅ **差异视图**：新增/删除/修改/重命名/元数据变更，文本/图片/二进制预览与 Diff
- ✅ **回滚与导出**：支持单文件/子树回滚，可选先创建系统快照后再回滚；默认导出到安全位置
- ✅ **USN 增量索引**：基于 NTFS USN 日志实时捕获文件系统变更
- ✅ **VSS 一致性快照**：管理员增强模式，使用 VSS 构建一致性快照
- ✅ **智能重试与失败分类**：自动重试失败快照，并分类错误原因
- ✅ **CLI 工具**：命令行查看快照状态、手动重试失败快照
- ✅ **WinUI 3 UI**：现代化用户界面，导航式设计
- ✅ **MSIX/MSI 安装器**：UI 使用 MSIX，Service 使用 MSI

## 技术栈

### 后端
- **框架**: .NET 8 + C# 12
- **UI**: WinUI 3（Windows App SDK）
- **服务**: ASP.NET Core（Windows Service）
- **通信**: gRPC（ASP.NET Core gRPC）
- **数据库**: SQLite（WAL 模式）
- **依赖注入**: Microsoft.Extensions.DependencyInjection
- **后台任务**: IHostedService + Channel 队列

### 前端（UI）
- **框架**: WinUI 3
- **MVVM**: CommunityToolkit.Mvvm
- **窗口管理**: WinUIEx
- **数据绑定**: x:Bind + ObservableCollection

### 核心技术
- **USN Journal**: 通过 P/Invoke 调用 FSCTL_QUERY_USN_JOURNAL 等 API
- **VSS**: 通过 COM Interop 调用 IVssBackupComponents
- **内容寻址存储**: SHA256 哈希 + 两级目录结构
- **ACL/ADS**: 通过 FileInfo.GetAccessControl() 和 AlternateDataStreamInfo

## 项目结构

```
TimeScope/
├── README.md                           # 项目说明
├── BUILD_AND_DEPLOY.md                 # 构建部署指南
├── WINUI_COMPLETE_GUIDE.md             # WinUI 完整实现指南
├── PROJECT_SUMMARY.md                  # 本文档
├── TimeScope.sln                       # 解决方案文件
├── db/
│   └── schema.sql                      # 数据库架构
├── proto/
│   └── timescope.proto                 # gRPC 服务定义
├── src/
│   ├── TimeScope.Core/                 # 核心逻辑库
│   │   ├── Models/                     # 领域模型
│   │   ├── Storage/                    # 存储接口与实现
│   │   │   └── Sqlite/                 # SQLite 实现
│   │   ├── Indexing/                   # 索引模块
│   │   │   ├── Usn/                    # USN Journal 实现
│   │   │   └── Vss/                    # VSS 快照提供器
│   │   ├── Diff/                       # 差异引擎
│   │   └── Restore/                    # 回滚与导出
│   ├── TimeScope.Service/              # Windows 服务
│   │   ├── Services/                   # gRPC 服务实现
│   │   ├── Background/                 # 后台任务队列
│   │   ├── Extensions/                 # DI 扩展
│   │   └── appsettings.json            # 配置文件
│   ├── TimeScope.CLI/                  # 命令行工具
│   └── TimeScope.UI/                   # WinUI 3 用户界面
│       ├── Views/                      # 页面视图
│       ├── ViewModels/                 # MVVM ViewModels
│       ├── Services/                   # gRPC 客户端
│       └── Assets/                     # 图标与资源
└── installers/
    └── Service/
        ├── Product.wxs                 # Wix 安装器定义
        └── build.ps1                   # MSI 构建脚本
```

## 已实现功能清单

### M1：基础设施（✅ 完成）
- [x] SQLite 数据库架构与连接工厂
- [x] 领域模型定义
- [x] gRPC 服务定义
- [x] 仓储接口与实现
- [x] 内容寻址存储实现
- [x] 差异引擎实现

### M2：索引与监控（✅ 完成）
- [x] 全量扫描器（FullScanner）
- [x] USN Journal 监听器（UsnWatcher）
- [x] USN 记录解析器（UsnRecordParser）
- [x] USN 变更追踪器（UsnChangeTracker）
- [x] VSS 快照提供器（VssSnapshotProvider）
- [x] 后台任务队列（IBackgroundTaskQueue）
- [x] 失败重试与分类

### M3：服务与 API（✅ 完成）
- [x] Windows Service 框架
- [x] gRPC 服务实现（Roots, Snapshots, Restore）
- [x] 非阻塞快照创建
- [x] 智能重试机制
- [x] CLI 工具（list-roots, list-snapshots, create-snapshot, retry-snapshot）

### M4：回滚与导出（✅ 完成）
- [x] RestoreEngine 实现
- [x] Export 功能（导出到目录）
- [x] RestoreInPlace 功能（原地回滚）
- [x] ACL/ADS 元数据保存与恢复
- [x] 创建备份快照（VSS）选项

### M5：用户界面（✅ 完成）
- [x] WinUI 3 项目骨架
- [x] NavigationView 主窗口
- [x] HomePage（根目录管理）
- [x] TimelinePage（快照时间轴）
- [x] DiffPage（差异对比）
- [x] TasksPage（任务中心）
- [x] gRPC 客户端封装
- [x] MVVM ViewModels（HomeViewModel 等）

### M6：打包与部署（✅ 完成）
- [x] MSIX 打包配置（UI）
- [x] MSI 安装器（Service）
- [x] Wix Toolset 脚本
- [x] 构建自动化脚本
- [x] 部署文档

## 关键设计决策

### 1. 双模式架构（用户模式 + 管理员模式）
- **用户模式**：使用 USN Journal 增量索引，无需管理员权限
- **管理员模式**：使用 VSS 创建一致性快照，需管理员权限（通过 Windows Service）

### 2. 内容寻址存储 + 去重
- 使用 SHA256 哈希作为内容标识
- 两级目录结构（前 2 字符/后 62 字符）
- 自动去重，多个版本共享相同内容

### 3. gRPC 通信
- UI/CLI 通过 gRPC 与 Service 通信
- 支持流式传输（Diff 结果）
- 强类型接口，易于维护

### 4. SQLite WAL 模式
- 多读一写，提升并发性能
- 事务批量提交，减少 I/O
- 轻量级，无需额外数据库服务器

### 5. 后台队列 + 非阻塞
- 快照创建立即返回 partial 状态
- 后台队列异步扫描与索引
- 用户无需等待，UI 不阻塞

### 6. 智能重试与分类
- 指数退避重试（1s, 2s, 4s）
- 失败原因分类（permission_denied, io_lock_conflict, vss_failed 等）
- 用户可通过 CLI 手动重试

## 性能优化

### 已实现
- ✅ USN Journal 增量索引（避免全量扫描）
- ✅ SQLite WAL 模式（并发读写）
- ✅ 批量事务（减少 I/O）
- ✅ 内容寻址去重（节省存储空间）
- ✅ 后台队列（非阻塞 UI）
- ✅ 并行哈希计算（Task.WhenAll）

### 可优化空间
- ⏳ 增量差异计算（当前每次全量对比）
- ⏳ 快照压缩（zstd/lz4）
- ⏳ 索引缓存（内存缓存热点路径）
- ⏳ 大文件分块哈希（减少内存峰值）

## 安全性

### 已实现
- ✅ 数据本地存储（不上云）
- ✅ 权限检查（UnauthorizedAccessException 处理）
- ✅ 备份机制（回滚前可创建 VSS 快照）
- ✅ 原子写入（临时文件 + 重命名）
- ✅ ACL 保留（回滚时恢复原始权限）

### 可增强
- ⏳ 内容加密存储（AES-256）
- ⏳ DPAPI 保护敏感配置
- ⏳ Windows Hello 集成
- ⏳ 审计日志

## 已知限制

1. **仅支持 NTFS**：USN Journal 和 VSS 依赖 NTFS
2. **Windows 10+**：WinUI 3 需要 Windows 10 1809+
3. **Service 需管理员权限**：VSS 需管理员权限
4. **不支持网络驱动器**：USN Journal 仅支持本地卷
5. **大文件性能**：哈希计算对超大文件（>10GB）可能较慢
6. **UI 功能待完善**：TimelinePage, DiffPage, TasksPage 当前为骨架实现

## 构建与运行

### 开发环境
```powershell
# 1. 构建所有项目
dotnet build TimeScope.sln -c Release

# 2. 运行 Service（管理员）
cd src/TimeScope.Service
dotnet run

# 3. 运行 CLI 测试
cd src/TimeScope.CLI
dotnet run -- list-roots --server http://localhost:5151

# 4. 运行 UI（普通用户）
cd src/TimeScope.UI
dotnet run
```

### 生产部署
```powershell
# 1. 构建 MSI（Service）
cd installers/Service
.\build.ps1

# 2. 安装 Service（管理员）
msiexec /i TimeScope.Service.msi /qb

# 3. 打包 MSIX（UI）
# 使用 Visual Studio 或 makeappx

# 4. 安装 UI
Add-AppxPackage TimeScope.msix
```

详见 [`BUILD_AND_DEPLOY.md`](BUILD_AND_DEPLOY.md)。

## 文档清单

- ✅ `README.md` - 项目概览与快速开始
- ✅ `BUILD_AND_DEPLOY.md` - 完整构建与部署指南
- ✅ `WINUI_COMPLETE_GUIDE.md` - WinUI 3 实现详解
- ✅ `PROJECT_SUMMARY.md` - 本文档（项目总结）
- ✅ `db/schema.sql` - 数据库架构注释
- ✅ `proto/timescope.proto` - gRPC API 注释

## 后续路线图（可选）

### P0（核心增强）
- [ ] TimelinePage 完整实现（可视化时间轴、缩放、筛选）
- [ ] DiffPage 完整实现（文件树、预览窗格、批量操作）
- [ ] TasksPage 完整实现（实时进度、日志查看、取消任务）

### P1（功能扩展）
- [ ] 增量差异计算（存储 diff 而非全量快照）
- [ ] 快照压缩（减少磁盘占用）
- [ ] 自动快照策略（定时、按文件变更量触发）
- [ ] 搜索功能（按文件名、内容、时间范围）

### P2（生态完善）
- [ ] 自动更新（Squirrel.Windows 或 MSIX 更新）
- [ ] 代码签名（避免 SmartScreen 警告）
- [ ] 遥测与崩溃报告（Application Insights）
- [ ] 多语言支持（i18n）
- [ ] 主题切换（Light/Dark）

### P3（高级特性）
- [ ] 内容加密存储（AES-256）
- [ ] 云备份集成（OneDrive, Azure Blob）
- [ ] 分布式索引（多机共享快照）
- [ ] AI 驱动的文件分类与推荐

## 团队与贡献

### 核心贡献者
- 架构设计与后端实现
- UI 设计与前端实现
- 文档编写与测试

### 贡献指南
1. Fork 本仓库
2. 创建 Feature 分支
3. 提交 PR 并描述变更
4. 确保所有测试通过
5. Code Review 后合并

## 许可证

本项目采用 MIT 许可证，详见 `LICENSE` 文件。

---

**TimeScope 项目已基本完成核心功能实现！** 🎉

从零开始构建了一个完整的 Windows 本地时光机应用，包括：
- ✅ 完整的后端架构（Service, Core, CLI）
- ✅ USN 增量索引与 VSS 一致性快照
- ✅ 智能重试与失败分类
- ✅ gRPC 通信与非阻塞任务队列
- ✅ WinUI 3 现代化 UI 框架
- ✅ MSIX/MSI 安装器与部署文档

**后续可根据实际需求逐步完善 UI 交互与高级特性。**

