using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Collections;
using System.Text.RegularExpressions;
using System.Collections.Generic;
class TestPipe {
 [STAThread] static int Main(){
    var lib=Assembly.LoadFrom(@"release\nativePC\HuntMusicMod\HuntMusicPlayer.dll");
    var t=lib.GetType("DesktopPipe");
    var ly=lib.GetType("SongLyrics");
    Directory.CreateDirectory("testprefs");
    var lyrics=Activator.CreateInstance(ly,new object[]{new Action<string>(s=>{}),Path.GetFullPath("testprefs/lyricMode.txt")});
    var text=ly.GetField("localLines7",BindingFlags.NonPublic|BindingFlags.Instance);
    using(var pipe=(IDisposable)Activator.CreateInstance(t))
    using(var owner=new Form()){
        var hwnd=owner.Handle;
        var delays=new List<double>();
        int tracks=0;bool cover=false,missing=false;
        long words=-1,first=-1;
        var watch=Stopwatch.StartNew();
        t.GetMethod("Start").Invoke(pipe,new object[]{owner,new Action<string>(s=>{
            if(s.Contains("\"track\"")){
                tracks++;
                var stamp=Regex.Match(s,"\\\"sample\\\":\\\"u([0-9]+)\\\"");
                if(stamp.Success)delays.Add((DateTime.UtcNow.Ticks-long.Parse(stamp.Groups[1].Value))/(double)TimeSpan.TicksPerMillisecond);
                if(first<0)first=watch.ElapsedMilliseconds;
                if(s.Contains("\"art\":\"iVBOR"))cover=true;
            }else missing=true;
        }),lyrics});
        while(watch.ElapsedMilliseconds<4800){
            Application.DoEvents();Thread.Sleep(8);
            if(words<0&&(text.GetValue(lyrics) as IList)?.Count>0)words=watch.ElapsedMilliseconds;
        }
        Console.WriteLine("read-only pipe: events="+tracks+" cover="+cover+" firstMs="+first+" localLinesMs="+words+" missing="+missing);
        pipe.Dispose();
        int stopped=tracks;
        for(int i=0;i<15;i++){Application.DoEvents();Thread.Sleep(8);}
        if(tracks!=stopped||t.GetField("process",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(pipe)!=null)return 1;
        Console.WriteLine("PASS detached helper, no queued track after disposal");
        delays.Sort();
        if(delays.Count>0)Console.WriteLine("helper to DLL before WebView ms p50={0:F1} p95={1:F1}",delays[delays.Count/2],delays[(int)(delays.Count*.95)]);
        return tracks>0?delays.Count==tracks?0:1:missing?0:1;
    }
 }
}
