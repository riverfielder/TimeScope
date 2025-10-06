# TimeScope 构建与部署完整指南

## 前置要求

### 必需软件
- ✅ Windows 10 21H2+ / Windows 11
- ✅ .NET 8 SDK
- ✅ Visual Studio 2022（含 .NET 桌面开发 + Windows App SDK）
- ✅ Wix Toolset v4（MSI 安装器）

### 安装 Wix Toolset
```powershell
dotnet tool install --global wix
```

## 构建流程

### 1. 克隆与初始化
```powershell
git clone <repository>
cd myapp
```

### 2. 构建所有项目
```powershell
# 完整构建
dotnet build TimeScope.sln -c Release

# 或单独构建各项目
dotnet build src/TimeScope.Core/TimeScope.Core.csproj -c Release
dotnet build src/TimeScope.Service/TimeScope.Service.csproj -c Release
dotnet build src/TimeScope.CLI/TimeScope.CLI.csproj -c Release
dotnet build src/TimeScope.UI/TimeScope.UI.csproj -c Release
```

### 3. 发布 Service（用于 MSI）
```powershell
cd src/TimeScope.Service
dotnet publish -c Release -r win-x64 --self-contained false
```

### 4. 构建 MSI 安装器
```powershell
cd ..\..\installers\Service
.\build.ps1
```

输出：`TimeScope.Service.msi`

### 5. 打包 WinUI 3 UI（MSIX）

#### 方式 A：使用 Visual Studio
1. 在 VS 中打开 `TimeScope.sln`
2. 右键点击 `TimeScope.UI` 项目
3. 选择"发布" → "创建应用程序包"
4. 按向导完成 MSIX 打包

#### 方式 B：命令行打包
```powershell
cd src/TimeScope.UI

# 发布
dotnet publish -c Release -r win10-x64 --self-contained false -p:PublishProfile=win10-x64.pubxml

# 创建 MSIX（需要 Windows SDK）
makeappx pack /d bin\Release\net8.0-windows10.0.19041.0\win10-x64\publish /p TimeScope.msix
```

## 部署流程

### 开发环境测试

#### 1. 运行 Service（管理员权限）
```powershell
cd src/TimeScope.Service
dotnet run
# Service 将在 http://localhost:5151 启动
```

#### 2. 运行 CLI 工具测试
```powershell
cd src/TimeScope.CLI

# 列出根目录
dotnet run -- list-roots --server http://localhost:5151

# 创建快照
dotnet run -- create-snapshot --root 1
```

#### 3. 运行 UI（无需管理员）
```powershell
cd src/TimeScope.UI
dotnet run
```

### 生产环境部署

#### 方案 A：完整安装（推荐）

**步骤 1：安装 Service（需管理员）**
```powershell
# 以管理员身份运行
msiexec /i TimeScope.Service.msi /qb
```

安装后自动启动 Windows Service。

**步骤 2：安装 UI（普通用户）**
- 双击 `TimeScope.msix`
- 或使用 PowerShell：
```powershell
Add-AppxPackage TimeScope.msix
```

**步骤 3：启动应用**
- 从开始菜单启动 "TimeScope"
- UI 将自动连接到本地 Service（localhost:5151）

#### 方案 B：便携式部署（无需安装）

**Service 便携模式：**
```powershell
# 1. 复制发布文件到目标目录
xcopy src\TimeScope.Service\bin\Release\net8.0\win-x64\publish\ C:\TimeScope\Service\ /E /I

# 2. 手动注册服务（管理员）
sc create TimeScope binPath= "C:\TimeScope\Service\TimeScope.Service.exe" start= auto
sc start TimeScope
```

**UI 便携模式：**
```powershell
# 直接运行 exe
cd src\TimeScope.UI\bin\Release\net8.0-windows10.0.19041.0\win10-x64
.\TimeScope.UI.exe
```

## 配置说明

### Service 配置文件
位置：`%ProgramFiles%\TimeScope\appsettings.json`（MSI 安装）
或：发布目录下

```json
{
  "Kestrel": {
    "Endpoints": {
      "Grpc": { "Url": "http://localhost:5151" }
    }
  },
  "Store": {
    "DbPath": "%ProgramData%/TimeScope/db/timescope.db",
    "ContentRoot": "%ProgramData%/TimeScope/store"
  },
  "Snapshot": {
    "MaxRetries": 3,
    "BaseDelayMs": 1000
  }
}
```

