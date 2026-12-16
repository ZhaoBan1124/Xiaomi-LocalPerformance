[English](CANDIDATE_INSTALL.md) · [简体中文](CANDIDATE_INSTALL.zh-CN.md)

# Installation and recovery

This guide covers the locally built setup. The Demo branch supplies [source build instructions](BUILD.md). The releaseVersion field identifies the test round. The build field determines upgrade order.

## 1. First launch

This local demo blocks hardware and model startup. Use a normal user account. Keep your production installation. Compare SHA-256 to the accompanying inventory. The setup file is unsigned. Hashes identify this build.

Run `Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe` and confirm. Open the desktop shortcut. A standard first install adds a background login entry. Turn it off on the performance page or in the tray menu. Closing the window hides it. Choose Exit from the tray before rollback or removal.

| Item | Location and ownership |
|---|---|
| Application, local vendor candidates and documentation | `%LOCALAPPDATA%\Programs\Xiaomi-LocalPerformance-V2_Demo` |
| Appearance, Insert preference, WebView data and local logs | `%LOCALAPPDATA%\LocalPerformance-V2_Demo`, retained after uninstall |
| Startup | Current user's `Software\Microsoft\Windows\CurrentVersion\Run` value `LocalPerformance-V2_Demo` with `--background` |
| Shortcut | `Xiaomi-LocalPerformance-V2_Demo.lnk` on the current desktop |
| Ownership | `.candidate-install.json`, `SHA256.json` and `dependency-report.json` in the installation folder |
| System changes | No vendor registry writes, service or driver registration, device binding or browser runtime installation |

Requires Windows x64 with .NET Framework 4.8, Windows PowerShell 5.1 and WebView2 Runtime. A missing browser runtime blocks installation. No online installers or system components are downloaded. In quiet mode, exit 0 confirms file deployment only. For errors see `%TEMP%\Xiaomi-LP-V2_Demo-*.error.txt`. Keep this local because it may contain machine paths.

For a separate test, choose a new directory outside the checkout. Custom targets default to no startup entry. Run from the installer folder in PowerShell.

```powershell
.\Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe /dir "D:\Demo\Xiaomi-LocalPerformance-V2_Demo" /noshortcut /nostartup
```

Read `dependency-report.json` in the install folder. Save manual scans to a separate file in a temporary directory to preserve the initial report recorded in the receipt.

- `packageIntegrity` covers the pinned inventory, layout and vendor bytes. `systemImports.issues` lists missing, unreadable or mismatched Windows files. `selectedEdges` identifies graphics, media and driver dependencies. Unresolved API sets have a separate count.
- `headers-match` describes the PE headers and target architectures. For `review-required` inspect the affected image and import type. The shell can still be tested with a missing optional plugin dependency. Neither result enables native functions.
- `host.conflicts` lists observed product, service or communication names. Absence of those names cannot certify a clean host. `readyForNativeFunctions` remains false in this demo.

## Before installing

Pass `/inspect "D:\\Demo\\review.json"` with a new JSON path in an existing local folder. This option cannot be combined with installation or update flags. It verifies the complete payload in a temporary directory and maps the Duilib resource as data without creating an installation or sign-in entry. A successful exit only means inspection completed. No existing report is replaced.

Use `/check` for installation discovery. It validates the full compressed archive and extracts six required files. The two modes serve different purposes. Prefer on-demand component inspection in the app. Do not run the experimental loader on the development computer. The `/inspect` report includes `deployment.serviceInventory` with service states, AppID views and pipe names. Existing registrations always remain external to this product.

## 2. Upgrading or migrating from V1

Open setup and check the proposed build and location. When you confirm a running V2 update, setup first verifies the new files. It requests a graceful exit only from the selected V2 process and then attempts to reopen the app in its prior foreground or background mode. No process is forcibly terminated. A running demo blocks quiet updates unless restart is requested.

| Detected state | Action |
|---|---|
| Local build 2.0.0.0, 2.0.1.0, 2.0.2.0 or 2.0.3.0 (second Demo) | Upgrade in place to V2.0.0.3 Demo, internal build 2.0.4.0. Keep preferences, startup choice and shortcut state. Keep the prior application under a sibling `.backup-*` folder and record its version and receipt digest. |
| Same build | Verify the installation and leave the backup chain unchanged. Different manifests for the same version are refused. |
| Older setup | The new schema 3 receipt is rejected by the old 2.0.0.0 installer. Use the installed rollback script for recovery. |
| V1.1.1 or 1.2.0-candidate.1 only | Install V2 separately. Interactive setup can import missing theme and Insert preferences. V1.1.1 is offered first when both are present. Earlier apps and startup entries stay intact. Import is optional. |
| Changed files or ownership | Stop the update, keeping the existing version. Keep backups and receipts intact. Never direct V2 to a V1 folder. |

Setup looks at the default location, a managed hint, the V2 Run command and shortcut. It does not scan whole drives. The hint is `%LOCALAPPDATA%\LocalPerformance-V2_Demo\install-location.json`. Use `/dir` for an older custom path with no entry points, or to resolve multiple locations. Use `/remember` to retain a new custom path during a quiet install with `/dir`. Uninstall removes an unchanged hint belonging to this installation.

### Inspection and quiet options

Open PowerShell in the installer folder. This example checks for V2 and writes a new local JSON report. The destination must not already exist. `installed` covers the target or known V2 locations only. Setup verifies the embedded content in a temporary location before reporting.

```powershell
$setup = (Resolve-Path '.\Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe').Path
$report = Join-Path $env:TEMP ('V2-check-' + [guid]::NewGuid().ToString('N') + '.json')
$p = Start-Process -FilePath $setup -ArgumentList @('/check', ('"' + $report + '"')) -PassThru
$p.WaitForExit()
if ($p.ExitCode -eq 0) { Get-Content -LiteralPath $report -Raw -Encoding UTF8 }
```

- `/upgrade` requires an existing V2 installation. `/quiet /upgrade /restart` authorizes a graceful restart. Wait for the installer process itself in a script.
- Choose at most one of `/importv1`, `/importcandidate` or `/noimport`. Quiet mode defaults to no import. On a first installation only, setup rewrites valid schema 1 theme and Insert choices and preserves existing V2 files. It skips personal logs, readings, accounts, brightness memory, browser data and startup backups.
- `/noshortcut` and `/nostartup` affect initial entries. An upgrade preserves prior choices. Setup verifies identity, previous files and staged content before the swap.
- Exit 0 means completion or current build verified, 1 means failure, 2 means cancellation and 3 means the upgrade finished but you must reopen the app. Native readiness remains a separate question.

Caught activation failures restore the previous directory. Force termination or a power loss can interrupt recovery. Keep all backups and staging folders. If the active folder is missing, check the owner's receipt, original `root`, hashes and version before restoring the verified backup to its recorded path. Never overwrite the only recovery copy with staging files.

## 3. Maintenance with the installed scripts

Select one command as needed. Rollback checks the backup and preflight first. The displaced version remains under `.failed-*`. Removal preserves changed files, unrelated directories, preferences and backups. Invalid receipts and inventory changes block uninstall.

```powershell
$app = Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance-V2_Demo'
& "$app\LocalPerformance.exe" --dependency-report "$env:TEMP\V2_Demo-check.json"
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "$app\Rollback-Candidate.ps1"
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "$app\Uninstall-Candidate.ps1"
```

Replace $app for custom targets and run from outside the install folder to avoid locking the directory. Use these commands only with V2_Demo. Vendor services, drivers, firmware, power safeguards and personal brightness history are outside the ownership scope.
