# Read-only host comparison. No service or driver registration or IPC connection.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $Output){throw 'Use a new report path'}
$root=Split-Path $PSScriptRoot -Parent
$vendor=Join-Path $root 'runtime'
$plan=Get-Content -LiteralPath "$vendor\deployment-plan.json" -Raw -Encoding UTF8|ConvertFrom-Json
$catalog=Get-Content -LiteralPath "$vendor\vendor-manifest.json" -Raw -Encoding UTF8|ConvertFrom-Json
$observer=Get-Content -LiteralPath "$root\artifacts\investigation\Host-Observation.json" -Raw -Encoding UTF8|ConvertFrom-Json
if((Get-FileHash -LiteralPath "$vendor\vendor-manifest.json").Hash -ne '945E9E2CAF1CA98A0B0723F5DC098E7F9966188609B06BBA49E34D732A4031E1' -or (Get-FileHash -LiteralPath "$vendor\deployment-plan.json").Hash -ne '3EEBC7E0AC25C0B0BC7BC8D8945BCB2CFC96F0A504DC7ED4B60C09C14E7CF35D'){throw 'Deployment inputs changed'}
$signtool=Get-ChildItem -Path 'C:\Program Files (x86)\Windows Kits\10\bin\*\x64\signtool.exe' -File|Sort-Object FullName -Descending|Select-Object -First 1
if(!$signtool){throw 'Use a Windows SDK installation for this development check'}
function Confirm-ManagedFile([string]$Name){
 $f=@($catalog.files|Where-Object destination -eq $Name)
 if($f.Count -ne 1){throw 'Invalid product path'}
 $p=Join-Path $vendor $Name
 if((Get-FileHash -LiteralPath $p).Hash -ne $f[0].sha256){throw 'Digest mismatch'}
 return $p
}
function Read-SigningResult([string]$Name){
 $p=Confirm-ManagedFile $Name
 $s=Get-AuthenticodeSignature -LiteralPath $p
 [ordered]@{file=$Name;status=[string]$s.Status;signer=if($s.SignerCertificate){$s.SignerCertificate.GetNameInfo('SimpleName',$false)}else{$null};sha256=(Get-FileHash -LiteralPath $p).Hash}
}
function Read-KernelPolicy([string]$File,[string]$Catalog){
 $argsList=@('verify','/kp')
 if($Catalog){$argsList+=@('/c',$Catalog)}
 $argsList+=$File
 & $signtool.FullName @argsList *> $null
 return $LASTEXITCODE
}
$drivers=foreach($driver in $plan.driverCandidates){
 $inf=$driver.files|Where-Object {$_ -like '*.inf'}
 $cat=$driver.files|Where-Object {$_ -like '*.cat'}
 $sys=$driver.files|Where-Object {$_ -like '*.sys'}
 $sysPath=Confirm-ManagedFile $sys
 $catPath=if($cat){Confirm-ManagedFile $cat}else{$null}
 $infPath=if($inf){Confirm-ManagedFile $inf}else{$null}
 $direct=Read-KernelPolicy $sysPath ''
 $viaCatalog=if($cat){Read-KernelPolicy $sysPath $catPath}else{$null}
 $infVia=if($inf -and $cat){Read-KernelPolicy $infPath $catPath}else{$null}
 $lines=if($infPath){Get-Content -LiteralPath $infPath|ForEach-Object{($_ -split ';')[0].Trim()}}else{@()}
 $declaresService=if($infPath){[bool]($lines -match '^AddService\s*=')}else{$null}
 $pathInInf=if($infPath){[bool]($lines -match '^ServiceBinary\s*=')}else{$null}
 $scm=@($observer.scm|Where-Object name -eq $driver.name)
 $pointsToSource=$null
 if($scm.Count -eq 1 -and $scm[0].registered){
  $configured=([string]$scm[0].imagePath).Trim('"') -replace '^\\\?\?\\',''
  $sourceRow=$catalog.files |Where-Object destination -eq $sys
  $stock=Join-Path $catalog.sourceRoots.($sourceRow.sourceRoot) $sourceRow.sourceRelativePath
  $pointsToSource=($configured -eq $stock)
 }
 [ordered]@{name=$driver.name;state=$scm[0].state;stockPathReferencesVendor=$pointsToSource;sys=(Read-SigningResult $sys);
  infPresent=[bool]$inf;catalogPresent=[bool]$cat;infDeclaresAddService=$declaresService;infDeclaresServiceBinary=$pathInInf;
  kernelPolicyEmbeddedExit=$direct;kernelPolicyViaCatalogExit=$viaCatalog;infCatalogExit=$infVia;bindingApproved=$false}
}
$serviceWmi=@(Get-CimInstance -ClassName Win32_Service -Filter "Name='MiDeviceService' OR Name='MiService'")
$services=foreach($s in $plan.serviceCandidates){
 $live=@($serviceWmi|Where-Object Name -eq $s.name)
 $row=$catalog.files|Where-Object destination -eq $s.binary
 $source=Join-Path $catalog.sourceRoots.($row.sourceRoot) $row.sourceRelativePath
 $same=$false
 if($live.Count -eq 1){$same=([string]$live[0].PathName).Trim('"') -eq $source}
 $list=@($s.binary);if($s.entryLibrary){$list+=$s.entryLibrary}
 $deps=@((Get-Service -Name $s.name).ServicesDependedOn |ForEach-Object Name)
 [ordered]@{name=$s.name;state=$live[0].State;startMode=$live[0].StartMode;runsAsExpected=($live[0].StartName -eq $s.observedAccount);
  dependencies=$deps;binaryAtStockLocation=$same;verifiedImages=@($list|ForEach-Object{Read-SigningResult $_});ownedByDemo=$false}
}
$names=@('MiDeviceService','MiService','OSDLauncher','OSDUtility','MiScenarioRecognition','PerfWndHelper','MiAIBrightness','MiAISceneRecognition')
$query=($names|ForEach-Object {"Name='$_.exe'"}) -join ' OR '
$processes=@(Get-CimInstance -ClassName Win32_Process -Filter $query)
$lineage=foreach($instance in $processes){
 $child=[IO.Path]::GetFileNameWithoutExtension($instance.Name)
 $parent=@($processes|Where-Object {$_.ProcessId -eq $instance.ParentProcessId -and $_.CreationDate -le $instance.CreationDate})
 [ordered]@{name=$child;session=if(!$instance.SessionId){'service'}else{'interactive'};parent=if($parent.Count -eq 1){[IO.Path]::GetFileNameWithoutExtension($parent[0].Name)}else{$null};parentIsRegisteredService=($parent.Count -eq 1 -and $parent[0].ProcessId -in $serviceWmi.ProcessId)}
}
$pipeObservation='unavailable';$present=@()
try{
 $visible=@([IO.Directory]::GetFiles('\\.\pipe\')|ForEach-Object{[IO.Path]::GetFileName($_)})
 $present=@($plan.pipeNames|Where-Object {$_ -in $visible});$pipeObservation='enumerated'
}catch{}
$detail=[ordered]@{capturedUtc=[datetime]::UtcNow.ToString('o');services=@($services);drivers=@($drivers);lineage=@($lineage);pipeObservation=$pipeObservation;knownPipeNames=$present;endpointOwnersVerified=$false;pipeOpened=$false;signToolVersion=$signtool.VersionInfo.FileVersion;scope='Current host configuration, process lineage, individual executable signatures and driver catalog comparisons. No global changes. Catalog success does not certify deployability, binding or necessity.'}
$detail|ConvertTo-Json -Depth 9|Set-Content -LiteralPath $Output -Encoding utf8
$detail.drivers|ForEach-Object{[pscustomobject]$_}|Select-Object name,state,stockPathReferencesVendor,infDeclaresAddService,kernelPolicyEmbeddedExit,kernelPolicyViaCatalogExit,infCatalogExit|Format-Table -AutoSize
$detail.lineage|ForEach-Object{[pscustomobject]$_}|Format-Table -AutoSize
