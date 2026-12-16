param([Parameter(Mandatory=$true)][string]$Setup,[Parameter(Mandatory=$true)][string]$Scratch,[Parameter(Mandatory=$true)][string]$Evidence,[Parameter(Mandatory=$true)][string]$PreviousSetup,[switch]$WithShell)
$ErrorActionPreference='Stop'
$fx=Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
if(![IO.Path]::IsPathRooted($Scratch) -or (Test-Path -LiteralPath $Scratch)){throw 'Pass a new absolute disposable test folder outside the checkout.'}
$box=[IO.Directory]::CreateDirectory($Scratch).FullName
[IO.Directory]::CreateDirectory($Evidence)|Out-Null
$target=Join-Path $box 'Demo with spaces'
$temp=Join-Path $box 'temp'
[IO.Directory]::CreateDirectory($temp)|Out-Null
$startTemp=$env:TEMP;$startTmp=$env:TMP;$env:TEMP=$temp;$env:TMP=$temp
$passed=@();$negative=@()
function Confirm-Result([bool]$Pass,[string]$Label){if(!$Pass){throw "FAILED $Label"};$script:passed+=$Label;Write-Host "pass $Label"}
function Invoke-Setup([string]$Installer,[string]$Destination,[string[]]$More=@()){
 $p=Start-Process -FilePath $Installer -ArgumentList (@('/quiet','/noshortcut','/nostartup','/dir',('"'+$Destination+'"'))+$More) -WindowStyle Hidden -PassThru
 if(!$p.WaitForExit(240000)){throw 'Setup did not return within 240 seconds.'}
 return $p.ExitCode
}
function Invoke-Maintenance([string]$Op){
 $script=Join-Path $target "$Op-Candidate.ps1"
 $p=Start-Process -FilePath $fx -ArgumentList @('-NoProfile','-NonInteractive','-ExecutionPolicy','RemoteSigned','-File',('"'+$script+'"')) -WorkingDirectory $box -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput "$box\$Op.out" -RedirectStandardError "$box\$Op.err"
 return $p.ExitCode
}
function Check-Refusal([string]$Label){
 $report=Join-Path $box "$Label.json"
 $p=Start-Process -FilePath (Join-Path $target 'LocalPerformance.exe') -ArgumentList @('--dependency-report',('"'+$report+'"')) -WorkingDirectory $target -WindowStyle Hidden -PassThru -Wait
 $r=Get-Content $report -Raw -Encoding UTF8 |ConvertFrom-Json
 Confirm-Result ($p.ExitCode -eq 2 -and $r.packageIntegrity -eq 'failed' -and $r.failures.Count -gt 0 -and !$r.nativeModulesStarted -and !$r.readyForNativeFunctions) ("refused "+$Label)
 $script:negative+=[ordered]@{test=$Label;exit=$p.ExitCode;issues=$r.failures}
}
function Current-Receipt(){Get-Content -LiteralPath (Join-Path $target '.candidate-install.json') -Raw -Encoding UTF8|ConvertFrom-Json}
function Get-DemoHash([string]$Name){(Get-FileHash -LiteralPath (Join-Path $target $Name)).Hash}
try{
 $priorHash=(Get-FileHash -LiteralPath $PreviousSetup).Hash
 switch($priorHash){
  '39060D2F40F1B2A7C1C121CD1A9224D6860BE86C92842CA1F180B7CA49C38A5C' {$priorBuild='2.0.0.0';$priorSchema=2}
  '1609CBB76CD02EC21F21B7DA9EE00FFCB63D5F2D7202B0587E5C76B3D1E0F792' {$priorBuild='2.0.1.0';$priorSchema=3}
  '8A85745B4FD191287BFA896AEBA16CF32A04E9CD96A6155FA90A18BD18985ED4' {$priorBuild='2.0.2.0';$priorSchema=3}
  'C4923C7C3061E8B1DBD4ECB03395EF5BD4EAF2FF8FF5EE3F905E4A31DB509F4B' {$priorBuild='2.0.3.0';$priorSchema=3}
  '357A4C0CA63AFCCE04DD796F8E0E5558A259B9FDD3B495CB88E24DE166E9F6C7' {$priorBuild='2.0.4.0';$priorSchema=3}
  default {throw 'Use a pinned original V2 predecessor setup.'}
 }
 $meta=(Get-Item -LiteralPath $Setup).VersionInfo
 Confirm-Result ($meta.FileVersion -ceq '2.0.5.0' -and $meta.ProductVersion -ceq 'V2.0.0.4 Demo') 'setup identifies release and numeric build separately'
 . (Join-Path $PSScriptRoot '..\packaging\Upgrade.ps1')
 $pipeName='LocalPerformance.V2_Demo.'+[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
 if([IO.Directory]::GetFiles('\\.\pipe\') -contains "\\.\pipe\$pipeName"){throw 'Existing V2 session. Do not test.'}
 Confirm-Result ((Invoke-Setup $Setup $target @('/upgrade')) -ne 0 -and ![IO.Directory]::Exists($target)) 'upgrade-only cannot silently create a new installation'
 $initial=Invoke-Setup $PreviousSetup $target
 Confirm-Result ($initial -eq 0) 'initial EXE installation'
 $prior=Current-Receipt
 $before=Get-DemoHash '.candidate-install.json'
 Confirm-Result (!$prior.servicesCreated.Count -and !$prior.driversInstalled.Count -and !$prior.startupEnabled -and !$prior.desktopShortcut -and !$prior.backendReady) 'receipt lists no machine or startup deployment'
 Confirm-Result ((Invoke-Maintenance 'Rollback') -ne 0 -and (Get-DemoHash '.candidate-install.json') -eq $before) 'rollback refused without backup'
 $unowned=Join-Path $box 'unowned'
 [IO.Directory]::CreateDirectory($unowned)|Out-Null
 [IO.File]::WriteAllText("$unowned\sentinel.txt",'retain')
 Confirm-Result ((Invoke-Setup $Setup $unowned) -ne 0 -and [IO.File]::ReadAllText("$unowned\sentinel.txt") -eq 'retain' -and @(Get-ChildItem -LiteralPath $unowned -Force).Count -eq 1) 'unowned directory preserved'
 $marker=Join-Path $target 'README.md'
 $old=[IO.File]::ReadAllBytes($marker)
 try{
  [IO.File]::AppendAllText($marker,'test-only change')
  Confirm-Result ((Invoke-Setup $Setup $target) -ne 0 -and (Get-DemoHash '.candidate-install.json') -eq $before -and [IO.File]::ReadAllText($marker).EndsWith('test-only change')) 'failed update kept active files and receipt'
 }finally{[IO.File]::WriteAllBytes($marker,$old)}
 $oldProcess=Start-Process -FilePath (Join-Path $target 'LocalPerformance.exe') -ArgumentList '--background','--isolated-data' -WorkingDirectory $target -WindowStyle Hidden -PassThru
 try{
  $priorStatus=Invoke-LocalDemoMessage $oldProcess 'status'
  $options=Get-ResumePlan $oldProcess $target
  Confirm-Result ($priorStatus.appVersion -eq 'V2_Demo' -and !$options.visible -and $options.isolated) "real $priorBuild process active in isolated background"
  Confirm-Result ((Invoke-Setup $Setup $target @('/upgrade')) -ne 0 -and !$oldProcess.HasExited -and (Get-DemoHash '.candidate-install.json') -eq $before) 'silent update without restart consent leaves running installation unchanged'
  $update=Invoke-Setup $Setup $target @('/upgrade','/restart')
  $current=Get-DemoProcess $target
  $active=Invoke-LocalDemoMessage $current 'status'
  $mode=Get-ResumePlan $current $target
  Confirm-Result ($oldProcess.HasExited -and $current.Id -ne $oldProcess.Id -and $active.buildVersion -eq '2.0.5.0' -and $active.releaseVersion -ceq 'V2.0.0.4' -and $active.channel -ceq 'Demo' -and !$active.windowCreated -and !$active.browserCreated -and !$active.nativeActive -and $mode.isolated) 'controlled exit, restart and live version readback without foreground UI'
 }finally{
  $running=Get-DemoProcess $target
  if($running){
   $null=Invoke-LocalDemoMessage $running 'quit'
   if(!$running.WaitForExit(12000)){throw 'Test process did not exit.'}
  }
 }
 Confirm-Result ($update -eq 0) 'EXE update'
 $r=Current-Receipt;$backup=[string]$r.backup
 Confirm-Result ($backup -match ('^'+[regex]::Escape($target)+'\.backup-[0-9a-f]{32}$') -and (Get-FileHash -LiteralPath "$backup\.candidate-install.json").Hash -eq $before) 'prior directory preserved with its exact receipt'
 $after=Get-DemoHash '.candidate-install.json'
 Confirm-Result ($prior.schema -eq $priorSchema -and $r.schema -eq 3 -and $r.previousBuild -eq $priorBuild -and $r.buildVersion -ceq '2.0.5.0' -and $r.releaseVersion -ceq 'V2.0.0.4' -and $r.releaseChannel -ceq 'Demo' -and $r.previousReceiptHash -eq $before -and !$r.startupEnabled -and !$r.desktopShortcut) 'schema and version upgrade preserves no-shortcut and no-startup choices'
 Confirm-Result ((Invoke-Setup $Setup $target) -eq 0 -and (Get-DemoHash '.candidate-install.json') -eq $after -and @(Get-ChildItem $box -Directory -Filter '*.backup-*').Count -eq 1) 'same build leaves current receipt and recovery chain intact'
 Confirm-Result ((Invoke-Setup $PreviousSetup $target) -ne 0 -and (Get-DemoHash '.candidate-install.json') -eq $after -and (Get-Item "$target\LocalPerformance.exe").VersionInfo.FileVersion -eq '2.0.5.0') 'previous EXE cannot overwrite a newer receipt'
 $priorBytes=[IO.File]::ReadAllBytes("$backup\.candidate-install.json")
 try{
  [IO.File]::AppendAllText("$backup\.candidate-install.json",' ')
  Confirm-Result ((Invoke-Maintenance 'Rollback') -ne 0 -and (Get-DemoHash '.candidate-install.json') -eq $after) 'rejection of replaced recovery receipt even if still valid JSON'
 }finally{[IO.File]::WriteAllBytes("$backup\.candidate-install.json",$priorBytes)}
 $backupFile=Join-Path $backup 'README.md'
 $bytes=[IO.File]::ReadAllBytes($backupFile)
 try{
  [IO.File]::AppendAllText($backupFile,'test-only change')
  Confirm-Result ((Invoke-Maintenance 'Rollback') -ne 0 -and (Get-DemoHash '.candidate-install.json') -eq $after) 'changed backup rejected before swap'
 }finally{[IO.File]::WriteAllBytes($backupFile,$bytes)}
 $rollback=Invoke-Maintenance 'Rollback'
 Confirm-Result ($rollback -eq 0 -and (Get-DemoHash '.candidate-install.json') -eq $before -and (Get-Item "$target\LocalPerformance.exe").VersionInfo.FileVersion -eq $priorBuild) 'rollback restored exact prior receipt'
 Confirm-Result (@(Get-ChildItem -LiteralPath $box -Directory|Where-Object Name -like 'Demo with spaces.failed-*').Count -eq 1) 'displaced revision retained'
 Confirm-Result ((Invoke-Setup $Setup $target) -eq 0) 'final EXE redeployed after rollback'
 $r=Current-Receipt;$report=Get-Content "$target\dependency-report.json" -Raw -Encoding UTF8|ConvertFrom-Json
 Confirm-Result ($report.packageIntegrity -eq 'verified' -and $report.expectedFiles -eq $report.matchedFiles -and !$report.readyForNativeFunctions -and $report.webView2Detected -and !$report.host.cleanHostProven) 'native deployment stays blocked'
 Confirm-Result ($report.releaseVersion -ceq 'V2.0.0.4' -and $report.channel -ceq 'Demo' -and $report.buildVersion -ceq '2.0.5.0') 'preflight, running program and setup release match'
 $scan=$report.systemImports
 Confirm-Result ($scan.checkedEdges -eq 479 -and $scan.apiSetEdges -eq 440 -and ($scan.apiSetEdgesNotChecked+$scan.apiSetEdgesMissing+$scan.apiSetEdgesPresent) -eq 440 -and $scan.matchingHeaderEdges+$scan.issues.Count -eq 479) 'system PE inventory separated from API sets'
 Confirm-Result (@($scan.selectedEdges|Where-Object {$_.library -eq 'CONCRT140.dll' -and $_.architecture -eq 'x86' -and $_.kind -eq 'PE-delay-import'}).Count -eq 1 -and @($scan.selectedEdges|Where-Object {$_.library -eq 'OpenCL.dll' -and $_.architecture -eq 'x64'}).Count -eq 2 -and @($scan.selectedEdges|Where-Object {$_.library -eq 'ze_loader.dll' -and $_.architecture -eq 'x64'}).Count -eq 1) 'graphics loaders and delayed x86 runtime reported'
 Copy-Item "$target\dependency-report.json" "$Evidence\Installed-Preflight.json" -Force
 $mismatch=@($r.files|Where-Object {(Get-DemoHash $_.path) -ne $_.sha256})
 Confirm-Result ($r.files.Count -gt $report.expectedFiles -and !$mismatch.Count) 'all installed payload bytes match inventory'
 foreach($case in @(@('tampered-plan','runtime\deployment-plan.json'),@('tampered-catalog','runtime\vendor-manifest.json'),@('missing-model','runtime\vendor\service\MiDeviceService\bright3.xml'),@('wrong-engine','runtime\vendor\service\MiDeviceService\OpenvinoWrapper.dll'))){
  $f=Join-Path $target $case[1];$saved=Join-Path $box ($case[0]+'.original')
  [IO.File]::Move($f,$saved)
  try{if($case[0] -ne 'missing-model'){[IO.File]::WriteAllText($f,'{}')};Check-Refusal $case[0]}
  finally{if([IO.File]::Exists($f)){[IO.File]::Delete($f)};[IO.File]::Move($saved,$f)}
 }
 $extra=Join-Path $target 'runtime\vendor\pcmanager\unlisted.txt'
 [IO.File]::WriteAllText($extra,'extra')
 try{Check-Refusal 'unlisted-file'}finally{[IO.File]::Delete($extra)}
 $rcpt=Join-Path $target '.candidate-install.json'
 $receiptBytes=[IO.File]::ReadAllBytes($rcpt)
 try{
  $r.files[0].path='../sentinel.txt'
  $r|ConvertTo-Json -Depth 12|Set-Content -LiteralPath $rcpt -Encoding UTF8
  Confirm-Result ((Invoke-Maintenance 'Uninstall') -ne 0 -and [IO.File]::Exists("$target\LocalPerformance.exe") -and [IO.File]::Exists("$target\Rollback-Candidate.ps1")) 'invalid receipt rejected before deletion'
 }finally{[IO.File]::WriteAllBytes($rcpt,$receiptBytes)}
 if($WithShell){& (Join-Path $PSScriptRoot 'HostShell.ps1') -Folder $target -Evidence (Join-Path $Evidence 'shell')}
 [IO.File]::AppendAllText($marker,'modified inside test only')
 $edited=Get-DemoHash 'README.md'
 [IO.File]::WriteAllText("$target\keep.txt",'keep')
 [IO.Directory]::CreateDirectory("$target\keep-empty")|Out-Null
 $uninstall=Invoke-Maintenance 'Uninstall'
 Confirm-Result ($uninstall -eq 0 -and ![IO.File]::Exists("$target\LocalPerformance.exe") -and ![IO.Directory]::Exists("$target\runtime") -and ![IO.File]::Exists($rcpt)) 'uninstall removed unmodified owned binaries and runtime'
 Confirm-Result ((Get-DemoHash 'README.md') -eq $edited -and [IO.File]::Exists("$target\keep.txt") -and [IO.Directory]::Exists("$target\keep-empty") -and [IO.File]::Exists("$($r.backup)\LocalPerformance.exe")) 'edited and unknown files, user directory and backup retained'
 Confirm-Result (!@(Get-ChildItem -Path $temp -Directory -Filter 'Xiaomi-LP-V2_Demo-*').Count) 'no installer payload directory left in isolated temp'
 [ordered]@{passed=$true;checkedUtc=[DateTime]::UtcNow.ToString('o');scope='Isolated host directory. No physical power change, vendor launch, guest, service or driver installation. /noshortcut /nostartup.';setupSha256=(Get-FileHash $Setup).Hash;predecessorSha256=(Get-FileHash $PreviousSetup).Hash;initialExit=$initial;updateExit=$update;rollbackExit=$rollback;uninstallExit=$uninstall;fromBuild=$r.previousBuild;toBuild=$r.buildVersion;liveVersion=$active.buildVersion;releaseVersion=$active.releaseVersion;channel=$active.channel;restartedInBackground=(!$active.windowCreated -and !$active.browserCreated);inventoryCount=$r.files.Count;vendorMatched=$report.matchedFiles;negativeIntegrity=$negative;assertions=$passed;readyForNativeFunctions=$report.readyForNativeFunctions}|ConvertTo-Json -Depth 12|Set-Content "$Evidence\Host-Installer.json" -Encoding UTF8
}finally{$env:TEMP=$startTemp;$env:TMP=$startTmp}
