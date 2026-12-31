# Standalone .NET Framework probes. Supply -WebViewDirectory to add a single
# intercepted about:blank in a fresh local profile. No game or player is loaded.
param(
    [string]$Compiler,
    [string]$OutputDirectory,
    [string]$WebViewDirectory
)
$ErrorActionPreference='Stop'
if(!$Compiler){$Compiler=Get-Variable csc -ValueOnly -ErrorAction SilentlyContinue}
if(!$Compiler){$Compiler=Join-Path $PSScriptRoot 'bin/deps/microsoft.net.compilers.toolset.4.12.0/tasks/net472/csc.exe'}
if(!$OutputDirectory){$OutputDirectory=Join-Path $PSScriptRoot 'bin/testprefs/LightResources'}
$Compiler=(Resolve-Path -LiteralPath $Compiler).Path
$source=Join-Path $PSScriptRoot 'PlayerLightResources142.cs'
$tests=Join-Path $PSScriptRoot 'test-light-resources.cs'
$run=New-Item -ItemType Directory -Force -Path (Join-Path $OutputDirectory ([guid]::NewGuid().ToString('N')))
$refs=@()
if($WebViewDirectory){
    $mod=(Resolve-Path -LiteralPath $WebViewDirectory).Path
    foreach($file in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll'){
        Copy-Item -LiteralPath (Join-Path $mod $file) -Destination $run.FullName
    }
    $refs=@('/define:WITH_WEBVIEW','/r:Microsoft.Web.WebView2.Core.dll','/r:Microsoft.Web.WebView2.WinForms.dll')
}
Push-Location -LiteralPath $run.FullName
try{
    & $Compiler /nologo /platform:x64 /unsafe /optimize /out:ResourceChild142.exe $source $tests @refs
    if($LASTEXITCODE){throw 'Stock sampler compilation failed'}
    & .\ResourceChild142.exe --stock
    if($LASTEXITCODE){throw 'Stock sampler test failed'}

    # Change only the accepted basename in this temporary copy. The fixture
    # exercises real process counters without impersonating a browser process.
    $code=[IO.File]::ReadAllText($source)
    $match='const string WebImage = "msedgewebview2.exe";'
    if([regex]::Matches($code,[regex]::Escape($match)).Count -ne 1){throw 'Image filter changed'}
    $fixture=$code.Replace($match,'const string WebImage = "resourcechild142.exe";')
    [IO.File]::WriteAllText((Join-Path $run.FullName 'Fixture.cs'),$fixture)
    & $Compiler /nologo /platform:x64 /unsafe /optimize /out:ResourceProbe142.exe Fixture.cs $tests
    if($LASTEXITCODE){throw 'Fixture compilation failed'}
    & .\ResourceProbe142.exe --fixture
    if($LASTEXITCODE){throw 'Child process sampler test failed'}
    if($WebViewDirectory){
        & .\ResourceChild142.exe --blank
        if($LASTEXITCODE){throw 'Blank WebView2 sampler test failed'}
    }
}finally{
    Pop-Location
}
