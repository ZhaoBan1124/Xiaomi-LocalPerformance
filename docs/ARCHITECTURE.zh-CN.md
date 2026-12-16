[English](ARCHITECTURE.md) · [简体中文](ARCHITECTURE.zh-CN.md)

# 应用架构

- **窗口与托盘**沿用原有 WPF 窗口和本地 WebView2 页面，保留导航、主题与浏览器原生滚动。同一用户只运行一个 V2 实例。默认后台启动不创建窗口或浏览器。启用原厂连接时，使用隐藏窗口接收设备事件与快捷键。
- **电池信息**在 Windows 模式使用 `SystemBattery.cs`，连接后使用原厂设备通知和容量接口。缺失读数显示未知。不会用容量比例推算原厂等级。
- **本机选择**由 `LocalChoice` 保存开关和清单指纹。启动时重新执行 `LocalEnvironment.Verify`。校验失败时硬件操作不可用。关闭开关会清除选择并重启 V2，让原厂模块退出进程。
- **设备操作**由 `OemSession.cs` 串行执行读写，`OemCallbackRouter.cs` 区分请求和通知，`NativeBridge.cpp` 在 V2 进程内加载现有小米模块。各功能核对机型、供电、支持条件、会话和最新状态。独立部署服务的开关继续保持关闭。
- **恢复机制**在普通安装解压前检查设备，提交安装前再次检查。暂存目录、安装记录和备份核验沿用 V2 原有归属规则。恢复命令独立于机型判断。

详见[通信说明](CALL_CHAIN.zh-CN.md)、[组件清单](DEPENDENCIES.zh-CN.md)和[验收方法](VALIDATION.zh-CN.md)。
