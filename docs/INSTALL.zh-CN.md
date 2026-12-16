[English](INSTALL.md) · [简体中文](INSTALL.zh-CN.md)

# 安装 V2.0.1.0

1. 从[项目正式发布页](https://github.com/ZhaoBan1124/Xiaomi-LocalPerformance/releases/tag/v2.0.1.0)下载 `Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe`。在 PowerShell 运行 `Get-FileHash .\Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe -Algorithm SHA256`，与发布页校验文件对照。项目安装包未做代码签名。
2. 在 Windows x64 使用普通用户权限打开安装包。检测通过后，点“安装”或“升级”，完成后点“启动应用”。如果缺少 WebView2，安装程序会调用微软签名的引导程序从微软下载安装，此步骤可能需要联网。
3. 默认目录为 `%LOCALAPPDATA%\Programs\Xiaomi-LocalPerformance`，自动创建桌面快捷方式，登录后在后台启动。左键点击托盘图标可显示或隐藏窗口。关闭窗口后仍在后台运行，右键托盘菜单选择“退出”才会结束进程。
4. 首次启动默认使用 Windows 模式。在窗口中主动打开 **使用本机原厂组件** 才会连接。[兼容性说明](COMPATIBILITY.zh-CN.md)列出了适用机型与软件版本。后续启动会重新核验。关闭连接时，应用会重启并保留主题和 Insert 偏好。

## 从旧版升级

V1 单独保留。首次交互安装按界面提示从可识别的旧版导入缺失的主题和 Insert 设置。不会导入个人亮度记录、硬件状态或原厂连接许可。使用 `/noimport` 可跳过导入。已有 V2 设置优先保留。

为原位升级，V2 沿用历史归属标识、数据目录 `%LOCALAPPDATA%\LocalPerformance-V2_Demo`、启动项名称 `LocalPerformance-V2_Demo` 和进程通信标识。升级时保留原路径和已认领的桌面快捷方式，包括旧的 Demo 文件名。请保留以 `.backup-…` 结尾的旧目录，直到确认不再需要回滚。安装器会核对安装记录和文件，禁止降级或同一内部构建号替换成不同内容。

## 维护命令

在下载目录打开 PowerShell。维护前建议先从托盘退出 V2。正常安装和静默升级都执行机型检测。

```powershell
$setup = '.\Xiaomi-LocalPerformance-V2.0.1.0-Setup.exe'
& $setup /check "$env:TEMP\lp-plan.json"
& $setup /inspect "$env:TEMP\lp-inspection.json"
& $setup /quiet /upgrade
& $setup /rollback
& $setup /uninstall
```

- `/check` 预览安装计划。`/inspect` 输出应用与机型的离线检查结果，不连接小米通信端点。每次使用新的绝对路径报告文件名。
- `/quiet` 静默执行。`/upgrade` 仅允许升级已有托管安装。`/restart` 允许符合条件且未连接硬件后端的副本正常退出再打开。正在使用原厂连接时，请自行从托盘退出。`/dir "D:\Apps\Xiaomi-LocalPerformance"` 可指定自定义目录。`/remember` 记住位置。`/noshortcut` 和 `/nostartup` 可取消首次安装的快捷方式和自启动。导入选项有 `/importv1`、`/importcandidate` 和 `/noimport`。
- `/rollback` 核验前一版备份后恢复，保留被替换的目录。`/uninstall` 删除未改动的受管应用文件、本应用拥有的启动项和快捷方式。个人设置、改动过的文件、未知内容和回滚备份会保留。若不希望保留原厂连接选择，请先在应用里关闭。共享 WebView2、小米软件、服务、驱动和 V1 均保留。
- 两项恢复命令均接受 `/dir` 和 `/quiet`，不受品牌限制。自动恢复失败时，请保留安装记录和所有备份，使用本安装器指定正确目录重试。请勿直接覆盖文件或删除唯一可恢复副本。

返回码 0 表示完成，2 表示取消，50 表示不支持该设备。其他非零结果需查看提示后处理。
