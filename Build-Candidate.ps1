param([switch]$SkipBuild,[string]$WebViewBootstrapper)
$ErrorActionPreference='Stop'
$webPin='AA0D34BC63AE42C4F6164C2EE6ECFDF573004A2D073234EF23394A8D8ADA2577'
if(!$WebViewBootstrapper){$WebViewBootstrapper=Join-Path $PSScriptRoot 'packages\MicrosoftEdgeWebview2Setup.exe'}
if(!(Test-Path -LiteralPath $WebViewBootstrapper -PathType Leaf)){throw 'Supply a local copy of the reviewed Microsoft WebView2 Evergreen Bootstrapper. See docs/BUILD.md.'}
$WebViewBootstrapper=(Resolve-Path -LiteralPath $WebViewBootstrapper).ProviderPath
$sign=Get-AuthenticodeSignature -FilePath $WebViewBootstrapper
if((Get-FileHash -LiteralPath $WebViewBootstrapper).Hash -cne $webPin -or $sign.Status -ne 'Valid' -or
    $sign.SignerCertificate.GetNameInfo([Security.Cryptography.X509Certificates.X509NameType]::SimpleName,$false) -ne 'Microsoft Corporation'){throw 'Unexpected WebView2 bootstrapper.'}
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!$SkipBuild){& (Join-Path $root 'build.ps1')}
& (Join-Path $root 'tools\Prepare-LocalRuntime.ps1') -ValidateOnly
$finder=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs=& $finder -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath|Select-Object -First 1
$compiler=Join-Path $vs 'MSBuild\Current\Bin\Roslyn\csc.exe'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& $compiler /nologo /target:exe /platform:x64 /optimize+ /deterministic ('/out:'+(Join-Path $root 'build\Probe-VendorLoader.exe')) ('/r:'+(Join-Path $root 'build\LocalPerformance.exe')) ('/r:'+(Join-Path $framework 'System.dll')) ('/r:'+(Join-Path $framework 'System.Core.dll')) ('/r:'+(Join-Path $framework 'System.Management.dll')) (Join-Path $root 'packaging\VendorLoaderProbe.cs')
if($LASTEXITCODE -ne 0){throw 'Loader probe build failed.'}
$release=(Get-Content -LiteralPath (Join-Path $root 'version.txt') -Raw).Trim()
$binary=(Get-Item -LiteralPath (Join-Path $root 'build\LocalPerformance.exe')).VersionInfo
if($binary.ProductVersion -cne "$release Demo"){throw 'The application release does not match version.txt.'}
$stamp=[Guid]::NewGuid().ToString('N')
$payload=Join-Path $root ('artifacts\payload-'+$stamp)
[IO.Directory]::CreateDirectory($payload)|Out-Null
[IO.Directory]::CreateDirectory((Join-Path $root 'dist'))|Out-Null
function Copy-Payload([string]$rel,[string]$from){
 $path=Join-Path $payload $rel
 if((Get-Item -LiteralPath $from).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'No redirected input.'}
 [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))|Out-Null
 [IO.File]::Copy($from,$path)
}
foreach($name in 'LocalPerformance.exe','NativeBridge.dll','App.ico','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll','Probe-VendorLoader.exe'){
 Copy-Payload $name (Join-Path $root "build\$name")
}
foreach($name in 'README.md','README.zh-CN.md','THIRD_PARTY_NOTICES.md','THIRD_PARTY_NOTICES.zh-CN.md','CHANGELOG.md','CHANGELOG.zh-CN.md','version.txt',
 'assets/App.ico','assets/App.png','assets/language-en-active.svg','assets/language-en.svg','assets/language-zh-CN.svg','assets/language-zh-CN-inactive.svg',
 'licenses/WebView2-LICENSE.txt','licenses/WebView2-NOTICE.txt','ui/app.css','ui/app.js','ui/theme.css','ui/index.html','ui/modes.js','ui/xiaomi-scroll.css',
 'docs/COMPATIBILITY.md','docs/COMPATIBILITY.zh-CN.md','docs/CALL_CHAIN.md','docs/CALL_CHAIN.zh-CN.md',
 'docs/ARCHITECTURE.md','docs/ARCHITECTURE.zh-CN.md','docs/VALIDATION.md','docs/VALIDATION.zh-CN.md',
 'docs/BUILD.md','docs/BUILD.zh-CN.md','docs/RELEASE_NOTES.md','docs/RELEASE_NOTES.zh-CN.md',
 'docs/CANDIDATE_DEPENDENCIES.md','docs/CANDIDATE_DEPENDENCIES.zh-CN.md','docs/CANDIDATE_INSTALL.md','docs/CANDIDATE_INSTALL.zh-CN.md','docs/CANDIDATE_TEST_REPORT.md','docs/CANDIDATE_TEST_REPORT.zh-CN.md','docs/COMPONENTS.csv','catalog/notebooks.json',
 'runtime/vendor-manifest.json','runtime/deployment-plan.json'){
 Copy-Payload $name (Join-Path $root $name)
}
$m=Get-Content (Join-Path $root 'catalog\vendor-manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json
foreach($item in $m.files){Copy-Payload ('runtime/'+$item.destination) (Join-Path $root ('runtime/'+$item.destination))}
foreach($name in 'Ownership.ps1','Upgrade.ps1','Recover-Demo.ps1','Install-Candidate.ps1','Rollback-Candidate.ps1','Uninstall-Candidate.ps1','Check-VM.ps1'){
 Copy-Payload $name (Join-Path $root "packaging\$name")
}
$zip=Join-Path $root 'artifacts\CandidatePayload.zip'
$packer=Join-Path $root 'artifacts\PackPayload.exe'
& $compiler /nologo /target:exe /platform:x64 /optimize+ /deterministic ('/out:'+$packer) ('/r:'+(Join-Path $framework 'System.dll')) ('/r:'+(Join-Path $framework 'System.Core.dll')) ('/r:'+(Join-Path $framework 'System.IO.Compression.dll')) (Join-Path $root 'packaging\PackPayload.cs')
if($LASTEXITCODE){throw 'Cannot compile deterministic payload packer.'}
$next=$zip+'.'+$stamp
& $packer $payload $next
if($LASTEXITCODE){throw 'Cannot pack payload.'}
if(Test-Path -LiteralPath $zip){[IO.File]::Replace($next,$zip,($zip+'.previous'),$true)}else{[IO.File]::Move($next,$zip)}
$pin=Join-Path $root 'artifacts\PayloadPin.cs'
[IO.File]::WriteAllText($pin,('static class PayloadPin {internal const string WebView="'+$webPin+'";internal const string Digest="'+(Get-FileHash $zip).Hash+'";}'))
$output=Join-Path $root "dist\Xiaomi-LocalPerformance-$release-Demo-Setup.exe"
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /deterministic ('/out:'+$output) ('/win32icon:'+(Join-Path $root 'assets\App.ico')) ('/resource:'+$zip+',CandidatePayload') ('/resource:'+$WebViewBootstrapper+',WebView2Bootstrapper') ('/resource:'+(Join-Path $root 'assets\App.png')+',SetupImage') ('/r:'+(Join-Path $framework 'System.dll')) ('/r:'+(Join-Path $framework 'System.Windows.Forms.dll')) ('/r:'+(Join-Path $framework 'System.IO.Compression.dll')) ('/resource:'+(Join-Path $root 'catalog\notebooks.json')+',NotebookCatalog') ('/r:'+(Join-Path $framework 'System.Core.dll')) ('/r:'+(Join-Path $framework 'System.Web.Extensions.dll')) ('/r:'+(Join-Path $framework 'System.Management.dll')) ('/r:'+(Join-Path $framework 'System.Drawing.dll')) (Join-Path $root 'src\NotebookGate.cs') (Join-Path $root 'packaging\SetupWindow.cs') (Join-Path $root 'packaging\SetupBootstrap.cs') (Join-Path $root 'src\ReleaseIdentity.cs') $pin
if($LASTEXITCODE -ne 0){throw 'Setup build failed.'}
$bootstrap=(Get-Item -LiteralPath $output).VersionInfo
if($bootstrap.FileVersion -cne $binary.FileVersion -or $bootstrap.ProductVersion -cne "$release Demo"){throw 'Inconsistent setup identity.'}
$hash=(Get-FileHash -LiteralPath $output).Hash
[IO.File]::WriteAllText($output+'.sha256',$hash+'  '+[IO.Path]::GetFileName($output)+[Environment]::NewLine,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText((Join-Path $root 'artifacts\last-payload.txt'),$payload,[Text.UTF8Encoding]::new($false))
Write-Host ('Built local-only demo setup: '+$output)
