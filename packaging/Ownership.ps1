$owner='Xiaomi-LocalPerformance-Standalone-V2_Demo'
$demoBuild=[version]'2.0.6.0'
$demoRelease='V2.0.1.0'
$demoChannel='Stable'
$demoDisplay=$demoRelease
# The V2 identity and location hint are shared with the earlier test builds.
function Get-ReleaseChannel([version]$Version){
 if($Version -ge [version]'2.0.6.0'){return 'Stable'}
 return 'Demo'
}
function Test-ProductIdentity($Info){
 if($Info.FileVersion -notmatch '^\d+\.\d+\.\d+\.\d+$'){return $false}
 if((Get-ReleaseChannel $Info.FileVersion) -eq 'Stable'){return $Info.ProductName -ceq 'Xiaomi-LocalPerformance'}
 return $Info.ProductName -ceq 'Xiaomi-LocalPerformance V2_Demo'
}
function Read-DemoRelease([string]$Folder){
 $label=(Get-Content -LiteralPath (Get-ChildPath $Folder 'version.txt') -Encoding UTF8 -Raw).Trim()
 $metadata=[Diagnostics.FileVersionInfo]::GetVersionInfo((Get-ChildPath $Folder 'LocalPerformance.exe'))
 if(!(Test-ProductIdentity $metadata)){throw 'Unknown application identity.'}
 if((Get-ReleaseChannel $metadata.FileVersion) -eq 'Stable'){
  if($label -cnotmatch '^V2\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.0$' -or $metadata.ProductVersion -cne $label){throw 'Inconsistent stable release.'}
 }elseif($label -cnotmatch '^V2\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.[1-9][0-9]*$' -or $metadata.ProductVersion -cne "$label Demo"){
  throw 'Public release name and application product version do not agree.'
 }
 return $label
}
$profileRoot=Join-Path $env:LOCALAPPDATA 'LocalPerformance-V2_Demo'
$locationFile=Join-Path $profileRoot 'install-location.json'
$runName='LocalPerformance-V2_Demo'
$runKey='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$defaultRoot=Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance'
$legacyRoot=Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance-V2_Demo'
$shortcutName='Xiaomi-LocalPerformance.lnk'
$legacyShortcut='Xiaomi-LocalPerformance-V2_Demo.lnk'
$desktop=[Environment]::GetFolderPath('Desktop')
function Get-OwnedHash([string]$File){
 $hash=[Security.Cryptography.SHA256]::Create();$stream=[IO.File]::OpenRead($File)
 try{[BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose();$hash.Dispose()}
}
function Assert-PlainPath([string]$File){
 for($p=[IO.DirectoryInfo]::new($File);$p;$p=$p.Parent){
  try{$attr=[IO.File]::GetAttributes($p.FullName)}
  catch [IO.FileNotFoundException]{continue}
  catch [IO.DirectoryNotFoundException]{continue}
  if($attr -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected path refused.'}
 }
}
function Get-SafeTarget([string]$InstallRoot){
 if($InstallRoot -notmatch '^[a-zA-Z]:[\\/]' -or $InstallRoot.Substring(2).Contains(':') -or $InstallRoot -match '[*?"<>|]|[. ]([\\/]|$)'){throw 'Use a plain absolute local path.'}
 $path=[IO.Path]::GetFullPath($InstallRoot).TrimEnd('\')
 if($path -eq [IO.Path]::GetPathRoot($path+'\').TrimEnd('\')){throw 'Drive root refused.'}
 Assert-PlainPath $path
 $protected=@($env:SystemRoot,$env:ProgramFiles,[Environment]::GetFolderPath('ProgramFilesX86'),(Join-Path $env:LOCALAPPDATA 'Programs\LocalPerformance'),(Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance-Candidate'),(Join-Path $env:LOCALAPPDATA 'LocalPerformance'),(Join-Path $env:LOCALAPPDATA 'LocalPerformance-Candidate'),(Join-Path $env:LOCALAPPDATA $runName))
 foreach($entry in $protected){if($entry -and ($path+'\').StartsWith($entry.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Protected application, vendor or system location.'}}
 for($p=[IO.DirectoryInfo]::new($path).Parent;$p;$p=$p.Parent){
  if([IO.File]::Exists([IO.Path]::Combine($p.FullName,'.candidate-install.json')) -or [IO.Directory]::Exists([IO.Path]::Combine($p.FullName,'.git'))){throw 'Do not nest installations in a candidate or a source checkout.'}
 }
 return $path
}
function Get-ChildPath([string]$Parent,[string]$Rel){
 if(!$Rel -or $Rel -notmatch '^[a-zA-Z0-9._/-]+$' -or $Rel -match '(^|/)\.|\.(/|$)|//|^/|/$'){throw 'Invalid relative file name.'}
 $path=[IO.Path]::GetFullPath([IO.Path]::Combine($Parent,$Rel.Replace('/','\')))
 if(!$path.StartsWith($Parent+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'File outside installation.'}
 Assert-PlainPath $path
 return $path
}
function Assert-Closed([string]$Folder){
 foreach($process in @(Get-Process -Name LocalPerformance -ErrorAction SilentlyContinue)){
  if($process.Path -eq (Join-Path $Folder 'LocalPerformance.exe')){throw 'Exit V2 from the tray before maintenance.'}
 }
}
function Read-Catalog([string]$Folder,[switch]$CheckBytes){
 $file=Get-ChildPath $Folder 'SHA256.json'
 $rows=Get-Content -LiteralPath $file -Raw -Encoding UTF8|ConvertFrom-Json
 if($rows -isnot [array] -or !$rows.Count){throw 'Missing payload inventory.'}
 $names=@{}
 foreach($row in $rows){
  $path=Get-ChildPath $Folder $row.path
  if($names.ContainsKey($row.path) -or $row.path -in @('SHA256.json','dependency-report.json') -or $row.sha256 -notmatch '^[a-f0-9]{64}$'){throw 'Invalid or duplicate inventory row.'}
  $names[$row.path]=$row.sha256
  if($CheckBytes -and (!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-OwnedHash $path) -ne $row.sha256)){throw "Payload mismatch $($row.path)"}
 }
 $required=@('LocalPerformance.exe','Ownership.ps1','Rollback-Candidate.ps1','Uninstall-Candidate.ps1')
 if($names.ContainsKey('catalog/local-components.json')){
  if(@($names.Keys|Where-Object {$_ -match '^runtime/'}).Count){throw 'Unexpected runtime in public package.'}
  $required+=@('version.txt','Upgrade.ps1','NativeBridge.dll','catalog/notebooks.json','ui/index.html','ui/app.js','ui/app.css','WebView2Loader.dll')
 }else{$required+=@('runtime/vendor-manifest.json','runtime/deployment-plan.json')}
 foreach($name in $required){
  if(!$names.ContainsKey($name)){throw "Missing required file $name"}
 }
 return $rows
}
function Read-Owned([string]$Folder,[string]$Target,[switch]$CheckBytes){
 Assert-PlainPath $Folder
 $file=Join-Path $Folder '.candidate-install.json';Assert-PlainPath $file
 $record=Get-Content -LiteralPath $file -Raw -Encoding UTF8|ConvertFrom-Json
 if($record.owner -cne $owner -or $record.root -ne $Target -or $record.schema -notin @(2,3) -or $record.version -cne 'V2_Demo' -or $record.servicesCreated.Count -or $record.driversInstalled.Count -or $record.backendReady -ne $false){throw 'Ownership mismatch.'}
 if($record.catalogHash -ne (Get-OwnedHash (Get-ChildPath $Folder 'SHA256.json')) -or $record.reportHash -notmatch '^[a-f0-9]{64}$'){throw 'Installation inventory changed.'}
 $listed=@(Read-Catalog $Folder -CheckBytes:$CheckBytes)
 if($record.files -isnot [array] -or $listed.Count -ne $record.files.Count){throw 'Invalid receipt count.'}
 for($i=0;$i -lt $listed.Count;$i++){
  if($listed[$i].path -cne $record.files[$i].path -or $listed[$i].sha256 -ne $record.files[$i].sha256){throw 'Receipt does not match payload inventory.'}
 }
 if($record.desktopShortcut -and (!$desktop -or $record.desktopShortcut -notin @((Join-Path $desktop $shortcutName),(Join-Path $desktop $legacyShortcut)))){throw 'Unexpected shortcut.'}
 if($CheckBytes){
  $preflight=Get-ChildPath $Folder 'dependency-report.json'
  if(!(Test-Path -LiteralPath $preflight -PathType Leaf) -or (Get-OwnedHash $preflight) -ne $record.reportHash){throw 'Original dependency report changed. Save manual reports outside the install folder.'}
  $info=[Diagnostics.FileVersionInfo]::GetVersionInfo((Get-ChildPath $Folder 'LocalPerformance.exe'))
  if(!(Test-ProductIdentity $info)){throw 'Not a recognized V2 application.'}
  $version=[version]$info.FileVersion
  if($record.schema -eq 2){
   if($version -ne [version]'2.0.0.0' -or $record.buildVersion){throw 'Unexpected legacy V2 receipt.'}
  }elseif($record.buildVersion -cne $version.ToString() -or $version -lt [version]'2.0.1.0' -or $record.channel -cne 'V2_Demo'){
   throw 'Application and receipt versions do not agree.'
  }
  if($version -ge [version]'2.0.2.0'){
   if($record.releaseVersion -cne (Read-DemoRelease $Folder) -or $record.releaseChannel -cne (Get-ReleaseChannel $version)){
    throw 'Public release name and installation receipt do not agree.'
   }
  }
 }
 return $record
}
function Get-StartupCommand([string]$Folder){return '"'+(Join-Path $Folder 'LocalPerformance.exe')+'" --background'}
function Get-RunValue(){return [string](Get-ItemProperty -LiteralPath $runKey -Name $runName -ErrorAction SilentlyContinue).$runName}
function New-RunValue([string]$Value){
 if(!(Test-Path -LiteralPath $runKey)){New-Item -Path $runKey -Force|Out-Null}
 New-ItemProperty -LiteralPath $runKey -Name $runName -PropertyType String -Value $Value|Out-Null
}
function Clear-RunValue(){Remove-ItemProperty -LiteralPath $runKey -Name $runName}
function Test-Launch([string]$Folder,[string]$Report){
 $proc=Start-Process -FilePath (Join-Path $Folder 'LocalPerformance.exe') -WorkingDirectory $Folder -ArgumentList @('--dependency-report',('"'+$Report+'"')) -WindowStyle Hidden -Wait -PassThru
 if($proc.ExitCode -ne 0){throw 'Preflight failed. Candidate was not activated.'}
 $r=Get-Content -LiteralPath $Report -Raw -Encoding UTF8|ConvertFrom-Json
 if($r.packageIntegrity -ne 'verified' -or $r.candidateVersion -ne 'V2_Demo'){throw 'Incomplete preflight.'}
 foreach($name in 'deploymentValidated','readyForNativeFunctions','existingVendorServicesReused','originalInstallationFallback','nativeModulesStarted','modelsLoadedByCandidate','hardwareChangedByCandidate'){
  if($r.$name -isnot [bool] -or $r.$name){throw "Unexpected preflight result $name"}
 }
 $version=[Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $Folder 'LocalPerformance.exe')).FileVersion
 if($version -ne '2.0.0.0' -and $r.buildVersion -cne $version){throw 'Preflight build version does not match.'}
 if([version]$version -ge [version]'2.0.2.0' -and ($r.releaseVersion -cne (Read-DemoRelease $Folder) -or $r.channel -cne (Get-ReleaseChannel $version))){throw 'Preflight release label mismatch.'}
 if((Get-ReleaseChannel $version) -eq 'Stable'){
  if($r.offlineInspection -cne 'passed' -or $r.webView2Detected -isnot [bool] -or !$r.webView2Detected -or
     $r.checkedLocal -isnot [bool] -or $r.checkedLocal -or $r.includedVendorFiles -ne 0 -or
     $r.servicesInstalled -ne 0 -or $r.driversInstalled -ne 0 -or $r.matchedFiles -ne 0 -or $r.publisherChecks -ne 0 -or
     ![IO.File]::Exists((Join-Path $Folder 'catalog\local-components.json')) -or [IO.Directory]::Exists((Join-Path $Folder 'runtime'))){
   throw 'Stable preflight failed. Check the WebView2 installation and application inventory.'
  }
  return
 }
 if($r.expectedFiles -lt 1 -or $r.matchedFiles -ne $r.expectedFiles -or $r.localImportEdges -le 0){throw 'Incomplete legacy preflight.'}
 if([version]$version -in @([version]'2.0.3.0',[version]'2.0.4.0',[version]'2.0.5.0')){
  if($r.matchedFiles -ne 145 -or $r.localImportEdges -ne 451 -or $r.deployment.nativeWritesPermitted -ne $false -or $r.deployment.machineStateChanged -ne $false -or
     $r.deployment.services.Count -ne 2 -or $r.deployment.drivers.Count -ne 4 -or
     @($r.deployment.services+$r.deployment.drivers|Where-Object {$_.installation -ne 'not-authorized'}).Count -or
     $r.deployment.registry.Count -ne 4 -or $r.systemImports.checkedEdges -ne 479 -or $r.systemImports.apiSetEdges -ne 440){
    throw 'This build must provide its complete offline inventory and keep native deployment locked.'
  }
 }
 if([version]$version -in @([version]'2.0.4.0',[version]'2.0.5.0')){
  $inventory=$r.deployment.serviceInventory
  if(!$inventory -or @($inventory.appIdViews).Count -ne 8 -or @($inventory.serviceStates).Count -ne 2 -or @($inventory.endpoints).Count -ne 2){
   throw 'Incomplete local service, AppID or endpoint inventory.'
  }
  foreach($flag in 'activationAllowed','machineChanges','protocolVerified'){
   if($inventory.$flag -isnot [bool] -or $inventory.$flag){throw 'Unexpected diagnostic permission.'}
  }
  foreach($row in $inventory.serviceStates){
   if($row.candidateMayReuse -isnot [bool] -or $row.candidateMayReuse -or $row.ownerVerified -isnot [bool] -or $row.ownerVerified){
    throw 'Setup cannot attach to existing services.'
   }
  }
  foreach($item in $inventory.endpoints){
   if($item.opened -isnot [bool] -or $item.opened -or $item.ownerVerified -isnot [bool] -or $item.ownerVerified){
    throw 'The installation inventory may only enumerate endpoint names.'
   }
  }
 }
 if(!$r.webView2Detected){throw 'Microsoft Edge WebView2 Runtime was not detected. Install the runtime before retrying.'}
}
