param([Parameter(Mandatory=$true)][string]$Runtime,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$inputs=Join-Path $root 'artifacts\contract-input'
[IO.Directory]::CreateDirectory($inputs)|Out-Null
python -B "$root\tools\ApiSet-Inputs.py" $Runtime $inputs
if($LASTEXITCODE){throw 'Unable to rebuild contract inventory'}
$finder=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs=& $finder -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath|Select-Object -First 1
$csc=Join-Path $vs 'MSBuild\Current\Bin\Roslyn\csc.exe'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if(Test-Path -LiteralPath $Output){throw 'Keep earlier verification'}
$results=@()
foreach($arch in 'x64','x86'){
 $exe=Join-Path $inputs "$arch.exe"
 & $csc /nologo /target:exe ("/platform:"+$arch) /deterministic /optimize+ ("/out:"+$exe) ("/r:"+$fx+"\System.Web.Extensions.dll") "$PSScriptRoot\ApiSetChecks.cs"
 if($LASTEXITCODE){throw 'Build failed'}
 $data=& $exe "$inputs\$arch.tsv"
 if(!$data){throw 'Unexpected input or process identity'}
 $report=$data|ConvertFrom-Json
 if($report.arch -ne $arch){throw 'Architecture mismatch'}
 $results+=$report
}
$ok=(@($results|Where-Object {!$_.passed}).Count -eq 0 -and ($results|Measure-Object imports -Sum).Sum -eq 2923)
[ordered]@{passed=$ok;capturedUtc=[datetime]::UtcNow.ToString('o');results=$results}|ConvertTo-Json -Depth 6 |Set-Content -LiteralPath $Output -Encoding UTF8
$results|Select-Object arch,passed,imports,unique,matched |Format-Table
if(!$ok){throw 'At least one contract is missing on this Windows host'}
