param([switch]$SkipBuild,[string]$WebViewBootstrapper)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'Build-Setup.ps1') -SkipBuild:$SkipBuild -WebViewBootstrapper $WebViewBootstrapper
$release=(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'version.txt') -Raw).Trim()
$archive=Join-Path $PSScriptRoot "dist\Xiaomi-LocalPerformance-$release-Source.zip"
$next=$archive+'.'+[Guid]::NewGuid().ToString('N')
try{
 & python -B (Join-Path $PSScriptRoot 'tools\Source-Archive.py') $next
 if($LASTEXITCODE){throw 'Source packaging failed.'}
 if([IO.File]::Exists($archive)){[IO.File]::Replace($next,$archive,($archive+'.previous'),$true)}else{[IO.File]::Move($next,$archive)}
 [IO.File]::WriteAllText($archive+'.sha256',(Get-FileHash -LiteralPath $archive).Hash+'  '+[IO.Path]::GetFileName($archive)+[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
 & python -B (Join-Path $PSScriptRoot 'tools\Audit-Package.py') $archive
 if($LASTEXITCODE){throw 'Package validation failed.'}
}finally{if(Test-Path -LiteralPath $next -PathType Leaf){Remove-Item -LiteralPath $next}}
