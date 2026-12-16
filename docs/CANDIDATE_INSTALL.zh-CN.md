[English](CANDIDATE_INSTALL.md) · [简体中文](CANDIDATE_INSTALL.zh-CN.md)

# 安装、升级与回滚

## 1. 首次使用

本页介绍本地构建的集成安装包。GitHub 的 Demo 分支仅提供源码及[构建步骤](BUILD.zh-CN.md)。使用版本字段 releaseVersion 标识测试轮次，build 决定升级顺序。

V2.0.0.3 Demo 供本地核验，硬件读写和模型均未开启。使用当前用户的普通权限，不需要管理员权限。建议保留原应用。请先核对下载目录中的 SHA-256 清单。安装器尚未进行发布者代码签名，哈希用于确认拿到的是本次构建。

双击 `Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe` 并确认安装。从桌面快捷方式启动应用。首次标准安装添加后台登录项。可在性能页下方或托盘菜单关闭。关闭窗口回到后台，回滚或卸载前请在托盘选择“退出应用”。

| 项目 | 位置与归属 |
|---|---|
| 程序、原厂候选文件、文档 | `%LOCALAPPDATA%\Programs\Xiaomi-LocalPerformance-V2_Demo` |
| 外观、Insert 偏好、WebView 配置和本地日志 | `%LOCALAPPDATA%\LocalPerformance-V2_Demo`，卸载保留 |
| 自启动 | 当前用户 `Software\Microsoft\Windows\CurrentVersion\Run` 中的 `LocalPerformance-V2_Demo`，参数 `--background` |
| 快捷方式 | 当前用户桌面的 `Xiaomi-LocalPerformance-V2_Demo.lnk` |
| 所属文件 | 安装目录中的 `.candidate-install.json`、`SHA256.json` 和 `dependency-report.json` |
| 系统组件 | 不写入原厂键，不注册服务、设备或驱动，不安装浏览器运行时 |

Windows x64 需有 .NET Framework 4.8、Windows PowerShell 5.1 和 WebView2 Runtime。浏览器运行时缺失会停止安装。联机安装器或系统组件不会自动下载。静默模式返回 0 只代表文件部署通过。失败时查看 `%TEMP%\Xiaomi-LP-V2_Demo-*.error.txt`，其中可能有本机路径，请勿公开。

在安装器目录的 PowerShell 中执行隔离部署可使用以下命令。请为目标选择一个新目录，放在源码仓库以外。自定义目录默认不添加登录项。

```powershell
.\Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe /dir "D:\Demo\Xiaomi-LocalPerformance-V2_Demo" /noshortcut /nostartup
```

安装结束后可查看安装目录中的 `dependency-report.json`。请将手动检测结果另存到临时目录，避免更改安装收据中记录的初始报告。

- `packageIntegrity` 只反映清单、布局和原厂文件校验。`systemImports.issues` 列出 Windows 文件缺失、不可读及架构异常。`selectedEdges` 列出图形、媒体与驱动等重点依赖。系统 API 集按已提供、缺失、未知三类单列。
- `headers-match` 表示目标文件的 PE 标头与架构匹配。`review-required` 表示请按来源模块和导入方式判断影响。可选插件缺少依赖时仍可核验应用界面。上述两种结果均不能开启原生功能。
- `host.conflicts` 仅显示已知注册、服务或通信名称。观察不到这些名称也不能证明系统干净。`readyForNativeFunctions` 在本版始终关闭。

## 安装前检查

运行安装器时加 `/inspect "D:\\Demo\\review.json"`，在一个已存在的本地目录中指定新的 JSON 文件。该选项不接受安装或升级参数。它在临时目录检查完整负载，按数据文件映射 Duilib 资源并生成报告，不写入产品目录或登录项。成功只表示检查完成。已有报告、错误路径或无效参数不会覆盖旧报告。

`/check` 用于判断是否已有同产品安装。它校验完整压缩包并只解压六个必要文件。诊断和升级预检不能相互替代。测试组件时优先使用性能页下方的“检查本地组件”。请勿在日用电脑运行实验性加载工具。`/inspect` 的 `deployment.serviceInventory` 会列出服务状态、AppID 视图和管道名称。检查只读，任何已存在的原厂注册项都不会归本应用所有。

## 2. 升级或从 V1 迁移

双击安装包，先核对提示中的版本和路径。标准 V2 安装可以直接升级。确认后会在新文件校验通过时正常退出目标 V2，完成后尝试按原来的前台或后台状态重新打开。安装器不会强行结束进程。静默更新时如未授权重启，运行中的旧版会阻止更新。

