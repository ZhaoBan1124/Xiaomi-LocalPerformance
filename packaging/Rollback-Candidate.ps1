param([string]$InstallRoot=$PSScriptRoot)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Ownership.ps1')
. (Join-Path $PSScriptRoot 'Upgrade.ps1')
$lock=Enter-DemoMaintenance
try{
 $target=Get-SafeTarget $InstallRoot
 $record=Read-Owned $target $target
 if($record.schema -ne 3 -or !$record.backup -or $record.backup -notmatch ('^'+[regex]::Escape($target)+'\.backup-[a-f0-9]{32}$')){throw 'No valid adjacent backup.'}
 $backup=Get-SafeTarget $record.backup
 $oldReceipt=Join-Path $backup '.candidate-install.json'
 Assert-PlainPath $oldReceipt
 if($record.previousReceiptHash -notmatch '^[a-f0-9]{64}$' -or (Get-OwnedHash $oldReceipt) -ne $record.previousReceiptHash){throw 'Wrong backup or changed backup receipt.'}
 $prior=Read-Owned $backup $target -CheckBytes
 $oldVersion=Get-DemoVersion $backup
 if($record.previousBuild -cne $oldVersion.ToString() -or $oldVersion -ge [version]$record.buildVersion){throw 'Not the expected earlier version.'}
 Assert-Closed $target
 Assert-Closed $backup
 $report=Join-Path ([IO.Path]::GetTempPath()) ('V2_Demo-'+[Guid]::NewGuid().ToString('N')+'.json')
 try{Test-Launch $backup $report}finally{if(Test-Path -LiteralPath $report){Remove-Item -LiteralPath $report}}
 Assert-Closed $target
 Assert-Closed $backup
 $failed=$target+'.failed-'+[Guid]::NewGuid().ToString('N')
 [IO.Directory]::Move($target,$failed)
 try{[IO.Directory]::Move($backup,$target)}catch{[IO.Directory]::Move($failed,$target);throw}
 if($record.locationCreated -and !$prior.locationHash){Remove-RecordedLocation $record $target}
 Write-Host "Restored verified V2_Demo $oldVersion. Preserved the displaced application and user preferences."
}finally{$lock.ReleaseMutex();$lock.Dispose()}
