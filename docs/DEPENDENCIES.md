[English](DEPENDENCIES.md) · [简体中文](DEPENDENCIES.zh-CN.md)

# Runtime dependencies

| Feature | Source | Scope |
| --- | --- | --- |
| Desktop, tray, settings | Project WPF application, .NET Framework 4.8, WebView2, project web assets | Windows x64. A Microsoft-signed bootstrapper is embedded for a missing runtime. |
| Windows battery | Windows battery report and power notifications | No vendor installation required. Missing fields remain unknown. |
| Native connection | Registered Xiaomi PC Manager 5.8.1.140, MiService 4.1.1.778, MiDeviceService under the MiService root | Explicit selection, TM2409, checked versions, images, running processes and endpoint owner. |
| Modes and prompts | Project bridge, SvrCModule.dll, OEM resources, device service and existing firmware support | Preserves OEM mode availability, power conditions and notifications. |
| Fn+K and Insert | HID_EVENT20 and optional Windows hotkey registration | Both call the same mode action. V2 defers if V1 is already running. |
| AI scheduling | Original scheduler, MiScenarioRecognition, MiAISceneRecognition and ScenariRecognition model pair | Original components handle the policy. A state change does not prove a workload benefit. |
| AI brightness | MiAIBrightness, AmbientLightSensor, OpenvinoWrapper, bright3 model pair and OEM configuration | Actual inference depends on OEM policy, content and sensors. V2 has no separate learning system. |
| Battery grade | Original health enum | Separate from the full-charge to design-capacity ratio. |

[COMPONENTS.csv](COMPONENTS.csv) maps each of the 103 installed files to its source version, role, hash, evidence level, verification reason, imports and signature rule. [local-components.json](../catalog/local-components.json) is the machine-readable selection. The areas correspond to the versioned PC Manager directory (40), MiService root (1) and its MiDeviceService subdirectory (62). Twelve publisher checks supplement byte-level verification.

These checks describe one tested combination. Static and configuration candidates are conservative compatibility checks. Prior file use and loaded images are recorded separately. The set has not been proven minimal. The installer ships zero of these files, does not copy another installation and does not provision a system service, driver, model or global Xiaomi registry value. A new OEM version requires another compatibility review.

No network requirement for all OEM scenarios has been established. The project does not implement an online replacement service.
