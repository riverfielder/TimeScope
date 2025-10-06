# TimeScope.Agent

用户态后台进程（无管理员）：
- 监听 USN 日志并入库（无 VSS，一致性最终一致）
- 暴露与 Service 相同的 gRPC 接口子集
- 可作为开发/调试或普通用户模式的替代


