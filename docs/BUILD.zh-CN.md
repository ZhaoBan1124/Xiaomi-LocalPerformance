[English](BUILD.md) · **简体中文**

# 重新构建 V2.0.0.3 Demo

需要 Windows x64、Visual Studio C++ 桌面工具、Windows SDK、.NET Framework 4.8 编译工具、Windows PowerShell 5.1 和 WebView2 Runtime。独立复核另用 Python 3.12 以上及 Node.js。WebView2 SDK 归档由 SHA-256 固定，可预先放在 `packages`。

在解压后的源码根目录运行下列 PowerShell 命令。源码构建可以不带原厂文件。

~~~powershell
.\build.ps1
.\test.ps1
.\tests\SourceDemo.ps1
.\tests\MutationCheck.ps1
~~~

仅在有权使用且版本匹配的开发机上，使用原厂文件准备受管运行目录和本地安装器。

~~~powershell
.\tools\Prepare-LocalRuntime.ps1
python -B .\tools\Verify-Layout.py .\runtime .\build\Layout.json
.\tests\PrivateLayout.ps1 -Runtime .\runtime -Output .\build\Private-Hive.json
.\tests\ApiSetChecks.ps1 -Runtime .\runtime -Output .\build\ApiSets.json
.\Build-Candidate.ps1 -SkipBuild
~~~

复查脚本需要新的报告路径。构建和准备目录都不会放行原生后端。版本与来源见 `catalog/vendor-manifest.json`。原件发生变化时应重新核对，不能只改哈希来接受不同的文件。

用 `python -B .\tools\Source-Archive.py <新输出路径.zip>` 输出到源码树外，允许打包的路径见 `catalog/source-files.txt`。压缩包采用固定时间并保留原始字节。编译器、SDK 和换行不同可能导致哈希不同。请勿公开本地安装器和验收数据。

[验证说明](CANDIDATE_TEST_REPORT.zh-CN.md) · [安装说明](CANDIDATE_INSTALL.zh-CN.md)
