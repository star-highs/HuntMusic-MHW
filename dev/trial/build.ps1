#requires -Version 7.0
# Local one-use bridge only. Never bundle these files in a normal Full/Update ZIP.
$ErrorActionPreference='Stop'
$src=$PSScriptRoot
. "$src\..\env.ps1"
$target='1.4.0-rc.2'
$old='1.4.0-rc.1'
$folder="../../release/v$target"
$spec=Get-Content -Raw "$folder/manifest.json" -Encoding utf8 |ConvertFrom-Json
$full=(Get-FileHash -LiteralPath "$folder/HuntMusic-MHW-v$target-Full.zip").Hash.ToLowerInvariant()
if($full -ne $spec.full.sha256 -or $spec.version -cne $target -or (Get-Content ../../VERSION -Raw).Trim() -cne $target){throw 'Expected verified rc.2 package'}
$cli=(Get-Command gh.exe -CommandType Application | Select-Object -First 1).Source
if(!$cli.EndsWith('\Programs\GitHub CLI\bin\gh.exe',[StringComparison]::OrdinalIgnoreCase)){throw 'Unexpected CLI installation'}
$pin=(Get-FileHash -LiteralPath $cli).Hash.ToLowerInvariant()
$trial=(New-Item -ItemType Directory -Force -Path 'private-trial').FullName
('internal static class TrialPins { internal const string Full="'+$full+'", Cli="'+$pin+'"; }') |Set-Content "$trial/TrialPins.cs" -Encoding ascii
$version=Get-Content -LiteralPath 'Version.cs' -Raw
if(!$version.Contains($target)){throw 'Build the target first'}
$version.Replace($target,$old) |Set-Content "$trial/Version.cs" -Encoding ascii
$coop=Get-Content -Raw -Encoding utf8 -LiteralPath 'res_coop'
$changes=@{
    '1.4.0-rc.2'='1.4.0-rc.1'
    '从 GitHub 获取稳定版，退出游戏后安装，保留个人设置。'='私有测试 · 从 GitHub 获取 rc.2，退出后安装兼容配置和启动检查工具。'
    '正在检查 GitHub 最新稳定版…'='正在通过 GitHub CLI 检查私有测试版…'
    '仓库为私有或暂无稳定版。测试期间请手动安装。'='无法访问私有测试版，请检查本机 GitHub CLI 登录和仓库权限。'
    '版本或文件校验失败，请重新检查版本或手动安装。'='校验未通过。请检查 GitHub CLI 版本、原前置配置和已有启动检查程序。'
}
foreach($entry in $changes.GetEnumerator()){
    if(!$coop.Contains($entry.Key)){throw $entry.Key}
    $coop=$coop.Replace($entry.Key,$entry.Value)
}
[IO.File]::WriteAllText("$trial/res_coop",$coop,[Text.UTF8Encoding]::new($false))
$helper="$trial/HuntMusicUpdater.exe"
& $csc /nologo /platform:x64 /codepage:65001 /t:exe /optimize /deterministic /define:PRIVATE_TRIAL /r:System.IO.Compression.dll /r:System.Web.Extensions.dll "/out:$helper" "$trial/Version.cs" "$trial/TrialPins.cs" "$src/PrivateSource.cs" ../UpdateInstall.cs ../UpdateRunner.cs
if($LASTEXITCODE){throw 'Trial helper compile'}
$sha=(Get-FileHash $helper -Algorithm SHA256).Hash
('internal static partial class ReleaseInfo { internal const string HelperSha="'+$sha+'"; }') | Set-Content -Encoding ASCII "$trial/Helper.cs"
$extras=Get-ChildItem ../Player*.cs | ForEach-Object FullName
$res=$playerAssets | ForEach-Object {$dir=if($_ -eq 'res_coop'){$trial}else{$PWD.Path};"/res:$dir\$_,"+$_.Substring(4)}
& $csc /nologo /t:library /codepage:65001 /platform:x64 /unsafe /optimize /deterministic /nowarn:0649 "/r:$mod\Microsoft.Web.WebView2.Core.dll" "/r:$mod\Microsoft.Web.WebView2.WinForms.dll" /r:System.Web.Extensions.dll /r:System.Security.dll $res "/out:$trial/HuntMusicPlayer.dll" P.cs ../HudBus.cs "$trial/Version.cs" "$trial/Helper.cs" $extras
if($LASTEXITCODE){throw 'Trial player compile'}
$dest=(New-Item -ItemType Directory -Force -Path '../../release/私有更新测试').FullName
$file=Join-Path $dest 'HuntMusic-MHW-rc1-to-rc2-PrivateTest.zip'
$stream=[IO.MemoryStream]::new()
$zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
try {
    foreach($name in 'HuntMusicPlayer.dll','HuntMusicUpdater.exe'){
        $item=$zip.CreateEntry("nativePC/HuntMusicMod/$name")
        $item.LastWriteTime=[DateTimeOffset]::new(2026,12,28,0,0,0,[TimeSpan]::Zero)
        $outStream=$item.Open()
        try{$outStream.Write([IO.File]::ReadAllBytes("$trial/$name"))}finally{$outStream.Dispose()}
    }
}finally{$zip.Dispose()}
$bytes=$stream.ToArray()
$stream.Dispose()
$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
if(Test-Path -LiteralPath $file){
    if((Get-FileHash $file).Hash -ne $hash){throw 'Existing overlay differs. Retain the earlier build in local before repackaging.'}
}else{[IO.File]::WriteAllBytes($file,$bytes)}
"PASS $hash $(Split-Path -Leaf $file)"
