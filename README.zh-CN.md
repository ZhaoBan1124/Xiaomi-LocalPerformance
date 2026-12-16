<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.1.0</h1>
  <p>Windows x64 · 正式版 · 内部构建 2.0.6.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN.svg" height="32" alt="简体中文" /></a>
  </p>
</div>

**Xiaomi-LocalPerformance** 是面向小米及 Redmi 笔记本的独立 Windows 应用。项目提取了小米电脑管家的关键功能逻辑，选择接入后，复用本机已核验的原厂组件提供性能档位、AI 智能调度和 AI 屏幕亮度调节。

[下载 Windows x64 安装包](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/download/v2.0.1.0/Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe) · [SHA-256 校验](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/download/v2.0.1.0/Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe.sha256) · [正式发布页](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v2.0.1.0)

## 在你的电脑上能用什么

| 使用条件 | 可用功能 |
| --- | --- |
| 通过识别的小米或 Redmi 笔记本 | Windows 电量、充放电状态、系统可提供的时间估计和容量比例，托盘、主题、登录自启和偏好保存 |
| Redmi Book Pro 16 2025（TM2409），手动接入且通过原厂环境核验 | 原厂档位控制和外部切档同步、Fn+K、可选 Insert、原厂电池健康等级、两项 AI 开关 |
| 设备不受支持或无法可靠识别 | 安装前终止。卸载和恢复仍可用。 |

**安装应用。** 用普通用户权限运行 EXE。程序包含微软 WebView2 引导程序，缺少运行时时需要联网下载或自行先装好运行时。V1 可以保留。

**选择是否接入硬件。** 在主界面打开 **使用本机原厂组件**。当前支持小米电脑管家 5.8.1.140 和 MiService 4.1.1.778。应用检查机型、安装位置、两项运行中的服务、103 个文件的哈希、12 项发布者签名和设备通信端点。选择保存在本机，每次启动重新核验。关闭开关后，只有此应用会重启并恢复 Windows 模式。

控制操作采用原厂请求，随后重新读取设备状态。共享回调无法单独证明某条指令的执行归属。即使 Windows 显示已接电，档位仍以原厂额定许可为准。需要由 V2 接管快捷键时，请先退出 V1 再启动 V2。亮度策略及原厂内部偏好处理由小米软件管理。

公开包**不包含小米二进制文件、模型和驱动**，不会安装或启动小米服务。V2 保留电池信息，已移除养护充电及上限设置。固件散热策略及供电保护保持原样。

## 文档

[机型兼容性](docs/COMPATIBILITY.zh-CN.md) · [安装、升级和回滚](docs/INSTALL.zh-CN.md) · [测试报告](docs/TEST_REPORT.zh-CN.md) · [发布说明](docs/RELEASE_NOTES.zh-CN.md)

[构建](docs/BUILD.zh-CN.md) · [架构](docs/ARCHITECTURE.zh-CN.md) · [通信调用链](docs/CALL_CHAIN.zh-CN.md) · [依赖](docs/DEPENDENCIES.zh-CN.md) · [第三方声明](THIRD_PARTY_NOTICES.zh-CN.md)

[Demo 分支](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/tree/Demo) 保留 V2.0.0.4。[V1.1.1](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v1.1.1) 仍可下载。
