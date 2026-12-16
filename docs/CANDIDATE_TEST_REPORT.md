**English** · [简体中文](CANDIDATE_TEST_REPORT.zh-CN.md)

# V2.0.0.4 Demo test report

**Result**　The software passed local checks. The independent Windows battery display works on the TM2409 reference. Factory hardware control still requires a supported machine without full PC Manager. The product backend remains disabled.

The 2.0.5.0 build series was tested in stages. The local supplement ties each result to the corresponding binary digest and observation time. Earlier checks and final package retests are separate.

| Area | Evidence and environment | Limits |
| --- | --- | --- |
| Eligibility | Real SMBIOS and WMI matched REDMI Book Pro 16 2025, TM2409. Forty policy and firmware parser cases passed. | Other profiles have fixture or documentary evidence only. No physical rejection or residue test on non-Xiaomi hardware in this revision. |
| Installation | Actual local EXE installation, upgrade, backup, rollback and uninstall in disposable locations. One-click installation and upgrade on a separate desktop. Cancellation did not create the target. | Separate shortcut and sign-in checks used temporary links and a file-backed startup value. The daily account did not receive a V2 startup entry. |
| Application | Isolated themes, system appearance, WebView2 scrolling, tray handlers, single instance, persistence and abnormal process restart. | Hardware key events remain separate. Recovery invalidation was tested without suspending or rebooting the host. |
| Idle | No main window or WebView created during a 120-second background observation. | No conclusion about long-term use or active native services. |
| Battery | A source-only V2 build without the vendor runtime folder displayed power connected, on battery and reconnected automatically. Windows supplied real levels. Sixteen boundary tests passed. | PC Manager was present on the host. Unavailable estimates remain unknown. Native grades, charging writes and cutoff still need independent qualification. |
| Factory logic | Compared 296 mode choices, 24 presentation fields, 18 APIs and nine boundaries with local factory evidence. All 28 shortcut policy checks passed. | Logic and contract evidence only. |
| IPC | The original host and the adapter selected identical listeners on 2,259 default-ID events. All 234 previous and 78 new getter windows had destinations, with zero exact native ID pairs. 41 baseline callback checks and 33 new routing checks passed. | No setter can be confirmed on that basis. The lab did not activate the native product path. |
| Services and drivers | Fourteen private-hive cases passed. Checked 145 original files, 17,023 private symbols and 2,923 API-set imports. | Live path use, service ownership, driver deployment and end-to-end communication on a clean supported PC remain open. |
| AI | Original brightness and scheduling executables, models, resources and settings retained. | No independent model loading, inference or display adjustment by V2. Network requirements remain unknown. |

## Earlier reference work

The VM software run was for V2.0.0.3. The service experiment used V2.0.0.2. The VM was not started for this revision. A V1 reference on the original installation established different eligibility on 140 W and 120 W, nine Fn+K or Insert transitions, unplug fallback, a real 80% cutoff and charging after release. With the OEM brightness feature enabled, 14 black and white transitions showed inference, target selection and panel movement. Those results establish original behavior only.

[Compatibility](COMPATIBILITY.md) · [Call chain](CALL_CHAIN.md) · [Dependencies](CANDIDATE_DEPENDENCIES.md) · [Installation and rollback](CANDIDATE_INSTALL.md)
