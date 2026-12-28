$ErrorActionPreference="Stop"
New-Item -ItemType Directory -Force "$PSScriptRoot\bin" | Out-Null
Set-Location "$PSScriptRoot\bin"
python -X utf8 "$PSScriptRoot\..\tools\prepare_local.py"
if($LASTEXITCODE){throw "Build inputs"}
$base=(Resolve-Path 'review\coop8\nativePC').Path
$mod="$base\HuntMusicMod"
$loader=(Resolve-Path '..\..\vendor\runtime\nativePC\plugins\CSharp\Loader').Path
$runtime = dotnet --list-runtimes | ForEach-Object {
    if ($_ -match '^Microsoft\.NETCore\.App (8\.0\.\d+) \[(.+)\]$') {
        [pscustomobject]@{Version=[version]$Matches[1]; Path=(Join-Path $Matches[2] $Matches[1])}
    }
} | Sort-Object Version -Descending
if(!$runtime){throw 'Install the x64 .NET 8 runtime'}
$fx=($runtime | Select-Object -First 1).Path
$csc="$PSScriptRoot\bin\deps\microsoft.net.compilers.toolset.4.12.0\tasks\net472\csc.exe"
$out="$PSScriptRoot\bin\release\nativePC"
$pm="$out\HuntMusicMod"
$wm="$out\plugins\CSharp"
$asm="$base\plugins\CSharp\HuntMusicWorld.dll"
Add-Type -Path 'deps\mono.cecil.0.11.6\lib\netstandard2.0\Mono.Cecil.dll'

$manifest=Get-Content -Raw '..\..\vendor\manifest.json' | ConvertFrom-Json -AsHashtable
$playerAssets=@($manifest.resources.Keys | Sort-Object)
$playerModule=[Mono.Cecil.ModuleDefinition]::ReadModule("$mod\HuntMusicPlayer.dll")
try {
    if($playerModule.Resources.Count -ne $playerAssets.Count){throw 'Unexpected player resources'}
    foreach($asset in $playerModule.Resources){
        $name='res_'+$asset.Name
        if($name -cnotin $playerAssets -or $name -cnotmatch '^res_[a-z0-9]+$'){throw "Unexpected resource: $name"}
        $data=$asset.GetResourceData()
        if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data)) -ne $manifest.resources[$name]){
            throw "Unexpected resource hash: $name"
        }
        $path=Join-Path "$PWD\review\coop8" $name
        if(Test-Path -LiteralPath $path){
            if((Get-FileHash -LiteralPath $path).Hash -ne $manifest.resources[$name]){throw "Unexpected cached asset: $name"}
        } else {
            [IO.File]::WriteAllBytes($path,$data)
        }
    }
} finally { $playerModule.Dispose() }
