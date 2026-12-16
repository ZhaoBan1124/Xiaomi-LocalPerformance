param([Parameter(Mandatory=$true)][string]$Payload,[Parameter(Mandatory=$true)][string]$PreviousPayload,[Parameter(Mandatory=$true)][string]$Scratch,[Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
if((Test-Path -LiteralPath $Scratch) -or ![IO.Path]::IsPathRooted($Scratch)){throw 'New absolute test directory required.'}
$box=[IO.Directory]::CreateDirectory($Scratch).FullName
$desktop=[IO.Directory]::CreateDirectory("$box\Desktop").FullName
$dir=Join-Path $box 'installation'
$stage=Join-Path $box 'files'
$old=Join-Path $box 'prior'
$checks=@()
function Assert-Entry([bool]$Condition,[string]$Name){if(!$Condition){throw "FAILED $Name"};$script:checks+=$Name;Write-Host "pass $Name"}
function Refresh-FixtureCatalog([string]$Folder){
 $rows=Get-Content -LiteralPath "$Folder\SHA256.json" -Raw -Encoding UTF8|ConvertFrom-Json
 foreach($row in $rows){if($row.path -like '*.ps1'){$row.sha256=(Get-FileHash -LiteralPath (Join-Path $Folder $row.path)).Hash}}
 $rows|ConvertTo-Json -Depth 4|Set-Content "$Folder\SHA256.json" -Encoding UTF8
}
function New-EntryFixture([string]$Source,[string]$Destination){
 Copy-Item -LiteralPath $Source -Destination $Destination -Recurse
 $helper=[IO.File]::ReadAllText("$Destination\Ownership.ps1")
 $a=$helper.IndexOf('function Get-RunValue(');$b=$helper.IndexOf('function Test-Launch(')
 if($a -lt 0 -or $b -le $a){throw 'Fixture boundary changed'}
 $fake=@(
  '$box=Split-Path $PSScriptRoot -Parent'
  '$desktop=Join-Path $box "Desktop"'
  '$defaultRoot=Join-Path $box "installation"'
  '$runFile=Join-Path $box "startup.fixture"'
  '$profileRoot=Join-Path $box "profile"'
  '$locationFile=Join-Path $profileRoot "install-location.json"'
  'function Get-RunValue(){if([IO.File]::Exists($runFile)){return [IO.File]::ReadAllText($runFile)}return ""}'
  'function New-RunValue([string]$Value){if([IO.File]::Exists($runFile)){throw "busy"};[IO.File]::WriteAllText($runFile,$Value)}'
  'function Clear-RunValue(){[IO.File]::Delete($runFile)}'
 ) -join [Environment]::NewLine
 $modified=$helper.Substring(0,$a)+$fake+[Environment]::NewLine+$helper.Substring($b)
 if($modified -match 'New-ItemProperty|Remove-ItemProperty'){throw 'Unisolated registry access'}
 [IO.File]::WriteAllText("$Destination\Ownership.ps1",$modified,[Text.UTF8Encoding]::new($true))
 Refresh-FixtureCatalog $Destination
}
if((Get-FileHash "$PreviousPayload\SHA256.json").Hash -ne 'D1721B10E9197DB4CDE70F6DFDCD92A041A70BB5CF9AED1A51E2125C56FB0759'){throw 'Unexpected legacy payload'}
New-EntryFixture $PreviousPayload $old
New-EntryFixture $Payload $stage
$lnk=Join-Path $desktop 'Xiaomi-LocalPerformance-V2_Demo.lnk'
$runFile=Join-Path $box 'startup.fixture'
$fakeExe=Join-Path $dir 'LocalPerformance.exe'
$cmd='"'+$fakeExe+'" --background'
& "$old\Install-Candidate.ps1" -InstallRoot $dir
$ws=New-Object -ComObject WScript.Shell
$link=$ws.CreateShortcut($lnk)
Assert-Entry ((Test-Path -LiteralPath $lnk) -and $link.TargetPath -eq $fakeExe -and $link.WorkingDirectory -eq $dir -and $link.IconLocation.StartsWith((Join-Path $dir 'App.ico'))) 'real shortcut in temporary desktop with valid target, working directory and icon'
Assert-Entry ([IO.File]::ReadAllText($runFile) -eq $cmd) 'old default startup command in file-backed fixture'
$shortcutDigest=(Get-FileHash $lnk).Hash
$previous=(Get-FileHash -LiteralPath "$dir\.candidate-install.json").Hash
$installer=[IO.File]::ReadAllText("$stage\Install-Candidate.ps1")
$injected=$installer.Replace('$activated=$true','$activated=$true;throw "fixture-swap-failure"')
if($installer -ceq $injected){throw 'Fault injection failed'}
[IO.File]::WriteAllText("$stage\Install-Candidate.ps1",$injected,[Text.UTF8Encoding]::new($true))
Refresh-FixtureCatalog $stage
$rejected=$false
try{& "$stage\Install-Candidate.ps1" -InstallRoot $dir}catch{$rejected=$_.Exception.Message -eq 'fixture-swap-failure'}
Assert-Entry ($rejected -and (Get-FileHash -LiteralPath "$dir\.candidate-install.json").Hash -eq $previous -and (Get-Item $fakeExe).VersionInfo.FileVersion -eq '2.0.0.0') 'activation exception restored exact prior build and receipt'
Assert-Entry ((Get-FileHash $lnk).Hash -eq $shortcutDigest -and [IO.File]::ReadAllText($runFile) -eq $cmd) 'failure preserved prior shortcut and startup command'
[IO.File]::WriteAllText("$stage\Install-Candidate.ps1",$installer,[Text.UTF8Encoding]::new($true))
Refresh-FixtureCatalog $stage
[IO.File]::Delete($runFile)
& "$stage\Install-Candidate.ps1" -InstallRoot $dir -UpgradeOnly
Assert-Entry (![IO.File]::Exists($runFile) -and (Get-Item $fakeExe).VersionInfo.FileVersion -eq '2.0.6.0') 'startup opt-out survives version upgrade'
Assert-Entry ((Get-FileHash $lnk).Hash -eq $shortcutDigest -and $ws.CreateShortcut($lnk).TargetPath -eq $fakeExe) 'owned desktop shortcut kept byte for byte'
$newReceipt=Get-Content "$dir\.candidate-install.json" -Raw -Encoding UTF8|ConvertFrom-Json
Assert-Entry ($newReceipt.previousReceiptHash -eq $previous -and !$newReceipt.startupEnabled) 'new receipt identifies original recovery version and disabled login'
[IO.File]::WriteAllText($runFile,'different target')
& "$dir\Uninstall-Candidate.ps1" -InstallRoot $dir
Assert-Entry (![IO.File]::Exists($lnk) -and [IO.File]::ReadAllText($runFile) -eq 'different target') 'owned shortcut removed and foreign startup preserved'
[IO.File]::Delete($runFile)
if(Test-Path -LiteralPath $dir){throw 'Unexpected fixture leftovers'}
$lnk=Join-Path $desktop 'Xiaomi-LocalPerformance.lnk'
& "$stage\Install-Candidate.ps1" -InstallRoot $dir
Assert-Entry ([IO.File]::ReadAllText($runFile) -eq $cmd -and $ws.CreateShortcut($lnk).TargetPath -eq $fakeExe) 'new setup creates expected shortcut and startup command on first standard install'
& "$dir\Uninstall-Candidate.ps1" -InstallRoot $dir
Assert-Entry (![IO.File]::Exists($runFile) -and ![IO.File]::Exists($lnk)) 'new setup removes only its own entries'
[ordered]@{passed=$true;checkedUtc=[DateTime]::UtcNow.ToString('o');scope='Temporary desktop with real shortcuts, file-backed Run value. Two copied payloads with only registry and desktop access stubbed. Failure injected after swap in a separate fixture. No real login or desktop change.';assertions=$checks}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $Output -Encoding UTF8
