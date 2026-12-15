[English](CANDIDATE_DEPENDENCIES.md) · [简体中文](CANDIDATE_DEPENDENCIES.zh-CN.md)

# V2_Demo dependency evidence

## Provenance and selection

The sources are the local Xiaomi PC Manager 5.8.1.140 and MiService 4.1.1.778 installations. Nine case-only pairs in the previous 130 rows had identical digests. After folding those pairs and selecting 23 additional files, 144 paths total 438,128,368 bytes. [COMPONENTS.csv](COMPONENTS.csv) records source, purpose, version, retention reasons, ordinary and delayed imports, evidence and SHA-256. A missing file version resource leaves that field empty. The source version is separate.

| Class | Count | Evidence |
|---|---:|---|
| stock-mapped | 36 | Observed in LocalPerformance, MiAIBrightness or PerfWndHelper on the original host on December 15. |
| historical-stock-only | 4 | OpenVINO auto, auto_batch, hetero and NPU plugins observed on December 7 only. |
| static-or-config-candidate | 94 | Selected from imports, literals, configuration or resources. Runtime necessity remains unknown. |
| driver-package-candidate | 10 | Package material. Service presence and activity are separate findings. |

Classes are exclusive. Processes for MiService, MiDeviceService, MiScenarioRecognition and OSDUtility were visible but their modules could not be inventoried. A process name does not establish a loaded model. The selected set is smaller than a complete manager copy. Minimality is unproven.

## Feature paths

| Feature | Interface and candidate dependencies | Outstanding evidence |
|---|---|---|
| Performance and synchronization | The bridge requests SvrCModule module types 0, 18, 17, 21 and 3. Calls include `get_workLoad_mode`, `set_workLoad_mode` and `register_workLoad_mode_change`. | Factory start, callback IDs, external changes and actual device behavior. |
| Power and beast protection | `register_battery_notify.if_battery`, `get_workLoad_mode_decepticon_enable.enable`, model and support flags. TM2409 offers quiet, intelligent and beast on rated AC. Battery or a confirmed insufficient adapter gives power saving, intelligent and speed. Unknown AC rating blocks selection. | Test original 140W supply, insufficient power and unplug fallback. The reported 120W slow charge case must be decided by the native check. |
| Fn+K and Insert | Original WMI `HID_EVENT20` handling and optional Insert share the cycling path. Existing duplicate and power safeguards stay in place. | Firmware events and real key presses. Only the Insert preference is saved while blocked. |
| Factory OSD | MiDeviceServiceEntry references OSDLauncher, which references OSDUtility. OSD_resource.7z lists 1,700 entries. SvrCModule ZIPRES 109 contains 135 CRC-verified members in 241,884 bytes including the power removal XML. | Actual resource loading, login session and deduplication. No extra mode pop-up was added. |
| AI scheduling | `get_turbo_engine_enable`, `set_turbo_engine`, `register_turbo_engine_changed`, MiScenarioRecognition, PerfWndHelper, MiAISceneRecognition, ScenariRecognition.xml/bin and policy tables. TM2409 appears in AIPerformanceModel and AIEnduranceModel. | Engine start, policy selection, input/output, actual scheduling and network requirement. |
| AI brightness | `is_support_ai_brightness`, `set_aibrightness`, `get_aibrightness_state`, MiAIBrightness, AmbientLightSensor, OpenvinoWrapper and bright3.xml/bin. | Light, scene, new preference memory, pause/resume, inference, panel response and network requirement. No userMemory.bin was copied. |
| Charge protection and thresholds | `get_charging_protect`, `set_charging_protect`, `is_support_hyper_charging`, `get_charging_threshold`, `set_charging_threshold`. | Supported values, readback and actual stopping point. Unknown capabilities block writes. |
| Battery and health | The battery notification supplies percentage, power and time. `get_battery_health_status` provides the grade. `get_battery_original_info` and `get_battery_info` supply additional information and capacity ratio. | Native readings. The ratio never determines a grade. |
| Window and tray | WPF, WebView2, a per-user mutex and pipe, separate theme and shortcut configuration. | Physical tray clicks, login, abnormal termination and resume on a clean host. |

## Services, registry and IPC

