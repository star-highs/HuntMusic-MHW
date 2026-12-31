# After build.ps1. Only the two DLLs are read from NativePC. Every marker,
# log and compiled test lives in a fresh directory under dev/bin/testprefs.
param(
    [string]$NativePC = "$PSScriptRoot/bin/release/nativePC",
    [ValidateSet('all','modes','perf','quiet','gap','callback','burst','sustained','disconnect','retention','replace','cost','framework')]
    [string]$Scenario='all'
)
$ErrorActionPreference='Stop'
$bin=(Resolve-Path -LiteralPath $NativePC).Path
$player=(Resolve-Path -LiteralPath "$bin/HuntMusicMod/HuntMusicPlayer.dll").Path
$world=(Resolve-Path -LiteralPath "$bin/plugins/CSharp/HuntMusicWorld.dll").Path
if(!$csc){ . "$PSScriptRoot/env.ps1" }
$qa=Join-Path $PSScriptRoot ("bin/testprefs/stutter-"+[guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $qa)
$refs='System.Private.CoreLib','System.Runtime','System.Console','System.Collections','System.Threading',
      'System.IO.FileSystem','System.Threading.Thread','System.Linq','System.Text.RegularExpressions' |
    ForEach-Object { "/r:$fx\$_.dll" }
$source=Join-Path $PSScriptRoot 'test-stutter.cs'
Push-Location -LiteralPath $qa
try {
    & $csc /nologo /noconfig /nostdlib /platform:x64 /optimize $refs /out:stutter.dll $source
    if($LASTEXITCODE){throw 'Build the combined World and Player monitor test'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' |
        Set-Content stutter.runtimeconfig.json -Encoding ascii
    & $csc /nologo /platform:x64 /optimize /define:FRAMEWORK /out:framework.exe $source
    if($LASTEXITCODE){throw 'Build the Framework Player monitor test'}
    # A new process per case also isolates PID-bound channels and delayed writers.
    foreach($case in 'modes','perf','quiet','gap','callback','burst','sustained','disconnect','retention','replace','cost'){
        if($Scenario -ne 'all' -and $Scenario -ne $case){continue}
        dotnet .\stutter.dll $case $player $world
        if($LASTEXITCODE){throw "Stutter monitor case failed: $case in $qa"}
    }
    if($Scenario -in 'all','framework'){
        $hostfxr=(Resolve-Path -LiteralPath "$fx/../../../host/fxr/$(Split-Path -Leaf $fx)/hostfxr.dll").Path
        & .\framework.exe framework $player $world $hostfxr
        if($LASTEXITCODE){throw "Framework Player test failed in $qa"}
    }
    Write-Output "PASS stutter monitor fixtures $qa"
} finally { Pop-Location }