| 检测结果 | 处理方式 |
|---|---|
| 构建 2.0.0.0、2.0.1.0、2.0.2.0 或 2.0.3.0（第二版 Demo） | 在原位置升级到 V2.0.0.3 Demo，内部构建 2.0.4.0。保留设置、原登录选择和快捷方式状态，在同级 `.backup-*` 保存旧程序。新收据记录上个版本及其收据哈希。 |
| 已有相同构建 | 核对收据和实际文件后结束，不刷新备份。同版本清单不同时拒绝混用。 |
| 旧安装包尝试回装 | 新版使用第 3 版收据。2.0.0.0 安装器会拒绝它。需要恢复时使用本版回滚脚本。 |
| 仅有 V1.1.1 或 1.2.0-candidate.1 | 独立安装 V2。首次交互安装可选择导入缺少的主题和 Insert 偏好。两者都有时优先询问 V1.1.1。原版和启动入口保留。选择不导入仍可安装。 |
| 文件或归属异常 | 终止更新并保留现有版本。不要删除唯一的备份、修改收据或把 V2 指向 V1 目录。 |

自动查找默认目录、受管位置记录、V2 专用登录项及桌面快捷方式，不扫描整盘。位置记录保存在 `%LOCALAPPDATA%\LocalPerformance-V2_Demo\install-location.json`。旧版自定义安装若没有任何入口，或同时找到多个位置，请用 `/dir` 指定原目录。静默指定自定义目录时，加入 `/remember` 才会为新位置保留记录。原记录未修改且属于本应用时由卸载器清除。

### 检查与静默选项

在安装器目录打开 PowerShell。下面只生成一个新的状态文件，不安装。目标文件须为尚不存在的本地 JSON 文件。`installed` 仅代表识别到指定或已登记的 V2。安装器需先在临时目录读取并校验内嵌内容。

```powershell
$setup = (Resolve-Path '.\Xiaomi-LocalPerformance-V2.0.0.3-Demo-Setup.exe').Path
$report = Join-Path $env:TEMP ('V2-check-' + [guid]::NewGuid().ToString('N') + '.json')
$p = Start-Process -FilePath $setup -ArgumentList @('/check', ('"' + $report + '"')) -PassThru
$p.WaitForExit()
if ($p.ExitCode -eq 0) { Get-Content -LiteralPath $report -Raw -Encoding UTF8 }
```

- `/upgrade` 要求已存在有效 V2，未安装时不会新装。`/quiet /upgrade /restart` 可在确认授权后请求目标 V2 正常退出并重开，静默重启脚本应等待安装器进程自身退出。
- `/importv1`、`/importcandidate` 和 `/noimport` 三者只选一项。静默模式默认不导入。只有首次安装才接受迁移。仅重写有效的 schema 1 主题与 Insert 值，已有 V2 文件不动。不会复制日志、设备读数、账号、个人亮度记忆、浏览器数据或启动项备份。
- `/noshortcut` 和 `/nostartup` 控制新装入口。升级时不强制开启曾被用户关闭的选项。安装器只在目标版本、旧收据和暂存文件校验后切换目录。
- 退出码 0 表示操作完成或同版已校验，1 表示失败，2 表示取消，3 表示升级完成但需要手动重开。原生能力另行核验。

在正常捕获的切换异常中恢复原目录。断电或进程被强行终止不保证自动恢复。若当前目录缺失，请保留所有备份和暂存目录，核对备份收据的 `root`、拥有者、文件哈希及版本，确认无误后仅将该备份恢复到收据原路径。不要用暂存目录覆盖唯一副本。

## 3. 通过已安装的 V2_Demo 脚本维护

按需选择一条命令。回滚会先检查旧目录、收据、文件及预检结果。换下的版本保留为 `.failed-*`。卸载仅清理收据中未改变的所属文件及匹配的入口。修改过的文件、非所属目录、个人设置和备份均保留。收据或清单本身不一致会停止卸载。

```powershell
$app = Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance-V2_Demo'
& "$app\LocalPerformance.exe" --dependency-report "$env:TEMP\V2_Demo-check.json"
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "$app\Rollback-Candidate.ps1"
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "$app\Uninstall-Candidate.ps1"
```

以上使用默认目录。自定义安装需将 $app 改为实际路径，先离开安装目录再运行维护脚本。以上命令只面向 V2_Demo。不要在生产目录或旧候选目录里运行。原厂服务、驱动、固件、电源保护、个人亮度记忆均不在本安装器的管理范围内。
