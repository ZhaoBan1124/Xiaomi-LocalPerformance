$ErrorActionPreference='Stop'
$packageRoot=$PSScriptRoot
$installRoot=Join-Path $env:LOCALAPPDATA 'Programs\LocalPerformance'
$dataRoot=Join-Path $env:LOCALAPPDATA 'LocalPerformance'
$runtimeNames=@('LocalPerformance.exe','NativeBridge.dll','App.ico','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','ui','WebView2-LICENSE.txt','WebView2-NOTICE.txt','USAGE.zh-CN.md','USAGE.en.md','VALIDATION.zh-CN.md','VALIDATION.en.md','README.md','README.zh-CN.md','CHANGELOG.md','CHANGELOG.zh-CN.md','THIRD_PARTY_NOTICES.md','THIRD_PARTY_NOTICES.zh-CN.md','docs','assets','licenses')
function Get-AppStatus {
 $currentSid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
 $connection=[IO.Pipes.NamedPipeClientStream]::new('.','LocalPerformance.'+$currentSid,[IO.Pipes.PipeDirection]::InOut)
 try{
  $connection.Connect(1500)
  $send=[IO.StreamWriter]::new($connection,[Text.UTF8Encoding]::new($false),1024,$true);$send.AutoFlush=$true
  $receive=[IO.StreamReader]::new($connection,[Text.Encoding]::UTF8,$false,1024,$true)
  $send.WriteLine('{"op":"status"}')
  $readTask=$receive.ReadLineAsync();if(!$readTask.Wait(6000)){throw '状态读取超时'}
  return ($readTask.Result|ConvertFrom-Json)
 }finally{if($receive){$receive.Dispose()};if($send){$send.Dispose()};$connection.Dispose()}
}
Write-Host '正在校验本地性能调度 V1.1.1…'
$manifest=Get-Content -LiteralPath (Join-Path $packageRoot 'SHA256.json') -Raw -Encoding UTF8|ConvertFrom-Json
foreach($entry in $manifest){
 $file=Join-Path $packageRoot $entry.path
 if(!(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.sha256){throw ('文件校验失败：'+$entry.path)}
}
if((Get-Item -LiteralPath (Join-Path $packageRoot 'LocalPerformance.exe')).VersionInfo.FileVersion -ne '1.1.1.0'){throw '版本不匹配'}
$backupRoot=Join-Path $installRoot ('backups\pre-1.1.1-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,6))
New-Item -ItemType Directory -Path $installRoot,$dataRoot -Force|Out-Null
$stop=Start-Process -FilePath (Join-Path $packageRoot 'LocalPerformance.exe') -ArgumentList '--quit' -WindowStyle Hidden -Wait -PassThru
$deadline=[DateTime]::UtcNow.AddSeconds(15)
$currentSession=(Get-Process -Id $PID).SessionId
do{
 $running=@(Get-Process LocalPerformance -ErrorAction SilentlyContinue|Where-Object {$_.SessionId -eq $currentSession})
 if(!$running.Count){break};Start-Sleep -Milliseconds 200
}while([DateTime]::UtcNow -lt $deadline)
if($running.Count){throw '旧版尚未退出，未覆盖程序文件。请关闭旧版后重新安装。'}
New-Item -ItemType Directory -Path $backupRoot -Force|Out-Null
foreach($name in $runtimeNames){$existing=Join-Path $installRoot $name;if(Test-Path -LiteralPath $existing){Copy-Item -LiteralPath $existing -Destination $backupRoot -Recurse -Force}}
try{
 foreach($name in $runtimeNames){Copy-Item -LiteralPath (Join-Path $packageRoot $name) -Destination $installRoot -Recurse -Force}
 $binary=Join-Path $installRoot 'LocalPerformance.exe'
 Start-Process -FilePath $binary -ArgumentList '--background' -WindowStyle Hidden|Out-Null
 $status=$null;$deadline=[DateTime]::UtcNow.AddSeconds(35)
 do{
  try{$status=Get-AppStatus;if($status.ok -and $status.state.appVersion -eq '1.1.1' -and $status.state.modules -eq 5 -and $status.state.nativeUiResourcesReady -and !$status.state.error){break}}catch{}
  Start-Sleep -Milliseconds 250
 }while([DateTime]::UtcNow -lt $deadline)
 if(!$status -or !$status.ok -or $status.state.appVersion -ne '1.1.1' -or $status.state.modules -ne 5 -or !$status.state.nativeUiResourcesReady -or $status.state.error){throw '新程序的原组件检查未通过；备份已保留，请查看原组件安装和应用日志。'}
 $startup=Start-Process -FilePath $binary -ArgumentList '--startup-on' -WindowStyle Hidden -Wait -PassThru
 if($startup.ExitCode -ne 0){throw '开机后台运行设置失败'}
 $shortcutTool=New-Object -ComObject WScript.Shell
 $shortcut=$shortcutTool.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) '本地性能调度.lnk'))
 $shortcut.TargetPath=$binary;$shortcut.WorkingDirectory=$installRoot;$shortcut.IconLocation=(Join-Path $installRoot 'App.ico')+',0';$shortcut.Description='本地性能调度 V1.1.1';$shortcut.Save()
 $record=@{version='1.1.1';installedAt=(Get-Date).ToString('o');path=$installRoot;backup=$backupRoot;status=$status.state}
 $record|ConvertTo-Json -Depth 20|Set-Content -LiteralPath (Join-Path $dataRoot 'installation-1.1.1.json') -Encoding UTF8
 Write-Host ('安装完成：'+$installRoot)
 Write-Host '已保留现有设置，已创建桌面快捷方式，程序正在后台运行。'
 Write-Host ('升级前备份：'+$backupRoot)
}catch{
 Write-Host ('安装未完成。旧版和设置未被清理，备份位置：'+$backupRoot)
 throw
}
