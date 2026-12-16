param([Parameter(Mandatory=$true)][string]$Folder,[Parameter(Mandatory=$true)][string]$Evidence)
$ErrorActionPreference='Stop'
$exe=Join-Path $Folder 'LocalPerformance.exe'
$test=Join-Path $Folder 'test-data'
$pipeName='LocalPerformance.V2_Demo.'+[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$checks=@();$run=$null
if(!('ShellPipeOwner' -as [type])){
 Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
public static class ShellPipeOwner {
 [DllImport("kernel32.dll",SetLastError=true)] public static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out uint pid);
}
'@
}
[IO.Directory]::CreateDirectory($Evidence)|Out-Null
function Assert-Check([bool]$Ok,[string]$Name){
 if(!$Ok){throw "FAILED $Name"}
 $script:checks+=$Name;Write-Host "pass $Name"
}
function Invoke-Demo([string]$Op,[int]$Value=0,[string]$Action='',[switch]$CanFail){
 $pipe=[IO.Pipes.NamedPipeClientStream]::new('.',$pipeName,[IO.Pipes.PipeDirection]::InOut,[IO.Pipes.PipeOptions]::Asynchronous)
 try{
  $pipe.Connect(8000)
  [uint32]$owner=0
  if(!$run -or $run.HasExited -or ![ShellPipeOwner]::GetNamedPipeServerProcessId($pipe.SafePipeHandle,[ref]$owner) -or $owner -ne $run.Id){throw 'Unexpected UI process.'}
  $message=(@{op=$Op;value=$Value;action=$Action}|ConvertTo-Json -Compress)+"`n"
  $bytes=[Text.Encoding]::UTF8.GetBytes($message);$pipe.Write($bytes,0,$bytes.Length);$pipe.Flush()
  $reader=[IO.StreamReader]::new($pipe,[Text.Encoding]::UTF8,$false,4096,$true)
  $read=$reader.ReadLineAsync()
  if(!$read.Wait(18000)){throw "RPC timeout $Op"}
  $r=$read.Result|ConvertFrom-Json
  if(!$CanFail -and !$r.ok){throw "RPC $Op $($r.error)"}
  return $r
 }finally{$pipe.Dispose()}
}
function Start-LocalDemo([string]$Argument){
 if([IO.Directory]::GetFiles('\\.\pipe\') -contains "\\.\pipe\$pipeName"){throw 'An existing demo session is running. Do not interact with it.'}
 $script:run=Start-Process -FilePath $exe -ArgumentList @('--isolated-data',$Argument) -WorkingDirectory $Folder -WindowStyle Hidden -PassThru
 $state=$null
 for($i=0;$i -lt 120;$i++){
  if($run.HasExited){throw "Demo exited early $($run.ExitCode)"}
  if([IO.Directory]::GetFiles('\\.\pipe\') -contains "\\.\pipe\$pipeName"){
   $state=(Invoke-Demo status).state
   if(!$state.connecting -and ($Argument -ne '--ui-check' -or (Invoke-Demo browser-diagnostics -CanFail).ok)){return $state}
  }
  Start-Sleep -Milliseconds 200
 }
 throw 'Demo not ready'
}
function Stop-LocalDemo(){
 if($run -and !$run.HasExited){
  $null=Invoke-Demo quit
  if(!$run.WaitForExit(12000) -or $run.ExitCode -ne 0){throw 'Demo quit failed'}
 }
}
function Save-Picture([string]$Op,[string]$Leaf){
 $file=(Invoke-Demo $Op).path
 if(!$file.StartsWith($test+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Unexpected output path'}
 Copy-Item -LiteralPath $file -Destination (Join-Path $Evidence $Leaf) -Force
}
if(Test-Path -LiteralPath (Join-Path $test 'local-components.json')){throw 'Use a fresh isolated folder without a remembered selection.'}
try{
 $bg=Start-LocalDemo '--background'
 Assert-Check ($bg.releaseVersion -ceq 'V2.0.1.0' -and $bg.channel -ceq 'Stable' -and $bg.buildVersion -ceq '2.0.6.0') 'running process reports the stable version and the monotonic build'
 Assert-Check (!$bg.windowCreated -and !$bg.visible -and !$bg.browserCreated -and !$bg.startup) 'isolated background creates neither main window nor WebView'
 Assert-Check ($bg.modules -eq 0 -and !$bg.nativeActive -and !$bg.readyForNativeFunctions -and $bg.mode -eq -1 -and $null -eq $bg.ac -and !$bg.allowedModes.Count) 'unknown hardware is not ready'
 Assert-Check (!$bg.shortcuts.insertRegistered -and !$bg.shortcuts.fnKReady) 'inactive shortcuts do not take keys'
 $other=Start-Process -FilePath $exe -ArgumentList '--background','--isolated-data' -WindowStyle Hidden -PassThru
 Assert-Check ($other.WaitForExit(9000) -and $other.ExitCode -eq 0 -and !$run.HasExited) 'second launch exits'
 foreach($op in 'refresh','cycle-mode','change'){
  Assert-Check (!(Invoke-Demo $op -CanFail).ok) "blocked $op"
 }
 $run.Refresh();$images=@($run.Modules|ForEach-Object FileName)
 Assert-Check ($images.Count -gt 0 -and !@($images|Where-Object {$_ -match '\\(SvrCModule|NativeBridge)\.dll$|\\runtime\\vendor\\|\\MI\\XiaomiPCManager\\|\\Timi Personal Computing\\MiService\\'}).Count) 'no vendor or bridge image in background snapshot'
 $start=$run.TotalProcessorTime;Start-Sleep -Seconds 3;$run.Refresh()
 $idle=[ordered]@{intervalSeconds=3;cpuMs=[Math]::Round(($run.TotalProcessorTime-$start).TotalMilliseconds,1);workingSetMiB=[Math]::Round($run.WorkingSet64/1MB,1);webViewCreated=(Invoke-Demo status).state.browserCreated}
 Stop-LocalDemo
 $state=Start-LocalDemo '--ui-check'
 Assert-Check ($state.visible -and $state.browserCreated) 'offscreen WPF and WebView2 opened'
 $surfaces=@()
 foreach($choice in @(0,1)){
  $theme=if($choice){'dark'}else{'light'}
  # Query each choice afresh. Startup preferences may be dark on a repeated run.
  if((Invoke-Demo status).state.theme -ne $theme){$null=Invoke-Demo theme-choice-check $choice}
  $deadline=[DateTime]::UtcNow.AddSeconds(5)
  do{
   $browser=(Invoke-Demo browser-diagnostics).diagnostics
   $shell=(Invoke-Demo shell-diagnostics).shell
   if($browser.theme -eq $theme -and $browser.themeSetting -eq $theme -and $shell.setting -eq $theme -and $shell.effective -eq $theme){break}
   Start-Sleep -Milliseconds 100
  }while([DateTime]::UtcNow -lt $deadline)
  $surface=(Invoke-Demo theme-surfaces).surfaces
  Assert-Check ($bg.isolatedData -and $browser.startupDisabled -and $browser.releaseText -ceq 'Windows 模式 · V2.0.1.0' -and !$browser.localSelected -and $browser.localAvailable) "isolated login preference disabled and correct footer $theme"
  Assert-Check ($browser.theme -eq $theme -and $browser.themeSetting -eq $theme -and $shell.setting -eq $theme -and $shell.effective -eq $theme -and $browser.appearanceOptionCount -eq 3) "theme $theme"
  $telemetry=(Invoke-Demo status).state
  $system=$telemetry.systemBattery
  if($system){
   Assert-Check ($system.source -ceq 'Windows' -and $system.status -in 'Charging','Discharging','Idle' -and $system.percent -ge 0 -and $system.percent -le 100 -and $browser.systemSource -ceq 'Windows' -and $browser.batteryDetail -like 'Windows*' -and $browser.fill -eq ([string]$system.percent+'%') -and $browser.health -match '待确认' -and !$telemetry.nativeActive -and $null -eq $telemetry.ac -and $telemetry.batteryHealthStatus -eq -1) "separate Windows reading without native grant $theme"
  }else{
   Assert-Check ($browser.fill -eq '0%' -and $browser.health -eq '待确认' -and !$browser.systemSource) "unsupported battery stays unknown $theme"
  }
  Assert-Check ($browser.disabledHardware -and !$browser.connected -and !$browser.modes.Count -and $browser.reason) "unknown native controls stay disabled $theme"
  Assert-Check (!$browser.horizontalOverflow -and !$surface.horizontalOverflow -and $browser.scrollHeight -gt $browser.clientHeight -and $shell.menuItems -ge 3) "layout and tray structure $theme"
  Assert-Check ($browser.batteryTitleColor -eq $browser.textColor -and $browser.batteryTitleColor -ne $browser.batteryBackground) "unknown title uses foreground $theme"
  Save-Picture snapshot "web-$theme.png";Save-Picture shell-snapshot "shell-$theme.png";Save-Picture menu-snapshot "tray-$theme.png"
  $review=Invoke-Demo component-review-snapshot

  $view=$review.view
  Assert-Check ($review.path -eq (Join-Path $test 'component-preview.png') -and $view.status -ceq 'passed' -and !$view.native -and $view.height -gt 150 -and $view.height -lt 600 -and $view.matched -in 0,103 -and $view.rows.Count -eq 6) "real component inspection $theme"
  Assert-Check (!(Invoke-Demo status).state.useLocalComponents -and !(Invoke-Demo status).state.nativeActive) "inspection does not opt in $theme"
  Copy-Item -LiteralPath $review.path -Destination (Join-Path $Evidence "components-$theme.png") -Force
  $surfaces+=[ordered]@{theme=$theme;web=$browser;shell=$shell;controls=$surface;inspection=$view}
 }
 $small=(Invoke-Demo small-layout-check).surfaces
 Assert-Check (!$small.horizontalOverflow) 'minimum window width'
 $null=Invoke-Demo theme-choice-check 2;Start-Sleep -Milliseconds 150
 $system=(Invoke-Demo shell-diagnostics).shell
 Assert-Check ($system.setting -eq 'system' -and (($system.effective -eq 'dark') -eq $system.systemDark)) 'system theme follows Windows'
 $null=Invoke-Demo theme-choice-check 1
 $scroll=(Invoke-Demo scroll-check).scroll
 Assert-Check ($scroll.down -gt 0 -and $scroll.up -lt $scroll.down) 'native wheel scroll moves in both directions'
 $hot=(Invoke-Demo shortcut-surface).surface
 Assert-Check ($hot.lastCard -and $hot.inViewport -and !$hot.disabled) 'Insert control last and accessible'
 if($hot.checked){$null=Invoke-Demo control-check 0 'insert-hotkey'}
 $changed=Invoke-Demo control-check 1 'insert-hotkey'
 Assert-Check ($changed.state.shortcuts.insertEnabled -and !$changed.state.shortcuts.insertRegistered) 'Insert preference saved without capturing key'
 $null=Invoke-Demo toggle;Start-Sleep -Milliseconds 400
 Assert-Check (!(Invoke-Demo status).state.visible) 'tray toggle handler hides window'
 $null=Invoke-Demo toggle;Start-Sleep -Milliseconds 450
 Assert-Check ((Invoke-Demo status).state.visible) 'tray toggle handler restores window'
 $null=Invoke-Demo close-check;Start-Sleep -Milliseconds 400
 Assert-Check (!(Invoke-Demo status).state.visible -and !$run.HasExited) 'close keeps background running'
 Stop-LocalDemo
 $again=Start-LocalDemo '--background'
 Assert-Check ($again.shortcuts.insertEnabled -and !$again.shortcuts.insertRegistered -and $again.theme -eq 'dark' -and !$again.browserCreated) 'preferences survive process restart'
 Stop-LocalDemo
 [ordered]@{dateUtc=[DateTime]::UtcNow.ToString('o');scope='Daily host, isolated data. WPF/WebView2 offscreen; no physical tray clicks or firmware events.';passed=$true;releaseVersion=$bg.releaseVersion;buildVersion=$bg.buildVersion;applicationSha256=(Get-FileHash -LiteralPath $exe).Hash;initialTheme=$bg.theme;assertions=$checks;idleSample=$idle;scroll=@{down=$scroll.down;up=$scroll.up;max=$scroll.max};surfaces=$surfaces;actualHardwareTest=$false;vmTest=$false}|ConvertTo-Json -Depth 14|Set-Content -LiteralPath (Join-Path $Evidence 'Host-Shell.json') -Encoding UTF8
}finally{Stop-LocalDemo}
