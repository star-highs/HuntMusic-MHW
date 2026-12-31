# Run in an isolated directory after build.ps1. -Base reads the local v1.4.0
# Update, or an extracted Player DLL verified against that release's SHA-256.
param(
    [Alias('Base')][switch]$Baseline,
    [string]$BasePlayer,
    [ValidateRange(1,100)][int]$Count=20,
    [ValidateRange(0,7200)][int]$Seconds=0,
    [ValidateSet('all','menu','opening','qq','qq-auto','audio','idle','assets','guards')][string]$Scene='all',
    [switch]$Trace,
    [switch]$Light,
    [switch]$Qhd,
    [switch]$ProbeStall,
    [switch]$Timeline,
    [switch]$Animation,
    [Alias('Name')][string]$RunName=''
)
if($BasePlayer){$BasePlayer=(Resolve-Path -LiteralPath $BasePlayer).Path;$Baseline=$true}
if($Baseline -and ($Trace -or $Light -or $Scene -eq 'guards')){throw 'Trace, light and guards require the candidate Player'}
if(($Trace -and $Light) -or ($ProbeStall -and !$Light)){throw 'Use one recording mode. ProbeStall requires Light.'}
if($Scene -eq 'assets' -and ($Trace -or $Light -or $Animation -or $Seconds -or $Timeline -or $Qhd)){throw 'Assets runs only offline CPU and file fixtures'}
. "$PSScriptRoot/env.ps1"
$kind=if($Baseline){'baseline'}else{'candidate'}
if(!$RunName){$RunName="$kind-$(Get-Date -Format yyyyMMdd-HHmmss)"}
if($RunName -notmatch '^[A-Za-z0-9_-]+$'){throw 'Unsafe benchmark name'}
$qa=Join-Path $PWD "perf/$RunName"
if(Test-Path -LiteralPath $qa){throw "Choose a fresh benchmark directory. $qa already exists"}
if($Scene -ne 'assets' -and [IO.Path]::GetPathRoot($qa) -eq [IO.Path]::GetPathRoot([Environment]::SystemDirectory)){
    throw 'The stock Player mirrors JPEG frames only from a non-system drive. Build and run this benchmark there.'
}
[void](New-Item -ItemType Directory -Path $qa)
foreach($file in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll'){
    Copy-Item -LiteralPath (Join-Path $pm $file) -Destination $qa
}
$dll=Join-Path $qa 'HuntMusicPlayer.dll'
if($Baseline){
    if($BasePlayer){
        Copy-Item -LiteralPath $BasePlayer -Destination $dll
    }else{
        $zip=[IO.Compression.ZipFile]::OpenRead("$PSScriptRoot/../release/v1.4.0/HuntMusic-MHW-v1.4.0-Update.zip")
        try{[IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('nativePC/HuntMusicMod/HuntMusicPlayer.dll'),$dll)}
        finally{$zip.Dispose()}
    }
    if((Get-FileHash $dll).Hash -ne '9ab1e4dec18547cd827d4ec97e075c73a68027fa6f14c6977681bf96812aab24'){throw 'Unexpected v1.4.0 Player'}
}else{
    Copy-Item -LiteralPath (Join-Path $pm 'HuntMusicPlayer.dll') -Destination $dll
}
Set-Location -LiteralPath $qa
if($Trace -or $Light){
    [void](New-Item -ItemType Directory -Path 'nativePC/HuntMusicMod')
    $marker=if($Light){'trace'}else{'perf'}
    $marker | Set-Content -Encoding ascii 'nativePC/HuntMusicMod/quest-diagnostics.txt'
}
& $csc /nologo /optimize /platform:x64 /main:PerfBench /r:System.Web.Extensions.dll /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /out:PerfBench.exe "$PSScriptRoot/test-switch-webview.cs" "$PSScriptRoot/test-perf.cs" "$PSScriptRoot/test-perf-assets.cs"
if($LASTEXITCODE){throw 'Performance harness compilation failed'}
& .\PerfBench.exe $Count $Seconds $Scene ([int]$Animation.IsPresent) ([int]$Timeline.IsPresent) ([int]$Qhd.IsPresent) ([int]$ProbeStall.IsPresent) ([int]$Light.IsPresent)
if($LASTEXITCODE){throw 'Performance harness failed'}
Write-Output "PASS $kind $((Get-FileHash $dll).Hash) $qa/result.json"
