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
Confirm-Source ($public -ceq 'V2.0.1.0' -and $meta.ProductVersion -ceq $public) 'public name and application resource'
Confirm-Source ($meta.FileVersion -ceq '2.0.6.0' -and [version]$meta.FileVersion -gt [version]'2.0.5.0') 'internal update ordering'
Confirm-Source ($meta.ProductName -ceq 'Xiaomi-LocalPerformance') 'stable product identity'
$dir=Join-Path $project ('artifacts\source-check-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($dir)|Out-Null
$report=Join-Path $dir 'preflight.json'
$p=Start-Process -FilePath $app -WorkingDirectory $root -ArgumentList @('--dependency-report',('"'+$report+'"')) -PassThru -WindowStyle Hidden
if(!$p.WaitForExit(30000)){throw 'Source preflight timed out.'}
Confirm-Source ($p.ExitCode -eq 0 -and [IO.File]::Exists($report)) 'no local OEM required at startup'
$r=Get-Content -Raw -Encoding UTF8 -LiteralPath $report|ConvertFrom-Json
Confirm-Source ($r.candidateVersion -ceq 'V2_Demo' -and $r.releaseVersion -ceq $public -and $r.channel -ceq 'Stable' -and $r.buildVersion -ceq $meta.FileVersion) 'runtime identity matches the actual file'
Confirm-Source ($r.packageIntegrity -eq 'verified' -and !$r.failures.Count -and !$r.checkedLocal -and $r.includedVendorFiles -eq 0 -and $r.matchedFiles -eq 0) 'no vendor runtime is resolved from elsewhere'
foreach($item in 'deploymentValidated','readyForNativeFunctions','nativeModulesStarted','existingVendorServicesReused','originalInstallationFallback','modelsLoadedByCandidate','hardwareChangedByCandidate'){
 Confirm-Source ($r.$item -is [bool] -and !$r.$item) ("inactive "+$item)
}
Confirm-Source (!$r.standaloneHardware -and !$r.localEnvironmentVerified -and !$r.publisherChecks) 'no hardware or local verification implied'
Confirm-Source (!(Test-Path -LiteralPath (Join-Path $root 'runtime'))) 'no runtime staged by the diagnostic'
[ordered]@{passed=$true;scope='Source-only EXE preflight without a runtime directory. No hardware or service operation.';releaseVersion=$public;buildVersion=$meta.FileVersion;applicationSha256=(Get-FileHash $app).Hash;checks=$checks.Count;assertions=$checks}|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $root 'SourceRelease.json') -Encoding UTF8
Write-Host "Source build checks passed ($($checks.Count) checks)."
