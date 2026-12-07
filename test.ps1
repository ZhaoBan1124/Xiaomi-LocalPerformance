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
foreach($test in @('ShortcutPolicyChecks','NativePolicyChecks')){
 $exe=Join-Path $root "build\$test.exe"
 & $compiler /nologo /target:exe /platform:x64 ('/out:'+$exe) ('/r:'+$app) @refs (Join-Path $root "tests\$test.cs")
 if($LASTEXITCODE -ne 0){throw "$test compile failed."}
 if($test -eq 'NativePolicyChecks'){$text=& $exe TM2409 TM2411 TM2420 TM2421 TM2422 TM2423 TM2307 UnknownModel}else{$text=& $exe}
 if($LASTEXITCODE -ne 0){throw "$test failed."}
 $result=$text|ConvertFrom-Json
 if(!$result.passed){throw "$test did not report success."}
 $text|Set-Content -LiteralPath (Join-Path $root "build\$test.json") -Encoding UTF8
 if($test -eq 'NativePolicyChecks'){Write-Host "$test passed ($($result.groupCases.Count) policy cases, $($result.additionalChecks) boundaries)."}else{Write-Host "$test passed ($($result.checks) checks)."}
}
