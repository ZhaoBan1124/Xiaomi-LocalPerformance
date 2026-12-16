$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$box=Join-Path $root ('artifacts\mutation-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($box)|Out-Null
$original=Join-Path $root 'src\OriginalDetection.cs'
$old=[IO.File]::ReadAllText($original)
$new=$old.Replace('new[]{0,10,3}','new[]{0,10,99}')
if($old -ceq $new){throw 'Mutation not applied'}
[IO.File]::WriteAllText((Join-Path $box 'OriginalDetection.cs'),$new)
$vs=& 'C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe' -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath|Select-Object -First 1
$csc=Join-Path $vs 'MSBuild\Current\Bin\Roslyn\csc.exe'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Management.dll','System.Xaml.dll','System.Web.Extensions.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll')|ForEach-Object {'/r:'+(Join-Path $fx $_)}
foreach($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll'){Copy-Item (Join-Path $root "build\$name") $box;$refs+=('/r:'+(Join-Path $box $name))}
$files=@(Get-ChildItem "$root\src\*.cs"|Where-Object Name -ne 'OriginalDetection.cs'|ForEach-Object FullName)
$kit=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Windows Kits\10\UnionMetadata\10.*\Windows.winmd'
$winmd=Get-ChildItem -Path $kit -ErrorAction SilentlyContinue|Sort-Object {[version]$_.Directory.Name} -Descending|Select-Object -First 1 -ExpandProperty FullName
if(!$winmd){throw 'Install Windows 10 or 11 SDK with Windows.winmd.'}
$winrt=@(('/r:'+$winmd),('/r:'+(Join-Path $fx 'System.Runtime.WindowsRuntime.dll')),('/r:'+(Join-Path $fx 'System.Runtime.InteropServices.WindowsRuntime.dll')),('/r:'+(Join-Path $fx 'System.Runtime.dll')))
& $csc /nologo @winrt (Join-Path $root 'build\ReleasePins.cs') ('/resource:'+(Join-Path $root 'catalog\local-components.json')+',LocalCatalog') ('/resource:'+(Join-Path $root 'catalog\notebooks.json')+',NotebookCatalog') /target:winexe /platform:x64 /optimize+ ('/out:'+(Join-Path $box 'LocalPerformance.exe')) @refs @files (Join-Path $box 'OriginalDetection.cs')
if($LASTEXITCODE){throw 'Mutation build failed'}
# Catch the assertion in this throwaway harness to avoid Windows crash reporting.
$test=[IO.File]::ReadAllText((Join-Path $root 'tests\NativePolicyChecks.cs')).Replace('static void Main(string[] args){','static int Main(string[] args){try{Run(args);return 0;}catch(Exception ex){Console.WriteLine(ex.Message);return 8;}} static void Run(string[] args){')
[IO.File]::WriteAllText((Join-Path $box 'Test.cs'),$test)
$exe=Join-Path $box 'Test.exe'
& $csc /nologo /target:exe /platform:x64 ('/out:'+$exe) @refs ('/r:'+(Join-Path $box 'LocalPerformance.exe')) (Join-Path $box 'Test.cs')
if($LASTEXITCODE){throw 'Mutation test build failed'}
$message=& $exe (Join-Path $root 'tests\FactoryModes.txt')
if($LASTEXITCODE -ne 8 -or $message -notlike '*factory mismatch*observed 0,10,99*'){throw 'Test did not detect wrong mode'}
[ordered]@{passed=$true;scope='Throwaway mutated assembly only';mutation='[0,10,3] to [0,10,99]';rejection=$message}|ConvertTo-Json|Set-Content (Join-Path $root 'build\MutationCheck.json') -Encoding UTF8
Write-Host "Rejected mutation - $message"
