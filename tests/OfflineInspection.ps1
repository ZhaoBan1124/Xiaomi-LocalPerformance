[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Setup,[Parameter(Mandatory=$true)][string]$Scratch,[Parameter(Mandatory=$true)][string]$Evidence)
$ErrorActionPreference='Stop'
if((Test-Path $Scratch) -or ![IO.Path]::IsPathRooted($Scratch)){throw 'Pass a new isolated test root.'}
$meta=(Get-Item -LiteralPath $Setup).VersionInfo
if($meta.FileVersion -ne '2.0.5.0' -or $meta.ProductVersion -ne 'V2.0.0.4 Demo'){throw 'Unexpected setup image'}
$root=[IO.Directory]::CreateDirectory($Scratch).FullName
$null=[IO.Directory]::CreateDirectory($Evidence)
$temp=[IO.Directory]::CreateDirectory("$root\T").FullName
$profile=[IO.Directory]::CreateDirectory("$root\L").FullName
$real=@($env:TEMP,$env:TMP,$env:LOCALAPPDATA)
$checks=[Collections.Generic.List[string]]::new()
$trials=[Collections.Generic.List[object]]::new()
function Assert-Review([bool]$condition,[string]$name){
 if(!$condition){throw "FAILED $name"}
 $checks.Add($name)
}
function Get-MachineState {
 $known=@('MiDeviceService','MiService','MiScenarioRecognition','MiAIBrightness','SvrCModule')
 $dirs=@($known|Where-Object {Test-Path -LiteralPath (Join-Path $env:ProgramData "MI\$_")})
 $registered=@('MiDeviceService','MiService','MiServiceDaemon','XiaomiBusEnumerator','XiaomiEcIo','xiaomisysmon','VirtualControlHID'|Where-Object {Test-Path -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$_"})
 $run=(Get-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').GetValue('LocalPerformance-V2_Demo','')
 $desk=Test-Path -LiteralPath (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Xiaomi-LocalPerformance-V2_Demo.lnk')
 return @(($dirs -join ','),($registered -join ','),$run,$desk) -join '|'
}
function Invoke-OfflineTrial([string]$Kind,[string[]]$Options){
 $timer=[Diagnostics.Stopwatch]::StartNew()
 $p=Start-Process -FilePath $Setup -WorkingDirectory $root -ArgumentList (@('/quiet')+$Options) -WindowStyle Hidden -PassThru
 $count=0;$maxBytes=0;$vendorSeen=$false;$appSeen=$false
 while(!$p.WaitForExit(80)){
  if($timer.Elapsed.TotalSeconds -gt 240){throw 'Setup did not exit'}
  $dirs=@(Get-ChildItem -LiteralPath $temp -Directory -Filter 'Xiaomi-LP-V2_Demo-*' -ErrorAction SilentlyContinue)
  foreach($d in $dirs){
   if($d.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected temporary redirection'}
   if([IO.File]::Exists($d.FullName+'\LocalPerformance.exe')){$appSeen=$true}
   if([IO.Directory]::Exists($d.FullName+'\runtime\vendor')){$vendorSeen=$true}
   if($Kind -eq 'metadata'){
    $f=@(Get-ChildItem -LiteralPath $d.FullName -File -ErrorAction SilentlyContinue)
    if($f.Count -gt $count){$count=$f.Count}
    if($f.Count -gt 0){$maxBytes=[Math]::Max([int64]$maxBytes,[int64]($f|Measure-Object Length -Sum).Sum)}
   }
  }
 }
 $trials.Add([ordered]@{case=$Kind;exit=$p.ExitCode;ms=$timer.ElapsedMilliseconds;observedManagedApp=$appSeen;observedVendorDirectory=$vendorSeen;maxTopLevelMetadataFiles=$count;observedMetadataBytes=$maxBytes})
 return $p.ExitCode
}
$before=Get-MachineState
try{
 $env:TEMP=$temp;$env:TMP=$temp;$env:LOCALAPPDATA=$profile
 $report=Join-Path $root 'offline report.json'
 $r=Invoke-OfflineTrial 'offline' @('/inspect',('"'+$report+'"'))
 Assert-Review ($r -eq 0 -and (Test-Path -LiteralPath $report)) 'offline review created a fresh local report'
 $doc=Get-Content -LiteralPath $report -Raw -Encoding utf8|ConvertFrom-Json
 Assert-Review ($doc.releaseVersion -ceq 'V2.0.0.4' -and $doc.buildVersion -ceq '2.0.5.0') 'report matches this setup'
 Assert-Review ($doc.packageIntegrity -ceq 'verified' -and $doc.offlineInspection -ceq 'passed' -and $doc.matchedFiles -eq 145 -and $doc.localImportEdges -eq 451) 'vendor bytes and internal edge layout'
 Assert-Review ($doc.resourceInspection.mapping -eq 'data-file-only' -and $doc.resourceInspection.id -eq 109 -and $doc.resourceInspection.length -eq 241884 -and $doc.resourceInspection.sha256 -eq '41395BD0EABB97E94D2C51CA0419F59E1F6D38B5BFA0677D402261C335B84E23') 'Duilib ZIPRES mapped as data only'
 Assert-Review ($doc.executableVendorImagesObserved -eq $false -and !$doc.nativeModulesStarted -and !$doc.deploymentValidated -and !$doc.existingVendorServicesReused -and !$doc.readyForNativeFunctions) 'no executable OEM mapping or activation'
 Assert-Review ($doc.deployment.registry.Count -eq 4 -and $doc.deployment.services.Count -eq 2 -and $doc.deployment.drivers.Count -eq 4 -and $doc.deployment.pipeNames.Count -eq 2 -and !$doc.deployment.pipeOwnersVerified) 'registration views, services, driver and pipe names separated'
 Assert-Review (!$doc.deployment.nativeWritesPermitted -and !$doc.deployment.machineStateChanged -and @($doc.deployment.services+$doc.deployment.drivers|Where-Object {$_.installation -ne 'not-authorized'}).Count -eq 0) 'no native installation authorization'
 Assert-Review ($doc.deployment.groups.scheduling.files -contains 'vendor/service/MiDeviceService/ScenariRecognition.bin' -and $doc.deployment.groups.brightness.files -contains 'vendor/service/MiDeviceService/bright3.xml' -and $doc.deployment.groups.serviceHost.files -contains 'vendor/service/SSO_dat.dll') 'selected feature chains include both models and stock service dependency'
 Assert-Review ($doc.systemImports.apiSetEdges -eq 440 -and $doc.systemImports.apiSets.PSObject.Properties.Name.Count -eq 17 -and $doc.systemImports.checkedEdges -eq 479) 'system files and API sets reported independently'
 $pin=(Get-FileHash -LiteralPath $report).Hash
 Assert-Review ((Invoke-OfflineTrial 'existing-report' @('/inspect',('"'+$report+'"'))) -ne 0 -and (Get-FileHash -LiteralPath $report).Hash -ceq $pin) 'existing report not overwritten'
 $alt=Join-Path $root 'no.json'
 foreach($bad in '/upgrade','/restart','/remember','/importv1','/nostartup'){
  Assert-Review ((Invoke-OfflineTrial "reject-$bad" @('/inspect',('"'+$alt+'"'),$bad)) -ne 0 -and !(Test-Path $alt)) "incompatible option rejected $bad"
 }
 $info=Join-Path $root 'metadata.json'
 $m=Invoke-OfflineTrial 'metadata' @('/check',('"'+$info+'"'))
 $plan=Get-Content -LiteralPath $info -Encoding UTF8 -Raw|ConvertFrom-Json
 Assert-Review ($m -eq 0 -and !$plan.installed -and $plan.action -ceq 'install' -and !$plan.nativeActivationAllowed) 'metadata-only preflight does not install'
 $minimal=$trials[-1]
 Assert-Review (!$minimal.observedVendorDirectory -and $minimal.observedManagedApp -and $minimal.maxTopLevelMetadataFiles -eq 6 -and $minimal.observedMetadataBytes -lt 1MB) 'metadata-only preflight extracts six small files'
 Assert-Review (!(Test-Path -LiteralPath "$profile\LocalPerformance-V2_Demo") -and !(Test-Path -LiteralPath "$profile\Programs\Xiaomi-LocalPerformance-V2_Demo")) 'no user installation or preference tree'
 Assert-Review (@(Get-ChildItem -LiteralPath $temp -Directory -Filter 'Xiaomi-LP-V2_Demo-*').Count -eq 0) 'temporary payload directories retired'
 Assert-Review ((Get-MachineState) -ceq $before) 'no observed change to known machine roots, service names, Run entry or desktop shortcut'
 [IO.File]::Copy($report,(Join-Path $Evidence 'Offline-Review.json'),$false)
 $record=[ordered]@{utc=[datetime]::UtcNow.ToString('o');setupSha256=(Get-FileHash -LiteralPath $Setup).Hash;reportSha256=$pin;passed=$true;checks=$checks.ToArray();trials=$trials.ToArray();scope='Non-elevated, isolated per-user folders. Observations are point samples and do not certify absence of every file or registry access.'}
 $record|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$Evidence\Inspection-Tests.json" -Encoding utf8
 "Offline setup checks passed: $($checks.Count)"
}finally{$env:TEMP=$real[0];$env:TMP=$real[1];$env:LOCALAPPDATA=$real[2]}
