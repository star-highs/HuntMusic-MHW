# Run after test.ps1, which stages the game's matched ImGui components.
if (!$csc) { . "$PSScriptRoot/env.ps1" }
& $csc /nologo /platform:x64 /define:PLAYER /out:test-aspect.exe ../test-aspect.cs
if ($LASTEXITCODE) { throw 'Player aspect test build' }
./test-aspect.exe
if ($LASTEXITCODE) { throw 'Player aspect tests' }
$probe = "$PWD/refs"
$libs = 'System.Private.CoreLib','System.Runtime','System.Console','System.Numerics.Vectors','System.IO.MemoryMappedFiles','System.Runtime.InteropServices' |
    ForEach-Object { "/r:$fx\$_.dll" }
& $csc /nologo /noconfig /nostdlib /platform:x64 /unsafe $libs "/r:$probe/ImGui.NET.dll" "/r:$probe/SharpPluginLoader.Core.dll" "/out:$probe/test-aspect.dll" ../test-aspect.cs
if ($LASTEXITCODE) { throw 'World aspect test build' }
dotnet exec --runtimeconfig "$probe/test-startup.runtimeconfig.json" "$probe/test-aspect.dll"
if ($LASTEXITCODE) { throw 'World aspect tests' }
