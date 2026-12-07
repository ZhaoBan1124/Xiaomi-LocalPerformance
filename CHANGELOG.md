[English](CHANGELOG.md) · [简体中文](CHANGELOG.zh-CN.md)

# Changelog

## Documentation update — 2026-12-07

- Add matching English and Simplified Chinese documentation, linked language buttons and the existing app icon in both README headers.
- Add bilingual release notes, usage instructions and validation documents; keep the V1.1.1 application and hardware logic unchanged.

## 1.1.1 — 2026-12-07

- Fix native UI resource loading after unplugging in Turbo mode.
- Initialize embedded UI resources from the matching original component, with full hash and entry checks.
- Preserve mode OSD and suppress this process's duplicate lower-right power-disconnection notice.
- Preserve existing settings, Insert choice and upgrade backups.

## 1.1.0 — 2026-12-06

- Receive native Fn+K firmware events to cycle currently available modes.
- Add a persistent Insert switching option at the bottom of the performance page, with hotkey registration and release.
- Add `--cycle-mode`, preserving background and single-instance behavior.
- Remove the extra custom mode popup and use the native OSD.

## 1.0.0 — 2026-12-06

- Bring performance, AI, charging, health, themes, tray and background operation into one app.
- Confirm native component state and control results by readback.
