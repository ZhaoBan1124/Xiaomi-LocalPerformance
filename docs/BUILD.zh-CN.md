[English](BUILD.md) · [简体中文](BUILD.zh-CN.md)

# 本地构建 V2.0.0.1 Demo

源码 ZIP 不带原厂二进制、个人数据或 SDK 缓存。编译环境为 Windows x64、Visual Studio C++ 桌面工具、Windows SDK、.NET Framework 4.8。首次编译会从 NuGet 取得已固定 SHA-256 的 WebView2 SDK，或读取 packages 目录中已有的同版压缩包。独立核验脚本另用 Python 3.12 以上和 Node.js。

在解压后的源码目录中执行以下 PowerShell 命令。源码测试不调用设备。只有准备 runtime 时才需要本次匹配的原厂文件。已安装的演示版不会运行收集脚本。

~~~powershell
.\build.ps1
.\test.ps1
.\tests\SourceDemo.ps1
.\tests\MutationCheck.ps1
~~~

以下步骤需要具有匹配的本机原厂文件，只能在本地用于验证。

~~~powershell
.\tools\Prepare-LocalRuntime.ps1
python -B .\tools\Verify-Layout.py .\runtime .\build\Layout.json
.\Build-Candidate.ps1 -SkipBuild
~~~

`catalog` 保存清单和计划。准备脚本拒绝来源版本、哈希或目录结构不匹配，不自动更新信任值。若存在 runtime 则仅核对。重新调查可使用 `tools/Capture-ReadOnlyEvidence.ps1`，它向 artifacts 写入本机证据。`tools/Collect-Components.py` 只使用开发者自行采集的 artifacts/investigation/Host-Observation.json 和 catalog 中的历史清单，生成待核对的候选清单，不会自动激活新文件。开发阶段的个人路径、负载、日志、备份和测试目录不得提交。

在有权读取相同原厂前端文件的开发机上，可另运行下方对照。它仅提取固定版本的一小段纯判定代码。不要执行整个界面包。

~~~powershell
$stock = 'C:\Program Files\MI\XiaomiPCManager\5.8.1.140\dist\static\js\main.js'
node .\tests\OriginalContracts.js $stock . .\build\NativePolicyChecks.json .\build\OriginalContracts.json
~~~

本地安装器输出在 dist。请勿将构建产物推送至公开仓库。

## 重建与比对

C# 编译采用确定性输出，原生桥接使用 /Brepro。PackPayload.cs 按固定次序写入 ZIP 条目，将归档时间统一为版本日期 2026-12-15。测试和观测时间独立记录。原厂文件内容、签名和内嵌版本信息保持不变。

本机使用 MSVC 19.44.35229.0、C# 编译器 4.1400.26.42407 及固定的 WebView2 SDK 1.0.4370.26。从源码 ZIP 原样解压，使用相同工具链和匹配的原厂文件运行上述步骤，再用 Get-FileHash 比较 dist 中的安装器。不同工具链、文件换行或原厂版本可能改变哈希，不能据此承诺跨任意机器的二进制一致性。
