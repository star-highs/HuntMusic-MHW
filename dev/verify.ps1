param([switch]$Stock)
. "$PSScriptRoot\env.ps1"
function Read-Contract([string]$path){
    $m=[Mono.Cecil.ModuleDefinition]::ReadModule($path)
    try {
        $m.Architecture.ToString()
        $m.Assembly.Name.FullName
        $m.AssemblyReferences.FullName | Sort-Object
        foreach($t in $m.GetTypes()){
            foreach($method in $t.Methods){
                if($method.IsPInvokeImpl -and $method.PInvokeInfo.Module.Name -eq 'HuntMusicLink.dll'){
                    "Link " + $method.FullName + " " + $method.PInvokeInfo.EntryPoint + " " + $method.PInvokeInfo.Attributes
                }
            }
            if(!$t.IsPublic -and !$t.IsNestedPublic){continue}
            $t.FullName
            $t.Methods|Where-Object {$_.IsPublic -and $_.DeclaringType.FullName -notmatch 'DisplayClass'}|ForEach-Object FullName
        }
        foreach($r in ($m.Resources|Sort-Object Name)){
            if($Stock -or $r.Name -notin 'ui','coop','bridge','bili','qqplay','qqmedia'){
                $r.Name+':'+[Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($r.GetResourceData()))
            }
        }
    } finally {$m.Dispose()}
}
if($Stock){
   $diff=Compare-Object (Read-Contract "$mod\HuntMusicPlayer.dll") (Read-Contract "$PWD\stock\HuntMusicPlayer.dll")
   if($diff){$diff|Format-Table;throw 'Stock Player mismatch'}
   'PASS stock Player identity, references, public API and all resources'
   return
}
foreach($fixed in 'HuntMusicMod\HuntMusicLink.dll','plugins\HuntMusicMain.dll','plugins\CSharp\HuntMusicLevel.dll'){
   if((Get-FileHash "$base\$fixed").Hash -ne (Get-FileHash "$out\$fixed").Hash){throw "Stock dependency changed: $fixed"}
}
"PASS original Link, Main and Level"
foreach($file in @('HuntMusicMod\HuntMusicPlayer.dll','plugins\CSharp\HuntMusicWorld.dll')){
   $diff=Compare-Object (Read-Contract "$base\$file") (Read-Contract "$out\$file")
   if($diff){$diff|Format-Table; throw "DLL contract mismatch $file"}
   $modCheck=[Mono.Cecil.ModuleDefinition]::ReadModule("$out\$file")
   try {
      $forbidden='Light142','Perf141','GpuCounters141','LightResources142'
      $found=$modCheck.GetTypes() | Where-Object {$_.Name -in $forbidden}
      if($found){throw "Removed sampler included in $file"}
      if($modCheck.GetMemberReferences().Name -contains 'GetProcessInfos'){throw "Unexpected WebView process query in $file"}
   } finally { $modCheck.Dispose() }
   "PASS x64 identity, references, public API and assets: $file"
}
if((Get-Content -Raw res_ui) -match 'INIT_LIGHT142|INIT_PERF141|clock141:|request141'){throw "Diagnostic bridge still in UI"}
"PASS no in-process performance sampler or UI clock probe"
python ../wish_bridges.py --verify
if($LASTEXITCODE){throw 'Unexpected service bridge changes'}
python ../audio13.py --verify
if($LASTEXITCODE){throw 'QQ audio patch'}
foreach($f in 'bridge','bili','qqplay','media10','qqmedia','ui'){
 $code=Get-Content -Raw "res_$f"
 if($f -eq "ui"){$code=[regex]::Match($code,'(?s)<script>(.*?)</script>').Groups[1].Value}
 if(!$code){ throw "script empty" }
 $code | node --check
 if($LASTEXITCODE){throw "JS $f"}
 "PASS $f"
}
$m=[Mono.Cecil.ModuleDefinition]::ReadModule("$pm\HuntMusicPlayer.dll")
try{
 foreach($r in $m.Resources){
    $disk=[IO.File]::ReadAllBytes("$PWD\res_$($r.Name)")
    if([Convert]::ToBase64String($r.GetResourceData()) -cne [Convert]::ToBase64String($disk)){throw "resource $($r.Name)"}
 }
 "PASS embedded resources "+$m.Resources.Count
}finally{$m.Dispose()}
