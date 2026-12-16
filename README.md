<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.0.3 Demo</h1>
  <p>Third Demo · test branch · Windows x64 · Internal build 2.0.4.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en-active.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN-inactive.svg" height="32" alt="简体中文" /></a>
  </p>
</div>

**The Demo branch is source-only.** Follow the [build guide](docs/BUILD.md) to run the UI and missing-component checks without PC Manager. The installer containing Xiaomi files stays local. See [software acceptance, physical reference tests and IPC limits](docs/CANDIDATE_TEST_REPORT.md).

This project extracts and reuses key Xiaomi PC Manager features and original components. The existing desktop window, WebView2 performance page, native scrolling, tray and shortcut preferences are retained. **This build supports local component inspection and UI testing. Independent native performance, battery controls and AI remain unverified and disabled.** For daily hardware control, use [V1.1.1](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/latest) with its matching Xiaomi environment.

## Using this build

- Open **组件与运行说明** at the bottom of the performance page and choose **检查本地组件**. Review real file counts, factory alert resources, Windows dependencies, existing OEM components and the activation decision. The panel now includes service states, occupied AppIDs, known pipe names and driver file sets. Inspection does not open OEM pipes or start services.
- Setup keeps the V2_Demo identity and recognizes the receipt format used by V2.0.0.2, V2.0.0.1 and the older 2.0.1.0 and 2.0.0.0 builds. In-place updates preserve settings and a verified backup. V1.1.1 and 1.2.0-candidate.1 remain separate. On first installation you can selectively import theme and Insert preferences.
- Switch between light, dark and system themes. Left-click the tray icon to toggle the window, right-click to open its menu. Closing the window leaves the app in the background. Until activation is verified, shortcuts remain inactive and no hardware state is fabricated.

## Local use

Windows x64, .NET Framework 4.8, Windows PowerShell 5.1 and WebView2 Runtime are required. Standard per-user installation creates its own desktop shortcut and background sign-in entry. Source-only builds support UI and missing-component checks.

From the local installer folder, use PowerShell to review the package before installation. Choose a new output file for every run.

~~~powershell
$setup = (Resolve-Path '.\Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe').Path
$report = Join-Path $env:TEMP ('LP-review-' + [guid]::NewGuid() + '.json')
Start-Process -FilePath $setup -ArgumentList @('/inspect',('"'+$report+'"')) -Wait -PassThru
Get-Content -LiteralPath $report -Raw -Encoding UTF8
~~~

Use `/inspect` for package and host diagnostics. Use `/check` to determine the installation target and upgrade state. Review missing files, access errors and dependencies separately from hardware readiness.

## Distribution

The fourth field identifies Demo revision 3. Setup uses the monotonically increasing internal build for upgrade ordering. One installer includes both languages. The source ZIP excludes all 145 vendor files, models, profiles and logs. The integrated EXE stays local pending redistribution clearance. This release does not register system services or drivers, reuse existing services, modify firmware or alter vendor version, supply or thermal checks.

[Release notes](docs/RELEASE_NOTES.md) · [Install, update and roll back](docs/CANDIDATE_INSTALL.md) · [Dependencies](docs/CANDIDATE_DEPENDENCIES.md) · [Acceptance](docs/CANDIDATE_TEST_REPORT.md) · [Build](docs/BUILD.md) · [Changes](CHANGELOG.md) · [Inventory](docs/COMPONENTS.csv) · [Third-party notices](THIRD_PARTY_NOTICES.md)
