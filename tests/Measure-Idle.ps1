# Run in an unused disposable V2 payload directory only. Never touch an existing session.
param([Parameter(Mandatory=$true)][string]$Folder,[Parameter(Mandatory=$true)][string]$Evidence)
$ErrorActionPreference='Stop'
$payload=[IO.Path]::GetFullPath($Folder)
$exe=Join-Path $payload 'LocalPerformance.exe'
if((Split-Path $payload -Leaf) -notmatch '^payload-[0-9a-f]{32}$' -or (Test-Path (Join-Path $payload 'test-data'))){throw 'New staging directory required.'}
if((Get-Content -LiteralPath "$payload\version.txt" -Raw).Trim() -cne 'V2.0.1.0'){throw 'Wrong build.'}
$manifest=Get-Content -LiteralPath "$payload\SHA256.json" -Raw -Encoding utf8|ConvertFrom-Json
$known=($manifest|Where-Object path -eq 'LocalPerformance.exe').sha256
if((Get-FileHash -LiteralPath $exe).Hash -ne $known){throw 'Application version mismatch.'}
$pipeName='LocalPerformance.V2_Demo.'+[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
if([IO.Directory]::GetFiles('\\.\pipe\') -contains "\\.\pipe\$pipeName"){throw 'An existing demo session is running.'}
function Read-DemoReply([string]$Operation){
 if($proc.HasExited -or $proc.MainModule.FileName -ne $exe){throw 'Test process no longer running.'}
 $pipe=[IO.Pipes.NamedPipeClientStream]::new('.',$pipeName,[IO.Pipes.PipeDirection]::InOut,[IO.Pipes.PipeOptions]::Asynchronous)
 try{
  $pipe.Connect(8000)
  $line=(@{op=$Operation}|ConvertTo-Json -Compress)+[char]10
  $message=[Text.Encoding]::UTF8.GetBytes($line)
  $pipe.Write($message,0,$message.Length)
  $pipe.Flush()
  $task=([IO.StreamReader]::new($pipe)).ReadLineAsync()
  if(!$task.Wait(8000)){throw 'Timeout waiting for test process.'}
  $result=$task.Result|ConvertFrom-Json
  if(!$result.ok){throw 'Request rejected.'}
  return $result.state
 }finally{$pipe.Dispose()}
}
$proc=Start-Process -FilePath $exe -ArgumentList '--isolated-data','--background' -WindowStyle Hidden -WorkingDirectory $payload -PassThru
try{
 $first=Read-DemoReply 'status'
 for($i=0;$i -lt 50 -and $first.connecting;$i++){Start-Sleep -Milliseconds 200;$first=Read-DemoReply 'status'}
 if($first.error -or $first.connecting -or $first.useLocalComponents -or $first.nativeActive -or $first.visible -or $first.browserCreated -or $first.windowCreated){throw 'Unexpected startup state.'}
 $watch=[Diagnostics.Stopwatch]::StartNew()
 $proc.Refresh()
 $cpu=$proc.TotalProcessorTime
 $data=@(for($i=0;$i -le 12;$i++){
  if($i){Start-Sleep -Seconds 10}
  $proc.Refresh()
  if($proc.HasExited){throw 'Exited during idle observation.'}
  $mods=@($proc.Modules|ForEach-Object FileName)
  if(!$mods.Count){throw 'Cannot observe process modules.'}
  $unexpected=@($mods|Where-Object {$_ -match '\\(SvrCModule|NativeBridge)\.dll$|\\runtime\\vendor\\|\\MI\\XiaomiPCManager\\|\\Timi Personal Computing\\MiService\\'}).Count
  [ordered]@{second=[Math]::Round($watch.Elapsed.TotalSeconds,2);cpuMs=[Math]::Round(($proc.TotalProcessorTime-$cpu).TotalMilliseconds,2)
   workingSetMiB=[Math]::Round($proc.WorkingSet64/1MB,1);privateMiB=[Math]::Round($proc.PrivateMemorySize64/1MB,1)
   handles=$proc.HandleCount;threads=$proc.Threads.Count;unexpectedModuleCount=$unexpected}
 })
 $last=Read-DemoReply 'status'
 if($data.Count -ne 13 -or $data[-1].second -lt 120 -or @($data|Where-Object unexpectedModuleCount -gt 0).Count -or $last.nativeActive -or $last.browserCreated -or $last.windowCreated -or $last.visible){throw 'Unexpected activity in sample.'}
 $record=[ordered]@{passed=$true;capturedUtc=[DateTime]::UtcNow.ToString('o');applicationSha256=$known
  scope='One isolated background session of the V2.0.1.0. Sampled every ten seconds with no intermediate RPC. Window and WebView checked at start and finish. No inference about all-day usage, transient loads, hardware polling or a active OEM connection.'
  windowCreatedAtStart=$first.windowCreated;windowCreatedAtEnd=$last.windowCreated;webViewAtStart=$first.browserCreated;webViewAtEnd=$last.browserCreated
  elapsedSeconds=$data[-1].second;cpuMilliseconds=$data[-1].cpuMs;workingSetLowMiB=($data.workingSetMiB|Measure-Object -Minimum).Minimum
  workingSetHighMiB=($data.workingSetMiB|Measure-Object -Maximum).Maximum;samples=$data}
}finally{
 if(!$proc.HasExited){$null=Read-DemoReply 'quit';if(!$proc.WaitForExit(12000) -or $proc.ExitCode -ne 0){throw 'Failed to quit isolated test.'}}
}
$record|ConvertTo-Json -Depth 7|Set-Content -LiteralPath $Evidence -Encoding UTF8
$record|Select-Object passed,elapsedSeconds,cpuMilliseconds,workingSetLowMiB,workingSetHighMiB
