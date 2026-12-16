**English** · [简体中文](CANDIDATE_TEST_REPORT.zh-CN.md)

# V2.0.0.3 Demo acceptance scope

The external delivery report ties actual runs to an installer digest. This page defines what each environment can establish.

| Environment | Coverage | Limits |
|---|---|---|
| Build host | 145 original file identities, versions and digests, 451 private import edges and alert resource 109 | A matching digest gives no runtime evidence. |
| Windows 11 VM without full PC Manager | Per-user setup, UI, background mode, single instance, inspection, missing components and refusal of unsupported actions | Virtual hardware only establishes software behavior and unavailability. |
| V2.0.0.2 separate lab | Temporary 64-bit product roots and versions, AppIDs, signed service startup and endpoint identity | This administrator-approved experiment remains separate from the application and is never deployed by setup. |
| Supported physical computer | Native reads and writes, Fn+K and Insert, rated power, fallback, charging limits, health grades, scheduling and brightness | Standalone acceptance is incomplete. Daily V1.1.1 evidence stays separate. |

## Results on 16 December 2026

**Software acceptance passed. Native V2 control remains disabled.** This branch provides buildable UI and inspection code. The integrated installer, vendor files, models, source logs and local measurements are excluded.

A Windows 11 x64 VM without full Xiaomi PC Manager passed 34 installation lifecycle checks and 31 UI and background checks. Coverage included upgrade from V2.0.0.2, rollback, re-upgrade, uninstall, default setup and automatic background startup after a real sign-in. The initial sign-in process exit code was unavailable. A separate repeat exited with code 0. Unknown virtual hardware states did not count toward hardware acceptance.

### Physical OEM reference

Daily V1.1.1 and the installed Xiaomi components controlled the laptop. These observations establish reference behavior only.

| Item | Observation |
| --- | --- |
| Power and shortcuts | The original 140 W adapter qualified for Quiet, Smart and 狂暴. Windows reported AC on 120 W, but the OEM rated-power flag was 0 and the available group was 省电, 智能 and 极速. All nine Fn+K and Insert transitions had notifications and readbacks. Unplugging in 狂暴 returned the laptop to Smart. |
| Charging | Settings at 40%, 50%, 60%, 70% and 80% read back successfully. The battery charged from 58% to 80% and recorded zero net power for 95 consecutive readings over about 287 seconds. Switching protection off on the same adapter allowed charging to 81%. Only the 80% cutoff was physically tested. The health grade came from the OEM interface. |
| Scheduling | 100 input, request and output sequences on battery. Two smart-mode commands had closely timed WMI success messages. Independent control and performance improvement remain unverified. |
| AI brightness | Windows adaptive brightness stayed enabled. With Xiaomi AI on, 14 same-window black and white transitions over two runs produced time-aligned model outputs, policy targets and panel changes. Bright pages settled at 66% and dark pages at 80%. With Xiaomi AI off, all 21 polls reported 80%. Another run lost focus and was excluded. |

The light sensor returned its last reading. Constant physical illumination is unproven. Brightness values came from Windows panel telemetry. Exact model-file attribution, execution device and network requirements remain open. Personal brightness learning was excluded.

### V2 communication limits

A separate observer used 40 original user-mode files and the bridge from the installer, initializing five modules on a PC with existing OEM services. All 234 read windows had same-method callbacks with ID -1. None matched the request ID. V1 refreshes also delivered broadcasts to the idle observer. Strict matching and `DeploymentValidated=false` remain in place. A broadcast cannot confirm a successful command. Independent paths, service configuration, driver binding, response ownership, writes and fresh readback still need validation.

A test of the OEM device service reported `START_PENDING` even after an endpoint appeared. Verify Windows service state, server identity and timely callbacks with matching method names and IDs independently. Unmatched responses do not establish hardware reads.

[Dependencies](CANDIDATE_DEPENDENCIES.md) · [Installation and rollback](CANDIDATE_INSTALL.md)
