[English](ARCHITECTURE.md) · [简体中文](ARCHITECTURE.zh-CN.md)

# Architecture and compatibility boundaries

`UserInterface.cs` provides the WPF shell, sidebar and tray; `BrowserPanel.cs` hosts the local WebView2 page; `Appearance.cs` manages themes. Pages are local, with external navigation and page network requests blocked.

Hardware / Controller in `LocalPerformance.cs` call the existing SvrCModule through `NativeBridge.cpp`. Native interfaces provide support flags, power, modes, AI switches, charging and battery data. Changes are checked against actual readback. `OriginalDetection.cs` keeps the supported grouping rules; unknown states are not replaced with guesses.

NativeBridge creates only the required modules. It also initializes embedded resources for the vendor component's statically linked DuiLib, fixing the missing resource context in an external host. Version-specific entry points are protected by the original DLL's full SHA-256 and additional entry-byte checks. This is not a general interface for arbitrary component versions.

`Hotkeys.cs` receives local `HID_EVENT20` firmware notifications and passes matching Fn+K data to the shared mode-switch action. Insert uses Windows global hotkey registration rather than keyboard polling. When the vendor main program runs in the same session, it handles Fn+K to avoid duplicate switching.

The lower-right notice filter is limited to this process and the `DuiLibDecepticonPowerRemoveAlertWnd` window class. Other dialogs and the vendor's independent OSD are unaffected. Vendor DLLs, firmware and cooling policy are not modified.

AI models continue running in vendor processes. Enabling a switch allows the native policy to run; it does not guarantee current inference or brightness changes. Power, ambient light, display scene and user/system brightness changes participate in pause, resume and preference handling.

## Pinned dependencies

- Supported SvrCModule version: **5.8.1.140**.
- Supported DLL SHA-256: `178B026363C186871E36DFF7DC28232DE621319C03D6BE1844732C51CBC1C489`.
- WebView2 SDK: **1.0.4370.26**; WebView2 Runtime is required separately on the computer.
- Vendor services, models, resources and firmware come from the user's existing installation and are not bundled.

System/component updates and other models require new validation. The fan page only explains availability; there is no independent fan-write interface in this release.
