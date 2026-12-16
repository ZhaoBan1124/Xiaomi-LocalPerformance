[English](COMPATIBILITY.md) · **简体中文**

# 小米及 Redmi 笔记本兼容性

安装器和应用编入同一份[规则表](../catalog/notebooks.json)与识别代码，不从外部路径、环境变量或命令行读取机型。原厂 `get_home_info.pc_model` 和前端使用 TM 系列代号。安装前尚无原厂宿主，所以先通过 [Windows 固件接口](https://learn.microsoft.com/windows/win32/api/sysinfoapi/nf-sysinfoapi-getsystemfirmwaretable)读取 SMBIOS，再核对 WMI。此策略有意保守，不能证明对所有机器的识别率。

| 主板 | 产品和系统厂商 | 当前范围 | 依据 |
| --- | --- | --- | --- |
| TM2409 | REDMI Book Pro 16 2025 · XIAOMI | 本机核验。可显示 Windows 只读电池数据。原生写入关闭。 | 实机固件、WMI 和原厂型号一致 |
| TM2121 | Xiaomi Book Pro 16 2022 · TIMI | 仅有限试用 | [公开 DMI 观察](https://gist.github.com/TripleCamera/8882d3a3eedd6082e449b9f816564e44)与前端代号 |
| TM1701 | TM1701 · TIMI | 仅有限试用 | [公开 DMI 观察](https://bbs.archlinux.org/viewtopic.php?pid=1797954)与前端代号 |
| TM1612 | TM1612 · TIMI · TIMIBOOK | 仅有限试用 | [Debian 设备记录](https://mail-archive.com/debian-bugs-dist%40lists.debian.org/msg1814749.html)与前端代号 |

以上后三项只有外部线索和规则测试。仍需满足机箱、BIOS 与 WMI 条件，未在相应实机验收。未列入表的新机型必须同时具备规范的小米或 Redmi 笔记本产品名、OEM 制造商与机箱、主板和 SKU 一致、已知系列与固件标识，最多获得有限试用。仅有商标子串或 TM 代号不足以放行。

机箱类别、系统与主板标识、BIOS 厂商和版本取自 [SMBIOS](https://learn.microsoft.com/en-us/windows-hardware/drivers/bringup/smbios)。识别失败、信息矛盾、虚拟机标志或不支持的机箱均拒绝安装。拒绝提示为“当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。”静默模式返回 50。应用不保存原始固件表、序列号或 UUID。此检查是兼容性策略，无法防止底层固件本身伪造整套一致数据。
