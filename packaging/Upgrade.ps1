# Stable V2_Demo product identity. Never infer ownership from an executable name alone.
function Enter-DemoMaintenance {
 $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
 $mutex=[Threading.Mutex]::new($false,('Local\Xiaomi.LocalPerformance.V2_Demo.Maintenance.'+$sid))
 try{$acquired=$mutex.WaitOne(0)}catch [Threading.AbandonedMutexException]{$acquired=$true}
 if(!$acquired){$mutex.Dispose();throw 'Another V2_Demo maintenance operation is in progress.'}
 return $mutex
}
function Get-DemoVersion([string]$Folder){
 $info=[Diagnostics.FileVersionInfo]::GetVersionInfo((Get-ChildPath $Folder 'LocalPerformance.exe'))
 if($info.ProductName -cne 'Xiaomi-LocalPerformance V2_Demo' -or $info.FileVersion -notmatch '^\d+\.\d+\.\d+\.\d+$'){throw 'Unexpected application product or version.'}
 return [version]$info.FileVersion
}
function Get-DemoLocation {
 Assert-PlainPath $locationFile
 if(![IO.File]::Exists($locationFile)){return $null}
 if((Get-Item -LiteralPath $locationFile).Length -gt 8192){throw 'Invalid V2_Demo location record.'}
 $hint=[IO.File]::ReadAllText($locationFile)|ConvertFrom-Json
 if($hint.owner -cne $owner -or $hint.schema -ne 1 -or $hint.root -isnot [string]){throw 'Unrecognized V2_Demo location record.'}
 return Get-SafeTarget $hint.root
}
function Resolve-DemoTarget([string]$ExplicitRoot){
 if($ExplicitRoot){return Get-SafeTarget $ExplicitRoot}
 $hints=@($defaultRoot)
 $saved=Get-DemoLocation
 if($saved){$hints+=$saved}
 $command=Get-RunValue
 if($command -match '^"([a-z]:\\[^"]+)\\LocalPerformance\.exe"\s+--background$'){$hints+=$Matches[1]}
 if($desktop){
  $short=Join-Path $desktop $shortcutName
  if([IO.File]::Exists($short)){
   Assert-PlainPath $short
   $p=(New-Object -ComObject WScript.Shell).CreateShortcut($short).TargetPath
   if($p -match '^([a-z]:\\.+)\\LocalPerformance\.exe$'){$hints+=$Matches[1]}
  }
 }
 $owned=@()
 foreach($hint in $hints|Sort-Object -Unique){
  $path=Get-SafeTarget $hint
  if([IO.File]::Exists((Join-Path $path '.candidate-install.json'))){
   $null=Read-Owned $path $path
   $owned+=$path
  }
 }
 if($owned.Count -gt 1){throw 'Multiple V2_Demo installations. Choose one using /dir and retry.'}
 if($owned.Count -eq 1){return $owned[0]}
 if($saved){throw 'A recorded V2_Demo installation is unavailable. Check its disk and path before reinstalling.'}
 return Get-SafeTarget $defaultRoot
}
function Get-LegacyProfile([string]$Label){
 if($Label -eq 'v1'){
  $base=Join-Path $env:LOCALAPPDATA 'Programs\LocalPerformance'
  $data=Join-Path $env:LOCALAPPDATA 'LocalPerformance'
  $expected='1.1.1.0'
 }elseif($Label -eq 'candidate'){
  $base=Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance-Candidate'
  $data=Join-Path $env:LOCALAPPDATA 'LocalPerformance-Candidate'
  $expected='1.2.0.0'
 }else{throw 'Unknown legacy preference source.'}
 $binary=Join-Path $base 'LocalPerformance.exe'
 if(![IO.File]::Exists($binary)){return $null}
 Assert-PlainPath $binary
 $info=[Diagnostics.FileVersionInfo]::GetVersionInfo($binary)
 if($info.ProductName -cne '本地性能调度' -or $info.FileVersion -cne $expected){return $null}
 if($Label -eq 'candidate'){
  $receipt=Join-Path $base '.candidate-install.json'
  if(![IO.File]::Exists($receipt)){return $null}
  Assert-PlainPath $receipt
  $old=[IO.File]::ReadAllText($receipt)|ConvertFrom-Json
  if($old.owner -cne 'Xiaomi-LocalPerformance-Standalone-Candidate' -or $old.version -cne '1.2.0-candidate.1' -or $old.root -ne $base){return $null}
 }
 return $data
}
function Get-PreferencePlan([string]$Origin){
 $legacy=Get-LegacyProfile $Origin
 if(!$legacy){throw 'Supported legacy application missing. No settings imported.'}
 foreach($leaf in @('appearance.json','hotkeys.json')){
  $old=Join-Path $legacy $leaf
  $dest=Join-Path $profileRoot $leaf
  Assert-PlainPath $dest
  if([IO.File]::Exists($dest) -or ![IO.File]::Exists($old)){continue}
  Assert-PlainPath $old
  if((Get-Item -LiteralPath $old).Length -gt 4096){throw "Unexpected $leaf size. Use /noimport to skip migration."}
  try{$val=[IO.File]::ReadAllText($old,[Text.UTF8Encoding]::new($false,$true))|ConvertFrom-Json}catch{throw "Cannot read $leaf. Use /noimport to skip migration."}
  if($val -is [array] -or $val.schema -isnot [int] -and $val.schema -isnot [long] -or $val.schema -ne 1){throw "Unsupported schema in $leaf. Use /noimport to skip migration."}
  if($leaf -eq 'appearance.json'){
   if($val.mode -isnot [string] -or $val.mode -cnotin @('light','dark','system')){throw 'Unknown theme. Use /noimport to skip migration.'}
   $pref=[ordered]@{schema=1;mode=$val.mode}
  }else{
   if(($val.insertEnabled -isnot [int] -and $val.insertEnabled -isnot [long]) -or $val.insertEnabled -notin @(0,1)){throw 'Unknown Insert setting. Use /noimport to skip migration.'}
   $pref=[ordered]@{schema=1;insertEnabled=[int]$val.insertEnabled}
  }
  [pscustomobject]@{name=$leaf;content=($pref|ConvertTo-Json -Compress)}
 }
}
function Write-NewProfileItem([string]$Name,[string]$Content){
 if($Name -notin @('appearance.json','hotkeys.json','install-location.json')){throw 'Unexpected settings file.'}
 $path=Join-Path $profileRoot $Name
 Assert-PlainPath $path
 [IO.Directory]::CreateDirectory($profileRoot)|Out-Null
 $temp=$path+'.writing-'+[Guid]::NewGuid().ToString('N')
 try{
  [IO.File]::WriteAllText($temp,$Content,[Text.UTF8Encoding]::new($false))
  $digest=Get-OwnedHash $temp
  [IO.File]::Move($temp,$path)
  return [pscustomobject]@{name=$Name;sha256=$digest}
 }finally{if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}}
}
function Remove-RecordedLocation($Record,[string]$Root){
 if(!$Record.locationHash -or ![IO.File]::Exists($locationFile)){return}
 Assert-PlainPath $locationFile
 if((Get-OwnedHash $locationFile) -eq $Record.locationHash -and (Get-DemoLocation) -eq $Root){
  [IO.File]::Delete($locationFile)
 }
}
function Get-DemoProcess([string]$Folder){
 $target=Join-Path $Folder 'LocalPerformance.exe'
 $instances=@(Get-Process -Name LocalPerformance -ErrorAction SilentlyContinue|Where-Object {$_.Path -eq $target})
 if($instances.Count -gt 1){throw 'Several matching demo processes. Exit the demo before maintenance.'}
 if($instances.Count -eq 1){return $instances[0]}
}
# Contact only a V2_Demo pipe whose server PID matches the receipt-verified executable.
function Invoke-LocalDemoMessage([Diagnostics.Process]$Instance,[string]$Operation){
 if($Operation -notin @('status','quit') -or $Instance.HasExited){throw 'Invalid V2_Demo maintenance request.'}
 if(!('V2DemoPipeOwner' -as [type])){
  Add-Type -TypeDefinition @"
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public static class V2DemoPipeOwner {
 [DllImport("kernel32.dll",SetLastError=true)]
 public static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out uint id);
}
"@
 }
 $name='LocalPerformance.V2_Demo.'+[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
 $pipe=[IO.Pipes.NamedPipeClientStream]::new('.',$name,[IO.Pipes.PipeDirection]::InOut,[IO.Pipes.PipeOptions]::Asynchronous)
 try{
  $pipe.Connect(6500)
  [uint32]$server=0
  if(![V2DemoPipeOwner]::GetNamedPipeServerProcessId($pipe.SafePipeHandle,[ref]$server) -or $Instance.HasExited -or $server -ne $Instance.Id){
   throw 'V2_Demo process identity changed. No request was sent.'
  }
  $message=[Text.Encoding]::UTF8.GetBytes(('{"op":"'+$Operation+'"}'+[char]10))
  $pipe.Write($message,0,$message.Length);$pipe.Flush()
  $reader=[IO.StreamReader]::new($pipe,[Text.Encoding]::UTF8,$false,4096,$true)
  $task=$reader.ReadLineAsync()
  if(!$task.Wait(7000)){throw 'V2_Demo did not acknowledge maintenance.'}
  $reply=$task.Result|ConvertFrom-Json
  if(!$reply.ok){throw 'V2_Demo rejected maintenance.'}
  return $reply.state
 }finally{$pipe.Dispose()}
}
function Get-ResumePlan([Diagnostics.Process]$Instance,[string]$Folder){
 if($Instance.SessionId -ne (Get-Process -Id $PID).SessionId){throw 'Close the demo from the other session.'}
 $detail=Get-CimInstance -ClassName Win32_Process -Filter ('ProcessId='+$Instance.Id)
 if(!$detail.CommandLine -or $detail.ExecutablePath -ne (Join-Path $Folder 'LocalPerformance.exe') -or $detail.CommandLine -match '(?i)(?:^|\s)--(ui-check|dependency-report)(?:\s|$)'){throw 'Cannot safely restart this V2_Demo process.'}
 $state=Invoke-LocalDemoMessage $Instance 'status'
 if($state.appVersion -cne 'V2_Demo' -or $state.nativeActive -isnot [bool] -or $state.nativeActive -or $state.visible -isnot [bool]){throw 'Unsupported V2_Demo session. Close it manually before changing versions.'}
 return [pscustomobject]@{visible=[bool]$state.visible;isolated=[bool]($detail.CommandLine -match '(?:^|\s)--isolated-data(?:\s|$)')}
}
function Restore-DemoSession([string]$Folder,$Resume){
 $options=@()
 if(!$Resume.visible){$options+='--background'}
 if($Resume.isolated){$options+='--isolated-data'}
 $launch=@{FilePath=(Join-Path $Folder 'LocalPerformance.exe');WorkingDirectory=$Folder;WindowStyle='Hidden';PassThru=$true}
 if($Resume.visible){$launch.WindowStyle='Normal'}
 if($options.Count){$launch.ArgumentList=$options}
 $proc=Start-Process @launch
 $state=Invoke-LocalDemoMessage $proc 'status'
 $version=Get-DemoVersion $Folder
 if($version -ge [version]'2.0.2.0' -and ($state.releaseVersion -cne (Read-DemoRelease $Folder) -or $state.channel -cne 'Demo')){throw 'Reopened demo did not report the expected release.'}
 if($state.appVersion -cne 'V2_Demo' -or $state.nativeActive -or ($version -ge [version]'2.0.1.0' -and $state.buildVersion -cne $version.ToString())){throw 'Relaunch check failed. Reopen the V2_Demo shortcut.'}
}
function Confirm-DemoChange($Text,[string]$Buttons='OKCancel'){
 Add-Type -AssemblyName System.Windows.Forms
 return [string][Windows.Forms.MessageBox]::Show([string]$Text,("Xiaomi-LocalPerformance · "+$demoDisplay),[Windows.Forms.MessageBoxButtons]$Buttons,[Windows.Forms.MessageBoxIcon]::Information)
}
function Write-CheckResult([string]$Destination,$Plan){
 if($Destination -notmatch '^[a-zA-Z]:\\[^:*?"<>|]+\.json$' -or $Destination -match '(^|\\)\.\.?(\\|$)'){throw 'Provide a new absolute local .json report path.'}
 $path=[IO.Path]::GetFullPath($Destination)
 Assert-PlainPath $path
 $dir=Split-Path $path -Parent
 if(![IO.Directory]::Exists($dir)){throw 'Choose an existing report directory.'}
 $raw=[Text.UTF8Encoding]::new($false).GetBytes(($Plan|ConvertTo-Json -Depth 5))
 $stream=[IO.File]::Open($path,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
 try{$stream.Write($raw,0,$raw.Length)}finally{$stream.Dispose()}
}
