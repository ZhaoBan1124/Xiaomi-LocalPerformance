param([string]$Output=(Join-Path $PSScriptRoot 'vm-environment-report.json'))
$ErrorActionPreference='Stop'
$computer=Get-CimInstance Win32_ComputerSystem
if(($computer.Manufacturer+' '+$computer.Model) -notmatch 'VMware'){throw 'Guest only. Do not run on the hardware host.'}
$os=Get-CimInstance Win32_OperatingSystem
$roots=@('C:\Program Files\MI\XiaomiPCManager','C:\Program Files (x86)\MI\XiaomiPCManager','C:\Program Files (x86)\Timi Personal Computing\MiService','C:\ProgramData\MI\MiDeviceService','C:\ProgramData\MI\MiService','C:\ProgramData\MI\MiScenarioRecognition','C:\ProgramData\MI\MiAIBrightness','C:\ProgramData\MI\SvrCModule','C:\ProgramData\Timi Personal Computing\MiService','C:\ProgramData\Timi Personal Computing\XiaomiPCManager')
if(Test-Path -LiteralPath $Output){throw 'Use a fresh report path.'}
$found=@($roots|Where-Object {Test-Path -LiteralPath $_})
$plan=Get-Content (Join-Path $PSScriptRoot 'runtime\deployment-plan.json') -Raw -Encoding UTF8|ConvertFrom-Json
$temp=Join-Path ([IO.Path]::GetTempPath()) ('V2-Demo-check-'+[Guid]::NewGuid().ToString('N')+'.json')
try{
 $p=Start-Process -FilePath (Join-Path $PSScriptRoot 'LocalPerformance.exe') -ArgumentList @('--deployment-review',('"'+$temp+'"')) -WindowStyle Hidden -Wait -PassThru
 $r=Get-Content -LiteralPath $temp -Raw -Encoding UTF8 |ConvertFrom-Json
 $seen=@(Get-Process -Name XiaomiPCManager,XiaomiPcHost,MiService,MiDeviceService,MiAIBrightness,MiScenarioRecognition,OSDUtility -ErrorAction SilentlyContinue|ForEach-Object ProcessName)
 $status=if($p.ExitCode -ne 0 -or $r.packageIntegrity -ne 'verified' -or $r.offlineInspection -ne 'passed'){'invalid-payload'}elseif($found.Count -or $seen.Count -or $r.host.conflicts.Count -or $r.deployment.observedProcessNames.Count){'known-stock-residue'}elseif($r.host.state -ne 'no-known-names' -or $r.deployment.knownDataAbsent -ne $true){'incomplete'}else{'no-known-residue'}
 [ordered]@{capturedUtc=[DateTime]::UtcNow.ToString('o');os=$os.Caption;build=$os.BuildNumber;architecture=$os.OSArchitecture;vmware=$true;knownRootsFound=$found;knownProcessesFound=$seen;preflight=$r;inventory=$status;nativeApproved=$plan.approved;cleanGuestAcceptance=$false;hardwareAcceptance=$false;limitations='Independent review of snapshot, guest state, file/registry traces, service and pipe owners required.'}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath $Output -Encoding UTF8
 if($status -ne 'no-known-residue'){throw "Stop guest tests and review inventory: $status"}
}finally{if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}}
