[English](VALIDATION.md) · [简体中文](VALIDATION.zh-CN.md)

# V2.0.0.1 Demo first test results

Tested on 2026-12-15 on a physical Windows host with Xiaomi PC Manager installed. The internal build is `2.0.2.0`. Deployment, recovery and UI checks passed. Independent native services, models and hardware behavior remain unverified.

| Environment | Observation |
|---|---|
| Source build without runtime | 15 checks passed. Missing runtime returned diagnostic exit code 2. Mode, health and battery readings stayed unknown. |
| UI | Ran from both light and dark initial preferences and repeated on the installed program. Each run passed 29 checks covering WPF, WebView2, native scrolling, single instance, preferences and tray handlers. |
| Local integration | Two independent upgrades from 2.0.0.0 and 2.0.1.0. Each passed 34 checks including graceful background restart, live version readback, damaged backup rejection, rollback, re-upgrade and removal. |
| Migration and prompts | 18 checks with earlier executable metadata and synthetic preferences. 10 assertions covered 13 real setup dialogs using automated button responses on a private Windows desktop. |
| Entries and failure recovery | 10 checks with a temporary desktop shortcut and a file standing in for the login entry, including recovery after a failed switch. No real sign-in or manual tray clicks. |
| Package and host | The 191 payload items include 144 matching original files. All 22 protected items were unchanged. The daily application kept running and no daily V2 installation remained. |
| Background | One 120.23-second sample recorded about 49.4 MiB working set and 0 ms of measured CPU time change. The window and WebView were absent at both endpoints. The native backend was disabled. |

The local integrated EXE had SHA-256 `8a85745b4fd191287bfa896aeba16cf32a04e9cd96a6155fa90a18bd18985ed4`. This identifies the tested file only. No vendor payload or integrated installer is attached to the branch.

No virtual machine was used. Service relocation, driver binding, IPC, real mode changes, rated power, Fn+K, charging limits, model loading, inference, network requirements and actual brightness changes remain unverified.

## Retesting

[Test report](CANDIDATE_TEST_REPORT.md) · [Build](BUILD.md)

`test.ps1` runs hardware-free checks. `tests/MutationCheck.ps1` verifies a deliberately bad result in a throwaway build. `tests/HostInstaller.ps1` checks deployment, recovery, tamper rejection and ownership using a new Scratch directory outside the checkout and a separate Evidence directory. -WithShell adds offscreen WPF/WebView2 tests. `tests/EntryFixture.ps1` uses a disposable script copy, a file-backed startup value and a real temporary shortcut. This is not a Windows login test.

Do not run Check-VM.ps1 or Probe-VendorLoader.exe until explicitly authorized. Preflight cannot confirm snapshots. Loading DLLs executes initialization code. Restrict the loader probe to a confirmed isolated guest and keep the copied native backend off the daily host.
