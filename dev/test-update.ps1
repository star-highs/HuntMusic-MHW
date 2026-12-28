param([string]$StableFixture)
$ErrorActionPreference='Stop'
if($StableFixture){$StableFixture=(Resolve-Path -LiteralPath $StableFixture).Path}
. "$PSScriptRoot/env.ps1"
$dir=(New-Item -ItemType Directory -Force 'updateqa').FullName
# Two version-stamped fixtures. No test-only network or file hooks in the shipped builds.
$mock='[assembly:System.Reflection.AssemblyInformationalVersion("1.4.0")] internal static class Program {static void Main(){}}'
$mock | Set-Content "$dir/example.cs" -Encoding ASCII
foreach($name in 'HuntMusicPlayer.dll','HuntMusicWorld.dll','HuntMusicDesktop.exe','HuntMusicUpdater.exe'){
    $kind=if($name.EndsWith('.exe')){'exe'}else{'library'}
    & $csc /nologo /platform:x64 /deterministic "/t:$kind" "/out:$dir/$name" "$dir/example.cs"
    if($LASTEXITCODE){throw $name}
}
& $csc /nologo /platform:x64 /define:SOURCE_TEST /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /main:UpdateTests "/out:$dir/test-update.exe" Version.cs ../UpdateInstall.cs ../UpdateRunner.cs ../UpdateSource.cs ../test-source.cs ../test-update.cs
if($LASTEXITCODE){throw 'Build updater tests'}
Set-Location $dir
& ./test-update.exe $StableFixture
if($LASTEXITCODE){throw 'Updater tests'}
