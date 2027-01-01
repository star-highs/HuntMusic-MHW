# Run after build.ps1. No game, account or DirectX device is required.
param([Alias('Base')][switch]$Baseline,[string]$BaseWorld)
if($BaseWorld){$BaseWorld=(Resolve-Path -LiteralPath $BaseWorld).Path;$Baseline=$true}
if(!$csc){. "$PSScriptRoot/env.ps1"}
$probe="$PWD/refs"
$libs='System.Private.CoreLib','System.Runtime','System.Console','System.IO.MemoryMappedFiles','System.Threading.Thread','System.Collections','System.Runtime.InteropServices','System.Numerics.Vectors','System.IO.FileSystem' | ForEach-Object {"/r:$fx\$_.dll"}
& $csc /nologo /noconfig /nostdlib /platform:x64 /unsafe $libs "/r:$probe/ImGui.NET.dll" "/r:$probe/SharpPluginLoader.Core.dll" "/out:$probe/test-perf-world.dll" ../test-perf-world.cs ../test-first-verse.cs
if($LASTEXITCODE){throw 'build performance regression tests'}
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' | Set-Content "$probe/test-perf-world.runtimeconfig.json"
$run=@()
if($Baseline){
    if(!$BaseWorld){
        $BaseWorld=Join-Path $probe ("perf140-"+[guid]::NewGuid().ToString('N')+".dll")
        $zip=[IO.Compression.ZipFile]::OpenRead("$PSScriptRoot/../release/v1.4.0/HuntMusic-MHW-v1.4.0-Update.zip")
        try{[IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('nativePC/plugins/CSharp/HuntMusicWorld.dll'),$BaseWorld)}
        finally{$zip.Dispose()}
    }
    if((Get-FileHash $BaseWorld).Hash -ne 'b2825dc67d413d0879cb9ac015a9969c84eb14c9aa7c409fe0dd9e811d7e26f6'){throw 'Unexpected v1.4.0 World'}
    $run=@($BaseWorld)
}
dotnet "$probe/test-perf-world.dll" @run
if($LASTEXITCODE){throw 'World performance regression failed'}
