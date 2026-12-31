using System;
using System.Numerics;
using System.IO;
using System.Diagnostics;
using System.Reflection;
class TestWorld {
 static void Require(bool b,string s){if(!b)throw new Exception(s);}
 static void Main(){
   var asm=Assembly.LoadFrom(@"release\nativePC\plugins\CSharp\HuntMusicWorld.dll");
   AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>{
     var n=new AssemblyName(args.Name).Name;
     string path=Path.Combine("refs",n+".dll");
     return File.Exists(path)?Assembly.LoadFrom(path):null;
   };
   string tmp=Path.GetFullPath("testprefs/quest");
   Directory.CreateDirectory(Path.Combine(tmp,"nativePC/HuntMusicMod"));
   var trace=asm.GetType("QuestTrace");
   const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
   foreach(var mode in new[]{"trace","no-screen","no-hud","no-lyrics","no-sample"}){
     File.WriteAllText(Path.Combine(tmp,"nativePC/HuntMusicMod/quest-diagnostics.txt"),mode);
     var probe=trace.GetConstructor(flags,null,new[]{typeof(string),typeof(string)},null).Invoke(new object[]{tmp,tmp});
     foreach(var part in new[]{"Screen","Hud","Lyrics","Sample"})
       Require((bool)trace.GetProperty("Skip"+part,flags).GetValue(probe)==(mode=="no-"+part.ToLowerInvariant()),mode);
   }
   Require(File.ReadAllText(Path.Combine(tmp,"HuntMusic/MHW/quest-trace.log")).Contains("load no-sample AutoReady=False HuntMusicMain=False"),"diagnostic log");
   Console.WriteLine("PASS diagnostic log and individual controls");
   var world=asm.GetType("HuntMusic.WorldLyrics",true);
   var instance=Activator.CreateInstance(world);
   const BindingFlags priv=BindingFlags.NonPublic|BindingFlags.Instance;
   var epoch=world.GetField("epoch",priv);
   var resume=world.GetField("resume",priv);
   var invalid=world.GetMethod("Invalid",priv);
   using(var channel=(IDisposable)Activator.CreateInstance(asm.GetType("VerseChannel"),new object[]{Environment.ProcessId})){
     world.GetField("pipe",priv).SetValue(instance,channel);
     int version=0;
     foreach(var name in new[]{"Accept","Depart","Enter","Leave","Return","Cancel","Complete","Abandon","Fail","Depart","Enter"}){
       world.GetMethod("OnQuest"+name).Invoke(instance,new object[]{1});
       Require((int)epoch.GetValue(instance)==++version&&(bool)invalid.Invoke(instance,new object[]{version}),name+" wait");
       world.GetMethod("OnUpdate").Invoke(instance,new object[]{.016f});
       world.GetMethod("OnImGuiFreeRender").Invoke(instance,null);
       Require((int)world.GetField("frame30",priv).GetValue(instance)==0,"no texture collection while waiting");
       resume.SetValue(instance,0L);
       Require(!(bool)invalid.Invoke(instance,new object[]{version})&&(bool)invalid.Invoke(instance,new object[]{version-1}),"only current epoch resumes");
     }
     Require((bool)channel.GetType().GetProperty("Ready").GetValue(channel),"heartbeat during wait");
     var read=world.GetMethod("ReadFreshLine",priv);
     bool fresh()=> (bool)read.Invoke(instance,new object[]{version});
     void publish(int key)=>channel.GetType().GetMethod("Publish").Invoke(channel,
         new object[]{key,"sample",25L,4500L,true,true,null,false,false,"",0,0,0,0,0,""});
     publish(77);Require(fresh(),"first verse");
     world.GetField("sampled",priv).SetValue(instance,77);
     world.GetMethod("OnQuestDepart").Invoke(instance,new object[]{2});version++;
     world.GetMethod("OnUpdate").Invoke(instance,new object[]{.016f});
     Require((int)world.GetField("sampled",priv).GetValue(instance)==0,"old hunter invalidated");
     resume.SetValue(instance,0L);Require(!fresh(),"old data refused");
     publish(77);Require(fresh(),"same line freshly published");
     world.GetMethod("OnQuestEnter").Invoke(instance,new object[]{2});version++;
     resume.SetValue(instance,0L);publish(77);Require(fresh(),"same line after arrival");
     publish(78);Require(fresh(),"next line");
     Console.WriteLine("PASS waiting heartbeat, stale data, new pose, same line across two transitions");
     Console.WriteLine("PASS quest guards, no collection, stale epochs, second departure");

     // Use the production World reader with the original publish format,
     // then extend that exact mapping as a new Player would.
     var data=channel.GetType().GetField("data",priv).GetValue(channel);
     var writer=data.GetType().GetMethod("Write",new[]{typeof(long),typeof(int)});
     void write(long at,int v)=>writer.Invoke(data,new object[]{at,v});
     object verse()=>world.GetField("last",priv).GetValue(instance);
     object field(string name)=>verse().GetType().GetField(name).GetValue(verse());
     write(3276,1300);write(20,0xc3);
     Require(fresh() && !(bool)field("range") && (bool)field("smooth") && (int)field("nextAt")==0 &&
        (int)field("accent")==4,"old Player ignores stale reserved bytes");
     write(20,0x1c3);
     Require(fresh() && (bool)field("range") && (int)field("nextAt")==1300 &&
        (int)field("accent")==4,"range bit and exact timing");
     write(3276,-1);Require(fresh() && (int)field("nextAt")==0,"invalid time discarded");
     write(8,777);write(20,3);fresh();
     Require((bool)field("range"),"torn write never replaces previous range");
     write(8,778);Require(fresh() && !(bool)field("range") && !(bool)field("smooth"),"legacy fixed mode");
     Console.WriteLine("PASS old/new flags, reserved timing slot, theme bit and odd sequence");

     object layer(string name)=>world.GetField(name,priv).GetValue(instance);
     object point(object item)=>item.GetType().GetField("anchor",priv).GetValue(item);
     object select(int k,int prior,bool range){
       var incoming=verse();
       void set(string name,object value)=>incoming.GetType().GetField(name).SetValue(incoming,value);
       set("key",k);set("prior",prior);set("range",range);
       world.GetMethod("SelectLayer39",priv).Invoke(instance,new object[]{incoming,Stopwatch.GetTimestamp()});
       var active=layer("now26");
       active.GetType().GetField("line").SetValue(active,incoming);
       var anchor=point(active);
       anchor.GetType().GetField("Key").SetValue(anchor,k);
       return active;
     }
     var first=select(30,0,true);
     var second=select(31,30,true);
     Require(first!=second && point(first)==point(second) && layer("old26")==null,"point only, never two active texts");
     var seek=select(32,0,true);
     Require(point(seek)!=point(second)&&layer("old26")==null,"discontinuity drops old point");
     var off=select(32,0,false);
     Require(point(off)!=point(seek)&&layer("old26")==null,"leave range on same line");
     select(33,32,false);
     Require(layer("old26")==off,"legacy layers still retire");
     select(33,32,true);
     Require(layer("old26")==null,"enter range clears retiring text");
     world.GetMethod("RendererReset",priv).Invoke(instance,null);
     Require(layer("now26")==null&&layer("old26")==null,"backend rebuild drops range state");
     select(33,0,true);
     world.GetMethod("OnQuestDepart").Invoke(instance,new object[]{2});
     world.GetMethod("OnImGuiFreeRender").Invoke(instance,null);
     Require(layer("now26")==null&&layer("old26")==null,"same quest epoch drops range state");
     Console.WriteLine("PASS range layer hand-over, seek, mode switch, restart and renderer reset");
   }
   Type a=asm.GetType("LineAnchor");
   object anchor=Activator.CreateInstance(a);
   FieldInfo pt=a.GetField("Point");
   var update=a.GetMethod("Update37");
   var size=new Vector2(1920,1080);
   Matrix4x4 proj=Matrix4x4.CreatePerspectiveFieldOfView(0.94f,16f/9,1,50000f);
   long t=Stopwatch.GetTimestamp(); int key=100;
   var facing=new Vector3(0,0,-1);
   Vector3 h=Vector3.Zero, camera=new Vector3(0,175,450);
   Matrix4x4 view=Matrix4x4.Identity;
   bool step(bool follow,float width=11){
     t+=Stopwatch.Frequency/90;
     view=Matrix4x4.CreateLookAt(h+camera,h+new Vector3(0,130,0),Vector3.UnitY);
     return (bool)update.Invoke(anchor,new object[]{key,h,facing,view,proj,size,width,default(Vector4),follow,t});
   }
   Vector3 pos()=> (Vector3)pt.GetValue(anchor);
   Require(step(false),"initial"); Vector3 p=pos(); h.X+=180;
   Require(step(false) && p==pos(),"world lock");
   Console.WriteLine("PASS disabled anchor fixed");
   h=default;key++;Require(step(true),"enable");p=pos();
   for(int i=0;i<60;i++){h.X+=7;Require(step(true),"sprint");}
   float lag=p.X+h.X-pos().X;
   Require(lag>=-0.1f && lag<75,"sprint lag "+lag);
   for(int i=0;i<75;i++) Require(step(true),"settle");
   Require(Vector3.Distance(p+h,pos())<1.2,"settle difference "+Vector3.Distance(p+h,pos()));
   Console.WriteLine("PASS smooth sprint and settle, lag "+lag);
   var plane=a.GetNestedType("Plane");
   int fit=0,total=0;
   foreach(float w in new float[]{5,12,22}){
     for(int i=0;i<180;i++){
        if(i%15==0)key++;
        float angle=i*MathF.PI/90;
        camera=new Vector3(450*MathF.Sin(angle),180,450*MathF.Cos(angle));
        h.X+=2;
        Require(step(true,w),"placement "+i);
        object pl=Activator.CreateInstance(plane,new object[]{anchor,view*proj,size,Vector2.Zero,w});
        if((bool)plane.GetMethod("Fits").Invoke(pl,new object[]{w,true}))fit++;total++;
     }
   }
   Require(fit==total,"screen bounds "+fit+"/"+total);
   Console.WriteLine("PASS camera moves, three lengths "+fit+"/"+total);
   key++;camera=new Vector3(0,180,-450);facing=Vector3.UnitZ;
   Require(step(true),"back");var old=pos();camera.Z=450;
   Require(step(true)&&pos()!=old,"rapid turn");
   p=pos();h.X+=300;Require(step(false)&&pos()==p,"toggle off");
   Console.WriteLine("PASS 180 turn and freeze");
   Vector2 project(Vector3 v){
     var q=Vector4.Transform(new Vector4(v,1),view*proj);
     return new Vector2(q.X/q.W,q.Y/q.W)*size*.5f;
   }
   foreach(int fps in new[]{30,60,144}){
     key++;h=default;facing=-Vector3.UnitZ;camera=new Vector3(0,175,450);
     Require(step(true),"init shake");p=pos();var origin=project(p);
     double raw=0,stable=0;
     for(int i=0;i<fps*4;i++){
       t+=Stopwatch.Frequency/fps;
       float phase=2*MathF.PI*i/fps;
       view=Matrix4x4.CreateLookAt(camera+new Vector3(6*MathF.Sin(11*phase),3*MathF.Cos(7*phase),0),
          new Vector3(9*MathF.Sin(8*phase),130+6*MathF.Sin(9*phase),0),Vector3.UnitY);
       Require((bool)update.Invoke(anchor,new object[]{key,h,facing,view,proj,size,11f,default(Vector4),true,t}),"shake");
       if(i>=fps){raw+=Vector2.DistanceSquared(project(p),origin);stable+=Vector2.DistanceSquared(project(pos()),origin);}
     }
     Console.WriteLine($"PASS shake {fps}fps RMS fixed {Math.Sqrt(raw/(3*fps)):F3}px / smooth {Math.Sqrt(stable/(3*fps)):F3}px");
     Require(raw>0&&stable<raw*.04,"anti-shake");
   }
 }
}
