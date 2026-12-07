[English](BUILD.md) · [简体中文](BUILD.zh-CN.md)

# Build and packaging

Install Visual Studio 2022 or Build Tools with Desktop development with C++, a Windows SDK and .NET Framework 4.8.

1. Run `build.ps1`. It discovers tools through vswhere, restores and verifies a pinned NuGet package, and builds the x64 native bridge and WPF application.
2. Run `test.ps1` for hardware-free policy checks only.
3. Run `package.ps1` to generate the bilingual installation archive and SHA-256 file in `dist/`.

Pass `-VisualStudioPath` to specify the tool installation. Network access is needed for the first SDK restore; a retained packages cache supports subsequent offline builds.

The archive contains the application, bridge, UI and WebView2 redistributable files/licenses, plus English and Simplified Chinese usage and validation documents. It excludes SvrCModule, models, firmware, personal logs and startup backups. The installer manages this app and does not uninstall vendor services.

Do not run `--ui-check` or hardware-changing operations in ordinary CI. Physical tests require matching components and power conditions; restore the original settings afterward.
