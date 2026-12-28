# Optional online check against the private GitHub repository. No installation.
# The isolated host must have the expected filename for the real helper PID check.
param([switch]$Local)
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'bin'
$csc=Join-Path $bin 'deps\microsoft.net.compilers.toolset.4.12.0\tasks\net472\csc.exe'
$source=Join-Path $bin 'release\nativePC\HuntMusicMod'
$qa=if($Local){Join-Path (Split-Path -Parent $PSScriptRoot) 'local\qa-updater-host'}else{Join-Path $bin 'hostqa'}
$run=Join-Path $qa ([Guid]::NewGuid().ToString('N'))
$mod=Join-Path $run 'nativePC\HuntMusicMod'
$exe=Join-Path $run 'MonsterHunterWorld.exe'
if(Test-Path -LiteralPath $run){throw 'Existing host directory'}
New-Item -ItemType Directory -Path $mod -Force | Out-Null
foreach($name in 'HuntMusicPlayer.dll','HuntMusicUpdater.exe','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','runtimes\win-x64\native\WebView2Loader.dll'){
    $dest=Join-Path $mod $name
    New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $source $name) -Destination $dest
}
# CLR 4 resolves the host's two WebView2 references beside the fixture EXE.
foreach($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll'){
    Copy-Item -LiteralPath (Join-Path $mod $name) -Destination $run
}
& $csc /nologo /t:exe /platform:x64 "/r:$mod\Microsoft.Web.WebView2.Core.dll" "/r:$mod\Microsoft.Web.WebView2.WinForms.dll" "/out:$exe" "$PSScriptRoot\test-updater-host.cs"
if($LASTEXITCODE){throw 'Compile isolated updater host'}
$info=[Diagnostics.ProcessStartInfo]::new($exe)
$info.WorkingDirectory=$run
$info.CreateNoWindow=$true
$info.UseShellExecute=$false
$info.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$info.RedirectStandardOutput=$true
$info.RedirectStandardError=$true
$info.Environment.Clear()
foreach($key in 'SystemRoot','windir','SystemDrive','ComSpec','TEMP','TMP','ProgramFiles','ProgramFiles(x86)','ProgramW6432','ProgramData','CommonProgramFiles','CommonProgramFiles(x86)','LOCALAPPDATA','APPDATA','USERPROFILE','PROCESSOR_ARCHITECTURE','OS'){
    $value=[Environment]::GetEnvironmentVariable($key)
    if($value){$info.Environment[$key]=$value}
}
$info.Environment['PATH']=Join-Path $env:SystemRoot 'System32'
$probe=[Diagnostics.Process]::Start($info)
try {
    $stdout=$probe.StandardOutput.ReadToEndAsync()
    $stderr=$probe.StandardError.ReadToEndAsync()
    if(!$probe.WaitForExit(60000)){throw 'Updater host timed out'}
    Write-Output $stdout.GetAwaiter().GetResult().TrimEnd()
    if($probe.ExitCode -eq 2){throw 'GitHub networking failed in the anonymous check'}
    if($probe.ExitCode -eq 3){throw 'Anonymous GitHub rate limit reached. Private 404 assertion remains unverified.'}
    if($probe.ExitCode){throw "Unexpected private release status, host code $($probe.ExitCode)"}
} finally {
    if(!$probe.HasExited){$probe.Kill($true);$probe.WaitForExit()}
    $probe.Dispose()
    Write-Output "Isolated updater host stopped"
}
