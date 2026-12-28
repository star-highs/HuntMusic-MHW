using System;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;

class TestLyricLayout {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static void Main(){
        var asm=Assembly.LoadFrom(@"release\nativePC\plugins\CSharp\HuntMusicWorld.dll");
        var type=asm.GetType("LineAnchor");
        var plane=type.GetNestedType("Plane");
        var anchor=Activator.CreateInstance(type);
        var update=type.GetMethod("Update37");
        var size=type.GetField("Scale",BindingFlags.Instance|BindingFlags.NonPublic);
        var frame=new Vector2(1920,1080);
        var project=Matrix4x4.CreatePerspectiveFieldOfView(.94f,16f/9,1,50000);
        var view=Matrix4x4.CreateLookAt(new Vector3(0,175,450),new Vector3(0,130,0),Vector3.UnitY);
        long tick=Stopwatch.GetTimestamp();
        bool step(int k,float width)=>(bool)update.Invoke(anchor,new object[]{
            k,Vector3.Zero,-Vector3.UnitZ,view,project,frame,width,default(Vector4),true,tick+=Stopwatch.Frequency/90});
        object transform(float width)=>Activator.CreateInstance(plane,new object[]{anchor,view*project,frame,Vector2.Zero,width});
        float em(float scale){
            size.SetValue(anchor,scale);
            object[] args={5f,0f};
            Check((float)plane.GetMethod("Opacity").Invoke(transform(5),args)>.90f,"anchor opacity");
            return (float)args[1];
        }
        Check(step(1,5),"line placement");
        float baseEm=em(1f);
        foreach(float scale in new[]{.6f,1.25f,1.6f})
            Check(Math.Abs(em(scale)/baseEm-scale)<.02f,"em at "+scale);
        Console.WriteLine("PASS lyric projection scale 60%, 100%, 125%, 160%");

        int key=1,total=0;
        foreach(float scale in new[]{.6f,1f,1.6f}){
            size.SetValue(anchor,scale);
            foreach(float width in new[]{5f,12f,22f}){
                for(int i=0;i<180;++i){
                    if(i%15==0)key++;
                    float angle=i*MathF.PI/90;
                    view=Matrix4x4.CreateLookAt(new Vector3(450*MathF.Sin(angle),180,450*MathF.Cos(angle)),new Vector3(0,130,0),Vector3.UnitY);
                    Check(step(key,width),"place scale="+scale+" width="+width);
                    Check((bool)plane.GetMethod("Fits").Invoke(transform(width),new object[]{width,true}),"fit scale="+scale+" width="+width);
                    total++;
                }
            }
        }
        Console.WriteLine("PASS lyric bounds across "+total+" frames, 3 scales and 3 line widths");

        // Enlarged text wraps at earlier timed groups. No gaps, repeated letters or skipped beats.
        string text=new string('字',30);
        var starts=new int[text.Length];var widths=new float[text.Length];
        for(int i=0;i<text.Length;i++){starts[i]=i/2*300;widths[i]=1;}
        var pages=asm.GetType("Pulse").GetMethod("Pages");
        foreach(float scale in new[]{1f,1.6f}){
            object[] args={text,starts,widths,4500,0f,19.8f/scale};
            var result=pages.Invoke(null,args);
            Check((float)args[4]<=19.8f/scale,"page width");
            var arr=(Array)result.GetType().GetMethod("ToArray").Invoke(result,null);
            Check(arr.Length==(scale>1?3:2),"page count");
            int end=0;
            foreach(var item in arr){
                int get(string k)=>(int)item.GetType().GetField(k).GetValue(item);
                Check(get("First")==end&&get("Begin")==starts[end],"page begin");
                end=get("End");
                Check(end%2==0&&get("Until")==end/2*300,"page end");
            }
            Check(end==text.Length,"all letters covered");
        }
        Console.WriteLine("PASS lyric reflow with timed pairs at 100% and 160%");
    }
}
