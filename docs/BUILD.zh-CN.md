[English](BUILD.md) · [简体中文](BUILD.zh-CN.md)

# 构建 Windows x64 正式版

使用 Windows PowerShell 5.1、带 MSVC x64 和 Roslyn 的 Visual Studio 2022、带 UnionMetadata 的 Windows SDK、.NET Framework 4.8 和 Python 3.10 或更高版本。请使用完整源码树。构建和默认策略测试无需安装小米软件、提取原厂文件或注册服务。

```powershell
.\build.ps1
.\test.ps1
.\package.ps1 -SkipBuild
python -B .\tools\Check-Release.py
```

`build.ps1` 对 NuGet 的 Microsoft.Web.WebView2 1.0.4370.26 校验固定哈希。`Build-Setup.ps1` 优先读取 `packages\MicrosoftEdgeWebview2Setup.exe`，缺少时从微软链接下载。已核验的 Evergreen 引导程序版本为 1.3.327.25。打包同时要求 SHA-256 与微软发布者签名通过。若微软更新下载内容，请用 `-WebViewBootstrapper` 指向已核验文件，或重新审查新版本和固定哈希。

应用和桥接文件输出至 `build`。`dist` 包含一个中英双语安装包、源码 ZIP 及对应校验文件。安装器只包含应用和选定的微软可分发组件，不含本机原始证据或小米运行文件。打包审查核对内嵌资源、源文件白名单和每个载荷文件的内容。

从 Git 工作目录构建时，索引与 `catalog/source-files.txt` 须一致。复现构建请保持换行、SDK 和工具链版本一致。工具链变化可能改变 EXE 哈希。公开版本第四位为 0 表示正式版，大于 0 表示测试版。本次 Windows 文件版本为 2.0.6.0，高于 Demo 的 2.0.5.0。
