[English](CHANGELOG.md) · [简体中文](CHANGELOG.zh-CN.md)

# V2.0.1.0 · Stable

- Added an explicit connection to verified local components for performance, AI scheduling, AI brightness and OEM battery health on TM2409.
- Removed battery care and charge-limit controls from the interface, adapter and request list. Kept battery reporting.
- Separated directed replies from shared notifications and verified state changes. Added V1 hotkey coexistence and a Windows-only disconnect path.
- Replaced the private test payload with an application-only setup and preserved V2 upgrade and recovery identity. Internal build 2.0.6.0.

[Release notes](docs/RELEASE_NOTES.md)

# V2.0.0.4 Demo · 2026-12-16

Fourth test revision · 2.0.5.0

Added notebook eligibility, a consolidated setup UI and EXE maintenance. Added read-only Windows battery data on TM2409. Implemented OEM callback routing and failure delivery while keeping strict write and activation checks.

[Demo history](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/tree/Demo)

## V2.0.0.3 Demo · 16 December 2026

- Kept the `V2_Demo` identity and advanced the internal build to `2.0.4.0`. Retained legacy receipt handling and added the previous `2.0.3.0` build to upgrade coverage.
- Added service state, AppID, pipe-name and driver file-set information to the existing component panel. Startup in progress and unavailable status are separate from a running service.
- Pinned the two `LocalService` bindings and their read-only policy. Checked both registry views in machine and current-user scopes without following recorded executable paths.
- Required a complete diagnostic structure during preflight. No OEM pipe connection, service deployment or driver installation. All 145 original files and the bridge stay unchanged. Hardware control stays disabled.
- Separated VM software acceptance, earlier service experiments and physical hardware qualification in the documentation.
- Added [software acceptance and physical results](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/9fb74e2f54309f832ddb7a243926245ee1d502e2/docs/CANDIDATE_TEST_REPORT.md) separating V1 control, V2 observation and pending independent deployment.

## V2.0.0.2 Demo · 16 December 2026

- Internal build 2.0.3.0 keeps the V2_Demo identity and settings folder. Upgrade paths include the first Demo and both earlier local builds.
- On-demand component inspection in the existing information window. Setup supports `/inspect` for resource-only review. After validating the full compressed payload, `/check` extracts just six metadata files.
- Invalidate mode and power eligibility on supply changes. Reject stale query responses and recheck mode selection before dispatch.
- Retain one more signed service dependency, check Windows API sets and separate observations of file use, signature status, registry paths, IPC and driver binding.
- Independent native activation stays blocked. The VM trials followed the original host-only package report.

## V2.0.0.1 Demo · 15 December 2026

- First public source test. Internal build 2.0.2.0 keeps updates ordered and recognizes both earlier local builds.
- The window, tray, installer, dependency report and version file share a display name. Updates check both the release resource and installation receipt.
- Isolated tests cannot change login settings. A missing runtime has a specific message. Repeated tests now check the current theme before each transition.
- This branch excludes vendor binaries, models and machine captures. Native controls remain disabled.

## Earlier local build 2.0.1.0 · 2026-12-15

- Recognize V2_Demo 2.0.0.0 receipts and program versions. Upgrade in place, remember custom locations, inspect installations, require an existing install or request a controlled restart of the selected demo.
- An identical build verifies without writing. A new receipt prevents the 2.0.0 installer from replacing the newer build. Rollback verifies the previous receipt hash, program version and inventory.
- First installation can import only missing theme and Insert choices from V1.1.1 or 1.2.0-candidate.1. Existing apps and vendor components stay untouched.
- Native activation remains blocked. No new hardware claims or public release.

## Earlier local build 2.0.0.0 · 2026-12-15

Local derivative of 1.2.0-candidate.1 at `2802ef2`, keeping the WPF and WebView2 shell from `4325e1c`. V2_Demo uses assembly version 2.0.0.0. No publication.

- Folded nine duplicate case pairs in 130 old rows into 121 Windows paths. Preserved provenance, added 23 selected files and kept the original x86 service / x64 device subdirectory relationship.
- Located both global installation keys. Added passive checks for registered products, services, drivers and named pipes. Pinned the plan and inventory. Unexpected, redirected and mismatched runtime files fail verification.
- Setup and manual diagnostics now separate 32-bit and 64-bit system imports from unresolved API sets. Checks cover graphics, NPU and media components and delay loads. Background launch skips this extra scan.
- Match replies by method and request ID, suppress failed readings and invalidate rated power on source changes. The native deployment guard remains closed.
- Corrected unknown battery presentation and dark title contrast. Background launches defer window creation. Theme and shortcut controls keep their original positions.
- Validate ownership across installation, recovery and removal. Compare all 296 inputs to independent expectations and test a deliberately incorrect mode. Results distinguish test environments.

[Test report](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/blob/9fb74e2f54309f832ddb7a243926245ee1d502e2/docs/CANDIDATE_TEST_REPORT.md)