### UI 配置
gRPC 服务地址在 `App.xaml.cs` 中硬编码为 `http://localhost:5151`。
如需修改，编辑源码后重新构建。

## 卸载

### 卸载 UI
```powershell
# 方式 1：设置 → 应用 → TimeScope → 卸载

# 方式 2：PowerShell
Remove-AppxPackage (Get-AppxPackage | Where-Object Name -like "*TimeScope*").PackageFullName
```

### 卸载 Service
```powershell
# 方式 1：控制面板 → 程序和功能 → TimeScope Service → 卸载

# 方式 2：PowerShell（管理员）
msiexec /x TimeScope.Service.msi /qb

# 方式 3：手动（如使用便携模式）
sc stop TimeScope
sc delete TimeScope
rmdir /s /q C:\TimeScope\Service
```

## 故障排查

### Service 无法启动
```powershell
# 检查服务状态
sc query TimeScope

# 查看事件日志
Get-EventLog -LogName Application -Source TimeScope -Newest 10

# 检查端口占用
netstat -ano | findstr 5151
```

### UI 无法连接 Service
1. 确认 Service 正在运行：`sc query TimeScope`
2. 测试连接：
```powershell
curl http://localhost:5151
# 应返回：TimeScope.Service is running
```
3. 检查防火墙设置

### MSIX 安装失败
- 确保已启用开发者模式或旁加载
- 检查证书是否受信任
- 查看错误代码：`Get-AppxLog -ActivityID <id>`

### MSI 构建失败
```powershell
# 确认 Wix 已安装
wix --version

# 重新安装
dotnet tool uninstall --global wix
dotnet tool install --global wix
```

## 自动化部署脚本

创建 `deploy.ps1`：
```powershell
# 完整自动化构建与部署
param(
    [switch]$BuildAll,
    [switch]$InstallService,
    [switch]$InstallUI
)

if ($BuildAll) {
    Write-Host "构建所有项目..." -ForegroundColor Green
    dotnet build TimeScope.sln -c Release
    
    # 构建 MSI
    cd installers/Service
    .\build.ps1
    cd ..\..
}

if ($InstallService) {
    Write-Host "安装 Service..." -ForegroundColor Green
    Start-Process msiexec -ArgumentList "/i","installers\Service\TimeScope.Service.msi","/qb" -Verb RunAs -Wait
}

if ($InstallUI) {
    Write-Host "安装 UI..." -ForegroundColor Green
    Add-AppxPackage TimeScope.msix
}

Write-Host "部署完成！" -ForegroundColor Green
```

使用：
```powershell
# 构建所有
.\deploy.ps1 -BuildAll

# 构建并安装
.\deploy.ps1 -BuildAll -InstallService -InstallUI
```

## 持续集成（CI/CD）

### GitHub Actions 示例
```yaml
name: Build and Release

on:
  push:
    tags:
      - 'v*'

jobs:
  build:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0.x'
      
      - name: Install Wix
        run: dotnet tool install --global wix
      
      - name: Build Solution
        run: dotnet build -c Release
      
      - name: Publish Service
        run: dotnet publish src/TimeScope.Service/TimeScope.Service.csproj -c Release -r win-x64
      
      - name: Build MSI
        run: |
          cd installers/Service
          wix build Product.wxs -out TimeScope.Service.msi
      
      - name: Upload Artifacts
        uses: actions/upload-artifact@v3
        with:
          name: installers
          path: |
            installers/Service/TimeScope.Service.msi
            TimeScope.msix
```

## 发布清单

- ✅ `TimeScope.Service.msi` - Service 安装器
- ✅ `TimeScope.msix` - UI 应用包
- ✅ `README.md` - 项目说明
- ✅ `BUILD_AND_DEPLOY.md` - 本文档
- ✅ `IMPLEMENTATION_GUIDE.md` - 实现指南
- ✅ `LICENSE` - 许可证文件

## 最佳实践

1. **版本管理**：使用语义化版本（SemVer）
2. **代码签名**：为 MSIX 和 MSI 签名以避免 SmartScreen 警告
3. **自动更新**：考虑集成 Squirrel.Windows 或 MSIX 自动更新
4. **日志收集**：配置 Serilog 或 NLog 收集诊断信息
5. **性能监控**：使用 Application Insights 或本地遥测

---

**完整的构建、部署与故障排查指南已就绪！**

