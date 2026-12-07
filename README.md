<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance app icon" />
  <h1>Xiaomi-LocalPerformance</h1>
  <p>Key Xiaomi PC Manager features, extracted and consolidated into one local Windows app.</p>
  <p>
    <a href="README.md"><img src="assets/language-en-active.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN-inactive.svg" height="32" alt="简体中文" /></a>
  </p>
  <p>
    <a href="https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/latest">Download</a> ·
    <a href="https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/actions/workflows/build.yml">Build status</a> ·
    <a href="https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/issues">Report an issue</a>
  </p>
</div>

---


**Current version: V1.1.1.** A Windows desktop app that brings native performance modes, AI scheduling, AI screen brightness and battery care into one local interface.

This project extracts and consolidates key features from Xiaomi PC Manager—performance modes, AI scheduling, AI brightness and battery care—into a local app, so they can be used without launching the original main interface. This app handles the UI, input and state synchronization; matching vendor components handle hardware control, capability detection and AI inference.

This is an independently maintained third-party project, unaffiliated with Xiaomi. Source is public; the required vendor components must already be installed locally. The language buttons switch project documentation; the current application interface remains in Chinese.

> Validated on **REDMI Book Pro 16 2025 / TM2409**, with Xiaomi PC Manager device component **5.8.1.140**. Other models and component versions have not been accepted for release. Vendor DLLs, models and firmware are not included.

## Highlights

- Read available modes separately for AC and battery operation, and confirm changes by reading the device state back.
- Native **Fn+K** background switching and an optional **Insert** switch at the bottom of the performance page.
- Reuse the vendor's local AI scheduling and brightness models, including their operating conditions and brightness preference handling.
- Battery care with supported 80%, 70%, 60%, 50% and 40% charge limits, health grade and capacity ratio.
- Light, dark and system themes; persistent preferences; event-driven updates with periodic refresh.
- Tray show/hide, a single instance and background startup after sign-in; no WebView is created on an initial background launch.
- Keep the native mode OSD while suppressing the duplicate lower-right power-disconnection notice.

Independent fan control is not available. Cooling remains under the vendor's thermal policy.

## Features in detail

| Feature | Current behavior |
|---|---|
| Performance modes | Uses vendor-reported capabilities, power conditions and modes; verifies writes and preserves native Turbo restrictions and unplug fallback |
| Mode shortcuts | Receives native Fn+K firmware events; optional Insert calls the same action and obtains the available list again for every switch |
| AI scheduling | Connects to the vendor switch and status, with the function name and description selected for the device model |
| AI brightness | Uses the vendor's local model and switch; preserves light, display-scene, pause and user-preference rules |
| Battery care | Reads support before enabling protection; offers 80%, 70%, 60%, 50% and 40% limits where supported |
| Battery information | Displays vendor-reported charge, power source, charging and runtime information, plus capacity ratio and native health grade |
| State synchronization | Refreshes on startup, window display, power changes and vendor notifications, with low-frequency supplemental reads |
| Interface | Performance page, consistent themed menus and prompts, WebView2 scrolling, and vendor mode text and colors |
| Background operation | Closing the window keeps the tray active; left-click toggles visibility, right-click opens the menu; supports sign-in startup and a single instance |
| Saved preferences | Saves theme and Insert choice locally; rereads performance, charging and AI states instead of treating cached values as live device state |
| Native prompts | Initializes the vendor UI resources, keeps mode OSD and filters only this app's duplicate lower-right power-disconnection notice |

## Download and installation

1. Confirm that your model and device component match the validated configuration below, and install Microsoft Edge WebView2 Runtime if needed.
2. Download `LocalPerformance-1.1.1-windows-x64-bilingual.zip` from [Releases](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases), optionally with its `.sha256` file.
3. **Extract the entire archive** to a local folder. Run `安装或更新.cmd` (Install or update); do not launch it inside the archive.
4. The installer checks file hashes, backs up an existing installation, copies the new files, verifies vendor initialization, creates a desktop shortcut and enables background startup.
5. Open the window from the shortcut or tray. Use **退出应用** (Exit application) in the tray menu to quit completely.

Keep the matching vendor device components, **MiService**, **MiDeviceService** and existing models. You may disable startup of the Xiaomi PC Manager **main interface** in Windows startup settings; keep the required device services enabled.

Application: `%LOCALAPPDATA%\Programs\LocalPerformance`. Settings and logs: `%LOCALAPPDATA%\LocalPerformance`. Insert is disabled by default; upgrades preserve an existing choice.

Updates preserve preferences and old program backups. The installer does not uninstall vendor components or change Xiaomi PC Manager's startup entry. Avoid repeatedly controlling the same feature from two interfaces at once.

## Compatibility and dependencies

| Item | Validated configuration / requirement |
|---|---|
| Computer | REDMI Book Pro 16 2025, model identifier TM2409 |
| System | Windows 11 x64, .NET Framework 4.8 and WebView2 Runtime |
| Vendor component | Xiaomi PC Manager device component / SvrCModule **5.8.1.140**; pinned integrity details are in [Architecture](docs/ARCHITECTURE.md) |
| Background dependencies | MiService, MiDeviceService, existing AI models and matching resources |
| Turbo mode | Native confirmation of rated-power conditions; tested on TM2409 with the original 140W adapter |
| Not validated | Other models, other component versions and extended thermal stress scenarios |

The main vendor interface does not need to auto-start, but removing all vendor services and models prevents these hardware features from working. Component upgrades may fail the version check until a new adaptation is validated.

## Modes and shortcuts

English mode names below describe the Chinese labels shown by the current application.

