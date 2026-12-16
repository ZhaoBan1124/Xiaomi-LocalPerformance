# Local QA: services and global registration are never modified.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Runtime,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$Runtime=(Resolve-Path -LiteralPath $Runtime).Path
if((Test-Path -LiteralPath $Output) -or $Runtime -notlike '*\runtime'){throw 'Use a new report and an existing managed runtime.'}
$folder=[IO.Directory]::CreateDirectory((Join-Path $root ('artifacts\private-layout-'+[Guid]::NewGuid().ToString('N')))).FullName
$finder=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs=& $finder -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath|Select-Object -First 1
$csc=Join-Path $vs 'MSBuild\Current\Bin\Roslyn\csc.exe'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
function Get-ClientProof {
 $items=@()
 foreach($view in 'Registry64','Registry32'){
  $reg=[Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine',$view)
  try{
   foreach($product in 'XiaomiPCManager','MiService'){
    $k=$reg.OpenSubKey("SOFTWARE\Timi Personal Computing\Update\Clients\$product")
    if(!$k){$items+='absent';continue}
    try{$items+=([string]$k.GetValue('Version')+'|'+[string]$k.GetValue('InstallPath'))}finally{$k.Dispose()}
   }
  }finally{$reg.Dispose()}
 }
 foreach($scope in 'LocalMachine','CurrentUser'){
  foreach($view in 'Registry64','Registry32'){
   $reg=[Microsoft.Win32.RegistryKey]::OpenBaseKey($scope,$view)
   try{
    foreach($id in '{8325D04D-65F4-4A30-A0BE-2772A4C10661}','{16B321D6-8D52-4FDE-BB47-64F887C33FC4}'){
     $key=$reg.OpenSubKey("SOFTWARE\Classes\AppID\$id")
     if(!$key){$items+='absent';continue}
     try{$items+=([string]$key.GetValue('LocalService')+'|'+$key.ValueCount)}finally{$key.Dispose()}
    }
   }finally{$reg.Dispose()}
  }
 }
 return $items -join ';'
}
$actualBefore=Get-ClientProof
$plan=Get-Content -LiteralPath "$Runtime\deployment-plan.json" -Raw -Encoding UTF8|ConvertFrom-Json
$catalog=Get-Content -LiteralPath "$Runtime\vendor-manifest.json" -Raw -Encoding UTF8|ConvertFrom-Json
if($plan.approved -or $plan.writeVendorRegistry -or $catalog.runtimeApproved -or $plan.registryCandidates.Count -ne 2){throw 'Untrusted deployment policy'}
$pins=@()
foreach($r in $plan.registryCandidates){
 $which=Split-Path $r.key -Leaf
 $clientRoot=Join-Path $Runtime $r.relativeRoot
 if($which -eq 'MiService'){$members=@('MiService.exe','MiDeviceService\MiDeviceService.exe','MiDeviceService\MiDeviceServiceEntry.dll')}else{$members=@('SvrCModule.dll','OSDUtility.exe')}
 foreach($name in $members){
  $p=Join-Path $clientRoot $name
  $expected=@($catalog.files|Where-Object destination -eq ($r.relativeRoot+'/'+$name.Replace('\','/')))
  if($expected.Count -ne 1 -or $expected[0].sourceVersion -ne $r.expectedVersion -or (Get-FileHash -LiteralPath $p).Hash -ne $expected[0].sha256){throw 'Managed registry target is inconsistent'}
  $pins+=$expected[0].destination
 }
}
foreach($bit in 64,86){
 $exe=Join-Path $folder "Read-$bit.exe"
 & $csc /nologo /target:exe ("/platform:x"+$bit) /deterministic /optimize+ ("/out:"+$exe) ("/r:"+$fx+"\System.Web.Extensions.dll") "$PSScriptRoot\PrivateLayout.cs"
 if($LASTEXITCODE){throw 'Compile the hive helper failed'}
}
$cases=@()
foreach($variant in 'match','missing','other-root','wrong-version','missing-appid','wrong-service','wrong-type'){
 & "$folder\Read-64.exe" create $Runtime $variant
 if($LASTEXITCODE){throw "Cannot initialize app-private file for $variant"}
 foreach($bit in 64,86){
  $raw=& "$folder\Read-$bit.exe" measure $Runtime $variant
  if(!$raw){throw "No observation for $variant"}
  $item=$raw|ConvertFrom-Json
  $cases+=$item
  if($LASTEXITCODE -ne 0 -or $item.bitness -ne $(if($bit -eq 64){64}else{32}) -or $item.explicit64 -ne $variant){throw "Private view mismatch $raw"}
 }
}
$realUnchanged=(Get-ClientProof) -ceq $actualBefore
$observed=[ordered]@{utc=[datetime]::UtcNow.ToString('o');passed=($cases.Count -eq 14 -and $realUnchanged);managedTargets=$pins;cases=$cases;liveClientValuesUnchanged=$realUnchanged;serviceRegistration=$false;OEMCodeExecuted=$false;scope='Private hive inputs and disposable test readers only. Only explicit 64-bit view is the tested contract. No claim about an OEM process, service, shared pipe, hardware or approval.'}
$observed|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $Output -Encoding UTF8
if(!$observed.passed){throw 'Live values differ or private probes incomplete'}
$cases|Format-Table -AutoSize
