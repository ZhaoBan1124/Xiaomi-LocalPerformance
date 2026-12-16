[English](BUILD.md) · [简体中文](BUILD.zh-CN.md)

# Build the stable Windows x64 package

Use Windows PowerShell 5.1, Visual Studio 2022 with MSVC x64 and Roslyn, a Windows SDK with UnionMetadata, .NET Framework 4.8 and Python 3.10 or newer. Build from the complete source tree. No Xiaomi installation, vendor extraction or service registration is required for the build or default policy tests.

```powershell
.\build.ps1
.\test.ps1
.\package.ps1 -SkipBuild
python -B .\tools\Check-Release.py
```

`build.ps1` checks Microsoft.Web.WebView2 1.0.4370.26 from NuGet against its pinned digest. `Build-Setup.ps1` accepts the reviewed Microsoft Evergreen bootstrapper 1.3.327.25 under `packages\MicrosoftEdgeWebview2Setup.exe` or downloads it from the Microsoft link. Setup packaging requires the pinned SHA-256 and a valid Microsoft publisher signature. If Microsoft changes its download, supply the reviewed file using `-WebViewBootstrapper` or separately review a new pin.

The app and bridge are built under `build`. `dist` receives a single bilingual installer, a source ZIP and both SHA-256 sidecars. The installer includes the application and selected Microsoft redistributables. It contains no local evidence or Xiaomi runtime. The packaging audit checks embedded resources, the source allowlist and individual payload bytes.

For a source checkout, keep the Git index and `catalog/source-files.txt` in agreement. Preserve line endings and the SDK version when comparing output. Toolchain changes can change the executable hash. The fourth public version field is zero on stable releases and positive on test releases. Windows file version 2.0.6.0 orders this release after Demo build 2.0.5.0.
