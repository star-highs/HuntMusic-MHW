# Run after dev/test.ps1. Load old and current lyrics in this test process only.
param(
    [Parameter(Mandatory=$true)][string]$Full140,
    [switch]$MeasureDraw,
    [string]$CjkFont
)
$ErrorActionPreference='Stop'
$archive=(Resolve-Path -LiteralPath $Full140).Path
if ($CjkFont) { $CjkFont=(Resolve-Path -LiteralPath $CjkFont).Path }
. "$PSScriptRoot/env.ps1"
$probe=Join-Path $PWD 'refs'
$config=Join-Path $probe 'test-startup.runtimeconfig.json'
if(!(Test-Path -LiteralPath $config) -or
   !(Test-Path -LiteralPath "$pm/HuntMusicPlayer.dll") -or
   !(Test-Path -LiteralPath "$wm/HuntMusicWorld.dll")){
    throw 'Run dev/build.ps1 and dev/test.ps1 before the optional lyrics check.'
}
$refs='System.Private.CoreLib','System.Runtime','System.Console','System.IO.FileSystem',
      'System.IO.Compression','System.IO.MemoryMappedFiles','System.Numerics.Vectors',
      'System.Runtime.InteropServices','System.Security.Cryptography' |
    ForEach-Object { "/r:$fx\$_.dll" }
$assembly=Join-Path $probe 'test-lyric-compat.dll'
& $csc /nologo /noconfig /nostdlib /platform:x64 /unsafe /optimize $refs "/r:$probe/ImGui.NET.dll" "/r:$probe/SharpPluginLoader.Core.dll" "/out:$assembly" ../test-lyric-compat.cs ../test-range-draw.cs
if ($LASTEXITCODE) { throw 'Lyrics compatibility harness build' }
$inputs=@($archive, "$pm/HuntMusicPlayer.dll", "$wm/HuntMusicWorld.dll")
if ($MeasureDraw) { $inputs+='--measure' }
if ($CjkFont) { $inputs+=@('--cjk',$CjkFont) }
dotnet exec --runtimeconfig $config $assembly @inputs
if ($LASTEXITCODE) { throw 'Lyrics compatibility tests' }
