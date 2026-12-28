# Run after test-startup.ps1, which extracts the matching native and managed ImGui libraries.
if(!$csc){. "$PSScriptRoot/env.ps1"}
$probe="$PWD/refs"
$libs='System.Private.CoreLib','System.Runtime','System.Console','System.Numerics.Vectors' | ForEach-Object {"/r:$fx\$_.dll"}
& $csc /nologo /noconfig /nostdlib /platform:x64 /unsafe $libs "/r:$probe/ImGui.NET.dll" "/out:$probe/test-hud-draw.dll" ../test-hud-draw.cs
if($LASTEXITCODE){throw 'build HUD draw tests'}
dotnet exec --runtimeconfig "$probe/test-startup.runtimeconfig.json" "$probe/test-hud-draw.dll"
if($LASTEXITCODE){throw 'HUD draw tests'}
