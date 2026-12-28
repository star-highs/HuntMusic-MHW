param([string[]]$Start=@('ne','bi','qq'))
. "$PSScriptRoot/env.ps1"
$test=New-Item -ItemType Directory -Force -Path '.\switchqa'
foreach($name in 'HuntMusicPlayer.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','runtimes\win-x64\native\WebView2Loader.dll'){
    Copy-Item -LiteralPath (Join-Path $pm $name) -Destination $test.FullName -Force
}
Set-Location -LiteralPath $test.FullName
& $csc /nologo /platform:x64 /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /out:SwitchTest.exe "$PSScriptRoot/test-switch-webview.cs"
if($LASTEXITCODE){throw 'Switch harness compilation failed'}
& .\SwitchTest.exe @Start
if($LASTEXITCODE){throw 'Switch harness failed'}