| Native condition | Cycle order on TM2409 |
|---|---|
| AC connected and rated-power requirements met | Quiet (静谧) → Smart (智能) → Turbo (狂暴) → Quiet |
| Battery, or rated-power requirements not met | Power saving (省电) → Smart (智能) → Fast (极速) → Power saving |

Each trigger checks the actual mode and available list again. Being plugged in alone does not guarantee Turbo availability. Fn is handled through firmware events; Insert directly invokes the same action without simulating the Fn key.

In the TM2409 tests, an original Xiaomi 120W adapter reported slow charging and could still fail the Turbo condition; the original 140W adapter enabled the AC mode group. Device interface results remain authoritative, rather than adapter branding or AC presence alone.

Quiet is orange, Smart green, Turbo purple and Fast blue. Text and icons follow the supported vendor version. Native rules determine Turbo exit after unplugging or restarting; restoring a previous UI selection does not force it back on.

Enabling Insert reserves the standalone key for switching and replaces its normal insert function. Disable the option at the bottom of the performance page to release it. If the vendor main program is running in the same session, it handles Fn+K to avoid duplicate switching.

`LocalPerformance.exe --cycle-mode` can be invoked by external shortcut tools: an existing instance switches once, or a new instance starts in the background and switches once. `--background` starts without opening the window.

## How the AI features work

**The current version reuses the vendor's local models and execution flow.** It does not substitute a custom timed brightness formula or add a separate cloud AI endpoint. Models and execution processes come from the existing vendor installation; model files are not redistributed.

AI scheduling and brightness switches allow the native policy to run. They do not guarantee an immediate visible change:

- Scheduling depends on the model, power source and vendor support conditions; the app displays native state.
- Brightness decisions depend on screen content, ambient light, the display scene and existing preferences.
- Insufficient light, an unsupported scene, or user/system brightness changes may pause the policy and update remembered preferences.
- Windows automatic brightness, content-adaptive brightness and other display tools can affect the final result. An enabled switch alone does not prove that inference ran.

Enabled, actively inferring and having applied a brightness value are different states. This app does not lower vendor light thresholds, clear preference history or force an override of system brightness. Separate update or network activity by vendor services does not establish a need for cloud inference; this project makes no blanket claim about every network behavior of those services.

## Background overhead and local data

An initial background launch creates no WebView. Opening the window loads the local page; hiding it attempts to suspend WebView and lower its memory usage target. Shortcuts use firmware events / Windows registration without continuous keyboard scanning.

Event notifications drive state updates. Supplemental reads run every 15 seconds while visible and every 60 seconds while hidden; battery capacity reads are less frequent. Actual CPU and memory use depends on WebView2 and vendor components; no fixed usage figure is promised.

Pages are mapped to local resources; external navigation and page network requests are blocked. Preferences, logs and WebView data stay in the current user's local data folder and are excluded from source and release archives.

## Troubleshooting

| Situation | What to check |
|---|---|
| Plugged in, but no Turbo mode | Check native rated-power eligibility, adapter and cable; preserve native restrictions |
| AI brightness enabled, but no visible change | Check lighting, display scene, manual changes and Windows brightness features; do not lower vendor thresholds to force activation |
| Component mismatch at startup | Confirm the supported component version and retain the error details for adaptation; do not replace or modify system DLLs |
| Fn+K does not respond | Confirm this app is running, firmware events are available and whether the vendor main program is also active; optional Insert or the command can switch modes |
| Tray remains after closing the window | Expected behavior; exit through the tray menu to shut down completely |
| Manual fan adjustment wanted | Fan writes are not provided; vendor cooling control and thermal protections remain in charge |

## Build from source

Requires Windows x64, .NET Framework 4.8 and Visual Studio 2022 / Build Tools with Desktop development with C++ and a Windows SDK. A separate .NET SDK is not required.

```powershell
.\build.ps1
.\test.ps1
.\package.ps1
```

The scripts discover Visual Studio through `vswhere`. An explicit location is also supported:

```powershell
.\build.ps1 -VisualStudioPath 'C:\Program Files\Microsoft Visual Studio\2022\BuildTools'
```

The first build restores a pinned WebView2 SDK from NuGet and verifies its SHA-256. Build output goes to `build/`, release archives to `dist/`. See [Build instructions](docs/BUILD.md).

## Source layout

| Path | Purpose |
|---|---|
| `src/LocalPerformance.cs` | Component calls, controller, single instance and inter-process communication |
| `src/NativeBridge.cpp` | Native bridge, version checks and vendor prompt resource initialization |
| `src/OriginalDetection.cs` | Model and mode detection for the supported vendor version |
| `src/Hotkeys.cs` | Fn+K firmware events and Insert shortcut |
| `src/UserInterface.cs` / `BrowserPanel.cs` | WPF shell, tray, background lifecycle and WebView2 |
| `ui/` | Local interface, themes, mode cards and scrolling styles |
| `tests/` | Hardware-free shortcut and mode-policy checks |
| `packaging/` | Installer and bundled bilingual documentation |
| `.github/workflows/` | Windows build, checks and packaging |

## Implementation and validation

- [Architecture and vendor dependencies](docs/ARCHITECTURE.md)
- [Changelog](CHANGELOG.md)
- [Validation scope](docs/VALIDATION.md)
- [Third-party notices](THIRD_PARTY_NOTICES.md)

CI only compiles and runs hardware-free policy checks. It does not try to change performance, charging or brightness on a cloud runner. Physical power transitions and native UI behavior require supported hardware.

Personal settings, device logs, screenshots, startup backups, intermediate reverse-engineering data and vendor binaries are excluded from the repository.

When reporting an issue, provide the model, component/app versions, power condition and reproduction steps. Remove personal paths, device identifiers and other private information before sharing logs. See [Third-party notices](THIRD_PARTY_NOTICES.md) for component and vendor UI provenance.
