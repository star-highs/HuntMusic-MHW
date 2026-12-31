# The optional GPU part needs hardware D3D11 and working WDDM/PDH counters.
param([switch]$OnlyResources)
if(!$csc){. "$PSScriptRoot/env.ps1"}
& $csc /nologo /platform:x64 /optimize /out:GpuProbe.exe "$PSScriptRoot/test-gpu141.cs"
if($LASTEXITCODE){throw 'GPU test compilation failed'}
$mode=if($OnlyResources){'resources'}else{'all'}
& .\GpuProbe.exe "$pm\HuntMusicPlayer.dll" $mode
if($LASTEXITCODE){throw 'GPU counter test failed'}
