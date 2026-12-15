<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.0.1 Demo</h1>
  <p>First test build · Windows x64 · Internal build 2.0.2.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en-active.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN-inactive.svg" height="32" alt="简体中文" /></a>
  </p>
</div>

**First Demo source branch. The native backend is disabled.** This project extracts and reuses key Xiaomi PC Manager features and original components. This branch retains the existing WPF window, WebView2 performance page, tray and native adapter. Use the [V1.1.1 stable release](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/latest) with the matching vendor environment for daily hardware control.

## Try the source build

On Windows x64, install Visual Studio Desktop C++, Windows SDK, .NET Framework 4.8 and WebView2 Runtime. Run these PowerShell commands from the source directory.

~~~powershell
.\build.ps1
.\test.ps1
.\tests\SourceDemo.ps1
.\build\LocalPerformance.exe --isolated-data
~~~

Isolated mode keeps preferences under `test-data` beside the application and disables login changes. Exit other V2 sessions first. Without the vendor runtime, the source test checks that the application reports missing components. You can still exercise themes, scrolling, the tray and saved preferences.

## Local setup and upgrades

The [build guide](docs/BUILD.md) covers local packaging on a development machine with matching original files. This GitHub branch excludes vendor binaries, models and the integrated installer.

`V2.0.0.1 Demo` identifies test 1 in the fourth position. A separate internal build number determines upgrade order. The existing `V2_Demo` identity and paths allow an in-place update from earlier local builds 2.0.0.0 or 2.0.1.0 to 2.0.2.0. Setup checks files and backs up the prior build while preserving preferences and login choices. Rerunning the identical build verifies it without adding a backup.

With only V1.1.1 or 1.2.0-candidate.1 installed, V2 uses a separate directory. First interactive setup can import the theme and Insert preference. Existing V2 preferences win. Earlier apps, login entries and shortcuts stay intact. For old custom V2 folders without any registered entry point, specify the original path in the [upgrade instructions](docs/CANDIDATE_INSTALL.md).

## What works in this demo

- Install the combined package with `Xiaomi-LocalPerformance-V2.0.0.1-Demo-Setup.exe`. Setup verifies pinned files and reports known global vendor names. You do not supply a PC Manager path.
- Use the existing performance page and light, dark or system theme. Closing the window leaves the tray available. Left-click to toggle the window or right-click for the menu and Exit. Background startup defers the window and WebView.
- Save the Insert preference at the bottom of the page. While blocked, the demo registers neither Insert nor the Fn+K watcher. Unavailable battery levels, grades and performance modes remain unknown.

## Limits

Performance changes, charging, factory notifications, AI scheduling and AI brightness still require independent deployment. The demo does not register vendor services, install drivers, modify vendor keys or use existing services. No independent fan controls are provided. Keep using the existing production app for daily hardware control.

A first standard install creates a separate desktop shortcut and a per-user background login entry. You can disable startup. Windows x64, .NET Framework 4.8 and Microsoft Edge WebView2 Runtime are required. Setup includes the WebView2 loader and SDK libraries. The offline browser runtime is not included. A missing runtime stops activation before an existing installation is replaced.

## Verification

[Release notes](docs/RELEASE_NOTES.md) · [Installation and recovery](docs/CANDIDATE_INSTALL.md) · [Feature dependencies](docs/CANDIDATE_DEPENDENCIES.md) · [Tests and limits](docs/CANDIDATE_TEST_REPORT.md) · [Changes](CHANGELOG.md) · [Inventory](docs/COMPONENTS.csv) · [Notices](THIRD_PARTY_NOTICES.md)

Its `catalog` holds the pinned inventory and plan. The installed `runtime` holds the same metadata and 144 selected files. Public redistribution terms for these components and models remain unresolved. Keep setup, runtime and investigation data local.
