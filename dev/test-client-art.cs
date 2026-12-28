using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;

// Tests the shipped observer without starting it or opening a desktop session.
internal static class TestClientArt {
    const BindingFlags Static=BindingFlags.Static|BindingFlags.NonPublic;
    static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
    static Size SizeOf(string value){
        using(var bytes=new MemoryStream(Convert.FromBase64String(value)))
        using(var image=Image.FromStream(bytes))return image.Size;
    }
    static void Main(string[] args){
        var observer=Assembly.LoadFrom(args.Length>0?args[0]:@"release\nativePC\HuntMusicMod\HuntMusicDesktop.exe");
        var library=observer.GetType("ClientLibrary",true);
        var serializer=new JavaScriptSerializer();
        var predict=library.GetMethod("Predict",Static);
        var entryType=library.GetNestedType("Entry").MakeArrayType();
        object Row(int id,int display,long random)=>new {displayOrder=display,randomOrder=random,
            track=new{id,name="曲目 "+id,duration=210000}};
        var a=Row(11,0,6000000000L);
        var b=Row(22,1,2100000000L);
        var c=Row(33,2,8000000000L);
        var d=Row(44,3,3500000000L);
        object rows(params object[] items)=>serializer.Deserialize(serializer.Serialize(items),entryType);
        var entries=rows(c,b,d,a);
        string next(string id,bool? shuffle=null,bool loop=false,params string[] history){
            var t=predict.Invoke(null,new object[]{entries,id,history,shuffle,loop});
            return (string)t?.GetType().GetField("id").GetValue(t);
        }
        Check(next("11",false)=="22"&&next("11",true)=="33","display and 64-bit shuffle order");
        Check(next("11",null,false,"11","44","22")=="33","inferred shuffle");
        Check(next("11",false,false,"11","44","22")=="22","explicit SMTC mode");
        Check(next("22",null,false,"22","11")=="33","inferred display order");
        Check(next("44",false)==null&&next("44",false,true)=="11","queue boundary and repeat list");
        Check(next("33",true,true)==null&&next("55")==null,"unknown shuffle and missing song");
        entries=rows(a,b,Row(11,2,10));Check(next("11")==null,"ambiguous match");
        entries=rows(a,Row(22,1,6000000000L));Check(next("11",true)==null,"duplicate random rank");
        entries=rows(a);Check(next("11",false,true)==null,"single song");
        Console.WriteLine("PASS desktop queue predictions, 64-bit shuffle, history, repeat list and ambiguous states");
        string Artwork(string picUrl,string cover=""){
            var entry=serializer.Deserialize(serializer.Serialize(new {name="专辑",picUrl,cover}),library.GetNestedType("Album"));
            return (string)library.GetMethod("Artwork",Static).Invoke(null,new[]{entry});
        }
        string original="https://p4.music.126.net/abc==/123456789.jpg";
        Check(Artwork(original.Replace("https:","http:")+"?param=96y96#abc")==original,"original URL");
        Check(Artwork("",original)==original,"cover fallback");
        foreach(var url in new[]{"https://p3.music.126.net.example.org/a.jpg","https://user@p3.music.126.net/a.png",
                                  "https://p4.music.126.net:444/a.jpg","https://p3.music.126.net/audio.mp3","file:///c:/a.jpg"})
            Check(Artwork(url)=="","rejected invalid URL");
        void Decode(int width,int expected,ImageFormat format){
            using(var bitmap=new Bitmap(width,width))
            using(var data=new MemoryStream()){
                bitmap.Save(data,format);
                var art=observer.GetType("Desktop").GetMethod("DecodeArt",Static).Invoke(null,new object[]{data.ToArray()});
                string Get(string key)=>(string)art.GetType().GetField(key).GetValue(art);
                Check(SizeOf(Get("hud"))==new Size(96,96),"HUD size");
                var preview=Get("preview");
                Check(expected==0?preview==null:SizeOf(preview)==new Size(expected,expected),"SMTC preview size");
                Check(serializer.Serialize(new{desktop7=art}).Length<400000,"bounded pipe packet");
            }
        }
        Decode(96,0,ImageFormat.Png);
        Decode(512,512,ImageFormat.Png);
        Decode(1024,1024,ImageFormat.Jpeg);
        Decode(2048,800,ImageFormat.Png);
        Console.WriteLine("PASS observer album URL validation, full image, bounded SMTC preview and 96px HUD");
    }
}
