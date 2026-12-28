using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.IO;
using System.Diagnostics;

class ArrivalTest
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Main(string[] args)
    {
        bool production=args[0]=="production";
        const BindingFlags hidden=BindingFlags.Static|BindingFlags.NonPublic;
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            string name=new AssemblyName(e.Name).Name;
            if(name=="SharpPluginLoader.Core")return core;
            string path="compat-enter/refs/"+name+".dll";
            return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        core=Assembly.LoadFrom(production?"ar3/SharpPluginLoader.Core.dll":"ar3/fixture.dll");
        Check(production || core.Location.EndsWith("fixture.dll"),"expected simulator assembly");
        var ar=core.GetType("SharpPluginLoader.Core.QuestArrival",true);
        var q=core.GetType("SharpPluginLoader.Core.Quest",true);
        Check(!ar.IsGenericType && ar.GetInterfaces().Length==0,"template type");
        foreach(var method in ar.GetMethods(hidden|BindingFlags.DeclaredOnly)) RuntimeHelpers.PrepareMethod(method.MethodHandle);
        RuntimeHelpers.PrepareMethod(q.GetMethod("NotifyArrival",hidden).MethodHandle);
        RuntimeHelpers.PrepareMethod(q.GetMethod("NotifyLeave",hidden).MethodHandle);
        if(production){
            foreach(var n in new[]{"Initialize","DepartOnQuestHook","EnterQuestHook","AcceptQuestHook","CancelQuestHook","EndQuestHook","ReturnFromQuestHook","LeaveQuestHook","AbandonQuestHook"})
                RuntimeHelpers.PrepareMethod(q.GetMethod(n,hidden).MethodHandle);
            RuntimeHelpers.PrepareMethod(core.GetType("SharpPluginLoader.Core.PluginManager").GetMethod("InvokeOnUpdate").MethodHandle);
            Console.WriteLine("PASS JIT of packaged SPL adapter, event hooks and update method");
            return;
        }
        var world=Assembly.LoadFrom("release/nativePC/plugins/CSharp/HuntMusicWorld.dll").GetType("HuntMusic.WorldLyrics",true);
        var w=Activator.CreateInstance(world);
        var plugins=Array.CreateInstance(core.GetType("SharpPluginLoader.Core.IPlugin"),1);
        plugins.SetValue(w,0);
        void set(string name,object value)=>ar.GetField(name,hidden).SetValue(null,value);
        object get(string name)=>ar.GetField(name,hidden).GetValue(null);
        set("listeners",plugins);
        set("questNumber",66845);
        void hook(string name,params object[] values)=>q.GetMethod(name,hidden).Invoke(null,values);
        void init(bool auto){
            var names=new[]{"AcceptQuest","EnterQuest","ReturnFromQuest","LeaveQuest","AbandonQuest","CancelQuest","EndQuest","DepartOnQuest"};
            foreach(string n in names)set(n,false);
            set("autoReady",auto);
            hook("Initialize");
            foreach(string n in names)Check((bool)get(n)==(!auto||(n!="EnterQuest"&&n!="LeaveQuest")),"registration "+n);
        }
        init(false);
        void call(string name)=>ar.GetMethod(name,hidden).Invoke(null,null);
        int epoch()=> (int)world.GetField("epoch",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(w);
        double wait()=>((long)world.GetField("resume",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(w)-Stopwatch.GetTimestamp())/(double)Stopwatch.Frequency;
        void depart()=>hook("DepartOnQuestHook",IntPtr.Zero,false);
        long time=1000;
        void frames(uint map,int count,bool hunter=true){
            set("map",map);set("hunter",hunter?new object():null);
            for(int i=0;i<count;i++){set("clock",time);call("Poll");time+=80;}
        }
        call("Begin");frames(417,50);Check(epoch()==0,"disabled without AutoReady");
        Check(!AppContext.TryGetSwitch("HuntMusic.AutoReadyArrival",out bool active)||!active,"ordinary loader path");
        init(true);Console.WriteLine("PASS original 8 registrations, AR3 exactly 6 with AutoReady");
        depart();frames(305,100);frames(0,900);frames(417,60,false);
        Check(epoch()==1 && wait()>100000,"long load never times out before hunter");
        frames(417,2);frames(417,1,false);frames(417,2);
        Check(epoch()==1,"transient hunter");
        frames(417,1);Check(epoch()==2 && wait()>0 && wait()<=1.01,"dispatch to World");
        frames(417,550);Check(epoch()==2,"no duplicate");
        depart();frames(301,6);frames(101,8);call("Cancel");frames(101,90);
        Check(epoch()==3,"abandon during load");
        depart();frames(417,9);depart();frames(417,2);Check(epoch()==5,"no stale quest");
        frames(417,12);Check(epoch()==6,"same stage retry");
        depart();frames(201,9);time+=23000;frames(201,2);Check(epoch()==7,"stall resets confirmation");
        frames(201,15);Check(epoch()==8,"arena");
        depart();frames(306,18);frames(407,16);frames(503,25);frames(100,16);
        Check(epoch()==9,"no town, room or loading stage");
        frames(101,9);frames(416,3);Check(epoch()==9,"map changed during confirmation");
        frames(416,20);Check(epoch()==10,"second hunt");
        void abandon()=>hook("AbandonQuestHook",IntPtr.Zero,0u);
        void accept(int number){
            set("questNumber",number);
            hook("AcceptQuestHook",IntPtr.Zero,number,false);
        }
        for(int count=0;count<100;count++){
            int old=epoch(),previous=(int)get("questNumber");
            abandon();
            if(count%2==0)frames(417,3);
            accept(66845);
            Check(epoch()==old+3 && (int)get("lastLeave")==previous && wait()>1.0 && wait()<=2,"drain before accept "+count);
            depart();frames(417,20);
            Check(epoch()==old+5 && wait()>0 && wait()<=1.0,"same-map direct restart "+count);
        }
        int at=epoch();
        abandon();abandon();frames(417,30);
        Check(epoch()==at+3,"duplicate abandon sends one leave");
        accept(66861);depart();frames(417,25);
        at=epoch();
        hook("ReturnFromQuestHook",IntPtr.Zero);set("questNumber",-1);frames(301,100);
        Check(epoch()==at+2 && (int)get("lastLeave")==66861,"return preserves previous ID");
        foreach(int result in new[]{3,5}){
            accept(66845);depart();frames(417,22);at=epoch();
            var reason=q.GetNestedType("QuestEndReason",BindingFlags.NonPublic);
            hook("EndQuestHook",IntPtr.Zero,false,IntPtr.Zero,Enum.ToObject(reason,result));
            frames(417,100);Check(epoch()==at+1,"no early leave during result screen");
            if(result==3)set("questNumber",-1);
            frames(result==3?417u:305u,30);Check(epoch()==at+2 && (int)get("lastLeave")==66845,"results exit");
        }
        Console.WriteLine("PASS 100 direct same-map resets, accept before update, duplicate abandon, return, completion and failure");
        Console.WriteLine("PASS simulated long load, transient player, single notification, cancellation, rapid retry, arena, stall, map change and World recovery");
    }
    static Assembly core;
}
