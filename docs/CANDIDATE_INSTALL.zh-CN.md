[English](CANDIDATE_INSTALL.md) · **简体中文**

# 安装、升级、回滚与卸载

## 开始之前

集成包文件名为 `Xiaomi-LocalPerformance-V2.0.0.4-Demo-Setup.exe`。它只在本地生成，未做发行者代码签名。用随附 SHA-256 清单核对文件。Windows x64 需提供 .NET Framework 4.8 和 Windows PowerShell 5.1。用普通账户运行，不需要关闭系统防护。首次解包与升级需要容纳临时文件、新文件及原有备份。

1. 双击安装器。它会在解包前读取 SMBIOS 和 WMI。若机型无法确认，提示“当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。”并退出。已识别但尚未适配的机型会看到有限试用提示。[机型范围](COMPATIBILITY.zh-CN.md)
2. 确认设备检查结果后点击“安装”或“升级”。默认安装在 `%LOCALAPPDATA%\Programs\Xiaomi-LocalPerformance-V2_Demo`，创建独立桌面图标及当前用户登录后台项。界面提示有旧版设置时，只补齐缺少的主题和 Insert 偏好，不复制日志或设备数据。
3. 完成后可点击“启动应用”。同一版本已存在时可校验后打开。托盘左键切换窗口，关闭窗口后保留后台进程，使用托盘菜单退出。

先用应用检查 [WebView2](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution)。仅缺少运行时时，安装器才会使用随包校验的 Microsoft Evergreen 引导程序联网安装。此依赖由微软管理，卸载 Demo 不会移除它。离线缺失时，请先部署微软官方离线运行时。无权分发的小米文件不在 GitHub。

## 维护

产品名固定为 `V2_Demo`，内部构建号 `2.0.5.0` 决定更新顺序。升级前检查旧收据与所有受管文件。同一构建不同内容、未登记目录、直接降级或篡改均拒绝覆盖。应用运行时，交互升级会说明需要重新打开。静默更新仅在显式指定 `/restart` 时请求正常退出。默认保留自启动选择和用户设置，不会接管 V1。

在 PowerShell 中可执行以下命令。一次选择一个操作，并把路径换成当前安装器。

~~~powershell
$setup = (Resolve-Path '.\Xiaomi-LocalPerformance-V2.0.0.4-Demo-Setup.exe').Path
$report = Join-Path $env:TEMP ('LP-' + [guid]::NewGuid() + '.json')
Start-Process -FilePath $setup -ArgumentList @('/inspect',('"'+$report+'"')) -Wait -PassThru
Get-Content -LiteralPath $report -Raw -Encoding UTF8
~~~

| 参数 | 行为 |
| --- | --- |
| `/quiet` | 静默执行，保留全部机型、版本与完整性检查。 |
| `/upgrade` | 只允许升级现有 V2 安装。 |
| `/dir "D:\Apps\LocalPerformance"` | 显式目标路径。自定义目录默认不写登录项。用 `/remember` 保存自定义位置。 |
| `/nostartup`、`/noshortcut` | 首次安装可选取消后台登录项或快捷方式。 |
| `/noimport`、`/importv1`、`/importcandidate` | 首次安装时三选一。静默默认不导入。 |
| `/check "新文件.json"` | 核对安装目录和版本，不安装。允许同时指定 `/dir`。 |
| `/inspect "新文件.json"` | 只读诊断，输出到指定的新 JSON 文件。也能核对不受支持环境。与安装参数互斥。 |
| `/rollback`、`/uninstall` | 退出 V2 后执行恢复或卸载。只允许附加 `/quiet` 和 `/dir`。不受品牌限制，仍检查所有权。 |

新建报告需使用本机绝对路径。请保留原始 `dependency-report.json`。退出码 0 表示该操作成功，1 表示失败，2 表示取消或检查未通过，3 表示需手动重开或诊断输出路径有误，50 表示机型拒绝。安装成功不代表硬件写入已开放。

回滚时核验相邻备份收据、哈希和旧版本，恢复上一版并保留被替换的副本。如只剩备份，先保留所有目录，核对备份中收据的原始 root、所有者、版本和逐文件哈希。确认原目标缺失且应用退出后，仅将验证过的备份恢复至原路径。不要删除唯一可恢复版本。捕获到的交换失败会尝试恢复原版，断电和进程中断无法保证自动恢复。

卸载仅处理本应用可核对的清单文件、位置记录、登录项和快捷方式。修改过或未知的文件、用户设置和版本备份会保留。也可从安装目录外使用 Windows PowerShell 5.1 执行已安装的 `Rollback-Candidate.ps1` 或 `Uninstall-Candidate.ps1`。安装器不注册、停用或卸载原厂服务和驱动。不要运行旧版脚本去清理其他版本。

[运行范围](CANDIDATE_TEST_REPORT.zh-CN.md) · [组件与权限](CANDIDATE_DEPENDENCIES.zh-CN.md) · [返回项目](../README.zh-CN.md)
