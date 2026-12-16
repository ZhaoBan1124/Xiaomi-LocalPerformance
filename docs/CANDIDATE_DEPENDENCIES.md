**English** · [简体中文](CANDIDATE_DEPENDENCIES.zh-CN.md)

# V2.0.0.4 Demo · Component evidence

The local package reuses original Xiaomi PC Manager 5.8.1.140 and MiService 4.1.1.778 files from an installed reference system. The [per-file table](COMPONENTS.csv) lists source, versions, feature, SHA-256, import names, evidence, reason for retention and distribution status.

**145 original files, 444,420,040 bytes.** All 145 files retain their V2.0.0.2 hashes. The x86 file introduced in that revision, `SSO_dat.dll` 1.3.0.1, has a valid Xiaomi signature on the development host. MiService was observed using it and SSO_SDK.dll contains its filename. It remains a conditional dependency of that service. No account session or credential data is bundled. The minimum required file set remains unknown.

| Evidence in the pinned table | Count | Meaning |
|---|---:|---|
| stock-mapped | 36 | Original process module enumeration showed a mapping. |
| stock-file-user | 47 | Windows Restart Manager associated a file with a relevant stock process or service. This label does not prove DLL execution. |
| static-or-config-candidate | 52 | PE imports, configuration, strings or resources only. |
| driver-package-candidate | 10 | Driver package material or a standalone driver image. Binding and deployment require independent evidence. |

These labels are exclusive. File usage overlaps module observations. Of 502 unlisted top-level EXE/DLL candidates reviewed, 475 had no observed users, 26 had unresolved attribution and one was matched to MiService. No negative sample proves a file can be dropped.

## Feature paths

| Feature | Preserved chain | Remaining question |
|---|---|---|
| Modes, battery, care | `SvrCModule.dll` modules 3, 0, 17, 18, 21. Native mode query, change notification, battery notification, protection getters, `get_charging_threshold`, `get_battery_health_status` | Real callbacks and actuation without installed PC Manager. Health grade comes from the native code, independently of capacity ratio. |
| Power and shortcuts | OEM `if_battery`, model, support flags and `get_workLoad_mode_decepticon_enable`. Fn+K and optional Insert share cycling logic. | Test fresh callbacks on rapid reconnection and sleep. Windows power changes can invalidate stale data but cannot authorize Beast mode. |
| Mode notifications | OSDLauncher, OSDUtility, OSD_resource.7z and the embedded Duilib ZIPRES 109 | A 241,884-byte resource with 135 archive members is retained. Verify process launch, resource use and duplicate suppression on the standalone laptop. |
| AI scheduling | MiDeviceServiceEntry, MiScenarioRecognition, MiAISceneRecognition, PerfWndHelper, ScenariRecognition.xml/bin, scene and performance configuration | TM2409 appears in both AI groups. A stock classification does not prove V2 can reach a model or apply the result. |
| AI brightness | MiAIBrightness, AmbientLightSensor, OpenvinoWrapper, OpenVINO, bright3.xml/bin | Verify actual plugin selection, input, inference, pause/resume and final panel behavior. No personal preference files included. |
| Background | Existing tray, WebView2, current-user mutex, application pipe and login preference | Refer to the separate, build-specific acceptance report for the observed results. |

## Deployment blockers

- The 64-bit Clients keys contain `InstallPath` and `Version` for both products. Both 32-bit views were absent. A 30-second trace observed eight related key openings from the daily app. Its registry query control failed, so the precise value and ordering remain unverified. The private hive test uses `RegLoadAppKey` and a disposable reader process. It does not alter global registration.
- The observed LocalSystem services depend on RPCSS. The stock parent of MiAIBrightness and MiScenarioRecognition was MiDeviceService. PerfWndHelper had MiScenarioRecognition as its parent. MiService necessity remains open. A user-writable runtime is never used as a system service path.
- The two observed pipe names are `E09DF953-5B84-4CB7-A23B-969218E24781` and `miperf_helper_share_data`. The application only lists names. A separate VM diagnostic independently verified the signed server of the first pipe. The second endpoint remains unqualified outside the full OEM environment.
- The bus, EC and sysmon catalogs passed explicit SignTool kernel-policy membership checks on their INF and SYS files. All four embedded SYS-only checks returned 1. The EC INF contains no AddService entry. The observed MiServiceDaemon SYS lacks a matching INF/CAT in the selected tree. No kernel installation or binding is authorized. VirtualControlHID is observed separately and remains excluded.
- 117 PE images, 451 local edges, 479 system file edges and 440 API contract references were inspected. Private imports matched 17,023 symbols. Two architecture-specific tests checked 2,923 API-set references. The VM lacked the x64 system import ze_loader.dll for the Intel NPU plugin. No system files were copied. This alone does not establish whether all models need an NPU.
- No network requirement was inferred. Default settings, writable data, IPC ownership, code-signing policy on the destination, independent stack startup and hardware effects remain open.

## Services and communication

The `deployment.serviceInventory` section records the two service states and registered path categories, machine and current-user AppID keys in both registry views, and two known pipe names. The eight observations can include shared views of the same key. The window counts distinct AppIDs.

| Service | AppID for LocalService | Scope |
|---|---|---|
| MiDeviceService | {8325D04D-65F4-4A30-A0BE-2772A4C10661} | Device service entry. The report distinguishes starting, running and verified hardware readback. |
| MiService | {16B321D6-8D52-4FDE-BB47-64F887C33FC4} | Updates and account service. Its necessity for performance, battery or AI remains unknown. |

Setup only queries status and registration. It changes no AppID or product paths and does not read service memory. The VM experiment used a separate protected folder, signed vendor files and demand-start services. It cannot authorize the application. See Microsoft's [LocalService registration](https://learn.microsoft.com/en-us/windows/win32/com/localservice) and [service status documentation](https://learn.microsoft.com/en-us/windows/win32/api/winsvc/nf-winsvc-queryservicestatusex) for the limits of process IDs while a service is starting.

[Installation](CANDIDATE_INSTALL.md) · [Acceptance](CANDIDATE_TEST_REPORT.md) · [Third-party notices](../THIRD_PARTY_NOTICES.md)

## Additional checks in this revision

- See the [host call chain](CALL_CHAIN.md) and [brand rules](COMPATIBILITY.md). The original UI and CLR wrapper were references for inspection. The application does not start them.
- The Windows read-only battery path unsubscribes when the UI is hidden. Native performance, charging control, AI scheduling and AI brightness still require an independent factory backend.
- Separate x86 and x64 processes checked product paths, versions and both LocalService mappings in a file-backed private registry. The VM service trials belong to an earlier build. Recorded values cannot establish actual service use of a path.
- All three driver groups with catalogs passed their INF and SYS membership checks using the specified CAT. Kernel policy verification on each SYS alone returned a nonzero code for all four. The matched MiServiceDaemon INF/CAT pair is missing. The XiaomiEcIo INF has no AddService directive. Its observed service uses a direct path. No driver installation is approved.
