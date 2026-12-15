<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.0.1 Demo</h1>
  <p>首轮测试 · Windows x64 · 内部构建 2.0.2.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN.svg" height="32" alt="简体中文" /></a>
  </p>
</div>

**本分支提供首版 Demo 源码。原生后端尚未启用。** 项目提取并复用了小米电脑管家的关键功能与原厂组件。此分支沿用原有 WPF 窗口、WebView2 性能页、托盘和原生适配代码。日常硬件控制请继续使用 [V1.1.1 正式版](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/latest)及匹配的原厂环境。

## 试用源码版

在 Windows x64 电脑上安装 Visual Studio C++ 桌面工具、Windows SDK、.NET Framework 4.8 和 WebView2 Runtime。在本分支源码根目录运行以下 PowerShell 命令。

~~~powershell
.\build.ps1
.\test.ps1
.\tests\SourceDemo.ps1
.\build\LocalPerformance.exe --isolated-data
~~~

隔离模式将偏好保存在程序旁边的 `test-data` 目录，禁用登录项写入。测试前请退出已运行的 V2。未附带原厂运行目录时，检查脚本会验证应用能否明确报告组件缺失。界面仍可测试主题、滚动、托盘和偏好保存。

## 本地安装与升级

仅在具有匹配原厂文件的开发机上，按[构建说明](docs/BUILD.zh-CN.md)制作本地 EXE。GitHub 分支不包含原厂二进制、模型或集成安装包。

公开名称为 `V2.0.0.1 Demo`，第四位表示第 1 轮测试。安装器按独立的内部构建号比较先后。原有 `V2_Demo` 路径和应用标识继续使用，以便将早期本机构建 2.0.0.0 或 2.0.1.0 原位升级到 2.0.2.0。升级前校验并备份旧版，保留偏好与登录选择。同一构建再次安装只校验，不新增备份。

如果只安装了 V1.1.1 或 1.2.0-candidate.1，V2 会装在独立目录。首次交互安装可选择迁移主题和 Insert，已有 V2 设置优先。旧版程序、登录项和快捷方式原样保留。旧 V2 使用自定义目录而且没有保留入口时，请按[升级说明](docs/CANDIDATE_INSTALL.zh-CN.md)指定原目录。

## 现在可以做什么

- 用统一的 `Xiaomi-LocalPerformance-V2.0.0.1-Demo-Setup.exe` 安装本地演示版。程序会检查文件版本和哈希，报告已存在的原厂全局名称。无需提供原厂安装路径。
- 打开现有性能页面，切换浅色、深色或跟随系统。关闭窗口会留在托盘。左键切换窗口，右键打开菜单并退出。后台首次启动按需创建主窗口和 WebView。
- 在页面下方保存 Insert 偏好。后端被阻止期间应用不会占用 Insert，也不会监听 Fn+K。电池未知时没有虚构的百分比、健康等级或当前档位。

## 使用限制

性能切换、充电保护、原厂通知、AI 调度与亮度模型均未完成独立部署。演示版不会注册原厂服务、安装驱动、修改原厂注册表或借用现有服务。没有独立风扇控制。请继续使用原有正式版完成日常设备控制。

首次标准安装为当前用户创建独立桌面快捷方式和后台登录项，设置可关闭。需要 Windows x64、.NET Framework 4.8 环境和 Microsoft Edge WebView2 Runtime。安装包包含 WebView2 加载器及 SDK 库，未附离线浏览器运行时。预检缺少运行时会在切换安装目录前停止。

## 核验入口

[本轮说明](docs/RELEASE_NOTES.zh-CN.md) · [安装、升级与回滚](docs/CANDIDATE_INSTALL.zh-CN.md) · [逐功能依赖](docs/CANDIDATE_DEPENDENCIES.zh-CN.md) · [测试与待验收项](docs/CANDIDATE_TEST_REPORT.zh-CN.md) · [更新说明](CHANGELOG.zh-CN.md) · [组件清单](docs/COMPONENTS.csv) · [第三方说明](THIRD_PARTY_NOTICES.zh-CN.md)

源码中的 `catalog` 保存清单、部署计划和固定版本信息。安装后的 `runtime` 保存完全相同的清单与计划及 144 个筛选文件。原厂组件及模型公开分发条件未确认，不要上传本地安装包、运行目录或调查数据。
