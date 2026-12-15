[English](CHANGELOG.md) · [简体中文](CHANGELOG.zh-CN.md)

# V2.0.0.1 Demo · 2026-12-15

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

[Test report](docs/CANDIDATE_TEST_REPORT.md)
