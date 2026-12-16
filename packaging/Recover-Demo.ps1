[CmdletBinding()]
param([Parameter(Mandatory=$true)][ValidateSet('uninstall','rollback')][string]$Mode,[string]$InstallRoot)
$ErrorActionPreference='Stop'
if([Console]::IsOutputRedirected){[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)}
. (Join-Path $PSScriptRoot 'Ownership.ps1')
. (Join-Path $PSScriptRoot 'Upgrade.ps1')
try{
 $target=Resolve-DemoTarget $InstallRoot
 if($target -match '\.(?:backup|failed|stage)-[0-9a-f]{32}(?:\\|$)'){throw 'Select the active V2 installation, not a backup.'}
 $record=Read-Owned $target $target
 if((Get-DemoVersion $target) -gt $demoBuild){throw 'Use the maintenance tools for the installed version.'}
 Assert-Closed $target
 # Trusted scripts come from this verified setup, not a path obtained from another registration.
 if($Mode -eq 'rollback'){
  & (Join-Path $PSScriptRoot 'Rollback-Candidate.ps1') -InstallRoot $target
 }else{
  & (Join-Path $PSScriptRoot 'Uninstall-Candidate.ps1') -InstallRoot $target
 }
 Write-Output 'V2_DEMO_RESULT=RECOVERED'
}catch{
 Write-Output ('V2_DEMO_ERROR='+($_.Exception.Message -split '[\r\n]')[0])
 throw
}
