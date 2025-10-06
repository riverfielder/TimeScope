# TimeScope.Service

Windows Service（管理员增强模式）占位：
- 监听 USN 日志，批处理写入 SQLite 与内容仓库
- 可选通过 AlphaVSS 创建 VSS 快照以保证一致性
- 向 UI/CLI 暴露 gRPC 服务（Roots/Snapshots/Restore）

安装建议：使用 MSI（Wix Toolset/Burn）独立安装；UI（MSIX）首次启动引导连接/安装。


