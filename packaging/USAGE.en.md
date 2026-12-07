[English](USAGE.en.md) · [简体中文](USAGE.zh-CN.md)

# LocalPerformance V1.1.1

Extract the entire archive and run `Install.cmd` (Install or update). The installer verifies files, keeps an old-program backup, creates a desktop shortcut and enables background startup after sign-in. Installer messages and the app interface are currently in Chinese.

Validated on TM2409 with vendor component 5.8.1.140. Keep the matching device components, MiService, MiDeviceService and existing local AI models. Do not remove or disable them to stop the vendor main interface from opening.

Fn+K switches available modes while the app runs in the background. The optional Insert setting at the bottom of the performance page invokes the same action and saves the choice. Enabling it reserves Insert instead of its normal text-editing function. Mode changes use the native OSD, without an additional custom popup or duplicate lower-right power-disconnection notice.

The tray's left click toggles the window; its right-click menu can exit. Closing the main window keeps background operation active. Light, dark and system themes are supported.

Application: `%LOCALAPPDATA%\Programs\LocalPerformance`. Settings/logs: `%LOCALAPPDATA%\LocalPerformance`. Updates preserve settings and backups. Vendor component upgrades require new compatibility validation.

Source and version history: https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance
