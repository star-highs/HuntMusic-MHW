param([switch]$OnlyWorld,[switch]$OnlyPlayer,[switch]$Stock)
. "$PSScriptRoot\env.ps1"
if($Stock){
    python ../prepare.py --stock
    if($LASTEXITCODE){throw "prepare stock"}
    $res=$playerAssets | ForEach-Object {"/res:$PWD\review\coop8\$_,"+$_.Substring(4)}
    New-Item -ItemType Directory -Force stock | Out-Null
    & $csc /nologo /t:library /platform:x64 /unsafe /optimize /deterministic /nowarn:0649 "/r:$mod\Microsoft.Web.WebView2.Core.dll" "/r:$mod\Microsoft.Web.WebView2.WinForms.dll" /r:System.Web.Extensions.dll /r:System.Security.dll $res /out:stock\HuntMusicPlayer.dll Stock.cs
    if($LASTEXITCODE){throw "stock compile"}
    return
}
python ../prepare.py
if($LASTEXITCODE){throw "prepare"}
$extras=Get-ChildItem ../Player*.cs | ForEach-Object FullName
$worldExtras=Get-ChildItem ../World*.cs | ForEach-Object FullName
if(!$OnlyPlayer){
# Use a build-only metadata copy to retain the stock plugin's assembly identity.
New-Item -ItemType Directory -Force .\refs | Out-Null
$stockModule=[Mono.Cecil.ModuleDefinition]::ReadModule($asm)
$wanted=($stockModule.AssemblyReferences | Where-Object Name -eq 'ImGui.NET').Version
[IO.File]::WriteAllBytes("$PWD\res_ink27",($stockModule.Resources | Where-Object Name -eq "ink27").GetResourceData())
$stockModule.Dispose()
$im=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$PWD\compat-enter\refs\ImGui.NET.dll")
if($wanted.Build -ne $im.Name.Version.Build -or $wanted.Minor -ne $im.Name.Version.Minor -or $wanted.Major -ne $im.Name.Version.Major){throw 'Incompatible ImGui API'}
$im.Name.Version=$wanted
$im.Write("$PWD\refs\ImGui.NET.dll")
$im.Dispose()
$refs=Get-ChildItem $fx -Filter *.dll |Where-Object Name -match '^(System\.(ComponentModel.Primitives|Private.CoreLib|Runtime|Collections|Runtime.InteropServices|Threading|Numerics.Vectors|Diagnostics.Process|IO.MemoryMappedFiles|Text.RegularExpressions|Linq|Threading.Thread)|netstandard)\.dll$'|ForEach-Object {"/r:"+$_.FullName}
& $csc /nologo /noconfig /nostdlib /t:library /platform:x64 /unsafe /optimize /deterministic /nowarn:SYSLIB0003 $refs /r:refs\ImGui.NET.dll "/r:$loader\SharpPluginLoader.Core.dll" /res:res_ink27,ink27 "/out:$wm\HuntMusicWorld.dll" W.cs ../HudBus.cs $worldExtras
if($LASTEXITCODE){throw "World compile"}
}
if(!$OnlyWorld){
$helper="$pm\HuntMusicUpdater.exe"
& $csc /nologo /platform:x64 /t:exe /optimize /deterministic /r:System.IO.Compression.dll /r:System.Web.Extensions.dll "/out:$helper" Version.cs ../UpdateSource.cs ../UpdateInstall.cs ../UpdateRunner.cs
if($LASTEXITCODE){throw "Updater compile"}
$sha=(Get-FileHash $helper -Algorithm SHA256).Hash
('internal static partial class ReleaseInfo { internal const string HelperSha="'+$sha+'"; }') | Set-Content -Encoding ASCII Helper.cs
$res=$playerAssets | ForEach-Object {"/res:$PWD\$_,"+$_.Substring(4)}
& $csc /nologo /t:library /platform:x64 /unsafe /optimize /deterministic /nowarn:0649 "/r:$mod\Microsoft.Web.WebView2.Core.dll" "/r:$mod\Microsoft.Web.WebView2.WinForms.dll" /r:System.Web.Extensions.dll /r:System.Security.dll $res "/out:$pm\HuntMusicPlayer.dll" P.cs ../HudBus.cs Version.cs Helper.cs $extras
if($LASTEXITCODE){throw "Player compile"}
}
if(!$OnlyWorld){& "$PSScriptRoot\probe.ps1";Set-Location "$PSScriptRoot\bin"}
