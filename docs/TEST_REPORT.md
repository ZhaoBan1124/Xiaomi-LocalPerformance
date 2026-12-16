[English](TEST_REPORT.md) · [简体中文](TEST_REPORT.zh-CN.md)

# V2.0.1.0 validation report

Testing took place on a physical Redmi Book Pro 16 2025 (TM2409) running Windows x64 with PC Manager 5.8.1.140 and MiService 4.1.1.778 already installed. Tests used disposable app data and installation paths. The public installer has no OEM payload. Evidence from an installed OEM environment cannot qualify independent hardware control.

| Area | Status | Evidence and limits |
| --- | --- | --- |
| Eligibility and power selection | Verified for this model and policy fixtures | Physical Redmi detected. 40 notebook checks, 296 mode cases compared with the original pure function, 9 boundaries, 24 presentation fields and 13 interface names. |
| Packaging and maintenance | Verified in isolated directories | EXE install and upgrade from V2.0.0.4 with controlled restart, same-build check, downgrade prevention, backup validation, rollback, reinstall, tamper rejection and uninstall. The interrupted activation test used a disposable copy with a file-backed login value. |
| Window and preferences | Verified in application tests | WebView2 light, dark and system themes, scrolling, minimum layout, tray handlers, close-to-background, second launch, saved settings and restart. Separate setup UI tested cancellation, install, current version and upgrade. |
| Default Windows path | Verified on this computer | Before selection the application loaded neither its bridge nor the OEM module. The battery read 100%, AC and idle. Capacity ratio was 102.0%. The OEM grade remained unknown. |
| Optional OEM path | Verified on this combination | 103 file digests, 12 signatures, both running services, device pipe owner, five modules, native health status 0 (极佳). After disconnect the new process returned to Windows mode without either module. |
| Mode and keys | Verified for exercised transitions | Actual quiet ↔ intelligent changes with native readings. With V1 closed, one physical Fn+K and one Insert each produced one quiet → intelligent transition. Quiet was set before each press. V1 resumed in the background. |
| Power protection | Partial | OEM rating 0 and 1 on AC selected different groups. Unplug fallback and adapter comparisons belong to earlier original-environment tests. No new high-power write or dedicated unplug trial in this release. |
| Native attribution | Partial | State changes were observed after notifications and two fresh reads. Shared messages with ID −1 do not prove causal ownership. All six installed-app actions were reported as ObservedOnly. The conditional direct-reply branch has fixture coverage. |
| AI scheduling | Switch verified, workload effect unverified | On → off → on. Original service set, get and posted status agreed. During the installed-app test, the service returned three post-write readings while off and four after restoration. V1 kept a previous value while off. No claim about task scheduling improvement. |
| AI screen brightness | Switch verified, OEM inference observed, panel output unverified | Both switch changes read back in V2 and V1. The original brightness process produced two recommendations during the installed-app test. One new target preceded the off/on sequence. An initialization and a second recommendation followed re-enabling. The shared service trace cannot prove a panel change caused by V2. |
| Sleep, sign-in, failure | Partial | Resume state invalidation tested with callbacks. Shortcut creation tested in an isolated desktop folder. No new system sleep, real sign-in, forced process exit or missing-runtime installation trial. |
| Other machines and independent OEM deployment | Unverified | No new VM refusal test, extra physical model or clean-system hardware trial. The product deliberately requires a verified local OEM environment for controls. |

## Idle measurements

| V2 background session | Duration | Process CPU time | Working set |
| --- | ---: | ---: | ---: |
| Windows mode | 120.34 s | 31.25 ms | 38.2–38.3 MiB |
| Connected to the OEM environment | 120.47 s | 93.75 ms | 155.6–155.8 MiB |

Each run sampled the V2 process 13 times. Neither run had a browser at the start or end. The connected path created a hidden controller. These short samples exclude separate vendor services and do not predict all-day use.

Counts and observations apply to this release cycle. The physical key test preceded the final UI file check and read-retry changes. Earlier Demo and V1 measurements are not counted as V2 independent hardware results. [Validation methods](VALIDATION.md)