- Under `runtime/vendor`, `pcmanager` holds the main libraries, `service` holds x86 MiService and `service/MiDeviceService` holds the x64 device service and engines. Identically named libraries remain in their original relative directories.
- In 64-bit HKLM, `SOFTWARE\Timi Personal Computing\Update\Clients\XiaomiPCManager` and sibling `MiService` have matching InstallPath and Version values. Neither direct `SOFTWARE\MI\MiService` nor `SOFTWARE\MI\MiDeviceService` provided this path. Literal strings and registry values do not establish lookup order or fallback behavior.
- Both observed services use LocalSystem, automatic startup and RPCSS. The names `E09DF953-5B84-4CB7-A23B-969218E24781` and `miperf_helper_share_data` were enumerated without opening either pipe. Ownership, access rights, messages and sequencing remain unknown.
- Never register a LocalSystem executable in this user-writable directory. Future machine deployment needs a protected location, explicit permissions, ownership and recovery. The plan describes candidates only.
- Of 116 PE images, 86 are x64 and 30 are x86. The 449 internal imports resolve to same-folder targets of matching architecture. The 909 external edges comprise 440 API sets, 467 host system file references and two host driver file references. Totals include 15 delay imports. Counts describe edges, not unique libraries. Dynamic loading requires separate checks.
- MiService imports lead to SSO, CEF and update components. plugins.xml declares MKLDNNPlugin and clDNNPlugin. Actual selection remains unknown. The service chain and legacy plugins are priorities for controlled removal tests.

## Drivers, configuration and privacy

XiaomiBusEnumerator, XiaomiEcIo and MiServiceDaemon were registered and running. No xiaomisysmon registration was observed. The bus INF, CAT and SYS match DriverStore. The system SYS also matches. All six bus, EC and sysmon INF/SYS members passed SignTool `/pa /c` against their catalogs. Direct Authenticode checks on the EC and sysmon INF returned UnknownError. MiServiceDaemon has a direct SYS for the target architecture. These observations do not establish kernel acceptance, binding, ownership or necessity.

The ProgramData log path, initial settings, plugin selection and runtime-created files still require tracing. No personal logs, cache, accounts, credentials, preferences or startup backups were collected into the package. No model or vendor checks were bypassed. Fan control, firmware, thermal and rated power protection remain untouched.

## Additional checks on vendor calls and external dependencies

The checked exports contain 16,983 regular and 38 delay-loaded private import entries, including 1,886 by ordinal. Of those, 1,028 forward to the local ucrtbase. A separate check matched 9,117 first-level imports against this Windows installation. The 815 further Windows forwards and API sets were not resolved to final loaded images.

| Area | Static or stock-host evidence | Still needed |
|---|---|---|
| Global paths | The SvrCModule range referencing InstallPath calls registry open and query APIs. A device entry range references both the Clients prefix and InstallPath and calls a helper containing a registry open. | Product key, registry view, read order, fallback on missing values and actual file paths. |
| Device service | One MiDeviceService range references MiDeviceServiceEntry.dll, GetModuleFileNameW, LoadLibraryW and GetProcAddress. Entry library references to the brightness and scenario executables lead to helpers with process creation calls. | Observed session, working directory, service dependencies, startup and shutdown. |
| Pipes | The main name appears in the bridge library, OSDUtility, device entry, scenario and brightness processes. The second appears in the scenario program and PerfWndHelper. Both device entry and scenario have pipe creation calls. | Names and code sites do not identify the actual server. Neither pipe was opened. |
| AI | Both scenario filenames and the brightness XML lead to helpers with wrapper initialization calls. Brightness calls RegisterLuxNotify. Both users call tensor setup and inference request methods. Wrapper calls include reading and compiling a model, starting async work and waiting. | Neither XML parsed as plain XML. No decryption, replacement or execution. Weight compatibility, device selection, networking, inference and hardware effect remain unknown. |
| Windows libraries | 32-bit msvcp140 delay-loads CONCRT140. The 64-bit GPU and legacy clDNN plugins import OpenCL and the NPU plugin imports ze_loader. OpenCV and CEF reference Media Foundation. Setup checks the architecture and PE headers. | Availability on a clean host, actual plugin selection and runtime symbol resolution. No Windows library was taken from system directories for packaging. |
| Device binding | The stock bus device is present with version 1.0.0.3 and a matching published INF. The configured EC and daemon driver files still point into the stock installation and match packaged bytes. VirtualControlHID 19.27.15.36 is present and matches DriverStore. | VirtualControlHID remains an observation only. Its name is monitored and its package is excluded. No binding on this host establishes independent installation. |

Neither group in MiSmartSceneConfig.ini lists TM2409. References to MiSmartTuning and MiSceneRecognitionService remain leads. MiDisFre.ini referenced by OSDUtility contains refresh-rate settings. Its role in performance notifications is unknown. None of these items were added solely on the basis of a string.
