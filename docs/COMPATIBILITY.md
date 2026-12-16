**English** · [简体中文](COMPATIBILITY.zh-CN.md)

# Xiaomi and Redmi notebook compatibility

Setup and the app compile the same [profile data](../catalog/notebooks.json) and detection logic. External files, environment variables and command-line options cannot select a model. The factory frontend consumes TM identifiers from `get_home_info.pc_model`. Before that host is available, setup uses the [Windows firmware API](https://learn.microsoft.com/windows/win32/api/sysinfoapi/nf-sysinfoapi-getsystemfirmwaretable) and checks WMI for agreement. The conservative policy can reject genuine, undocumented models.

| Board | System product and manufacturer | Scope | Evidence |
| --- | --- | --- | --- |
| TM2409 | REDMI Book Pro 16 2025 · XIAOMI | Physical reference. Windows battery information only. Native writes off. | Matching firmware, WMI and OEM model |
| TM2121 | Xiaomi Book Pro 16 2022 · TIMI | Limited trial | [Public DMI observation](https://gist.github.com/TripleCamera/8882d3a3eedd6082e449b9f816564e44) and frontend identifier |
| TM1701 | TM1701 · TIMI | Limited trial | [Public DMI observation](https://bbs.archlinux.org/viewtopic.php?pid=1797954) and frontend identifier |
| TM1612 | TM1612 · TIMI · TIMIBOOK | Limited trial | [Debian hardware report](https://mail-archive.com/debian-bugs-dist%40lists.debian.org/msg1814749.html) and frontend identifier |

The last three profiles have external evidence and policy tests only. Actual devices still have to pass enclosure, firmware and WMI checks. Unlisted models need a recognized product pattern, OEM identifiers, notebook enclosure, consistent TM board and SKU, family and matching firmware evidence. A trademark substring or a TM code alone cannot qualify a device.

The system, board, chassis and BIOS fields come from [SMBIOS](https://learn.microsoft.com/en-us/windows-hardware/drivers/bringup/smbios). Missing or conflicting identity, a virtual-machine flag or an unsupported enclosure leads to rejection. The message reads “当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。” Silent setup returns 50. Raw firmware tables, serials and UUIDs are not saved. This is a compatibility check. It does not authenticate hardware against firmware-level identity spoofing.
