# V1.1.1

[English](#english) · [简体中文](#简体中文)

## English

This project extracts and consolidates key features from Xiaomi PC Manager—performance modes, AI scheduling, AI brightness and battery care—into one local app, while reusing the installed vendor components.

LocalPerformance V1.1.1 for the validated **REDMI Book Pro 16 2025 / TM2409** and Xiaomi PC Manager device component **5.8.1.140**.

### Features

- Native AC / battery mode lists with readback confirmation, Fn+K and optional Insert switching.
- Existing vendor local AI scheduling, content-aware brightness and preference handling; battery care and health information.
- Light, dark and system themes, tray show/hide and background startup after sign-in.
- Fix native prompt resources when unplugging in Turbo; preserve native fallback and mode OSD, suppress the duplicate lower-right power-disconnection notice.

### Download and install

Use **`LocalPerformance-1.1.1-windows-x64.zip`** and its optional `.sha256` file. It includes English and Simplified Chinese usage / validation documents. Extract everything, then run **`Install.cmd`** (Install or update). Settings and old-program backups are retained; the installer creates a shortcut and enables background startup. Application and installer messages remain in Chinese.

A single archive includes both complete README files (`README.md` in English and `README.zh-CN.md` in Simplified Chinese), supporting documents and local header assets. All archive filenames are in English; there are no separate language editions. The V1.1.1 application and hardware-control logic are unchanged.

Keep matching vendor components, MiService, MiDeviceService, models and resources. Vendor DLLs/models and personal settings/logs are excluded. Independent fan control is unavailable; other models and component versions are not yet validated.

### Validation and documentation

Local compilation, **28 shortcut checks, 64 policy cases and 9 boundaries** passed. GitHub Windows compilation, hardware-free checks and packaging also passed. Physical validation scope is documented separately; CI does not write hardware settings.

[English project introduction](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/main/README.md) · [Validation](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/main/docs/VALIDATION.md) · [Changelog](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/main/CHANGELOG.md)

---

## 简体中文

本项目提取并整合小米电脑管家中的关键功能，包括性能档位、AI 智能调度、AI 屏幕亮度调节与养护充电，集中到一个本地应用中，底层仍复用本机已安装的原厂组件。

本地性能调度 V1.1.1，适配已验证的 **REDMI Book Pro 16 2025 / TM2409** 与小米电脑管家设备组件 **5.8.1.140**。

### 主要功能

- 按原组件分别读取接电 / 离电档位，设置后读回确认；支持 Fn+K 与可选 Insert 切档。
- 复用原厂本地 AI 调度、内容感知亮度及偏好处理，提供养护充电与电池健康信息。
- 支持浅色、深色、跟随系统、托盘显示 / 隐藏与登录后后台运行。
- 修复狂暴模式拔电时原厂提示资源初始化；保留原生回退与切档提示，去掉重复的右下角拔电通知。

### 下载与安装

推荐下载 **`LocalPerformance-1.1.1-windows-x64.zip`** 及可选的 `.sha256` 文件，内含中英文使用与验收说明。完整解压后运行 **`Install.cmd`**。安装器保留设置与旧程序备份，创建桌面快捷方式并启用后台启动；应用界面及安装消息仍为中文。

只提供一个完整压缩包，内含英文 `README.md`、简体中文 `README.zh-CN.md`、配套文档和本地顶部图标素材；所有文件名均为英文，不再区分语言版安装包。程序及硬件控制逻辑仍为同一 V1.1.1。

需要保留匹配的原设备组件、MiService、MiDeviceService、模型及资源。仓库和压缩包不含原厂 DLL、模型、个人设置或日志。独立风扇调速暂未开放，其他机型与组件版本尚未完成实机验收。

### 验证与文档

本地编译、**28 项快捷键检查、64 组规则与 9 项边界检查**通过；GitHub Windows 编译、不接触硬件的检查与打包也已通过。实机验收范围单独记录，CI 不执行硬件设置。

[简体中文项目介绍](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/main/README.zh-CN.md) · [验收说明](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/main/docs/VALIDATION.zh-CN.md) · [版本记录](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/main/CHANGELOG.zh-CN.md)
