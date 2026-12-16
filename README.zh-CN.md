<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.0.3 Demo</h1>
  <p>第三版 · 测试分支 · Windows x64 · 内部构建 2.0.4.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN.svg" height="32" alt="简体中文" /></a>
  </p>
</div>

**Demo 测试分支只提供源码。** 请按[构建说明](docs/BUILD.zh-CN.md)编译。无需完整管家即可检查缺失提示和界面。含原厂文件的安装器仅供本地验证。查看[软件验收、实机对照和通信限制](docs/CANDIDATE_TEST_REPORT.zh-CN.md)。

本项目提取并复用了小米电脑管家的关键功能与原厂组件，沿用现有的本地窗口、原生滚动性能页、托盘和快捷键设置。**本轮可独立检查组件和试用界面，原生性能、电池控制与 AI 仍待独立部署验收。** 日用硬件控制请继续使用 [V1.1.1 正式版](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/latest)及匹配的小米环境。

## 本版的使用范围

- 在性能页下方打开 **组件与运行说明**，点击 **检查本地组件**。可看到实际匹配的原件数量、提示资源、系统依赖、现有原厂环境和后端状态。新版还列出服务和 AppID 数量、同名管道与驱动文件组。检查不会连接原厂管道或启动服务。
- 升级流程沿用 V2_Demo 产品标识，覆盖 V2.0.0.2、V2.0.0.1 和旧版 2.0.1.0、2.0.0.0 的安装记录。原位更新会保留设置和原备份。V1.1.1 及 1.2.0-candidate.1 使用独立目录，首次安装 V2 可选迁移主题与 Insert 偏好。
- 使用浅色、深色和跟随系统。左键切换托盘窗口，右键打开菜单。关闭窗口后驻留后台。原生功能未就绪时不接管快捷键，电池与可用档位保持未知。

## 本地试用

运行环境为 Windows x64、.NET Framework 4.8、Windows PowerShell 5.1 和 WebView2 Runtime。安装器使用当前用户权限，标准安装默认创建独立桌面快捷方式和登录后台项。没有原厂运行目录的源码版也能检查界面与缺失提示。

如需先核验本地安装包，可在其所在目录执行下列 PowerShell 命令。请使用新的报告文件名。

~~~powershell
$setup = (Resolve-Path '.\Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe').Path
$report = Join-Path $env:TEMP ('LP-review-' + [guid]::NewGuid() + '.json')
Start-Process -FilePath $setup -ArgumentList @('/inspect',('"'+$report+'"')) -Wait -PassThru
Get-Content -LiteralPath $report -Raw -Encoding UTF8
~~~

`/inspect` 校验包和本机依赖，`/check` 只判断目标安装及升级状态。报告中的文件匹配不表示硬件可用。缺少组件、权限不够或依赖不完整时应按报告分项判断。

## 交付边界

第四位 3 表示第三版 Demo，安装器按内部构建号递增。一个安装包内同时含中英文说明。源码 ZIP 不含 145 个原厂文件、模型、个人配置或日志。原厂文件公开分发条件未确认，集成 EXE 仅留本地。应用安装器不注册系统服务或安装驱动，不借用已有服务，不改原厂版本、供电、温控或固件保护。

[本轮说明](docs/RELEASE_NOTES.zh-CN.md) · [安装、升级与回滚](docs/CANDIDATE_INSTALL.zh-CN.md) · [逐功能依赖](docs/CANDIDATE_DEPENDENCIES.zh-CN.md) · [验收范围](docs/CANDIDATE_TEST_REPORT.zh-CN.md) · [构建](docs/BUILD.zh-CN.md) · [更新说明](CHANGELOG.zh-CN.md) · [组件清单](docs/COMPONENTS.csv) · [第三方说明](THIRD_PARTY_NOTICES.zh-CN.md)
