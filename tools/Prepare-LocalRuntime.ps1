[CmdletBinding()]
param([switch]$ValidateOnly)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$runtime=Join-Path $root 'runtime'
$catalog=Join-Path $root 'catalog'
$src=[IO.File]::ReadAllText((Join-Path $root 'src\CandidateRuntime.cs'))
$meta=@('vendor-manifest.json','deployment-plan.json')
foreach($name in $meta){
 $pin=if($name -eq $meta[0]){'CatalogHash'}else{'PlanHash'}
 $hash=(Get-FileHash -LiteralPath (Join-Path $catalog $name)).Hash
 if($src -notmatch ($pin+'="'+$hash+'"')){throw "Unreviewed catalog or plan: $name"}
}
function Assert-RealFile([string]$File,[string]$Digest){
 if(!(Test-Path -LiteralPath $File -PathType Leaf)){throw "Missing $File"}
 for($p=[IO.FileInfo]::new($File);$p;){
  if($p.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Refusing redirection: $File"}
  if($p -is [IO.FileInfo]){$p=$p.Directory}else{$p=$p.Parent}
 }
 if((Get-FileHash -LiteralPath $File).Hash -ne $Digest){throw "Version/hash mismatch: $File"}
}
$m=Get-Content -LiteralPath (Join-Path $catalog $meta[0]) -Raw -Encoding UTF8|ConvertFrom-Json
if($m.runtimeApproved -or $m.candidate -cne 'V2_Demo' -or (Get-Content (Join-Path $root 'version.txt') -Raw).Trim() -cnotmatch '^V2\.\d+\.\d+\.[1-9]\d*$'){throw 'Version or policy mismatch'}
$stage=$runtime+'.stage-'+[Guid]::NewGuid().ToString('N')
$create=!(Test-Path -LiteralPath $runtime)
if($create -and $ValidateOnly){throw 'Run Prepare-LocalRuntime.ps1 on a matching development host.'}
if($create){[IO.Directory]::CreateDirectory($stage)|Out-Null}
$seen=@{}
foreach($f in $m.files){
 $rel=$f.destination
 if($seen.ContainsKey($rel) -or $rel -notmatch '^vendor/(pcmanager|service)/[a-z0-9_./-]+$' -or $rel.Contains('..')){throw "Invalid destination $rel"}
 $seen[$rel]=$true
 if($create){
  $from=Join-Path $m.sourceRoots.($f.sourceRoot) $f.sourceRelativePath
  Assert-RealFile $from $f.sha256
  $to=Join-Path $stage $rel
  [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))|Out-Null
  [IO.File]::Copy($from,$to)
 }else{$to=Join-Path $runtime $rel}
 Assert-RealFile $to $f.sha256
}
foreach($name in $meta){
 $from=Join-Path $catalog $name
 if($create){[IO.File]::Copy($from,(Join-Path $stage $name))}
 else{Assert-RealFile (Join-Path $runtime $name) (Get-FileHash -LiteralPath $from).Hash}
}
if($create){[IO.Directory]::Move($stage,$runtime)}
$dirs=[Collections.Generic.Stack[string]]::new();$dirs.Push($runtime)
while($dirs.Count){
 foreach($node in Get-ChildItem -LiteralPath $dirs.Pop() -Force){
  if($node.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected runtime entry'}
  $rel=$node.FullName.Substring($runtime.Length+1).Replace('\','/')
  if($node.PSIsContainer){$dirs.Push($node.FullName)}elseif(!$seen.ContainsKey($rel) -and $rel -notin $meta){throw "Unexpected file: $rel"}
 }
}
Write-Host "Pinned local runtime verified ($($seen.Count) vendor files). No catalog pins updated."
