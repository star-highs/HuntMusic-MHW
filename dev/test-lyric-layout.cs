using System;
using System.Diagnostics;
using System.Numerics;
using System.Reflection;

class TestLyricLayout {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    delegate float Range(int key,Vector3 hunter,Matrix4x4 view,Matrix4x4 projection,
        Vector2 size,float width,Vector4 hud,long stamp,double elapsed,int nextAt);
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static long At(double ms)=>Stopwatch.Frequency+(long)Math.Round(ms*Stopwatch.Frequency/1000.0);
    static Matrix4x4 View(Vector3 h)=>Matrix4x4.CreateLookAt(h+new Vector3(0,175,450),h+new Vector3(0,130,0),Vector3.UnitY);
    static Vector3 Ground(Vector3 v)=>new Vector3(v.X,0,v.Z);
    static void TestRange(Type type){
        var plane=type.GetNestedType("Plane");
        var point=type.GetField("Point");
        var scale=type.GetField("Scale",Private);
        float outer=(float)type.GetField("Outer39",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
        float inner=(float)type.GetField("Inner39",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
        var update=type.GetMethod("Update39",Private);
        Range bind(object o)=>(Range)update.CreateDelegate(typeof(Range),o);
        var heading=type.GetMethod("Heading39",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(float degrees in new[]{-90f,-75f,-42f,0f,42f,75f,90f}){
            Vector3 dir=(Vector3)heading.Invoke(null,new object[]{-Vector3.UnitZ,degrees});
            Check(Math.Abs(MathF.Atan2(dir.X,-dir.Z)*180f/MathF.PI-Math.Clamp(degrees,-75f,75f))<.001f,"150-degree sector");
        }
        var anchor=Activator.CreateInstance(type);
        Vector3 pos()=>(Vector3)point.GetValue(anchor);
        var step=bind(anchor);
        var frame=new Vector2(1920,1080);
        var proj=Matrix4x4.CreatePerspectiveFieldOfView(.94f,16f/9,1,50000);
        int key=100;
        var broken=View(default);broken.M22=float.NaN;
        var vertical=Matrix4x4.CreateLookAt(new Vector3(0,450,0),Vector3.Zero,Vector3.UnitZ);
        foreach(var v in new[]{default(Matrix4x4),broken,vertical})
            Check(step(key,default,v,proj,frame,5,default,At(0),0,0)==0f,"invalid/vertical view");
        foreach(var p in new[]{default(Matrix4x4),Matrix4x4.Identity,broken})
            Check(step(key,default,View(default),p,frame,5,default,At(0),0,0)==0f,"invalid projection");
        Check(step(key,new Vector3(float.PositiveInfinity),View(default),proj,frame,5,default,At(0),0,0)==0,"invalid hunter");
        int placed=0;
        foreach(var viewport in new[]{new Vector2(1920,1080),new Vector2(2520,1080)}){
            foreach(float value in new[]{.6f,1f,1.25f,1.6f}){
                scale.SetValue(anchor,value);
                foreach(float width in new[]{5f,12f,22f,35f}){
                    for(int i=0;i<72;i++){
                        float yaw=i*MathF.PI/36f;
                        var h=new Vector3(2444f,340f,7102f);
                        var eye=h+new Vector3(450*MathF.Sin(yaw),175+150*MathF.Sin(4*yaw),450*MathF.Cos(yaw));
                        var aim=h+new Vector3(0,130,0);
                        var camera=Matrix4x4.CreateLookAt(eye,aim,Vector3.UnitY);
                        var projection=Matrix4x4.CreatePerspectiveFieldOfView(.67f+.48f*(i%3)/2f,viewport.X/viewport.Y,1,50000);
                        if(i%2==0){
                            // Also exercise a positive M34 camera.
                            var flip=Matrix4x4.CreateScale(1,1,-1);
                            camera*=flip;
                            projection=flip*projection;
                        }
                        var hud=new Vector4(.05f,.07f,.31f,.21f);
                        long time=At(2000.0*++key);
                        Check(step(key,h,camera,projection,viewport,width,hud,time,500,3400)>.9f,"place "+key);
                        var offset=Ground(pos()-h);
                        var forward=Vector3.Normalize(Ground(aim-eye));
                        Check(offset.Length()<=inner+.01f && Vector3.Dot(Vector3.Normalize(offset),forward)>=.2588f,"inside 150 degree sector");
                        var actual=Activator.CreateInstance(plane,new object[]{anchor,camera*projection,viewport,Vector2.Zero,width});
                        Check((bool)plane.GetMethod("Fits").Invoke(actual,new object[]{width,true}),"range fit "+value+" "+width);
                        var box=(Vector4)plane.GetMethod("Bounds26").Invoke(actual,new object[]{width+1,viewport});
                        Check(box.X>.07f&&box.Z<.93f&&box.Y>.09f&&box.W<.86f,"ornament and edge bounds");
                        Check(!(bool)type.GetMethod("Touch26").Invoke(null,new object[]{box,hud}),"avoid music HUD");
                        var locked=pos();
                        h.X+=12;h.Y+=180;
                        var opposite=Matrix4x4.CreateLookAt(eye,2*eye-aim,Vector3.UnitY);
                        step(key,h,opposite,projection,viewport,width,hud,time+Stopwatch.Frequency/60,517,3400);
                        Check(pos()==locked,"camera-only turn must not move the point");
                        step(key,h,camera,projection,viewport,width,hud,time+Stopwatch.Frequency/30,533,3400);
                        Check(pos()==locked,"world coordinate drift");
                        placed++;
                    }
                }
            }
        }
        Console.WriteLine($"PASS {placed} range poses, both projection signs, ±75 degrees, 180 turns, HUD, scales and long words");
        scale.SetValue(anchor,1.6f);
        foreach(float x in new[]{-110f,110f}){
            var target=new Vector3(x,125,0);
            var close=Matrix4x4.CreateLookAt(target+new Vector3(0,-82,226),target,Vector3.UnitY);
            var lens=Matrix4x4.CreatePerspectiveFieldOfView(.56f,16f/9,1,50000);
            for(int i=0;i<100;i++)
                Check(step(++key,default,close,lens,frame,35,default,At(key*2000.0),500,2100)>.9f,"narrow shoulder camera");
        }
        Console.WriteLine("PASS 200 close shoulder-camera placements at 160%");

        anchor=Activator.CreateInstance(type);
        step=bind(anchor);
        step(1,default,View(default),proj,frame,4,default,At(0),0,1200);
        var first=pos();
        // Align the short line just inside the left edge. A much wider page
        // cannot reuse this point, even within a group of quick sentences.
        var side=first+new Vector3(0,-185,180);
        var q=Vector4.Transform(new Vector4(first,1),View(side)*proj);
        side.X+=.66f*q.W/proj.M11;
        step(1,side,View(side),proj,frame,4,default,At(850),850,1200);
        Check(pos()==first,"side step stays fixed");
        step(2,side,View(side),proj,frame,35,default,At(1200),0,1450);
        Check(pos()!=first,"longer incoming phrase must fit");
        var wide=Activator.CreateInstance(plane,new object[]{anchor,View(side)*proj,frame,Vector2.Zero,35f});
        Check((bool)plane.GetMethod("Fits").Invoke(wide,new object[]{35f,true}),"replacement fits new width");
        first=pos();
        var reverse=Ground(first)+Vector3.UnitZ*(outer+10);
        var back=Matrix4x4.CreateLookAt(reverse+new Vector3(0,175,-450),reverse+new Vector3(0,130,0),Vector3.UnitY);
        step(2,reverse,back,proj,frame,35,default,At(2350),1150,1450);
        Check(pos()!=first && pos().Z>reverse.Z,"off-screen crossing does not wait until the next line");
        Console.WriteLine("PASS short-to-long reflow and invisible departure with a known next onset");

        foreach(int fps in new[]{30,60,144}){
            anchor=Activator.CreateInstance(type);
            step=bind(anchor);
            float draw(int token,Vector3 actor,double at,double age,int following,float w=6)=>
                step(token,actor,View(actor),proj,frame,w,default,At(at),age,following);
            var start=new[]{0,1360,2780,4000,5200,6500,8000};
            int changes=0,boundary=0;
            Vector3 last=default,destination=default;
            var visible=new int[6];
            for(int j=0;j<fps*8;j++){
                double ms=1000.0*j/fps;
                while(ms>=start[boundary+1])boundary++;
                var actor=destination*Math.Clamp((float)((ms-3450)/230),0f,1f);
                float alpha=draw(1+boundary,actor,ms,ms-start[boundary],start[boundary+1]-start[boundary]);
                if(j==0)destination=Ground(pos())+Vector3.UnitZ*(outer+10);
                if(j!=0 && pos()!=last){changes++;Check(ms>=4000&&ms<4040,"one movement at the 4s boundary");}
                if(alpha>.8f)visible[boundary]++;
                if(ms>3679&&ms<3850)Check(alpha>.95f,"keep readable line until boundary fade");
                last=pos();
            }
            foreach(int seen in visible)Check(seen>.8f*fps,"every phrase visible");
            Check(changes==1,"one relocation for six lines, got "+changes);

            // One departure fades in place, then settles at the current
            // camera pose. Wobbling at the former boundary cannot retrigger.
            anchor=Activator.CreateInstance(type);
            step=bind(anchor);
            draw(10,default,9000,800,9000);
            Vector3 original=pos();
            var edge=Ground(original)+Vector3.UnitZ*outer;
            draw(10,edge-Vector3.UnitZ,9300,1100,9000);
            Check(pos()==original,"inner side locked");
            var outOfRange=edge+Vector3.UnitZ*4;
            Check(draw(10,outOfRange,9400,1200,9000)>.99f&&pos()==original,"start fade in place");
            float half=draw(10,outOfRange,9490,1290,9000);
            Check(Math.Abs(half-.5f)<.02f&&pos()==original,"halfway out "+half);
            Check(draw(10,outOfRange,9582,1382,9000)<.05f&&pos()!=original,"change only when faded");
            var replacement=pos();
            Check(Ground(replacement-outOfRange).Length()<=inner+.01f,"inner landing");
            Check(draw(10,outOfRange,9800,1600,9000)>.99f,"rise on same clock");
            for(int j=0;j<fps;j++)
                draw(10,edge+Vector3.UnitZ*(j%2==0?4:-4),9800+j*1000.0/fps,1600+j*1000.0/fps,9000);
            Check(pos()==replacement,"no repeat at old boundary");
            draw(10,new Vector3(3000,0,0),10900,2700,9000);
            Check(pos()!=replacement&&Ground(pos()-new Vector3(3000,0,0)).Length()<=inner+.01f,"teleport discards old pose");

            anchor=Activator.CreateInstance(type);
            step=bind(anchor);
            draw(100,default,12000,0,0);
            last=pos();
            draw(101,default,13100,0,0);
            Check(pos()==last,"observed short gap without next time");
            draw(102,default,15100,0,0);
            Check(pos()!=last,"observed long gap chooses new point");
            var far=Ground(pos())+Vector3.UnitZ*(outer+20);
            last=pos();
            draw(102,far,16000,900,0);
            Check(draw(102,far,16090,990,0)<.6f && pos()==last,"no speculative wait on live source");
            draw(102,far,16200,1100,0);last=pos();
            draw(103,far,16650,0,110);
            Check(pos()==last,"recent relocation reused");
            for(int j=1;j<20;j++)
                Check(draw(103+j,far,16650+110*j,0,110)==1f && pos()==last,"ultra-short cut "+j);
            int moved=0;
            last=default;
            for(int j=0;j<fps*12;++j){
                double ms=j*1000.0/fps;
                var actor=Vector3.UnitZ*(float)(ms*.49);
                draw(200,actor,20000+ms,ms,13000);
                if(j>0&&pos()!=last){
                    Check(Ground(pos()-actor).Length()<=inner+.01f,"sprint re-landing");
                    moved++;
                }
                last=pos();
            }
            Check(moved>=5&&moved<=17,"sprint rate limiting "+moved);
            Console.WriteLine($"PASS range {fps} fps, 6 phrases / {changes} move, one crossing, live/ultra-short/teleport, 12s sprint / {moved} moves");
        }

        // No reflection or array construction inside the measured loop.
        anchor=Activator.CreateInstance(type);step=bind(anchor);
        var view=View(default);
        for(int j=0;j<1000;j++)step(j+1,default,view,proj,frame,11,default,At(4000.0*j),200,4000);
        long before=GC.GetAllocatedBytesForCurrentThread(),begin=Stopwatch.GetTimestamp();
        for(int j=0;j<100000;j++)
            step(1001+j/100,default,view,proj,frame,11,default,At(4000000.0+40*j),200+(j%100)*30,4000);
        long ticks=Stopwatch.GetTimestamp()-begin;
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Check(bytes==0,"range placement allocations "+bytes);
        Console.WriteLine($"PASS 100000 calls to range position update incl. 1000 placements, {bytes} managed bytes, {ticks*1000.0/Stopwatch.Frequency:F2} ms");
    }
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
        TestRange(type);
    }
}
