[English](BUILD.md) · [简体中文](BUILD.zh-CN.md)

# Build V2.0.0.1 Demo locally

The source ZIP excludes vendor images, personal data and SDK caches. Build on Windows x64 with Visual Studio Desktop C++, Windows SDK and .NET Framework 4.8. A first build retrieves the SHA-256-pinned WebView2 SDK from NuGet or uses its package cache. Additional audits use Python 3.12+ and Node.js.

Use PowerShell in the extracted source folder. Policy tests do not invoke hardware. Preparing the runtime requires the matching original files on a development machine. Installed demos never run the collection scripts.

~~~powershell
.\build.ps1
.\test.ps1
.\tests\SourceDemo.ps1
.\tests\MutationCheck.ps1
~~~

The following local packaging steps require matching original files on the development computer.

~~~powershell
.\tools\Prepare-LocalRuntime.ps1
python -B .\tools\Verify-Layout.py .\runtime .\build\Layout.json
.\Build-Candidate.ps1 -SkipBuild
~~~

The inventory and plan are in `catalog`. Preparation checks pins and paths, refuses mismatched sources and never repins automatically. An existing runtime is validated in place. For fresh observations use `tools/Capture-ReadOnlyEvidence.ps1` to write local evidence to artifacts. `tools/Collect-Components.py` uses your own artifacts/investigation/Host-Observation.json and the prior selection in catalog to produce a proposed inventory for review. Never commit machine-specific observations, logs, backups or payloads.

For the optional direct comparison on an authorized development host, extract only the pinned pure selection callback from the original UI bundle.

~~~powershell
$stock = 'C:\Program Files\MI\XiaomiPCManager\5.8.1.140\dist\static\js\main.js'
node .\tests\OriginalContracts.js $stock . .\build\NativePolicyChecks.json .\build\OriginalContracts.json
~~~

Setup is written to dist. Keep all outputs local.

## Rebuilding and comparing

The C# compiler uses deterministic output and the native bridge uses /Brepro. PackPayload.cs writes ZIP members in a fixed order using the version date of 2026-12-15. Observation and test times are recorded separately. Original file contents, signatures and embedded version resources stay intact.

The local toolchain used MSVC 19.44.35229.0, C# compiler 4.1400.26.42407 and the pinned WebView2 SDK 1.0.4370.26. Extract the source ZIP without changing line endings, use the same tools and matching originals, then compare the resulting dist installer with Get-FileHash. Different tools, line endings or original versions may change the output. Cross-machine identity remains untested.
