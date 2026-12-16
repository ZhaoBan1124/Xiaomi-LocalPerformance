[English](ARCHITECTURE.md) · [简体中文](ARCHITECTURE.zh-CN.md)

# Application structure

- **Shell.** The existing WPF window and local WebView2 content handle navigation, themes and browser-native scrolling. A single per-user V2 instance owns the tray. The default background path leaves both the window and browser uncreated. The optional local controller uses a hidden window for device events and hotkeys.
- **Battery.** Windows mode uses `SystemBattery.cs`. In local mode the original device notifications and capacity APIs supply the readings. Missing values remain unknown. The application does not infer an OEM grade from a ratio.
- **Selection.** `LocalChoice` stores only the decision and a catalog fingerprint. The selected environment must pass `LocalEnvironment.Verify` on launch. A failed check leaves controls unavailable. Opting out clears the preference and restarts V2 so the native module leaves the process.
- **Control.** `OemSession.cs` serializes reads and writes, `OemCallbackRouter.cs` separates notification and request paths, and `NativeBridge.cpp` hosts the existing Xiaomi modules in the V2 process. Per-feature gates include model, power, support, session and fresh state checks. The separate standalone service deployment flag remains false.
- **Recovery.** Setup checks the machine before normal extraction and rechecks before committing an installation. Stage, receipt and backup checks preserve the existing V2 identity. Recovery is independent of notebook eligibility.

See [communication details](CALL_CHAIN.md), [components](DEPENDENCIES.md) and [validation](VALIDATION.md).
