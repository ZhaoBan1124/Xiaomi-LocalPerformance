[English](INSTALL.md) · [简体中文](INSTALL.zh-CN.md)

# Installing V2.0.1.0

1. Get `Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe` from the [official project release](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v2.0.1.0). In PowerShell run `Get-FileHash .\Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe -Algorithm SHA256`. Compare it with the published checksum. This project build is unsigned.
2. Run setup as your normal Windows x64 user. It checks the notebook before installation. On eligible hardware select **Install** or **Upgrade**, then **Open app**. If missing, the signed Microsoft bootstrapper obtains WebView2 from Microsoft. This step can require an Internet connection.
3. The default installation uses `%LOCALAPPDATA%\Programs\Xiaomi-LocalPerformance`, puts a shortcut on the desktop and starts in the background at sign-in. Left-click the tray icon to show or hide the window. Closing the window keeps the app running. Right-click and choose **退出** to stop it.
4. Windows mode is the default. Choose **使用本机原厂组件** in the window to connect. See [compatibility](COMPATIBILITY.md). A saved choice is rechecked on each launch. Turning the switch off restarts this app and keeps your theme and Insert preference.

## Upgrades

V1 is separate. A first interactive install can copy missing theme and Insert preferences from a recognized earlier installation, as displayed by setup. No other preference, hardware state or connection permission is imported. Use `/noimport` to skip this. Existing V2 preferences win.

V2 retains its previous ownership marker, per-user data directory `%LOCALAPPDATA%\LocalPerformance-V2_Demo`, Run value `LocalPerformance-V2_Demo` and IPC identifier. An upgrade keeps its installed path and existing managed shortcut, including an old Demo filename. Keep the previous directory ending in `.backup-…` until recovery is no longer needed. The installer verifies receipts, refuses conflicting files and prevents downgrades or replacement by different bytes at the same build number.

## Maintenance

Examples assume PowerShell in the download folder. Exit V2 from the tray before maintenance. Standard installation and silent upgrades use the same model check.

```powershell
$setup = '.\Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe'
& $setup /check "$env:TEMP\lp-plan.json"
& $setup /inspect "$env:TEMP\lp-inspection.json"
& $setup /quiet /upgrade
& $setup /rollback
& $setup /uninstall
```

- `/check` previews the plan. `/inspect` writes offline application and device information without contacting the OEM endpoint. Choose a new absolute report filename each time.
- `/quiet` suppresses dialogs. `/upgrade` requires a managed copy. `/restart` allows an eligible inactive-backend session to exit and reopen. Close active hardware sessions manually. `/dir "D:\Apps\Xiaomi-LocalPerformance"` targets a custom directory. Use `/remember` to save that location. `/noshortcut` and `/nostartup` suppress first-install integrations. Explicit import choices are `/importv1`, `/importcandidate` and `/noimport`.
- `/rollback` checks the previous backup and retains the displaced directory. `/uninstall` removes unchanged managed application files and owned startup and shortcut entries. Personal settings, modified files, unrecognized content and recovery copies stay on disk. To remove the optional connection preference, turn it off before uninstall. Shared WebView2, Xiaomi software, services, drivers and V1 remain in place.
- Both recovery commands accept `/dir` and `/quiet` and work without a brand check. If automatic recovery fails, retain the receipt and all backup folders. Retry via this setup with the correct target. Never copy one version over another or delete the only verified backup.

Exit codes include 0 for completion, 2 for cancellation and 50 for an unsupported device. Treat any other nonzero result as incomplete and inspect the message before retrying.
