param([string]$InstallRoot=(Join-Path $env:LOCALAPPDATA "Programs\Xiaomi-LocalPerformance-V2_Demo"),[switch]$NoShortcut)
& (Join-Path $PSScriptRoot "Install-Candidate.ps1") -InstallRoot $InstallRoot -NoShortcut:$NoShortcut
