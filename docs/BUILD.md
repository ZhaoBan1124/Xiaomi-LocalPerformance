**English** · [简体中文](BUILD.zh-CN.md)

# Rebuilding V2.0.0.4 Demo

Use Windows x64, Visual Studio C++ desktop tools with the Windows SDK, the .NET Framework 4.8 targeting tools, Windows PowerShell 5.1 and WebView2 Runtime. Python 3.12+ and Node.js are used for independent checks. The WebView2 SDK archive is pinned by SHA-256 and may be provided in `packages` before building.

From the extracted source root, run these commands in PowerShell. Building without the vendor payload is supported.

~~~powershell
.\build.ps1
.\test.ps1
.\tests\SourceDemo.ps1
.\tests\MutationCheck.ps1
~~~

On a matching, authorized development installation only, use the original files to prepare the managed runtime and build the local EXE.

For the private installer, follow the [Microsoft WebView2 deployment guide](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution). Place the reviewed Evergreen Bootstrapper at packages\MicrosoftEdgeWebview2Setup.exe. A valid Microsoft Corporation signature and a pinned digest are required. Review a changed upstream package before updating the pins. The source-only application does not require the bootstrapper.

SHA-256 · AA0D34BC63AE42C4F6164C2EE6ECFDF573004A2D073234EF23394A8D8ADA2577

~~~powershell
.\tools\Prepare-LocalRuntime.ps1
python -B .\tools\Verify-Layout.py .\runtime .\build\Layout.json
.\tests\PrivateLayout.ps1 -Runtime .\runtime -Output .\build\Private-Hive.json
.\tests\ApiSetChecks.ps1 -Runtime .\runtime -Output .\build\ApiSets.json
.\Build-Candidate.ps1 -SkipBuild
~~~

The developer checks require new report names. Compilation and preparation never approve runtime activation. The SKU and local source roots are described by `catalog/vendor-manifest.json`. Do not edit a hash to accept changed binaries. Reassess the source and dependencies first.

Use `python -B .\tools\Source-Archive.py <new-output.zip>` outside the source tree. The allowlist is `catalog/source-files.txt`. Packaging preserves exact bytes with fixed archive timestamps. A different SDK, compiler or line endings can change the installer hash. Do not publish local binaries or evidence.

[Validation](CANDIDATE_TEST_REPORT.md) · [Installer](CANDIDATE_INSTALL.md)
