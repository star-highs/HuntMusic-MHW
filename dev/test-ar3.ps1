. "$PSScriptRoot/env.ps1"
$refs='System.Private.CoreLib','System.Runtime','System.Console','System.Diagnostics.Process' | ForEach-Object {"/r:$fx\$_.dll"}
& $csc /nologo /noconfig /nostdlib /platform:x64 $refs /out:test-ar3.dll ../test-ar3.cs
if($LASTEXITCODE){throw 'AR3 test build'}
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}'|Set-Content test-ar3.runtimeconfig.json
dotnet test-ar3.dll production
if($LASTEXITCODE){throw 'AR3 JIT test'}
# Only this isolated fixture substitutes game state, plugin discovery, logging
# and time. Run the actual arrival state machine and notification loop.
$resolver=[Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory("$PWD/compat-enter/refs")
$resolver.AddSearchDirectory($fx)
$params=[Mono.Cecil.ReaderParameters]::new()
$params.AssemblyResolver=$resolver
$core=[Mono.Cecil.ModuleDefinition]::ReadModule("$PWD/ar3/SharpPluginLoader.Core.dll",$params)
try{
    $ar=$core.GetType('SharpPluginLoader.Core.QuestArrival')
    $q=$core.GetType('SharpPluginLoader.Core.Quest')
    function New-SimField($name,$type){
        $f=[Mono.Cecil.FieldDefinition]::new($name,([Mono.Cecil.FieldAttributes]'Assembly,Static'),$type)
        $ar.Fields.Add($f)
        $f
    }
    $mock=@{
        get_CurrentQuestId=New-SimField 'questNumber' $core.TypeSystem.Int32
        get_TickCount64=New-SimField 'clock' $core.TypeSystem.Int64
        get_CurrentStage=New-SimField 'map' $core.TypeSystem.UInt32
        get_MainPlayer=New-SimField 'hunter' $core.TypeSystem.Object
    }
    $subs=New-SimField 'listeners' ([Mono.Cecil.ArrayType]::new($core.GetType('SharpPluginLoader.Core.IPlugin')))
    foreach($poll in $ar.Methods){
        foreach($op in $poll.Body.Instructions){
            if($op.Operand -isnot [Mono.Cecil.MethodReference]){continue}
            $name=$op.Operand.Name
            if($mock.ContainsKey($name)){$op.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldsfld;$op.Operand=$mock[$name]}
            elseif($name -eq 'get_SingletonInstance'){$op.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldstr;$op.Operand='present'}
            elseif($name -eq 'Info'){$op.OpCode=[Mono.Cecil.Cil.OpCodes]::Pop;$op.Operand=$null}
            elseif($op.Operand.DeclaringType -ne $ar -and $op.Operand.DeclaringType.FullName -like 'SharpPluginLoader*' -and $name -notin 'NotifyLeave','NotifyArrival'){throw "Unexpected game dependency $name"}
        }
    }
    $q.Methods.Remove(($q.Methods|Where-Object Name -eq '.cctor'))|Out-Null
    $module=New-SimField 'autoReady' $core.TypeSystem.Boolean
    $seen=New-SimField 'lastLeave' $core.TypeSystem.Int32
    $init=$q.Methods|Where-Object Name -eq Initialize
    $ops=$init.Body.Instructions
    function Set-Nop($op){$op.OpCode=[Mono.Cecil.Cil.OpCodes]::Nop;$op.Operand=$null}
    # Preserve both conditional branches. Substitute flags for the eight native registrations.
    foreach($op in $ops){
        if($op.Operand -like 'Quest:*'){
            $slot=New-SimField $op.Operand.Substring(6) $core.TypeSystem.Boolean
            $op.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldc_I4_1
            $op.Operand=$null
            $p=$op.Next
            while($p -and $p.Operand.Name -ne 'Create'){Set-Nop $p;$p=$p.Next}
            if(!$p -or $p.Next.OpCode.Name -ne 'stsfld'){throw 'Unexpected registration'}
            Set-Nop $p
            $p.Next.Operand=$slot
        }elseif($op.Operand.Name -eq 'GetModuleHandle'){
            Set-Nop $op.Previous
            $op.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldsfld
            $op.Operand=$module
        }elseif($op.Operand.Name -eq 'Info'){Set-Nop $op.Previous;Set-Nop $op}
    }
    foreach($method in $q.Methods|Where-Object Name -in 'NotifyArrival','NotifyLeave','AcceptQuestHook','DepartOnQuestHook','AbandonQuestHook','ReturnFromQuestHook','EndQuestHook','CancelQuestHook'){
        $ops=$method.Body.Instructions
        $il=$method.Body.GetILProcessor()
        foreach($p in @($ops|Where-Object {$_.Operand.Name -eq 'get_Instance'})){
            $next=$p.Next
            $p.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldsfld
            $p.Operand=$subs
            while($next -and $next.Operand.Name -ne 'GetPlugins'){Set-Nop $next;$next=$next.Next}
            if(!$next){throw 'Expected GetPlugins'}
            Set-Nop $next
        }
        foreach($p in @($ops|Where-Object {$_.Operand.Name -eq 'get_CurrentQuestId'})){
            $p.OpCode=[Mono.Cecil.Cil.OpCodes]::Ldsfld
            $p.Operand=$mock.get_CurrentQuestId
        }
        foreach($p in @($ops|Where-Object {$_.Operand.Name -eq 'get_Original'})){
            $p.Previous.OpCode=[Mono.Cecil.Cil.OpCodes]::Ret
            $p.Previous.Operand=$null
            while($ops[$ops.Count-1].OpCode.Name -ne 'ret' -or $ops.Contains($p)){$ops.RemoveAt($ops.Count-1)}
        }
        if($method.Name -eq 'NotifyLeave'){
            $p=$ops|Where-Object {$_.Operand.Name -eq 'OnQuestLeave'}
            $il.InsertBefore($p,$il.Create([Mono.Cecil.Cil.OpCodes]::Dup))
            $il.InsertBefore($p,$il.Create([Mono.Cecil.Cil.OpCodes]::Stsfld,$seen))
        }
    }
    $core.Write("$PWD/ar3/fixture.dll")
}finally{$core.Dispose();$resolver.Dispose()}
dotnet test-ar3.dll fixture
if($LASTEXITCODE){throw 'AR3 quest fixture'}
