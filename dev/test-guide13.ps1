. "$PSScriptRoot/env.ps1"
$qa=New-Item -ItemType Directory -Force -Path '.\guideqa'
foreach($name in 'HuntMusicPlayer.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','runtimes\win-x64\native\WebView2Loader.dll'){
    Copy-Item -LiteralPath (Join-Path $pm $name) -Destination $qa.FullName -Force
}
Set-Location -LiteralPath $qa.FullName
& $csc /nologo /platform:x64 /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /out:GuideTest.exe "$PSScriptRoot/test-guide13.cs"
if($LASTEXITCODE){throw 'Guide harness compilation failed'}
& .\GuideTest.exe
if($LASTEXITCODE){throw 'Guide WebView2 regression failed'}
