[English](COMPATIBILITY.md) · [简体中文](COMPATIBILITY.zh-CN.md)

# Notebook compatibility

The [machine-readable profiles](../catalog/notebooks.json) are embedded in setup and the application. The gate reads SMBIOS and WMI system, BIOS, board and portable chassis fields. It compares normalized manufacturers, product, family, board and OEM identifiers. A brand substring alone never qualifies a device.

| Notebook or identifier | Scope | Evidence |
| --- | --- | --- |
| Redmi Book Pro 16 2025 · TM2409 · RMAA BIOS family | Windows and optional local controls | Physical reference, matching stock model and registered OEM stack |
| Xiaomi Book Pro 16 2022 · TM2121 | Windows features | Reported profile, no hardware qualification |
| TIMI TM1701 or TM1612 | Windows features | Reported profile, no hardware qualification |
| Other coherent Xiaomi or Redmi laptop | Windows features when all limited-profile rules pass | Limited compatibility warning |
| Unknown, inconsistent, virtual or non-notebook identifiers | Setup stops with code 50 | Detection policy, no new VM trial |

A recognized brand alone does not activate hardware. TM2409 requires the [local dependency profile](DEPENDENCIES.md), successful initialization, valid native support and compatible power readings. A different OEM build can leave Windows mode available while controls remain unavailable.

When the OEM permits rated power, TM2409 offers 静谧 / 智能 / 狂暴. Otherwise its supported group is 省电 / 智能 / 极速. Missing AC rating data keeps selection disabled. Windows AC status never grants 狂暴. Firmware limits and OEM fallback remain in force. Battery capacity can exceed 100% of the design figure. Only the OEM health status supplies the grade.
