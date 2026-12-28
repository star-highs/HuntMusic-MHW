# Exercise the packaged ImGui and SPL interfaces in a separate process without a game or GPU.
if(!$csc){. "$PSScriptRoot/env.ps1"}
$probe = "$PWD/refs"
# env.ps1 has verified and staged the native ImGui library and AR3 Core.
$libs='System.Private.CoreLib','System.Runtime','System.Console','System.IO.MemoryMappedFiles','System.Threading.Thread','System.Collections','System.Runtime.InteropServices' | ForEach-Object {"/r:$fx\$_.dll"}
& $csc /nologo /noconfig /nostdlib /platform:x64 /unsafe $libs "/r:$probe/ImGui.NET.dll" "/r:$probe/SharpPluginLoader.Core.dll" "/out:$probe/test-startup.dll" ../test-startup.cs
if($LASTEXITCODE){throw 'startup test build'}
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}'|Set-Content "$probe/test-startup.runtimeconfig.json"
dotnet "$probe/test-startup.dll"
if($LASTEXITCODE){throw 'startup tests'}
