# 本地性能调度 · LocalPerformance

Windows 桌面控制应用，统一管理原生性能档位、AI 智能调度、AI 屏幕亮度与养护充电。当前版本 **V1.1.1**。

> 已在 REDMI Book Pro 16 2025 / TM2409 验证，适配小米电脑管家设备组件 **5.8.1.140**。其他机型与组件版本尚未完成验收。本项目复用本机原厂服务和模型，不包含原厂 DLL、模型或固件。

## 主要功能

- 接电及离电分别读取原组件的可用档位，切换后读回确认。
- 原生 Fn+K 后台切档；性能页底部提供可选的 Insert 快捷切档开关。
- 复用原有本地 AI 调度和 AI 亮度模型，保留其运行条件与亮度偏好处理。
- 养护充电及 80%、70%、60%、50%、40% 上限；电池健康等级及容量比例。
- 浅色、深色、跟随系统；设置持久化、状态通知与补充刷新。
- 托盘显示/隐藏、单实例、登录后后台运行，首次后台启动不创建 WebView。
- 保留原厂切档 OSD，去掉重复的右下角拔电通知。

独立风扇调速尚未开放，风扇继续由原厂散热策略管理。

## 下载与使用

在 [Releases](https://github.com/ZhaoBan1124/LocalPerformance/releases) 下载 V1.1.1 的 Windows x64 压缩包，完整解压后运行 `安装或更新.cmd`。安装器校验文件、保留旧版备份、创建桌面快捷方式并启用后台启动。

必须保留匹配的原厂设备组件、MiService、MiDeviceService 和原有模型。可以在 Windows 启动应用设置中关闭原电脑管家**主界面**的开机运行；不要为此停用所需设备服务。

安装位置：`%LOCALAPPDATA%\Programs\LocalPerformance`。用户设置与日志：`%LOCALAPPDATA%\LocalPerformance`。Insert 默认关闭，已有选择在升级时保留。

## 档位与快捷键

| 原组件判定 | TM2409 上的循环顺序 |
|---|---|
| 接电且额定供电满足 | 静谧 → 智能 → 狂暴 → 静谧 |
| 离电，或额定供电未满足 | 省电 → 智能 → 极速 → 省电 |

每次触发都会重新核对实际档位与可用列表；“已接电”本身不保证狂暴可用。Fn 键通过固件事件接入，Insert 开关直接调用相同切档动作，无需模拟 Fn。

`LocalPerformance.exe --cycle-mode` 可供外部快捷键工具调用：已有实例切一次；没有实例则后台启动并切一次。`--background` 只在后台启动。

## 从源码构建

需要 Windows x64、.NET Framework 4.8，以及 Visual Studio 2022 / Build Tools 的 C++ 桌面工具与 Windows SDK。本机构建不要求安装 .NET SDK。

```powershell
.\build.ps1
.\test.ps1
.\package.ps1
```

脚本使用 `vswhere` 自动查找 Visual Studio，也可显式指定：

```powershell
.\build.ps1 -VisualStudioPath 'C:\Program Files\Microsoft Visual Studio\2022\BuildTools'
```

首次构建从 NuGet 恢复固定版本的 WebView2 SDK，并校验下载包 SHA-256。构建输出在 `build/`，发布压缩包在 `dist/`。详情见 [构建说明](docs/BUILD.md)。

## 实现与验证

- [架构与原厂依赖](docs/ARCHITECTURE.md)
- [版本记录](CHANGELOG.md)
- [验收范围](docs/VALIDATION.md)
- [第三方组件说明](THIRD_PARTY_NOTICES.md)

CI 只执行编译和不接触硬件的规则检查；不会在云端尝试设置性能、充电或亮度。真实供电切换与原生界面行为需要在支持的实机验证。

仓库不包含个人设置、设备日志、截图、启动项备份、逆向中间数据或小米原厂二进制文件。
