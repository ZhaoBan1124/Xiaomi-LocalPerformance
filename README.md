<div align="center">
  <img src="assets/App.png" width="112" height="112" alt="Xiaomi-LocalPerformance" />
  <h1>Xiaomi-LocalPerformance · V2.0.1.0</h1>
  <p>Windows x64 · Stable · Build 2.0.6.0</p>
  <p>
    <a href="README.md"><img src="assets/language-en-active.svg" height="32" alt="English" /></a>
    <a href="README.zh-CN.md"><img src="assets/language-zh-CN-inactive.svg" height="32" alt="简体中文" /></a>
  </p>
</div>

**Xiaomi-LocalPerformance** is an independent Windows app for Xiaomi and Redmi notebooks. It extracts key behaviors from Xiaomi PC Manager and reuses verified, locally installed Xiaomi components for performance modes, AI scheduling and AI screen brightness. The interface is in Simplified Chinese.

[Download the Windows x64 installer](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/download/v2.0.1.0/Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe) · [SHA-256](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/download/v2.0.1.0/Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe.sha256) · [Release](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v2.0.1.0)

## What works on your computer

| Configuration | Available features |
| --- | --- |
| Eligible Xiaomi or Redmi notebook | Windows battery percentage, charge state, available estimates and capacity ratio, tray, themes, sign-in startup and saved preferences |
| Redmi Book Pro 16 2025 (TM2409) with verified Xiaomi software and explicit opt-in | Native performance controls and external mode updates, Fn+K, optional Insert, original battery health grade and both AI switches |
| Unsupported or inconclusive device identity | Setup stops before installation. Recovery and uninstall remain available. |

**Install once.** Run the EXE as a standard user. The package contains the app and a Microsoft WebView2 bootstrapper. If the runtime is missing, installation requires Internet access or a separately installed runtime. V1 can remain installed.

**Choose the hardware connection.** In the main window, turn on **使用本机原厂组件**. This requires Xiaomi PC Manager 5.8.1.140 and MiService 4.1.1.778 in their expected locations, the two running services and the supported notebook. The app checks 103 file hashes, 12 publisher signatures and the device endpoint. Selecting the option stores a local preference. Every startup rechecks the environment. Turning the option off restarts only this app in Windows mode.

The adapter sends original requests and verifies state through fresh readings. A shared callback cannot establish who caused a change. Available modes follow the OEM power decision even when Windows reports AC power. Exit V1 before starting V2 if you want V2 to handle shortcuts. The brightness policy and any internal preference handling remain inside Xiaomi software.

The public package contains **no Xiaomi binaries, models or drivers**. It never installs or starts Xiaomi services. V2 provides battery information without charging controls. Firmware cooling and power protections remain in place.

## Reference

[Compatibility](docs/COMPATIBILITY.md) · [Install, upgrade and rollback](docs/INSTALL.md) · [Tests](docs/TEST_REPORT.md) · [Release notes](docs/RELEASE_NOTES.md)

[Build](docs/BUILD.md) · [Architecture](docs/ARCHITECTURE.md) · [Call chain](docs/CALL_CHAIN.md) · [Dependencies](docs/DEPENDENCIES.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)

The [Demo branch](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/tree/Demo) preserves V2.0.0.4. [V1.1.1](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v1.1.1) remains available.
