param([switch]$SkipBuild)
$ErrorActionPreference="Stop"
& (Join-Path $PSScriptRoot "Build-Candidate.ps1") -SkipBuild:$SkipBuild
