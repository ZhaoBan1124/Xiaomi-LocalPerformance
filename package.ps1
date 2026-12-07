param([switch]$SkipBuild,[string]$VisualStudioPath='')
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!$SkipBuild){& (Join-Path $root 'build.ps1') -VisualStudioPath $VisualStudioPath}
$version=(Get-Content -LiteralPath (Join-Path $root 'version.txt') -Raw).Trim()
$dist=Join-Path $root 'dist'
$package=Join-Path $dist "LocalPerformance-$version-windows-x64-bilingual"
New-Item -ItemType Directory -Path $package -Force|Out-Null
foreach($name in @('LocalPerformance.exe','NativeBridge.dll','App.ico','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','ui')){Copy-Item -LiteralPath (Join-Path $root "build\$name") -Destination $package -Recurse -Force}
foreach($name in @('Install.ps1','安装或更新.cmd','使用说明.md','USAGE.en.md','最终验收报告.md','VALIDATION.en.md')){Copy-Item -LiteralPath (Join-Path $root "packaging\$name") -Destination $package -Force}
foreach($name in @('WebView2-LICENSE.txt','WebView2-NOTICE.txt')){Copy-Item -LiteralPath (Join-Path $root "licenses\$name") -Destination $package -Force}
$manifest=@(Get-ChildItem -LiteralPath $package -Recurse -File|Where-Object Name -ne 'SHA256.json'|Sort-Object FullName|ForEach-Object {@{path=$_.FullName.Substring($package.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}})
$manifest|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $package 'SHA256.json') -Encoding UTF8
$zip=Join-Path $dist "LocalPerformance-$version-windows-x64-bilingual.zip"
Compress-Archive -LiteralPath $package -DestinationPath $zip -Force
$sha=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
[IO.File]::WriteAllText($zip+'.sha256',$sha+'  '+[IO.Path]::GetFileName($zip)+[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
Write-Host ('Created '+$zip)
