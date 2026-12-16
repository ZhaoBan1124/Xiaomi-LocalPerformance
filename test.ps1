param([string]$VisualStudioPath='')
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!$VisualStudioPath){
 $finder=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
 if(Test-Path -LiteralPath $finder){$VisualStudioPath=(& $finder -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath|Select-Object -First 1)}
 if(!$VisualStudioPath -and $env:VSINSTALLDIR){$VisualStudioPath=$env:VSINSTALLDIR}
}
if(!$VisualStudioPath){throw 'Visual Studio was not found.'}
$compiler=Join-Path $VisualStudioPath 'MSBuild\Current\Bin\Roslyn\csc.exe'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$app=Join-Path $root 'build\LocalPerformance.exe'
if(!(Test-Path -LiteralPath $app)){throw 'Run build.ps1 first.'}
$refs=@('System.dll','System.Core.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll')|ForEach-Object {'/r:'+(Join-Path $framework $_)}
foreach($test in @('ShortcutPolicyChecks','NativePolicyChecks','ReplyPolicyChecks','RouteChecks','SystemBatteryChecks','HostImportChecks','NotebookChecks')){
 $exe=Join-Path $root "build\$test.exe"
 $inputs=@((Join-Path $root "tests\$test.cs"))
 if($test -eq 'NotebookChecks'){
  $inputs+=@(('/r:'+(Join-Path $framework 'System.Management.dll')),('/r:'+(Join-Path $framework 'System.Web.Extensions.dll')),('/resource:'+(Join-Path $root 'catalog\notebooks.json')+',NotebookCatalog'),(Join-Path $root 'src\NotebookGate.cs'))
 }
 if($test -eq 'HostImportChecks'){$inputs+=Join-Path $root 'src\HostImports.cs'}
 & $compiler /nologo /target:exe /platform:x64 ('/out:'+$exe) ('/r:'+$app) @refs @inputs
 if($LASTEXITCODE -ne 0){throw "$test compile failed."}
 if($test -eq 'NativePolicyChecks'){$matrix=Join-Path $root 'tests\FactoryModes.txt'
 if((Get-FileHash -LiteralPath $matrix).Hash -ne 'DDF7855797977473C14121C743FDF1446C24BEEDA40EDFF2DC9E0E2862CDD38A'){throw 'Unreviewed mode matrix.'}
 $text=& $exe $matrix}else{$text=& $exe}
 if($LASTEXITCODE -ne 0){throw "$test failed."}
 $result=$text|ConvertFrom-Json
 if(!$result.passed){throw "$test did not report success."}
 $text|Set-Content -LiteralPath (Join-Path $root "build\$test.json") -Encoding UTF8
 if($test -eq 'NativePolicyChecks'){Write-Host "$test passed ($($result.groupCases.Count) policy cases, $($result.additionalChecks) boundaries)."}else{Write-Host "$test passed ($($result.checks) checks)."}
}
