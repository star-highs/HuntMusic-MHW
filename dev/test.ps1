. "$PSScriptRoot\env.ps1"
$refs='System.Private.CoreLib','System.Runtime','System.Console','System.IO.FileSystem','System.Numerics.Vectors' | ForEach-Object {"/r:$fx\$_.dll"}
& $csc /nologo /noconfig /nostdlib /platform:x64 $refs /out:test-world.dll ../test-world.cs
if ($LASTEXITCODE){throw 'build tests'}
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}'|Set-Content test-world.runtimeconfig.json
dotnet test-world.dll
if($LASTEXITCODE){ throw "world tests" }
& "$PSScriptRoot/test-startup.ps1"
& "$PSScriptRoot/test-hud-draw.ps1"
& "$PSScriptRoot/test-perf-world.ps1"
python -X utf8 "$PSScriptRoot/test-perf-report.py"
if($LASTEXITCODE){throw 'Performance report'}
node "$PSScriptRoot/test-perf-view.cjs" --data
if($LASTEXITCODE){throw 'Offline performance viewer'}
& "$PSScriptRoot/test-aspect.ps1"
& $csc /nologo /platform:x64 /out:test-player.exe ../test-player.cs
if($LASTEXITCODE){throw "test build"}
./test-player.exe
if($LASTEXITCODE){throw "player tests"}
node "$PSScriptRoot/coop142-test.cjs"
if($LASTEXITCODE){throw "Multiplayer clock and queue tests"}
node "$PSScriptRoot/netease142-test.cjs"
if($LASTEXITCODE){throw "NetEase route and deadline tests"}
node "$PSScriptRoot/heart143-test.cjs"
if($LASTEXITCODE){throw "Cloud favorite controls and sync"}
node "$PSScriptRoot/recover143-test.cjs"
if($LASTEXITCODE){throw "Cloud preload and official player fallback"}
node ../library-test.cjs
if($LASTEXITCODE){throw "library tests"}
node ../wish-bili-test.cjs
if($LASTEXITCODE){throw "video request tests"}
node ../bili-favorites-test.cjs
if($LASTEXITCODE){throw "Bilibili created and followed directories"}
node ../bili-history-test.cjs
if($LASTEXITCODE){throw "Bilibili history and watch later tests"}
& $csc /nologo /platform:x64 /out:test-pipe.exe ../test-pipe.cs
if($LASTEXITCODE){throw "desktop pipe test build"}
& $csc /nologo /platform:x64 /out:test-hud.exe ../test-hud.cs
if($LASTEXITCODE){throw "build HUD tests"}
./test-hud.exe
if($LASTEXITCODE){throw "HUD tests"}
node ../hud-next-test.cjs
if($LASTEXITCODE){throw "HUD next track tests"}
& $csc /nologo /noconfig /nostdlib /platform:x64 $refs /out:test-lyric-layout.dll ../test-lyric-layout.cs
if($LASTEXITCODE){throw "build lyric layout tests"}
dotnet exec --runtimeconfig test-world.runtimeconfig.json test-lyric-layout.dll
if($LASTEXITCODE){throw "lyric layout tests"}
& $csc /nologo /platform:x64 /r:System.Web.Extensions.dll /out:test-client-art.exe ../test-client-art.cs
if($LASTEXITCODE){throw "build client artwork tests"}
./test-client-art.exe
if($LASTEXITCODE){throw "client artwork tests"}
node ../wish-rank-test.cjs
if($LASTEXITCODE){throw "request matching tests"}
& $csc /nologo /platform:x64 /nowarn:0649 /r:System.Web.Extensions.dll /out:test-wish-host.exe ../PlayerWishes.cs ../test-wish-host.cs
if($LASTEXITCODE){throw "build dual-source host tests"}
./test-wish-host.exe
if($LASTEXITCODE){throw "dual-source host tests"}
node ../audio13-test.cjs
if($LASTEXITCODE){throw 'QQ audio tests'}
& $csc /nologo /platform:x64 /out:test-audio13.exe ../test-audio13.cs
if($LASTEXITCODE){throw 'relay tests build'}
./test-audio13.exe
if($LASTEXITCODE){throw 'relay tests'}
