[CmdletBinding()]
param(
 [string]$InstallRoot,[switch]$NoShortcut,[switch]$NoStartup,[switch]$UpgradeOnly,
 [switch]$Restart,[switch]$Interactive,[switch]$Remember,
 [ValidateSet('ask','none','v1','candidate')][string]$ImportSettings='ask',
 [string]$CheckOnly
)
$ErrorActionPreference='Stop'
if([Console]::IsOutputRedirected){[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)}
. (Join-Path $PSScriptRoot 'Ownership.ps1')
. (Join-Path $PSScriptRoot 'Upgrade.ps1')
$lock=Enter-DemoMaintenance
try{
 $target=Resolve-DemoTarget $InstallRoot
 if($target -match '\.(?:backup|failed|stage)-[0-9a-f]{32}(?:\\|$)'){throw 'Do not install into a recovery or staging directory.'}
 $parent=Split-Path $target -Parent
 $existing=Test-Path -LiteralPath $target
 $old=$null;$previous=$null;$oldHash=$null;$instance=$null
 $incoming=Get-DemoVersion $PSScriptRoot
 if($incoming -ne $demoBuild -or (Read-DemoRelease $PSScriptRoot) -cne $demoRelease){throw 'Setup and application build numbers differ.'}
 $digest=Get-OwnedHash (Join-Path $PSScriptRoot 'SHA256.json')
 $action='install'
 if($existing){
  $receipt=Join-Path $target '.candidate-install.json'
  if(![IO.File]::Exists($receipt)){throw 'Unowned directory. The V1 application and old candidates cannot be replaced.'}
  Assert-PlainPath $receipt
  $oldHash=Get-OwnedHash $receipt
  $old=Read-Owned $target $target -CheckBytes
  $previous=Get-DemoVersion $target
  if($previous -gt $incoming){throw 'Downgrade refused. Use the installed rollback script.'}
  $action='upgrade'
  if($previous -eq $incoming){
   if($old.catalogHash -ne $digest){throw 'Different contents for the same version. Use a newer signed-off build.'}
   $action='current'
  }
  $instance=Get-DemoProcess $target
 }
 $v1=[bool](Get-LegacyProfile 'v1')
 $candidate=[bool](Get-LegacyProfile 'candidate')
 $plan=[ordered]@{product='V2_Demo';releaseVersion=$demoRelease;channel=$demoChannel;build=$incoming.ToString();installed=$existing;installedRelease=if($old){$old.releaseVersion}else{$null};installedBuild=if($previous){$previous.ToString()}else{$null};action=$action;running=[bool]$instance
  location=if($target -eq $defaultRoot){'default'}else{'custom'};explicitTarget=[bool]$InstallRoot;legacyV111Present=$v1;candidatePresent=$candidate
  installReceiptChecked=[bool]$existing;nativeActivationAllowed=$false;wouldReplaceLegacy=$false
  scope='Default folder, managed location hint, owned Run command or shortcut, or explicit /dir. Does not search unrelated folders. No action taken in check mode.'}
 if($CheckOnly){Write-CheckResult $CheckOnly $plan;Write-Output 'V2_DEMO_RESULT=CHECK';return}
 if($UpgradeOnly -and !$existing){throw 'No owned V2_Demo installation at the selected location. No installation was made.'}
 if($existing -and $ImportSettings -in @('v1','candidate')){throw 'Import is available only on first V2 installation. Existing settings are preserved.'}
 $manifest=@(Read-Catalog $PSScriptRoot -CheckBytes)
 if($action -eq 'current'){Write-Output 'V2_DEMO_RESULT=CURRENT';return}
 $run=Get-RunValue
 $expected=Get-StartupCommand $target
 $createRun=!$existing -and !$NoStartup -and $target -eq $defaultRoot
 if($createRun -and $run -and $run -ne $expected){throw 'Another copy owns the demo startup value.'}
 $shortcutPath=$null;$link=$null;$createLink=$false
 if((!$existing -and !$NoShortcut) -or ($existing -and $old.desktopShortcut)){
  if(!$desktop){throw 'Desktop unavailable. Use /noshortcut for a new installation.'}
  $shortcutPath=Join-Path $desktop $shortcutName
  Assert-PlainPath $shortcutPath
  $ws=New-Object -ComObject WScript.Shell
  $link=$ws.CreateShortcut($shortcutPath)
  if(Test-Path -LiteralPath $shortcutPath){
   if(!$old -or !$old.desktopShortcut -or $old.shortcutHash -ne (Get-OwnedHash $shortcutPath) -or $link.TargetPath -ne (Join-Path $target 'LocalPerformance.exe')){throw 'Unowned or edited shortcut. No changes made.'}
  }elseif($existing){$shortcutPath=$null}else{$createLink=$true}
 }
 $register=(!$InstallRoot -or $Interactive -or $Remember -or [bool]$old.locationHash)
 $locationHash=$null;$createLocation=$false
 if($register){
  $saved=Get-DemoLocation
  if($saved -and $saved -ne $target){throw 'Another V2_Demo copy owns the recorded location. No change made.'}
  if($saved){$locationHash=Get-OwnedHash $locationFile}else{$createLocation=$true}
  if($old.locationHash -and $saved -and $locationHash -ne $old.locationHash){throw 'Install location record changed.'}
 }
 if($Interactive){
  $text=if($existing){"升级至 $demoDisplay  /  Upgrade"+[Environment]::NewLine+"内部构建 / Build  $previous  →  $incoming"+[Environment]::NewLine+"保留设置、启动选择和旧版备份。Keep preferences, startup choice and the previous version."}
    else{"安装 $demoDisplay  /  Install"+[Environment]::NewLine+"内部构建 / Build  $incoming"+[Environment]::NewLine+"旧版保持原样。Earlier applications stay installed."}
  if($createRun){$text+=[Environment]::NewLine+'添加 V2 后台登录项。Add V2 background startup.'}
  if($createLink){$text+=[Environment]::NewLine+'添加独立桌面快捷方式。Add a separate desktop shortcut.'}
  if($instance){$text+=[Environment]::NewLine+'将正常退出并重新打开此 V2。Close and reopen this V2 session.';$Restart=$true}
  $text+=[Environment]::NewLine+'原生性能、充电和 AI 暂不可用。Native controls and AI remain blocked.'+[Environment]::NewLine+[Environment]::NewLine+$target
  if((Confirm-DemoChange $text) -ne 'OK'){Write-Output 'V2_DEMO_RESULT=CANCEL';return}
  if(!$existing -and $ImportSettings -eq 'ask' -and ($v1 -or $candidate)){
   $origin=if($v1){'V1.1.1'}else{'1.2.0-candidate.1'}
   $answer=Confirm-DemoChange ("从 $origin 导入主题和 Insert 偏好？只补齐缺少的设置，保留原版和已有 V2 设置。"+[Environment]::NewLine+"Import missing theme and Insert preferences from $origin without changing the old app?") 'YesNoCancel'
   if($answer -eq 'Cancel'){Write-Output 'V2_DEMO_RESULT=CANCEL';return}
   if($answer -eq 'Yes'){$ImportSettings=if($v1){'v1'}else{'candidate'}}
  }
 }
 $preferences=@()
 if($ImportSettings -in @('v1','candidate')){$preferences=@(Get-PreferencePlan $ImportSettings)}
 if($instance -and !$Restart){throw 'Exit V2_Demo or explicitly allow a graceful restart with /restart.'}
 $resume=$null;$stopped=$false
 [IO.Directory]::CreateDirectory($parent)|Out-Null
 $stage=$target+'.stage-'+[Guid]::NewGuid().ToString('N')
 $backup=$null;$renamed=$false;$activated=$false;$madeRun=$false;$madeLink=$false;$createdProfileItems=@()
 try{
  [IO.Directory]::CreateDirectory($stage)|Out-Null
  foreach($file in $manifest){
   $dest=Get-ChildPath $stage $file.path
   [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))|Out-Null
   [IO.File]::Copy((Join-Path $PSScriptRoot $file.path),$dest)
  }
  [IO.File]::Copy((Join-Path $PSScriptRoot 'SHA256.json'),(Join-Path $stage 'SHA256.json'))
  if((Get-OwnedHash (Join-Path $stage 'SHA256.json')) -ne $digest){throw 'Stage inventory changed.'}
  $null=Read-Catalog $stage -CheckBytes
  $report=Join-Path $stage 'dependency-report.json'
  Test-Launch $stage $report
  if($existing){$backup=$target+'.backup-'+[Guid]::NewGuid().ToString('N')}
  $record=[ordered]@{
   schema=3;owner=$owner;channel='V2_Demo';version='V2_Demo';releaseVersion=$demoRelease;releaseChannel=$demoChannel;buildVersion=$incoming.ToString();root=$target;backup=$backup;createdUtc=[DateTime]::UtcNow.ToString('o')
   previousBuild=$plan.installedBuild;previousReceiptHash=$oldHash
   files=@($manifest|ForEach-Object {[ordered]@{path=[string]$_.path;sha256=[string]$_.sha256}})
   catalogHash=$digest;reportHash=(Get-OwnedHash $report)
   servicesCreated=@();driversInstalled=@();registryWrites=@();startupEnabled=($createRun -or $run -eq $expected);backendReady=$false
   settingsDirectory='%LOCALAPPDATA%\LocalPerformance-V2_Demo';startupValue=$runName;desktopShortcut=$shortcutPath;shortcutHash=$null
   importedPreferences=@();locationHash=$locationHash;locationCreated=$createLocation
  }
  if($shortcutPath -and !$createLink){$record.shortcutHash=Get-OwnedHash $shortcutPath}
  if($createRun -and !$run){$record.registryWrites=@("HKCU\Software\Microsoft\Windows\CurrentVersion\Run\$runName")}
  $record|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $stage '.candidate-install.json') -Encoding UTF8
  if($existing){
   if((Get-OwnedHash $receipt) -ne $oldHash){throw 'Existing installation changed while upgrading.'}
   if($instance -and !$instance.HasExited){
    $resume=Get-ResumePlan $instance $target
    $null=Invoke-LocalDemoMessage $instance 'quit'
    if(!$instance.WaitForExit(15000)){throw 'The selected demo did not exit. No process was killed.'}
    $stopped=$true
   }
   Assert-Closed $target
   $null=Read-Owned $target $target -CheckBytes
   if((Get-OwnedHash $receipt) -ne $oldHash){throw 'Old receipt changed during the update.'}
   [IO.Directory]::Move($target,$backup);$renamed=$true
  }
  [IO.Directory]::Move($stage,$target);$activated=$true
  if($createLink){
   if([IO.File]::Exists($shortcutPath)){throw 'Shortcut ownership changed.'}
   $link.TargetPath=Join-Path $target 'LocalPerformance.exe';$link.WorkingDirectory=$target;$link.IconLocation=(Join-Path $target 'App.ico')+',0'
   $link.Save();$record.shortcutHash=Get-OwnedHash $shortcutPath;$madeLink=$true
  }
  if($createRun -and !$run){
   if(Get-RunValue){throw 'Startup ownership changed.'}
   New-RunValue $expected
   $madeRun=$true
   if((Get-RunValue) -ne $expected){throw 'Run value did not persist.'}
  }
  foreach($pref in $preferences){
   $createdProfileItems+=Write-NewProfileItem $pref.name $pref.content
   $record.importedPreferences+=$pref.name
  }
  if($createLocation){
   $hint=[ordered]@{schema=1;owner=$owner;root=$target}|ConvertTo-Json -Compress
   $location=Write-NewProfileItem 'install-location.json' $hint
   $createdProfileItems+=$location
   $record.locationHash=$location.sha256
  }
  $recordFile=Join-Path $target '.candidate-install.json'
  $next=$recordFile+'.next-'+[Guid]::NewGuid().ToString('N')
  [IO.File]::WriteAllText($next,($record|ConvertTo-Json -Depth 8),[Text.UTF8Encoding]::new($true))
  [IO.File]::Replace($next,$recordFile,($next+'.old'))
  [IO.File]::Delete($next+'.old')
  $null=Read-Owned $target $target -CheckBytes
 }catch{
  $failure=$_
  try{
   if($activated){[IO.Directory]::Move($target,($target+'.failed-'+[Guid]::NewGuid().ToString('N')))}
   if($renamed){[IO.Directory]::Move($backup,$target)}
  }finally{
   foreach($item in $createdProfileItems){
    $created=Join-Path $profileRoot $item.name
    Assert-PlainPath $created
    if([IO.File]::Exists($created) -and (Get-OwnedHash $created) -eq $item.sha256){[IO.File]::Delete($created)}
   }
   if($madeRun -and (Get-RunValue) -eq $expected){Clear-RunValue}
   if($madeLink -and (Test-Path -LiteralPath $shortcutPath) -and (Get-OwnedHash $shortcutPath) -eq $record.shortcutHash){Remove-Item -LiteralPath $shortcutPath}
  }
  if($stopped -and [IO.File]::Exists($receipt) -and (Get-OwnedHash $receipt) -eq $oldHash){
   try{Restore-DemoSession $target $resume}catch{Write-Warning 'Previous version restored. Reopen it manually.'}
  }
  throw $failure
 }
 if($stopped){
  try{Restore-DemoSession $target $resume}catch{Write-Output 'V2_DEMO_RESULT=REOPEN';return}
 }
 Write-Output ('V2_DEMO_RESULT='+$action.ToUpperInvariant())
}finally{
 $lock.ReleaseMutex();$lock.Dispose()
}
