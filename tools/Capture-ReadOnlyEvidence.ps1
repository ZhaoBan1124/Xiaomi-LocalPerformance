param([string]$Output=(Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts\investigation'))
$ErrorActionPreference='Stop'
[IO.Directory]::CreateDirectory($Output)|Out-Null
$pc='C:\Program Files\MI\XiaomiPCManager\5.8.1.140'
$svc='C:\Program Files (x86)\Timi Personal Computing\MiService\4.1.1.778'
$roots=[ordered]@{device=$svc+'\MiDeviceService';service=$svc;pcmanager=$pc}
$processes=@(foreach($n in 'LocalPerformance','MiService','MiDeviceService','MiAIBrightness','MiScenarioRecognition','PerfWndHelper','OSDLauncher','OSDUtility','MiUserLogon'){
 foreach($proc in @(Get-Process -Name $n -ErrorAction SilentlyContinue)){
  $mods=@();$status='unavailable'
  try{
   $all=$proc.Modules
   if($all.Count){$status='enumerated'}
   foreach($m in $all){foreach($a in $roots.Keys){if($m.FileName.StartsWith($roots[$a]+'\',[StringComparison]::OrdinalIgnoreCase)){
    $mods+=[ordered]@{root=$a;relativePath=$m.FileName.Substring($roots[$a].Length+1).Replace('\','/');kind='mapped-image'};break
   }}}
  }catch{$status='incomplete'}
  [ordered]@{name=$n;status=$status;modules=$mods}
 }
})
$scm=@(foreach($n in 'MiDeviceService','MiService','MiServiceDaemon','XiaomiBusEnumerator','XiaomiEcIo','xiaomisysmon'){
 $key=Get-ItemProperty -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$n" -ErrorAction SilentlyContinue
 $state=[string](Get-Service -Name $n -ErrorAction SilentlyContinue).Status
 $image=[string]$key.ImagePath
 if($image -match '(?i)\\users\\'){$image='redacted'}
 [ordered]@{name=$n;registered=[bool]$key;imagePath=$image;state=$state;start=$key.Start;type=$key.Type;account=$key.ObjectName;dependencies=@($key.DependOnService|Where-Object {$_})}
})
$keys=@(foreach($view in 'Registry64','Registry32'){
 $hive=[Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine',$view)
 foreach($key in 'Software\Timi Personal Computing\Update\Clients\XiaomiPCManager','Software\Timi Personal Computing\Update\Clients\MiService','Software\MI\Update\Clients\XiaomiPCManager','Software\MI\Update\Clients\MiService','Software\MI\MiDeviceService','Software\MI\MiService'){
  $k=$hive.OpenSubKey($key);$path='';$version=''
  if($k){$path=[string]$k.GetValue('InstallPath','');$version=[string]$k.GetValue('Version','');$k.Dispose()}
  [ordered]@{hive='HKLM';view=$view;key=$key;keyPresent=[bool]$k;hasInstallPath=[bool]$path;matchesKnownRoot=$path -in $roots.Values;version=if($version -match '^[0-9.]+$'){$version}else{''}}
 }
 $hive.Dispose()
})
$pipes=$null
try{$pipes=@([IO.Directory]::GetFiles('\\.\pipe\')|ForEach-Object {[IO.Path]::GetFileName($_)}|Where-Object {$_ -in @('E09DF953-5B84-4CB7-A23B-969218E24781','miperf_helper_share_data')}|Sort-Object -Unique)}catch{}
$tool=(Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin\*\x64\signtool.exe' -ErrorAction SilentlyContinue|Sort-Object FullName|Select-Object -Last 1).FullName
$store=@(Get-ChildItem "$env:SystemRoot\System32\DriverStore\FileRepository" -Directory -Filter 'xiaomibusenumerator.inf_*')
$drivers=@(foreach($dir in "$pc\Drivers\Bus","$pc\Drivers\EcIo","$svc\MiDeviceService\driver"){
 $cat=(Get-ChildItem "$dir\*.cat").FullName
 foreach($f in (Get-ChildItem "$dir\*.inf","$dir\*.sys","$dir\*.cat")){
  $hash=(Get-FileHash -LiteralPath $f.FullName).Hash;$rc=$null;$storeMatch=$null;$activeMatch=$null
  if($tool -and $f.Extension -ne '.cat'){& $tool verify /pa /c $cat $f.FullName *> $null;$rc=$LASTEXITCODE}
  if($dir -like '*\Bus'){
   $storeMatch=$false;foreach($package in $store){$peer=Join-Path $package.FullName $f.Name;if((Test-Path -LiteralPath $peer) -and (Get-FileHash -LiteralPath $peer).Hash -eq $hash){$storeMatch=$true}}
   if($f.Extension -eq '.sys'){$activeMatch=(Get-FileHash -LiteralPath "$env:SystemRoot\System32\drivers\XiaomiBusEnumerator.sys").Hash -eq $hash}
  }
  [ordered]@{name=$f.Name;sha256=$hash;catalog=[IO.Path]::GetFileName($cat);signToolPaCatalogExit=$rc;authenticodeStatus=[string](Get-AuthenticodeSignature -FilePath $f.FullName).Status;driverStoreMatch=$storeMatch;systemDriverFileMatch=$activeMatch}
 }
})
[ordered]@{capturedUtc=[DateTime]::UtcNow.ToString('o');scope='Passive stock-host inventory. No candidate engine or hardware operations.';processes=$processes;scm=$scm;knownPipeNames=$pipes;registry=$keys;driverFiles=$drivers;limitations=@('Pipe names do not show ownership, messages or necessity.','Image enumeration can be denied or incomplete.','SignTool /pa /c checks catalog membership under Authenticode, not kernel load, binding or installation.','InstallPath observations and binary literals are separate evidence. No access trace.')}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$Output\Host-Observation.json" -Encoding UTF8
