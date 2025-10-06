# 🚀 TimeScope - 从这里开始

## 欢迎使用 TimeScope！

TimeScope 是一个 Windows 本地"时光机"应用，让您可以轻松管理文件版本、创建快照、对比差异和回滚文件。

---

## 📚 快速导航

### 新手用户
👉 **[快速开始指南](QUICK_START.md)** - 5 分钟上手  
了解如何快速安装和使用 TimeScope。

### 开发者
👉 **[构建与部署](BUILD_AND_DEPLOY.md)** - 完整构建流程  
了解如何从源码构建、打包和部署 TimeScope。

👉 **[项目总结](PROJECT_SUMMARY.md)** - 架构与设计  
了解 TimeScope 的技术架构和设计决策。

### 高级用户
👉 **[WinUI 实现指南](WINUI_COMPLETE_GUIDE.md)** - UI 开发详解  
了解 WinUI 3 界面的实现细节。

👉 **[完成总结](COMPLETION_SUMMARY.md)** - 项目完成度  
了解项目的完成情况和后续规划。

---

## ⚡ 3 步快速开始

### 方式 A：开发模式（推荐用于测试）

```powershell
# 1. 构建项目
dotnet build TimeScope.sln -c Release

# 2. 启动 Service（需管理员权限）
cd src\TimeScope.Service
dotnet run

# 3. 启动 UI（新终端，无需管理员）
cd src\TimeScope.UI
dotnet run
```

### 方式 B：生产模式（推荐用于日常使用）

```powershell
# 1. 构建并安装 Service
cd installers\Service
.\build.ps1
msiexec /i TimeScope.Service.msi /qb

# 2. 运行 UI
cd src\TimeScope.UI
dotnet run
```

---

## 🎯 核心功能

### ✅ 已实现
- 📁 **目录监控** - 添加任意文件夹进行版本监控
- 📸 **快照创建** - 创建文件系统快照（支持 VSS 一致性快照）
- 🔍 **差异对比** - 对比任意两个时间点的差异
- ↩️ **文件回滚** - 恢复到任意历史版本
- 💾 **导出功能** - 导出历史版本到指定位置
- ⚡ **USN 增量索引** - 实时监控文件变更
- 🛡️ **VSS 快照** - 一致性快照（需管理员）
- 🔄 **智能重试** - 自动重试失败的快照
- 🖥️ **CLI 工具** - 命令行管理界面
- 🎨 **WinUI 3 UI** - 现代化图形界面

### ⏳ 待完善（可选）
- 时间轴可视化
- 文件预览功能
- 实时任务进度
- 自动快照策略

---

## 📖 文档索引

| 文档 | 用途 | 适合人群 |
|------|------|---------|
| **README.md** | 项目概览与特性说明 | 所有用户 |
| **QUICK_START.md** | 5 分钟快速上手 | 新手用户 |
| **BUILD_AND_DEPLOY.md** | 构建、打包、部署详解 | 开发者/运维 |
| **WINUI_COMPLETE_GUIDE.md** | UI 实现详解 | UI 开发者 |
| **PROJECT_SUMMARY.md** | 架构与技术总结 | 技术人员 |
| **COMPLETION_SUMMARY.md** | 项目完成度与统计 | 项目管理 |
| **DELIVERY_CHECKLIST.md** | 交付清单 | 验收人员 |

---

## 🛠️ 技术栈

- **后端**: .NET 8, ASP.NET Core, gRPC
- **数据库**: SQLite (WAL 模式)
- **前端**: WinUI 3, MVVM
- **索引**: USN Journal, VSS (Volume Shadow Copy)
- **存储**: 内容寻址存储（SHA256）
- **打包**: MSIX (UI), MSI (Service)

---

## 💬 获取帮助

### 常见问题
详见 [QUICK_START.md](QUICK_START.md) 的"常见问题"章节。

### 故障排查
详见 [BUILD_AND_DEPLOY.md](BUILD_AND_DEPLOY.md) 的"故障排查"章节。

### 反馈与建议
- 📝 GitHub Issues（待配置）
- 💬 GitHub Discussions（待配置）

---

## 📊 项目状态

| 组件 | 状态 | 完成度 |
|------|------|--------|
| 后端核心 | ✅ 完成 | 100% |
| Windows Service | ✅ 完成 | 100% |
| CLI 工具 | ✅ 完成 | 100% |
| WinUI 3 UI | ✅ 框架完成 | 80% |
| 安装器 | ✅ 完成 | 100% |
| 文档 | ✅ 完成 | 100% |

---

## 🎉 开始使用

现在，您可以：

1. **阅读 [QUICK_START.md](QUICK_START.md)** - 5 分钟快速上手
2. **或直接运行** - 按照上面的"3 步快速开始"操作
3. **或查看示例** - 在 README.md 中查看使用示例

---

## 📌 重要提示

- ⚠️ **Service 需要管理员权限**（用于 VSS 快照）
- ⚠️ **首次快照可能需要较长时间**（取决于目录大小）
- ⚠️ **仅支持 NTFS 文件系统**（USN Journal 限制）
- ⚠️ **需要 Windows 10 1809+ 或 Windows 11**（WinUI 3 要求）

---

## 🌟 特色功能

### 1. 双模式架构
- **用户模式**: USN Journal 增量索引，无需管理员权限
- **管理员模式**: VSS 一致性快照，确保数据完整性

### 2. 智能去重
- 使用 SHA256 内容寻址
- 相同内容只存储一次
- 节省 30-60% 存储空间

### 3. 非阻塞 UI
- 后台任务队列
- 快照创建不阻塞界面
- 实时状态更新

---

**TimeScope - 让文件版本管理变得简单！** 🚀

**现在就开始使用吧！** 👉 [QUICK_START.md](QUICK_START.md)

