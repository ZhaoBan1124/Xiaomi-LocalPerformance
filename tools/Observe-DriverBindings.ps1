# Read-only on the existing development host. Do not serialize device or parent instance IDs.
param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$catalog=Get-Content -LiteralPath (Join-Path $root 'catalog\vendor-manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$plan=Get-Content -LiteralPath (Join-Path $root 'catalog\deployment-plan.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$names=@($plan.driverCandidates | ForEach-Object name)+@('VirtualControlHID')
$filter=($names|ForEach-Object {"Service='$_'"}) -join ' OR '
$services=Get-CimInstance -ClassName Win32_SystemDriver -Filter ($filter.Replace("Service=","Name="))
$devices=Get-CimInstance -ClassName Win32_PnPEntity -Filter $filter
$signed=Get-CimInstance -ClassName Win32_PnPSignedDriver -Filter "DriverProviderName LIKE '%Xiaomi%' OR DriverProviderName LIKE '%Timi%'"
$store=Join-Path $env:WINDIR 'System32\DriverStore\FileRepository'
function Get-ObservedDigest([string]$File){
 if($File -and (Test-Path -LiteralPath $File -PathType Leaf)){return (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash}
 return $null
}
$rows=foreach($name in $names){
 $svc=$services|Where-Object Name -eq $name|Select-Object -First 1
 $path=([string]$svc.PathName).Trim('"') -replace '^\\\?\?\\',''
 $group=$plan.driverCandidates|Where-Object name -eq $name
 $stock=if($group){
  $row=$catalog.files|Where-Object {$_.destination -in $group.files -and $_.destination -like '*.sys'}|Select-Object -First 1
  Split-Path (Join-Path $catalog.sourceRoots.($row.sourceRoot) $row.sourceRelativePath) -Parent
 }else{Join-Path $catalog.sourceRoots.pcmanager 'Drivers\VirtualControlHID'}
 $dirs=@(Get-ChildItem -LiteralPath $store -Directory -Filter ($name+'.inf_*'))
 $pnps=@(foreach($node in @($devices|Where-Object Service -eq $name)){
  $inf=$signed|Where-Object {$_.DeviceID -eq $node.PNPDeviceID}|Select-Object -First 1
  $publ=$null
  if($inf.InfName -match '^oem\d+\.inf$'){$publ=Get-ObservedDigest (Join-Path $env:WINDIR ('INF\'+$inf.InfName))}
  $parentIsBus=$null
  try{
   $parent=(Get-PnpDeviceProperty -InstanceId $node.PNPDeviceID -KeyName DEVPKEY_Device_Parent -ErrorAction Stop).Data
   if($parent){$parentIsBus=$parent -in @($devices|Where-Object Service -eq 'XiaomiBusEnumerator'|ForEach-Object PNPDeviceID)}
  }catch{}
  [ordered]@{present=$node.Present;class=$node.PNPClass;status=$node.Status;configError=$node.ConfigManagerErrorCode
   matchedSignedRecord=[bool]$inf;reportedSigned=$inf.IsSigned;driverVersion=$inf.DriverVersion
   publishedInfMatchesStock=if($publ){$publ -eq (Get-ObservedDigest (Join-Path $stock ($name+'.inf')))}else{$null}
   directParentIsObservedXiaomiBus=$parentIsBus}
 })
 $files=@(foreach($ext in 'sys','inf','cat'){
  $leaf=$name+'.'+$ext
  $hash=Get-ObservedDigest (Join-Path $stock $leaf)
  if(!$hash){continue}
  $approvedFile=$catalog.files|Where-Object {$_.destination -in $group.files -and $_.destination -like ('*/'+$leaf)}|Select-Object -First 1
  $storeCount=0
  foreach($dir in $dirs){if((Get-ObservedDigest (Join-Path $dir.FullName $leaf)) -eq $hash){$storeCount++}}
  [ordered]@{file=$leaf;stockSha256=$hash;inDemoCatalog=[bool]$approvedFile
   matchesDemoCatalog=if($approvedFile){$hash -eq $approvedFile.sha256}else{$null}
   matchingStoreFiles=$storeCount
   configuredSysBytesMatch=if($ext -eq 'sys' -and $svc -and $path -match '^[a-zA-Z]:\\' -and [IO.Path]::GetFileName($path) -eq $leaf){$hash -eq (Get-ObservedDigest $path)}else{$null}}
 })
 $source=if(!$svc){'unregistered'}elseif($path.StartsWith($store,[StringComparison]::OrdinalIgnoreCase)){'DriverStore'}elseif($path.StartsWith($stock,[StringComparison]::OrdinalIgnoreCase)){'vendor-directory'}elseif($path.StartsWith((Join-Path $env:WINDIR 'System32\drivers'),[StringComparison]::OrdinalIgnoreCase)){'system-drivers'}else{'other-or-unknown'}
 [ordered]@{service=$name;catalogCandidate=[bool]$group;state=$svc.State;startMode=$svc.StartMode;configuredLocation=$source;pnPEntities=$pnps;files=$files}
}
[ordered]@{capturedUtc=[DateTime]::UtcNow.ToString('o');scope='Stock host only. Read-only CIM, published INF and configured image file digests. Only matching service names and selected vendor providers examined. Configured file bytes do not establish the loaded kernel bytes, necessity or independent binding. No instance identifiers retained.';drivers=@($rows)}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $Output -Encoding UTF8
