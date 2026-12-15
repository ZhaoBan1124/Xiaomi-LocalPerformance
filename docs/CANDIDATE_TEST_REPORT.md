[English](CANDIDATE_TEST_REPORT.md) · [简体中文](CANDIDATE_TEST_REPORT.zh-CN.md)

# V2.0.0.1 Demo acceptance record · 2026-12-15

**File deployment and local UI checks passed. Independent native operation is blocked.** The host has the complete Xiaomi installation. Demo tests used separate paths and identities. VMware, production services, drivers, physical power conditions and candidate models were left alone.

| Environment or check | Status | Evidence and limits |
|---|---|---|
| Production and previous candidate | Verified | Repository 4325e1c and candidate 2802ef2. All 17 old digests and 167 embedded records matched. The 130 vendor rows represent 121 Windows paths. |
| First source test | Verified | V2.0.0.1 Demo, internal build 2.0.2.0. 15 checks with no runtime directory. Diagnostics return exit code 2 and the UI keeps missing values unknown. |
| First installer test | Documented separately | Run HostInstaller.ps1 with each earlier build for shutdown, update, recovery, repeat setup and removal. Use the verification report tied to the new installer hash. Historical checks are separate. |
| Static inventory | Verified | 144 unique vendor files and 449 private import edges. Both factory exports, ZIPRES 109 and factory OSD assets were located as data. |
| Private symbols and system files | Partial | All 17,021 private symbols are present in their local targets. The host check covers 469 file references. 440 API-set edges remain unresolved at runtime. Fourteen synthetic PE header tests include missing files and architecture mismatches. |
| Integrity and startup guard | Verified | Checks cover plan, catalog, architecture, layout and bytes. Altered plan, changed inventory, wrong engine, missing model and unexpected files were rejected. |
| Pure power policy | Verified | Compared with an extracted pure callback from the stock main.js. 37 model inputs including unknown, 296 combinations, nine boundaries, 24 visible metadata values and 18 API names. A mutation from 3 to 99 was rejected. |
| Callback and shortcut rules | Verified | 26 synthetic callback and state checks plus 28 shortcut rules. Covered wrong IDs, stale values, power transitions and resume invalidation. No test calls went to hardware. |
| Local build 2.0.1.0 deployment | Historical | 32 checks include system import classification, installation, update, retained prior files, rollback, corrupt backup rejection, tamper handling and removal. EXE tests used a custom directory with /noshortcut and /nostartup. |
| Upgrade between earlier builds | Historical | The actual 2.0.0.0 installer established the predecessor. Tested refusal without restart consent, a controlled background restart into 2.0.1.0, version readback, repeat install, prior installer refusal and rollback. |
| Local build 2.0.1.0 preferences | Historical | Sixteen checks use an isolated profile, previous executable metadata, synthetic preferences and a candidate receipt. The actual EXE accepts a Unicode path. No personal profile was migrated. |
| Actual UI engines | Verified | 29 offscreen checks starting from light and dark settings, including display identity and startup protection in isolated mode. Background launches defer the window and WebView. Second launch exits. Light, dark, system, minimum width, native wheel scrolling, Insert preference, close-to-tray, toggle handler and restart readback passed. |
| Default entry points | Partial | Ten script fixture checks. Real shortcut in a temporary desktop, file-backed login value and injected activation failure in a test copy. Actual desktop, login and physical tray clicks remain untested. |
| Environment conflicts | Partial | Preflight detects original registration, services and pipe names. No bridge or vendor images were found in the demo background snapshot. Continuous file, registry, IPC and network tracing is outstanding. |
| Clean Windows 11 | Untested | Verify the desktop, absence of stock residue and snapshot before installation, dependency, lifecycle, update or removal tests. |
| Independent services and drivers | Blocked | Missing protected machine deployment, global lookup and fallback trace, IPC ownership, startup order, configuration closure and driver binding. |
| Five native modules | Blocked | DeploymentValidated=false. No factory start or hardware calls. Matching hardware does not lift the restriction. |
| Supported physical device | Untested | Performance read/write, adapter rating, unplug fallback, Fn+K, notification deduplication, health and charging limits, sleep, abnormal exit and reboot consistency. |
| AI scheduling and brightness | Untested | Model loading, inference, policy selection, preferences, pause/resume, hardware output and network use require distinct observations. |
| Vendor redistribution | Blocked | Vendor distribution terms remain unconfirmed. Public material is limited to source, documentation and dependency metadata. |

## Next acceptance steps

1. In an authorized test environment, inspect the guest desktop and installed products before taking a clean snapshot. Retain before/after evidence. Unsupported hardware must show unknown or unavailable.
2. Check WebView2, actual module directories and file accesses. Establish accounts, registry views, pipe owners and shared component ownership before machine deployment. Never point LocalSystem at a per-user writable folder.
3. On supported hardware, log startup, requests, readback and physical effects separately. Record adapter, scene, ambient light, brightness outcome and times. Keep network requirements unknown pending controlled online and offline observations.

Matching files and successful installation alone cannot establish hardware readiness.
