using System;
using System.Globalization;
using System.Linq;
using System.Reflection;

// Test the shipped DLL without opening audio devices or loading a game profile.
class TestAudio13 {
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    static readonly Type Audio=Assembly.LoadFrom(@"release\nativePC\HuntMusicMod\HuntMusicPlayer.dll").GetType("RelayAudio13",true);
    static readonly object Dsp=Activator.CreateInstance(Audio);
    static object Call(string name,params object[] args)=>Audio.GetMethod(name,Flags).Invoke(Dsp,args);
    static bool Field(string name)=>(bool)Audio.GetField(name,Flags).GetValue(Dsp);
    static void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
        Console.WriteLine("PASS audio "+label);
    }
    static float[] Process(float sample,bool reset=false,bool echo=false,float limit=.68f){
        float[] samples=Enumerable.Repeat(sample,1920).ToArray();
        Call("Process",samples,samples.Length,100f,limit,reset,echo);
        return samples;
    }
    static void Main(){
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("fr-FR");
        foreach(bool qq in new[]{false,true}){
            bool valid=true;
            for(int i=0;i<=100;i++){
                double direct=double.Parse((string)Call("Volume",i,qq,false),CultureInfo.InvariantCulture);
                double browser=double.Parse((string)Call("Volume",i,qq,true),CultureInfo.InvariantCulture)/100;
                float limit=(float)Call("Limit",i,qq);
                valid&=direct==i&&Math.Abs((qq?browser:browser*browser)*100-limit)<1e-6;
                var data=Process((float)(qq?browser:browser*browser),true,false,limit);
                valid&=!Field("Rejected")&&data.All(x=>x<=.32001f&&x<=limit+.00001f);
            }
            Check(valid,"all volume settings "+(qq?"QQ":"cloud / local"));
        }
        var full=Process(.0068f,true);
        Check(full[0]>0&&full[0]==full[1]&&full[2]>full[0]&&full.Last()<=.32f,"paired stereo gain and peak ceiling");
        Check(Process(.0068f).First()>full.First()&&Process(.0068f,true).First()==full.First(),"discontinuity restarts the ramp");
        Check(Process(.0136f,true,true).Last()>0&&!Field("Rejected"),"two limited co-op buses");
        foreach(float invalid in new[]{Single.NaN,Single.PositiveInfinity,-.0102f,.1f,1f}){
            var data=Process(invalid);
            if(!Field("Input")||!Field("Rejected")||data.Any(x=>x!=0))throw new Exception("unsafe packet");
        }
        Check(Process(.005f,limit:.1f).All(x=>x==0)&&Field("Rejected"),"absolute, relative, NaN and infinity guards");
        Check(Process(.005f,limit:0f).All(x=>x==0)&&!Field("Input")&&!Field("Rejected"),"mute");
        Check(Process(0f).All(x=>x==0)&&!Field("Input")&&!Field("Rejected"),"pause");
        short[] pcm=new short[288];
        bool Pack(float[] samples)=>(bool)Call("Pack",samples,pcm,pcm.Length,144);
        Check(Pack(full)&&pcm[0]==0&&pcm[1]==0&&pcm.Last()>0,"PCM fade-in");
        Check(!Pack(Process(.000000001f))&&Field("Input")&&pcm.All(x=>x==0),"sub-PCM input is not audible");
        full[117]=float.NaN;
        Check(!Pack(full)&&pcm.All(x=>x==0),"invalid sample silences whole packet");
        string Meter(int level,int heard,int input,int rejected)=>(string)Call("Meter",10000,level,heard,input,rejected);
        Check(Meter(0,9999,9999,0)=="已静音"&&Meter(35,9999,9999,0)=="有信号"&&
              Meter(35,8800,9999,0)=="信号微弱"&&Meter(35,0,9999,9999)=="电平异常"&&
              Meter(35,0,0,0)=="等待信号","local signal, rejection, expiry and silence indicators");
        Check((string)Call("Meter",int.MinValue+10,20,int.MaxValue-100,0,0)=="有信号","tick wrap");
    }
}
