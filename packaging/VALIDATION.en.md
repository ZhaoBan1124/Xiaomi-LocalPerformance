[English](VALIDATION.en.md) · [简体中文](VALIDATION.zh-CN.md)

# Validation scope

V1.1.1 was validated on TM2409 for:

- Quiet / Smart / Turbo under rated AC power and Power saving / Smart / Fast on battery, including settings and native readback.
- Fn+K and Insert input, persistence of the Insert choice, registration and release.
- Native fallback when unplugging in Turbo, with successful prompt loading after the resource-initialization fix.
- Keeping the mode OSD while removing the duplicate lower-right power-disconnection notice.
- Light/dark themes, tray, background operation, single instance and retained settings.

At minimum, run `test.ps1` in the source repository for subsequent changes. Current automated checks cover 28 shortcut checks, 64 mode-policy cases and 9 additional boundaries. They check packet filtering, mode cycles and native detection boundaries without writing to hardware and cannot replace physical acceptance testing.

The development-only `--ui-check` entry point supports controlled verification. Normal operation rejects event injection and window-test commands reserved for that mode.

This record contains no personal data or raw device logs. It does not promise compatibility with every model or claim extended thermal stress testing. Bilingual documentation updates do not change the previously validated hardware logic.
