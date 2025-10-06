# TimeScope 快速开始指南

## 5 分钟上手

### 前置检查

```powershell
# 检查 .NET 版本
dotnet --version
# 需要 8.0.x

# 检查 Visual Studio（可选，用于 WinUI）
# 需要 Visual Studio 2022 + Windows App SDK
```

### 快速构建与运行

#### 1. 构建项目

```powershell
# 克隆或解压项目
cd c:\Users\ASUS\Desktop\myapp

# 构建所有项目
dotnet build TimeScope.sln -c Release
```

#### 2. 运行 Service（需管理员权限）

**方式 A：直接运行（开发模式）**
```powershell
# 以管理员身份打开 PowerShell
cd src\TimeScope.Service
dotnet run
```

**方式 B：安装为 Windows 服务（生产模式）**
```powershell
# 1. 构建 MSI
cd installers\Service
.\build.ps1

# 2. 安装（需管理员）
msiexec /i TimeScope.Service.msi /qb
```

#### 3. 测试 CLI 工具

```powershell
# 打开新的 PowerShell（无需管理员）
cd src\TimeScope.CLI

# 列出根目录
dotnet run -- list-roots --server http://localhost:5151

# 添加一个目录（需要先通过 UI 或手动测试）
# dotnet run -- create-snapshot --root 1
```

#### 4. 运行 WinUI 3 UI

```powershell
# 打开新的 PowerShell（无需管理员）
cd src\TimeScope.UI
dotnet run
```

或在 Visual Studio 中：
1. 打开 `TimeScope.sln`
2. 设置 `TimeScope.UI` 为启动项目
3. 按 `F5` 运行

## 首次使用流程

### 1. 添加监控目录

在 UI 首页：
1. 点击 "➕ 添加目录"
2. 选择要监控的文件夹
3. VSS 默认启用（需管理员权限的 Service）

### 2. 创建快照

1. 在根目录列表中，点击 "📸 创建快照"
2. 快照会在后台异步创建
3. 状态会实时更新

### 3. 查看快照（通过 CLI）

```powershell
cd src\TimeScope.CLI
dotnet run -- list-snapshots --root 1 --server http://localhost:5151
```

输出示例：
```
快照 ID: 1
  状态: complete
  创建时间: 2025-10-06T10:30:00Z
  方法: vss
  备注: 手动快照
```

### 4. 对比差异（通过 CLI）

```powershell
# 需要至少 2 个快照
dotnet run -- diff --root 1 --a 1 --b 2
```

### 5. 回滚文件（通过 CLI）

```powershell
# 导出到指定目录（安全）
dotnet run -- export --root 1 --snap 1 --dest C:\Backup --paths "document.txt,folder/"

# 原地回滚（需谨慎）
dotnet run -- restore --root 1 --snap 1 --backup --paths "document.txt"
```

## 常见问题

### Q1: Service 无法启动，提示端口占用

**解决方案：**
```powershell
# 检查端口 5151
netstat -ano | findstr 5151

# 如果被占用，修改 appsettings.json 中的 Kestrel:Endpoints:Grpc:Url
# 或终止占用进程
taskkill /F /PID <进程ID>
```

### Q2: UI 无法连接 Service

**解决方案：**
1. 确认 Service 正在运行：
```powershell
sc query TimeScope
# 或检查进程
Get-Process TimeScope.Service -ErrorAction SilentlyContinue
```

2. 测试 gRPC 端点：
```powershell
curl http://localhost:5151
# 应返回错误（gRPC 不支持 HTTP GET），但表示服务可达
```

3. 检查防火墙设置

### Q3: VSS 快照失败

**可能原因：**
- Service 未以管理员权限运行
- 卷不支持 VSS（如 FAT32）
- 磁盘空间不足

**解决方案：**
- 确保 Service 以管理员身份运行（MSI 安装会自动配置）
- 通过 CLI 检查错误详情：
```powershell
dotnet run -- list-snapshots --root 1
# 查看 Note 字段的错误信息
```

### Q4: WinUI 项目编译失败

**解决方案：**
```powershell
# 1. 确保安装了 Windows App SDK
# 通过 Visual Studio Installer 安装

# 2. 清理并重新构建
cd src\TimeScope.UI
dotnet clean
dotnet restore
dotnet build
```

### Q5: gRPC 代码未生成

**解决方案：**
```powershell
# 确保 Grpc.Tools 包已安装
cd src\TimeScope.UI
dotnet restore

# 手动触发 Protobuf 编译
dotnet build --no-incremental
```

## 开发模式 vs 生产模式

### 开发模式（推荐用于测试）

**优点：**
- 快速迭代，无需安装/卸载
- 易于调试
- 日志输出到控制台

**启动方式：**
```powershell
# Terminal 1: Service
cd src\TimeScope.Service
dotnet run

# Terminal 2: UI
cd src\TimeScope.UI
dotnet run
```

### 生产模式（推荐用于日常使用）

**优点：**
- Service 自动启动（Windows 服务）
- 稳定性更高
- 日志持久化

**安装方式：**
```powershell
# 1. 构建并安装 Service
cd installers\Service
.\build.ps1
msiexec /i TimeScope.Service.msi /qb

# 2. 打包并安装 UI（通过 Visual Studio）
# 或直接运行 exe：
cd src\TimeScope.UI\bin\Release\net8.0-windows10.0.19041.0\win10-x64
.\TimeScope.UI.exe
```

## 性能优化建议

### 对于大型目录（>100GB）

1. **首次扫描**：
   - 可能需要数小时
   - 建议在夜间或空闲时创建首次快照

2. **增量索引**：
   - USN Journal 自动捕获变更
   - 后续快照创建速度显著提升

3. **存储空间**：
   - 内容去重减少冗余
   - 建议预留 20-30% 的原始目录大小作为存储空间

### 对于频繁变更的目录

1. **快照频率**：
   - 建议每 6-12 小时创建一次快照
   - 避免过于频繁（增加存储与 I/O 压力）

2. **清理策略**（未来版本）：
   - 保留最近 30 天的所有快照
   - 30 天前仅保留每周一次

## 下一步

- 📖 阅读 [`README.md`](README.md) 了解完整特性
- 🛠️ 阅读 [`BUILD_AND_DEPLOY.md`](BUILD_AND_DEPLOY.md) 了解高级部署
- 🎨 阅读 [`WINUI_COMPLETE_GUIDE.md`](WINUI_COMPLETE_GUIDE.md) 了解 UI 实现
- 📊 阅读 [`PROJECT_SUMMARY.md`](PROJECT_SUMMARY.md) 了解项目架构

## 获取帮助

- 📝 查看日志：
  - Service: `%ProgramData%\TimeScope\logs\` （生产模式）
  - Service: 控制台输出（开发模式）

- 🐛 报告问题：创建 GitHub Issue

- 💬 交流讨论：GitHub Discussions

---

**祝您使用愉快！TimeScope 让文件版本管理变得简单。** 🎉

