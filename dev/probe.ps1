$ErrorActionPreference="Stop"
New-Item -ItemType Directory -Force "$PSScriptRoot\bin" | Out-Null
Set-Location $PSScriptRoot
$csc="bin\deps\microsoft.net.compilers.toolset.4.12.0\tasks\net472\csc.exe"
$rt=@("/r:C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.WindowsRuntime.dll")
$rt+= Get-ChildItem C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Runtime* -Recurse -Include System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll | ForEach-Object {"/r:"+$_.FullName}
$rt+= 'Foundation','Media','Storage' | ForEach-Object {"/r:C:\Windows\System32\WinMetadata\Windows.$_.winmd"}
& $csc /nologo /optimize /deterministic /platform:x64 /nowarn:0649 $rt /r:System.Web.Extensions.dll /out:bin/release/nativePC/HuntMusicMod/HuntMusicDesktop.exe Desktop.cs ClientLibrary.cs ClientBar.cs
if($LASTEXITCODE){throw "desktop build failed"}
