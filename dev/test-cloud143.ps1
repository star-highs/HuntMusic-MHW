# Offline WebView2 integration. Reads a locally built Player.
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot bin
$pm=Join-Path $bin 'release/nativePC/HuntMusicMod'
$csc=Join-Path $bin 'deps/microsoft.net.compilers.toolset.4.12.0/tasks/net472/csc.exe'
$qa=(New-Item -ItemType Directory -Path (Join-Path $bin 'cloud143') -Force).FullName
foreach($name in 'HuntMusicPlayer.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll'){
    Copy-Item -LiteralPath (Join-Path $pm $name) -Destination $qa -Force
}
Push-Location -LiteralPath $qa
try{
    & $csc /nologo /platform:x64 /main:CloudProbe143 /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /out:CloudProbe143.exe "$PSScriptRoot/test-switch-webview.cs" "$PSScriptRoot/test-cloud143.cs" "$PSScriptRoot/test-cloud-stream143.cs"
    if($LASTEXITCODE){throw 'Compile cloud test'}
    & .\CloudProbe143.exe
    if($LASTEXITCODE){throw 'Cloud integration'}
}finally{Pop-Location}
