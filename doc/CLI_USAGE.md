# TimeScope CLI 使用指南

## 可用命令

TimeScope CLI 现在支持以下命令：

### 1. `list-roots` - 列出所有监控目录

列出所有已添加的监控根目录。

```powershell
dotnet run -- list-roots
# 或指定服务器地址
dotnet run -- list-roots --server http://localhost:5151
```

**输出示例**：
```
共 2 个根目录：
  Root #1: C:\MyDocuments
    创建时间: 2025-10-06T10:30:00Z
    VSS: 已启用

  Root #2: C:\Projects
    创建时间: 2025-10-06T11:00:00Z
    VSS: 已启用
```

---

### 2. `add-root` - 添加新的监控目录

添加一个新的目录到监控列表。

```powershell
# 添加目录（默认启用 VSS）
dotnet run -- add-root --path "C:\TestDir"

# 添加目录（不启用 VSS）
dotnet run -- add-root --path "C:\TestDir" --vss false
```

**参数**：
- `--path`: 必需，要监控的目录路径
- `--vss`: 可选，是否启用 VSS 快照（默认 true）

**输出示例**：
```
✓ 根目录已添加: #1
  路径: C:\TestDir
  VSS: 已启用
```

---

### 3. `create-snapshot` - 创建新快照

为指定的根目录创建一个新快照。

```powershell
# 创建快照（默认备注）
dotnet run -- create-snapshot --root 1

# 创建快照（自定义备注）
dotnet run -- create-snapshot --root 1 --note "重要更新前的备份"
```

**参数**：
- `--root`: 必需，根目录 ID
- `--note`: 可选，快照备注（默认 "手动创建"）

**输出示例**：
```
✓ 快照已创建: #3
  状态: partial
  方法: vss
  备注: 重要更新前的备份
```

> **注意**：快照创建是异步的，状态为 `partial` 表示正在后台处理。

---

### 4. `list-snapshots` - 列出快照

列出指定根目录的所有快照及其状态。

```powershell
dotnet run -- list-snapshots --root 1
```

**参数**：
- `--root`: 必需，根目录 ID

**输出示例**：
```
#1 2025-10-06T10:30:00Z [complete] 初始快照
#2 2025-10-06T11:00:00Z [complete] 手动创建
#3 2025-10-06T12:00:00Z [partial] 重要更新前的备份
```

---

### 5. `retry-snapshot` - 重试失败的快照

对于失败或部分完成的快照，创建一个新的快照尝试。

```powershell
# 基本重试
dotnet run -- retry-snapshot --root 1

# 带提示的重试
dotnet run -- retry-snapshot --root 1 --hint "已关闭占用文件的程序"
```

**参数**：
- `--root`: 必需，根目录 ID
- `--hint`: 可选，提示信息（会显示在控制台）

**输出示例**：
```
Hint: 已关闭占用文件的程序
Enqueued snapshot #4 for root 1, state=partial
```

---

## 全局选项

### `--server` - 指定 gRPC 服务地址

所有命令都支持 `--server` 选项来指定 TimeScope Service 的地址。

```powershell
# 默认值: http://localhost:5151
dotnet run -- list-roots --server http://localhost:5151

# 使用其他地址
dotnet run -- list-roots --server http://192.168.1.100:5151
```

---

## 完整工作流示例

### 首次使用

```powershell
# 1. 启动 Service（需管理员权限）
# 在新的管理员 PowerShell 窗口中：
cd src\TimeScope.Service
dotnet run

# 2. 添加要监控的目录（新终端）
cd src\TimeScope.CLI
dotnet run -- add-root --path "C:\MyDocuments"

# 3. 列出根目录确认
dotnet run -- list-roots

# 4. 创建初始快照
dotnet run -- create-snapshot --root 1 --note "初始快照"

# 5. 等待几秒后查看快照状态
dotnet run -- list-snapshots --root 1
```

### 日常使用

```powershell
# 查看所有监控目录
dotnet run -- list-roots

# 创建快照
dotnet run -- create-snapshot --root 1 --note "每日备份"

# 查看快照历史
dotnet run -- list-snapshots --root 1

# 如果快照失败，重试
dotnet run -- retry-snapshot --root 1
```

---

## 故障排查

### 问题：无法连接到服务

**错误信息**：
```
RpcException: Status(StatusCode="Unavailable", ...)
```

**解决方案**：
1. 确认 Service 正在运行：
   ```powershell
   # 检查进程
   Get-Process | Where-Object { $_.ProcessName -like "*TimeScope*" }
   ```

2. 确认端口 5151 未被占用：
   ```powershell
   netstat -ano | findstr 5151
   ```

3. 检查防火墙设置

---

### 问题：Service 需要管理员权限

**原因**：VSS 快照需要管理员权限。

**解决方案**：
1. 以管理员身份运行 PowerShell
2. 或者在添加根目录时禁用 VSS：
   ```powershell
   dotnet run -- add-root --path "C:\TestDir" --vss false
   ```

---

### 问题：快照一直处于 partial 状态

**可能原因**：
1. 文件被其他程序占用
2. 权限不足
3. 磁盘空间不足

**排查步骤**：
1. 查看 Service 控制台输出的日志
2. 检查快照备注中的错误信息：
   ```powershell
   dotnet run -- list-snapshots --root 1
   ```
3. 尝试重试：
   ```powershell
   dotnet run -- retry-snapshot --root 1
   ```

---

## 提示与技巧

### 1. 使用别名简化命令

在 PowerShell 配置文件中添加别名：

```powershell
# 编辑配置文件
notepad $PROFILE

# 添加以下内容
function ts-list { dotnet run --project C:\path\to\TimeScope.CLI -- list-roots @args }
function ts-snap { dotnet run --project C:\path\to\TimeScope.CLI -- create-snapshot @args }
function ts-history { dotnet run --project C:\path\to\TimeScope.CLI -- list-snapshots @args }

# 使用
ts-list
ts-snap --root 1
ts-history --root 1
```

### 2. 查看帮助信息

```powershell
# 查看所有命令
dotnet run -- --help

# 查看特定命令的帮助
dotnet run -- add-root --help
dotnet run -- create-snapshot --help
```

### 3. 批处理脚本

创建一个 PowerShell 脚本自动化备份：

```powershell
# daily-backup.ps1
$roots = @(1, 2, 3)  # 要备份的根目录 ID

foreach ($rootId in $roots) {
    Write-Host "创建快照 for root $rootId..."
    dotnet run --project .\src\TimeScope.CLI -- create-snapshot `
        --root $rootId `
        --note "每日自动备份 $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
}

Write-Host "所有快照已排队创建"
```

---

## 下一步

- 📖 查看 [`README.md`](README.md) 了解完整功能
- 🛠️ 查看 [`BUILD_AND_DEPLOY.md`](BUILD_AND_DEPLOY.md) 了解部署方式
- 🐛 查看 [`TEST_REPORT.md`](TEST_REPORT.md) 了解测试结果

---

**祝您使用愉快！** 🎉

