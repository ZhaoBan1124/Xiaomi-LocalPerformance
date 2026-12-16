# Exercise the built application without any Xiaomi files. Never start a device operation.
param()
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$root=Join-Path $project 'build'
$app=Join-Path $root 'LocalPerformance.exe'
$public=(Get-Content -LiteralPath (Join-Path $project 'version.txt') -Raw).Trim()
$checks=@()
function Confirm-Source([bool]$condition,[string]$label) {
 if(!$condition){throw $label}
 $script:checks+=$label
}
if(!(Test-Path -LiteralPath $app)){throw 'Run build.ps1 first.'}
if(Test-Path -LiteralPath (Join-Path $root 'runtime')){throw 'This test requires a source build with no runtime directory.'}
$meta=(Get-Item -LiteralPath $app).VersionInfo
Confirm-Source ($public -ceq 'V2.0.0.3' -and $meta.ProductVersion -ceq "$public Demo") 'public name and application resource'
Confirm-Source ($meta.FileVersion -ceq '2.0.4.0' -and [version]$meta.FileVersion -gt [version]'2.0.2.0') 'internal update ordering'
Confirm-Source ($meta.ProductName -ceq 'Xiaomi-LocalPerformance V2_Demo') 'stable product identity'
$dir=Join-Path $project ('artifacts\source-check-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir)|Out-Null
$report=Join-Path $dir 'preflight.json'
$p=Start-Process -FilePath $app -WorkingDirectory $root -ArgumentList @('--dependency-report',('"'+$report+'"')) -PassThru -WindowStyle Hidden
if(!$p.WaitForExit(30000)){throw 'Source preflight timed out.'}
Confirm-Source ($p.ExitCode -eq 2 -and [IO.File]::Exists($report)) 'missing runtime returns failure with a report'
$r=Get-Content -Raw -Encoding UTF8 -LiteralPath $report|ConvertFrom-Json
Confirm-Source ($r.candidateVersion -ceq 'V2_Demo' -and $r.releaseVersion -ceq $public -and $r.channel -ceq 'Demo' -and $r.buildVersion -ceq $meta.FileVersion) 'runtime identity matches the actual file'
Confirm-Source ($r.packageIntegrity -eq 'failed' -and $r.failures -contains 'Missing: runtime' -and $r.matchedFiles -eq 0) 'no vendor runtime is resolved from elsewhere'
foreach($item in 'deploymentValidated','readyForNativeFunctions','nativeModulesStarted','existingVendorServicesReused','originalInstallationFallback','modelsLoadedByCandidate','hardwareChangedByCandidate'){
 Confirm-Source ($r.$item -is [bool] -and !$r.$item) ("inactive "+$item)
}
Confirm-Source ($r.inference -ceq 'not-tested' -and $r.hardwareEffects -ceq 'not-tested' -and $r.networkRequirement -ceq 'unknown') 'unknown results remain explicit'
Confirm-Source (!(Test-Path -LiteralPath (Join-Path $root 'runtime'))) 'no runtime staged by the diagnostic'
[ordered]@{passed=$true;scope='Source-only EXE preflight without a runtime directory. No hardware or service operation.';releaseVersion=$public;buildVersion=$meta.FileVersion;applicationSha256=(Get-FileHash $app).Hash;checks=$checks.Count;assertions=$checks}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'SourceDemo.json') -Encoding UTF8
Write-Host "Source demo checks passed ($($checks.Count) checks)."
