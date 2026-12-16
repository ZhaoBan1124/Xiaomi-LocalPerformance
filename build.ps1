param([string]$VisualStudioPath='')
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!$VisualStudioPath){
 $finder=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
 if(Test-Path -LiteralPath $finder){$VisualStudioPath=(& $finder -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath|Select-Object -First 1)}
 if(!$VisualStudioPath -and $env:VSINSTALLDIR){$VisualStudioPath=$env:VSINSTALLDIR}
}
if(!$VisualStudioPath){throw 'Visual Studio C++ tools were not found. Install Desktop development with C++, or pass -VisualStudioPath.'}
$compiler=Join-Path $VisualStudioPath 'MSBuild\Current\Bin\Roslyn\csc.exe'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if(!(Test-Path -LiteralPath $compiler)){throw 'The Visual Studio C# compiler was not found.'}
New-Item -ItemType Directory -Path (Join-Path $root 'packages'),(Join-Path $root 'build') -Force|Out-Null
$version='1.0.4370.26'
$archive=Join-Path $root "packages\microsoft.web.webview2.$version.zip"
$expected='1C0DACAC84B70109B3FD42F90C53A0BA942ABC3A87590D7A4E0CCD86E4A06CF4'
if(!(Test-Path -LiteralPath $archive)){
 $download=$archive+'.download'
 Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $download
 if((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $expected){throw 'WebView2 package hash does not match the pinned version.'}
 Move-Item -LiteralPath $download -Destination $archive
}
if((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected){throw 'Cached WebView2 package hash does not match.'}
$sdk=Join-Path $root 'packages\webview2'
Expand-Archive -LiteralPath $archive -DestinationPath $sdk -Force
& (Join-Path $root 'build-native.cmd') $VisualStudioPath
if($LASTEXITCODE -ne 0){throw 'Native bridge build failed.'}
$references=@('System.dll','System.Core.dll','System.Management.dll','System.Xaml.dll','System.Web.Extensions.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll')|ForEach-Object {'/r:'+(Join-Path $framework $_)}
$references+=@(('/r:'+(Join-Path $sdk 'lib\net462\Microsoft.Web.WebView2.Core.dll')),('/r:'+(Join-Path $sdk 'lib\net462\Microsoft.Web.WebView2.Wpf.dll')))
$kit=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\UnionMetadata\10.*\Windows.winmd'
$winmd=Get-ChildItem -Path $kit -ErrorAction SilentlyContinue|Sort-Object {[version]$_.Directory.Name} -Descending|Select-Object -First 1 -ExpandProperty FullName
if(!$winmd){throw 'Install Windows 10 or 11 SDK with Windows.winmd.'}
$winrt=@(('/r:'+$winmd),('/r:'+(Join-Path $framework 'System.Runtime.WindowsRuntime.dll')),('/r:'+(Join-Path $framework 'System.Runtime.InteropServices.WindowsRuntime.dll')),('/r:'+(Join-Path $framework 'System.Runtime.dll')))
$pinSource=Join-Path $root 'build\ReleasePins.cs'
$webFiles=@('app.js','app.css','index.html','modes.js','theme.css','xiaomi-scroll.css')
$rows=@(foreach($name in $webFiles){
 $p=Join-Path $root "ui\$name"
 if((Get-Item -LiteralPath $p).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected interface asset'}
 '{"'+$name+'","'+(Get-FileHash -LiteralPath $p).Hash+'"}'
})
$bridge=(Get-FileHash -LiteralPath (Join-Path $root 'build\NativeBridge.dll')).Hash
[IO.File]::WriteAllText($pinSource,('internal static class ReleasePins {internal const string Bridge="'+$bridge+'";internal static readonly System.Collections.Generic.Dictionary<string,string> Web=new System.Collections.Generic.Dictionary<string,string>{'+($rows -join ',')+'};}'))
& $compiler /nologo @winrt /target:winexe /platform:x64 ('/resource:'+(Join-Path $root 'catalog\notebooks.json')+',NotebookCatalog') /optimize+ /deterministic /utf8output ('/out:'+(Join-Path $root 'build\LocalPerformance.exe')) ('/win32icon:'+(Join-Path $root 'assets\App.ico')) ('/resource:'+(Join-Path $root 'catalog\local-components.json')+',LocalCatalog') $pinSource @references (Get-ChildItem (Join-Path $root 'src\*.cs')|ForEach-Object FullName)
if($LASTEXITCODE -ne 0){throw 'Managed application build failed.'}
foreach($file in @('lib\net462\Microsoft.Web.WebView2.Core.dll','lib\net462\Microsoft.Web.WebView2.Wpf.dll','runtimes\win-x64\native\WebView2Loader.dll')){Copy-Item -LiteralPath (Join-Path $sdk $file) -Destination (Join-Path $root 'build') -Force}
Copy-Item -LiteralPath (Join-Path $root 'assets\App.ico') -Destination (Join-Path $root 'build\App.ico') -Force
Copy-Item -LiteralPath (Join-Path $root 'ui') -Destination (Join-Path $root 'build') -Recurse -Force
Write-Host ('Built '+(Join-Path $root 'build\LocalPerformance.exe'))
