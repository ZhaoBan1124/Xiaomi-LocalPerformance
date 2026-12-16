<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.0.4 Demo</h1>
  <p>第四版 · 测试分支 · Windows x64 · 内部构建 2.0.5.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN.svg" height="32" alt="简体中文" /></a>
  </p>
</div>


本项目提取并复用了小米电脑管家的关键功能与原厂组件，保留原有窗口、WebView2 原生滚动、托盘和快捷键设置。本分支提供 **V2.0.0.4 Demo 测试源码**。只有在有权使用匹配原件的本地环境中，才能生成含原厂组件的单个安装包。仓库不分发这些文件。

## 本版能做什么

- 安装器在解包前核对小米或 Redmi 笔记本身份。识别明确但未完成适配的机型会收到提示。查看[机型清单](docs/COMPATIBILITY.zh-CN.md)。
- 在已核验的 TM2409 上，不带原厂运行目录的应用也能显示来自 Windows 的电量、充放电状态和可用容量比。离电时间仅在系统提供估计时显示，健康等级仍需原厂接口。
- 继续使用现有深浅色主题、原生滚动和单实例托盘。关闭窗口留在后台。可保存 Insert 偏好，硬件控制未开放时不注册切档快捷键。
- 在“组件与运行说明”中可核对文件、系统依赖、服务、AppID、管道名称和驱动文件。检查程序不会接管现有小米服务。

**原生性能切换、养护写入、AI 调度和原厂 AI 亮度尚未通过独立验收。** 新版按原厂机制分发状态消息，仍要求可归属的指令应答与独立读回。不会把共享广播算成操作成功。日常硬件控制可继续使用 [V1.1.1](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v1.1.1) 和匹配的原厂环境。

## 使用与更新

Windows x64，.NET Framework 4.8，Windows PowerShell 5.1 和 WebView2。从[源码构建](docs/BUILD.zh-CN.md)可直接测试界面。已在本地取得集成包的用户运行 `Xiaomi-LocalPerformance-V2.0.0.4-Demo-Setup.exe`。安装器使用普通用户权限，显示设备检查结果，支持安装、升级和完成后启动。默认添加桌面图标与后台登录项。缺少 WebView2 时才使用微软引导程序，需要网络。

版本号的第四位是测试轮次，0 为正式版。当前内部构建为 `2.0.5.0`，产品标识仍为 `V2_Demo`。支持从旧版升级、保留设置、备份与回滚。不要用 Demo 覆盖日用版。

[安装与回滚](docs/CANDIDATE_INSTALL.zh-CN.md) · [发布说明](docs/RELEASE_NOTES.zh-CN.md) · [调用链](docs/CALL_CHAIN.zh-CN.md) · [依赖](docs/CANDIDATE_DEPENDENCIES.zh-CN.md) · [清单](docs/COMPONENTS.csv) · [测试报告](docs/CANDIDATE_TEST_REPORT.zh-CN.md) · [更新记录](CHANGELOG.zh-CN.md) · [第三方说明](THIRD_PARTY_NOTICES.zh-CN.md)
