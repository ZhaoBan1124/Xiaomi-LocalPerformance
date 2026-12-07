[English](BUILD.md) · [简体中文](BUILD.zh-CN.md)

# 构建与发布

安装 Visual Studio 2022 或 Build Tools，勾选 C++ 桌面生成工具及 Windows SDK，并具备 .NET Framework 4.8。

1. 运行 `build.ps1`。脚本通过 vswhere 查找工具，恢复并校验固定版本 NuGet 包，构建 x64 原生桥接及 WPF 程序。
2. 运行 `test.ps1`，只做不接触设备的规则检查。
3. 运行 `package.ps1`，在 dist 中生成便于安装的 zip 及 SHA-256。

可传 `-VisualStudioPath` 指定工具路径。仅在首次恢复 SDK 时需要网络；packages 缓存保留后可以重复构建。

发布包包含自建程序、桥接、界面和 WebView2 分发文件/许可；不包含原 SvrCModule、模型、固件、个人日志或启动项备份。安装器只管理本应用，不卸载原厂服务。

不要在普通 CI 任务中运行 `--ui-check` 或实际硬件操作。需要实机测试时，先确认匹配组件与供电条件，并在结束后恢复原设置。
