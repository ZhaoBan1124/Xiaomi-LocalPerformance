**English** · [简体中文](CANDIDATE_INSTALL.zh-CN.md)

# Installation, upgrade and recovery

## Before installation

The local file is `Xiaomi-LocalPerformance-V2.0.0.4-Demo-Setup.exe`. It has no publisher signature. Check the supplied SHA-256 inventory. Use a normal account on Windows x64 with .NET Framework 4.8 and Windows PowerShell 5.1. Keep system protections enabled. Leave space for temporary extraction, staged files and retained backups.

1. Open the installer. Before extracting files, setup reads SMBIOS and WMI. An unconfirmed device receives “当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。” and setup exits. A recognized model without completed adaptation gets a limited-support notice. See [compatibility](COMPATIBILITY.md).
2. Select Install or Upgrade. The default is `%LOCALAPPDATA%\Programs\Xiaomi-LocalPerformance-V2_Demo`, with a separate desktop shortcut and per-user sign-in entry. When the window indicates migration, only missing theme and Insert settings are imported.
3. Select Open app. A current installation can be verified and opened. A left click on the tray icon toggles visibility. Closing the window keeps the background process. Exit from the tray menu.

The app first detects [WebView2](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution). If missing, the local installer can start the verified Microsoft Evergreen Bootstrapper, which needs internet access. Uninstalling the Demo leaves this shared runtime in place. Offline machines without WebView2 need the official offline runtime first. This repository does not ship Xiaomi's files.

## Maintenance

The product identity remains `V2_Demo`. Internal build `2.0.5.0` controls upgrade order. Setup checks ownership, the previous receipt and all managed files. It refuses to replace an unowned folder, switch content at the same build number, downgrade directly or overwrite altered files. The interactive window explains if V2 needs to reopen. Silent updates require explicit `/restart` for a graceful restart. Preferences and previous sign-in choices remain intact. V1 is separate.

Use one operation per invocation. A diagnostic example in PowerShell follows.

~~~powershell
$setup = (Resolve-Path '.\Xiaomi-LocalPerformance-V2.0.0.4-Demo-Setup.exe').Path
$report = Join-Path $env:TEMP ('LP-' + [guid]::NewGuid() + '.json')
Start-Process -FilePath $setup -ArgumentList @('/inspect',('"'+$report+'"')) -Wait -PassThru
Get-Content -LiteralPath $report -Raw -Encoding UTF8
~~~

| Option | Behavior |
| --- | --- |
| `/quiet` | Silent execution with the same model, version and integrity checks. |
| `/upgrade` | Require an existing V2 installation. |
| `/dir "D:\Apps\LocalPerformance"` | Select a custom destination. New custom installations do not add sign-in startup. Use `/remember` to record the path. |
| `/nostartup`, `/noshortcut` | Skip the corresponding new startup entry or shortcut. |
| `/noimport`, `/importv1`, `/importcandidate` | Choose one first-install option. Silent setup does not import by default. |
| `/check "new.json"` | Check location and version only. May be combined with `/dir`. |
| `/inspect "new.json"` | Request a separate, read-only diagnostic report, including on unsupported systems. Cannot be combined with installation options. |
| `/rollback`, `/uninstall` | Exit V2 before either operation. Only `/quiet` and `/dir` can be added. Ownership checks remain mandatory regardless of brand. |

Use a new local absolute report path. Keep the installed `dependency-report.json` intact. Exit code 0 means the requested operation completed, 1 is a failure, 2 is cancellation or a failed inspection, 3 requires reopening or correcting an inspection destination, and 50 is an unsupported device. Successful installation does not enable hardware writes.

Rollback validates the neighboring backup, its receipt and hashes and the expected old version. It retains the displaced copy. If only a backup remains, keep all directories until the original root, owner, versions and file hashes have been verified. With V2 closed and the original target absent, restore only the verified backup to its recorded location. Never delete the only recovery copy. Caught swap failures attempt restoration. A power loss or forced termination can require manual recovery.

Uninstall removes the unchanged managed files, location record, startup value and shortcut it owns. It leaves edited or unknown files, preferences and backups intact. Installed `Rollback-Candidate.ps1` and `Uninstall-Candidate.ps1` also work in Windows PowerShell 5.1 from outside the installation directory. No vendor service or driver is registered, stopped or removed. Avoid applying an older script to an unrelated installation.

[Acceptance](CANDIDATE_TEST_REPORT.md) · [Dependencies](CANDIDATE_DEPENDENCIES.md) · [Project](../README.md)
