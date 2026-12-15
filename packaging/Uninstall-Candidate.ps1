param([string]$InstallRoot=$PSScriptRoot)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Ownership.ps1')
. (Join-Path $PSScriptRoot 'Upgrade.ps1')
$lock=Enter-DemoMaintenance
try{
$target=Get-SafeTarget $InstallRoot
$record=Read-Owned $target $target
Assert-Closed $target
$remove=@();$keep=@();$folders=@{}
foreach($row in @($record.files)+@(@{path='SHA256.json';sha256=$record.catalogHash},@{path='dependency-report.json';sha256=$record.reportHash})){
 $file=Get-ChildPath $target $row.path
 if(Test-Path -LiteralPath $file -PathType Leaf){
  if((Get-OwnedHash $file) -eq $row.sha256){$remove+=$file}else{$keep+=$row.path}
 }
 for($p=[IO.FileInfo]::new($file).Directory;$p -and $p.FullName.Length -gt $target.Length;$p=$p.Parent){$folders[$p.FullName]=$true}
}
if($record.desktopShortcut -and (Test-Path -LiteralPath $record.desktopShortcut)){
 Assert-PlainPath $record.desktopShortcut
 $ws=New-Object -ComObject WScript.Shell
 if($record.shortcutHash -eq (Get-OwnedHash $record.desktopShortcut) -and $ws.CreateShortcut($record.desktopShortcut).TargetPath -eq (Join-Path $target 'LocalPerformance.exe')){Remove-Item -LiteralPath $record.desktopShortcut}
}
if((Get-RunValue) -eq (Get-StartupCommand $target)){Clear-RunValue}
foreach($file in $remove){[IO.File]::Delete($file)}
Remove-RecordedLocation $record $target
[IO.File]::Delete((Join-Path $target '.candidate-install.json'))
foreach($dir in @($folders.Keys|Sort-Object Length -Descending)+@($target)){
 if([IO.Directory]::Exists($dir) -and ![IO.Directory]::GetFileSystemEntries($dir).Length){[IO.Directory]::Delete($dir,$false)}
}
Write-Host "Removed unchanged owned files. Preserved $($keep.Count) changed files, settings and backups."
}finally{$lock.ReleaseMutex();$lock.Dispose()}
