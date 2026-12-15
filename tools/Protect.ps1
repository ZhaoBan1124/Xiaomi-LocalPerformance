param([Parameter(Mandatory=$true)][string]$Baseline,[string]$CompareReport)
$ErrorActionPreference='Stop'
function Get-ValueDigest([string]$Text){
 $alg=[Security.Cryptography.SHA256]::Create()
 try{[BitConverter]::ToString($alg.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text))).Replace('-','')}finally{$alg.Dispose()}
}
$items=[ordered]@{}
foreach($pair in @(
 @('Programs\LocalPerformance','LocalPerformance.exe','NativeBridge.dll','App.ico','ui\app.js','ui\index.html'),
 @('LocalPerformance','appearance.json','hotkeys.json'),
 @('LocalPerformance-Candidate','appearance.json','hotkeys.json'),
 @('Programs\Xiaomi-LocalPerformance-Candidate','LocalPerformance.exe','NativeBridge.dll')
)){
 foreach($leaf in $pair[1..($pair.Length-1)]){
  $name=$pair[0]+'\'+$leaf;$file=Join-Path $env:LOCALAPPDATA $name
  $items[$name]=if(Test-Path -LiteralPath $file){(Get-FileHash -LiteralPath $file).Hash}else{'absent'}
 }
}
foreach($key in 'LocalPerformance','LocalPerformance-Candidate','LocalPerformance-V2_Demo'){
 $items["Run/$key"]=Get-ValueDigest ([string](Get-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').GetValue($key,''))
}
foreach($n in 'MiDeviceService','MiService','MiServiceDaemon','XiaomiBusEnumerator','XiaomiEcIo','xiaomisysmon'){
 $p=Get-ItemProperty -LiteralPath "HKLM:\SYSTEM\CurrentControlSet\Services\$n" -ErrorAction SilentlyContinue
 $state=(Get-Service -Name $n -ErrorAction SilentlyContinue).Status
 $items["SCM/$n"]=Get-ValueDigest (@($p.ImagePath,$p.Start,$p.Type,$p.ObjectName,($p.DependOnService -join ','),$state) -join '|')
}
foreach($n in 'XiaomiPCManager','MiService'){
 $k=Get-Item "HKLM:\SOFTWARE\Timi Personal Computing\Update\Clients\$n"
 $items["Clients/$n"]=Get-ValueDigest ($k.GetValue('InstallPath')+'|'+$k.GetValue('Version'))
}
if(!$CompareReport){
 if(Test-Path -LiteralPath $Baseline){throw 'Keep original baseline.'}
 $items|ConvertTo-Json|Set-Content -LiteralPath $Baseline -Encoding UTF8
 Write-Host "Captured $($items.Count) checks locally"
}else{
 $old=Get-Content -LiteralPath $Baseline -Raw|ConvertFrom-Json
 $checks=@(foreach($n in $items.Keys){[ordered]@{scope=$n;unchanged=$items[$n] -ceq $old.$n}})
 $ok=@($checks|Where-Object {!$_.unchanged}).Count -eq 0
 [ordered]@{passed=$ok;checkedUtc=[DateTime]::UtcNow.ToString('o');checks=$checks}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $CompareReport -Encoding UTF8
 if(!$ok){throw 'Protected state changed. Inspect the checks.'}
 Write-Host "All $($checks.Count) protected items unchanged"
}
