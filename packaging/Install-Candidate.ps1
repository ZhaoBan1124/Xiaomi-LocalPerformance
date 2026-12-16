[CmdletBinding()]
param(
 [string]$InstallRoot,[switch]$NoShortcut,[switch]$NoStartup,[switch]$UpgradeOnly,
 [switch]$Restart,[switch]$Remember,[ValidatePattern('^[0-9A-F]{64}$')][string]$ExpectedPlan,
 [ValidateSet('ask','none','v1','candidate')][string]$ImportSettings='ask',
 [string]$CheckOnly
)
$ErrorActionPreference='Stop'
if([Console]::IsOutputRedirected){[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)}
. (Join-Path $PSScriptRoot 'Ownership.ps1')
. (Join-Path $PSScriptRoot 'Upgrade.ps1')
function Assert-Notebook {
 # Only the application packaged with this exact build evaluates the machine.
 # No model strings, test providers or overrides are accepted by the installer.
 $exe=Join-Path $PSScriptRoot 'LocalPerformance.exe'
 Assert-PlainPath $exe
 $row=@(Read-Catalog $PSScriptRoot|Where-Object {$_.path -ceq 'LocalPerformance.exe'})
 if($row.Count -ne 1 -or (Get-OwnedHash $exe) -cne $row[0].sha256){throw 'Application identity mismatch.'}
 $child=Start-Process -FilePath $exe -WorkingDirectory $PSScriptRoot -ArgumentList '--check-notebook' -PassThru -WindowStyle Hidden -Wait
 if($child.ExitCode -ne 0){throw '当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。'}
}
function Assert-Browser {
 $app=Join-Path $PSScriptRoot 'LocalPerformance.exe'
 $probe=Start-Process -FilePath $app -WorkingDirectory $PSScriptRoot -ArgumentList '--check-webview' -PassThru -WindowStyle Hidden -Wait
 if($probe.ExitCode -eq 0){return}
 if($probe.ExitCode -ne 51){throw '无法检查 WebView2。'}
 $boot=Join-Path $PSScriptRoot 'WebView2Bootstrapper.exe'
 Assert-PlainPath $boot
 if(![IO.File]::Exists($boot) -or (Get-OwnedHash $boot) -cne 'AA0D34BC63AE42C4F6164C2EE6ECFDF573004A2D073234EF23394A8D8ADA2577'){throw '请安装 Microsoft Edge WebView2 运行时，或使用完整安装程序。'}
 $sig=Get-AuthenticodeSignature -FilePath $boot
 if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.GetNameInfo([Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false) -cne 'Microsoft Corporation'){throw 'WebView2 安装程序签名未通过验证。'}
 if(([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw '请用普通用户权限重新运行，以安装 WebView2。'}
 $helper=Start-Process -FilePath $boot -WorkingDirectory $PSScriptRoot -ArgumentList @('/silent','/install') -PassThru -WindowStyle Hidden -Wait
 $probe=Start-Process -FilePath $app -WorkingDirectory $PSScriptRoot -ArgumentList '--check-webview' -PassThru -WindowStyle Hidden -Wait
 if($probe.ExitCode -ne 0){throw '未能安装 WebView2，请连接网络或先安装微软离线运行时。'}
}
function Get-SetupSnapshot([string]$Text){
 $sha=[Security.Cryptography.SHA256]::Create()
 try{[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text))).Replace('-','')}finally{$sha.Dispose()}
}
$lock=$null
try{
 Assert-Notebook
 $lock=Enter-DemoMaintenance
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
 $plan['planHash']=Get-SetupSnapshot (@($target,$oldHash,$action,$plan.running,$v1,$candidate,$digest) -join '|')
 if($ExpectedPlan -and $ExpectedPlan -cne $plan.planHash){throw '安装状态已改变，请重新打开安装器确认。'}
 if($CheckOnly){Write-CheckResult $CheckOnly $plan;Write-Output 'V2_DEMO_RESULT=CHECK';return}
 if($UpgradeOnly -and !$existing){throw 'No owned V2 installation at the selected location. No installation was made.'}
 if($existing -and $ImportSettings -in @('v1','candidate')){throw 'Import is available only on first V2 installation. Existing settings are preserved.'}
 Write-Output 'V2_PROGRESS=59'
 $manifest=@(Read-Catalog $PSScriptRoot -CheckBytes)
 Write-Output 'V2_PROGRESS=65'
 Write-Output ('V2_DEMO_PATH='+(Join-Path $target 'LocalPerformance.exe'))
 if($action -eq 'current'){Assert-Browser;Write-Output 'V2_DEMO_RESULT=CURRENT';return}
 $run=Get-RunValue
 $expected=Get-StartupCommand $target
 $createRun=!$existing -and !$NoStartup -and $target -eq $defaultRoot
 if($createRun -and $run -and $run -ne $expected){throw 'Another copy owns the demo startup value.'}
 $shortcutPath=$null;$link=$null;$createLink=$false
 if((!$existing -and !$NoShortcut) -or ($existing -and $old.desktopShortcut)){
  if(!$desktop){throw 'Desktop unavailable. Use /noshortcut for a new installation.'}
  $shortcutPath=if($old){$old.desktopShortcut}else{Join-Path $desktop $shortcutName}
  Assert-PlainPath $shortcutPath
  $ws=New-Object -ComObject WScript.Shell
  $link=$ws.CreateShortcut($shortcutPath)
  if(Test-Path -LiteralPath $shortcutPath){
   if(!$old -or !$old.desktopShortcut -or $old.shortcutHash -ne (Get-OwnedHash $shortcutPath) -or $link.TargetPath -ne (Join-Path $target 'LocalPerformance.exe')){throw 'Unowned or edited shortcut. No changes made.'}
  }elseif($existing){$shortcutPath=$null}else{$createLink=$true}
 }
 $register=(!$InstallRoot -or $Remember -or [bool]$old.locationHash)
 $locationHash=$null;$createLocation=$false
 if($register){
  $saved=Get-DemoLocation
  if($saved -and $saved -ne $target){throw 'Another V2 copy owns the recorded location. No change made.'}
  if($saved){$locationHash=Get-OwnedHash $locationFile}else{$createLocation=$true}
  if($old.locationHash -and $saved -and $locationHash -ne $old.locationHash){throw 'Install location record changed.'}
 }
 $preferences=@()
 if($ImportSettings -in @('v1','candidate')){$preferences=@(Get-PreferencePlan $ImportSettings)}
 if($instance -and !$Restart){throw 'Exit V2 or explicitly allow a graceful restart with /restart.'}
 Assert-Browser
 Write-Output 'V2_PROGRESS=70'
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
  Write-Output 'V2_PROGRESS=78'
  $null=Read-Catalog $stage -CheckBytes
  $report=Join-Path $stage 'dependency-report.json'
  Test-Launch $stage $report
  $stagedInfo=Get-Content -LiteralPath $report -Raw -Encoding UTF8|ConvertFrom-Json
  if($stagedInfo.notebook.eligible -isnot [bool] -or !$stagedInfo.notebook.eligible -or
     $stagedInfo.notebook.nativeWritesPermitted -isnot [bool] -or $stagedInfo.notebook.nativeWritesPermitted -or
     $stagedInfo.webView2Detected -isnot [bool] -or !$stagedInfo.webView2Detected){throw '设备身份或运行依赖复核未通过。'}
  Write-Output 'V2_PROGRESS=87'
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
    if(!$instance.WaitForExit(15000)){throw 'The selected V2 application did not exit. No process was killed.'}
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
  Write-Output 'V2_PROGRESS=94'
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
 }catch{
 Write-Output ('V2_DEMO_ERROR='+($_.Exception.Message -split '[\r\n]')[0])
 throw
}finally{
 if($lock){$lock.ReleaseMutex();$lock.Dispose()}
}
