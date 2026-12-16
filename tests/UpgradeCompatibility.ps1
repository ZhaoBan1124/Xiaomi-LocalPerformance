param([Parameter(Mandatory=$true)][string]$Setup,[Parameter(Mandatory=$true)][string]$LegacyExe,[Parameter(Mandatory=$true)][string]$CandidateExe,[Parameter(Mandatory=$true)][string]$Scratch,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
if((Test-Path -LiteralPath $Scratch) -or ![IO.Path]::IsPathRooted($Scratch)){throw 'A new disposable target is required.'}
$box=[IO.Directory]::CreateDirectory($Scratch).FullName
$osLocal=$env:LOCALAPPDATA;$osTemp=$env:TEMP;$osTmp=$env:TMP
$checks=@()
function Confirm-Upgrade([bool]$OK,[string]$Name){
 if(!$OK){throw "FAILED $Name"};$script:checks+=$Name;Write-Host "pass $Name"
}
function Invoke-Trial([string[]]$Options){
 $proc=Start-Process -FilePath $Setup -ArgumentList (@('/quiet')+$Options) -WorkingDirectory $box -WindowStyle Hidden -PassThru
 if(!$proc.WaitForExit(240000)){throw 'Installer timeout'}
 return $proc.ExitCode
}
function Get-Snapshot([string]$Name,[string]$Target){
 $report=Join-Path $box ($Name+'.json')
 $opts=@('/check',('"'+$report+'"'))
 if($Target){$opts+=@('/dir',('"'+$Target+'"'))}
 if((Invoke-Trial $opts) -ne 0){throw "Unable to inspect $Name"}
 return Get-Content -LiteralPath $report -Encoding UTF8 -Raw|ConvertFrom-Json
}
function Remove-TestInstallation([string]$Folder){
 if(!$Folder.StartsWith($box+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Outside isolated test'}
 $exe=Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
 $p=Start-Process -FilePath $exe -ArgumentList @('-NoProfile','-NonInteractive','-ExecutionPolicy','RemoteSigned','-File',('"'+$Folder+'\Uninstall-Candidate.ps1"')) -WorkingDirectory $box -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -ne 0){throw 'Test uninstall failed'}
}
function New-DirectoryForTest([string]$path){[IO.Directory]::CreateDirectory($path)|Out-Null}
function Get-PreferencesHash([string]$dir){
 return @('hotkeys.json','appearance.json')|ForEach-Object {(Get-FileHash -LiteralPath (Join-Path $dir $_)).Hash}
}
function Start-InstallFixture([string]$Target,[string[]]$Options){
 if(!$Target.StartsWith($box+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Outside disposable test directory.'}
 return Invoke-Trial (@('/nostartup','/noshortcut','/dir',('"'+$Target+'"'))+$Options)
}
try{
 $env:LOCALAPPDATA=Join-Path $box 'Local'
 $env:TEMP=Join-Path $box 'temp';$env:TMP=$env:TEMP
 New-DirectoryForTest $env:LOCALAPPDATA
 New-DirectoryForTest $env:TEMP
 $v1=Join-Path $env:LOCALAPPDATA 'Programs\LocalPerformance'
 $v1Prefs=Join-Path $env:LOCALAPPDATA 'LocalPerformance'
 $c1=Join-Path $env:LOCALAPPDATA 'Programs\Xiaomi-LocalPerformance-Candidate'
 $cPrefs=Join-Path $env:LOCALAPPDATA 'LocalPerformance-Candidate'
 $v2Prefs=Join-Path $env:LOCALAPPDATA 'LocalPerformance-V2_Demo'
 $target=Join-Path $box '自定义路径 Demo'
 $empty=Get-Snapshot 'empty' $target
 Confirm-Upgrade (!$empty.installed -and !$empty.legacyV111Present -and !$empty.candidatePresent -and !$empty.nativeActivationAllowed -and !(Test-Path -LiteralPath $target)) 'read-only check with no installations in disposable profile'
 $sameReport=Join-Path $box 'empty.json'
 $digest=(Get-FileHash -LiteralPath $sameReport).Hash
 Confirm-Upgrade ((Invoke-Trial @('/check',('"'+$sameReport+'"'))) -ne 0 -and (Get-FileHash -LiteralPath $sameReport).Hash -eq $digest) 'an existing report cannot be overwritten'
 foreach($p in @($v1,$v1Prefs,$c1,$cPrefs,$v2Prefs)){New-DirectoryForTest $p}
 Copy-Item -LiteralPath $LegacyExe -Destination "$v1\LocalPerformance.exe"
 Copy-Item -LiteralPath $CandidateExe -Destination "$c1\LocalPerformance.exe"
 [ordered]@{owner='Xiaomi-LocalPerformance-Standalone-Candidate';root=$c1;version='1.2.0-candidate.1'}|ConvertTo-Json|Set-Content -LiteralPath "$c1\.candidate-install.json" -Encoding UTF8
 [IO.File]::WriteAllText("$v1Prefs\appearance.json",'{"schema":1,"mode":"system","ignored":"private fixture"}')
 [IO.File]::WriteAllText("$v1Prefs\hotkeys.json",'{"schema":1,"insertEnabled":1,"other":"discard"}')
 [IO.File]::WriteAllText("$v1Prefs\application.log",'fixture log')
 [IO.File]::WriteAllText("$v1Prefs\last-confirmed-state.json",'{"mode":3}')
 [IO.File]::WriteAllText("$v1Prefs\userMemory.bin",'fixture marker')
 [IO.File]::WriteAllText("$cPrefs\appearance.json",'{"schema":1,"mode":"dark","unused":"fixture"}')
 [IO.File]::WriteAllText("$cPrefs\hotkeys.json",'{"schema":1,"insertEnabled":0,"unused":"fixture"}')
 $legacyBefore=(@(Get-PreferencesHash $v1Prefs)+@(Get-PreferencesHash $cPrefs)+@((Get-FileHash "$v1\LocalPerformance.exe").Hash,(Get-FileHash "$c1\LocalPerformance.exe").Hash)) -join '/'
 $probe=Get-Snapshot 'legacy' $target
 Confirm-Upgrade ($probe.legacyV111Present -and $probe.candidatePresent -and !$probe.installed -and !$probe.wouldReplaceLegacy) 'V1.1.1 and 1.2.0-candidate.1 detected without claiming V2 is installed'
 Confirm-Upgrade ((Start-InstallFixture $v1 @()) -ne 0 -and (Start-InstallFixture $c1 @()) -ne 0) 'original program and previous candidate folders protected'
 Confirm-Upgrade ((Start-InstallFixture $target @('/importv1','/importcandidate')) -ne 0 -and ![IO.Directory]::Exists($target)) 'ambiguous settings source rejected'
 [IO.File]::WriteAllText("$v1Prefs\hotkeys.json",'{"schema":1,"insertEnabled":9}')
 Confirm-Upgrade ((Start-InstallFixture $target @('/importv1')) -ne 0 -and ![IO.Directory]::Exists($target) -and ![IO.File]::Exists("$v2Prefs\appearance.json")) 'malformed source rejected before any migration'
 [IO.File]::WriteAllText("$v1Prefs\hotkeys.json",'{"schema":1,"insertEnabled":1,"other":"discard"}')
 Confirm-Upgrade ((Start-InstallFixture $target @('/importv1','/remember')) -eq 0) 'actual EXE first installation with a Unicode path and explicit V1 preference import'
 $prefs=Get-Content -LiteralPath "$v2Prefs\appearance.json" -Raw -Encoding UTF8|ConvertFrom-Json
 $hk=Get-Content -LiteralPath "$v2Prefs\hotkeys.json" -Raw -Encoding UTF8|ConvertFrom-Json
 $files=@(Get-ChildItem -LiteralPath $v2Prefs -Force -File|ForEach-Object Name)
 Confirm-Upgrade ($prefs.mode -ceq 'system' -and $hk.insertEnabled -eq 1 -and $prefs.schema -eq 1 -and $hk.schema -eq 1 -and !$prefs.ignored -and !$hk.other -and $files.Count -eq 3 -and 'install-location.json' -in $files) 'rewrite only the two approved fields, excluding logs, prior states, preferences and unknown keys'
 $second=Get-Snapshot 'remembered' ''
 Confirm-Upgrade ($second.releaseVersion -ceq 'V2.0.0.3' -and $second.installedRelease -ceq $second.releaseVersion -and $second.channel -ceq 'Demo') 'read-only report distinguishes current release and installed build'
 Confirm-Upgrade ($second.installed -and $second.installedBuild -eq '2.0.4.0' -and $second.action -eq 'current' -and !$second.explicitTarget -and $second.location -eq 'custom' -and $second.installReceiptChecked) 'custom install rediscovered without an explicit directory'
 $prefHash=(Get-PreferencesHash $v2Prefs) -join '/'
 $prior=(Get-FileHash "$target\.candidate-install.json").Hash
 Confirm-Upgrade ((Invoke-Trial @('/upgrade','/noshortcut','/nostartup')) -eq 0 -and $prior -eq (Get-FileHash "$target\.candidate-install.json").Hash -and ((Get-PreferencesHash $v2Prefs) -join '/') -eq $prefHash) 'current installation left intact by auto-discovered quiet upgrade'
 $metadata=[IO.File]::ReadAllBytes("$target\.candidate-install.json")
 try{
  $bad=Get-Content "$target\.candidate-install.json" -Encoding UTF8 -Raw |ConvertFrom-Json
  $bad.buildVersion='3.0.0.0'
  $bad|ConvertTo-Json -Depth 9|Set-Content "$target\.candidate-install.json" -Encoding UTF8
  Confirm-Upgrade ((Start-InstallFixture $target @('/upgrade')) -ne 0 -and (Get-Item "$target\LocalPerformance.exe").VersionInfo.FileVersion -eq '2.0.4.0') 'version mismatch between receipt and real PE is rejected'
 }finally{[IO.File]::WriteAllBytes("$target\.candidate-install.json",$metadata)}
 try{
  $wrong=Get-Content "$target\.candidate-install.json" -Encoding UTF8 -Raw |ConvertFrom-Json
  $wrong.releaseVersion='V2.0.0.0'
  $wrong|ConvertTo-Json -Depth 9|Set-Content "$target\.candidate-install.json" -Encoding UTF8
  Confirm-Upgrade ((Start-InstallFixture $target @('/upgrade')) -ne 0 -and (Get-Item "$target\LocalPerformance.exe").VersionInfo.ProductVersion -ceq 'V2.0.0.3 Demo') 'changed release name cannot bypass receipt verification'
 }finally{[IO.File]::WriteAllBytes("$target\.candidate-install.json",$metadata)}
 Confirm-Upgrade ((Start-InstallFixture $target @('/importcandidate')) -ne 0 -and ((Get-PreferencesHash $v2Prefs) -join '/') -eq $prefHash) 'existing V2 cannot be overwritten by a legacy import'
 Remove-TestInstallation $target
 Confirm-Upgrade (![IO.File]::Exists("$v2Prefs\install-location.json") -and ((Get-PreferencesHash $v2Prefs) -join '/') -eq $prefHash) 'uninstall removed its own path hint and preserved settings'
 $another=Join-Path $box 'Candidate settings'
 [IO.File]::Move("$v2Prefs\appearance.json","$box\retained-appearance.json")
 Confirm-Upgrade ((Start-InstallFixture $another @('/importcandidate')) -eq 0) 'explicit candidate preference input accepted'
 $newPref=Get-Content "$v2Prefs\appearance.json" -Raw -Encoding UTF8|ConvertFrom-Json
 $newKey=Get-Content "$v2Prefs\hotkeys.json" -Raw -Encoding UTF8|ConvertFrom-Json
 $r=Get-Content "$another\.candidate-install.json" -Raw -Encoding UTF8|ConvertFrom-Json
 Confirm-Upgrade ($newPref.mode -eq 'dark' -and !$newPref.unused -and $newKey.insertEnabled -eq 1 -and $r.importedPreferences.Count -eq 1 -and $r.importedPreferences[0] -eq 'appearance.json') 'existing V2 preference wins when only one field is missing'
 Remove-TestInstallation $another
 $legacyAfter=(@(Get-PreferencesHash $v1Prefs)+@(Get-PreferencesHash $cPrefs)+@((Get-FileHash "$v1\LocalPerformance.exe").Hash,(Get-FileHash "$c1\LocalPerformance.exe").Hash)) -join '/'
 Confirm-Upgrade ($legacyBefore -eq $legacyAfter) 'both earlier applications and final preference fixtures match starting hashes'
 [ordered]@{passed=$true;checkedUtc=[DateTime]::UtcNow.ToString('o');setupSha256=(Get-FileHash $Setup).Hash;scope='V2_Demo setup EXE, private LOCALAPPDATA, temporary custom destinations, genuine earlier executable metadata as inert input, synthetic settings and candidate receipt. No original application start, shutdown, personal setting copy, shortcut or Run write.';assertions=$checks}|ConvertTo-Json -Depth 6 |Set-Content -LiteralPath $Output -Encoding UTF8
}finally{$env:LOCALAPPDATA=$osLocal;$env:TEMP=$osTemp;$env:TMP=$osTmp}
