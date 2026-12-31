using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.RegularExpressions;
using ImGuiNET;
using SharpPluginLoader.Core.Rendering;

internal sealed class WorldHud : IDisposable {
    HudBus bus;
    // Current card in the effective game viewport, including its collapse animation.
    internal Vector4 Bounds { get; private set; }
    internal float LyricScale=>bus?.LyricScale??1f;
    internal float LyricOpacity=>bus?.LyricOpacity??1f;
    TextureHandle tex=TextureHandle.Invalid;
    int track=-1;
    long opened;
    string loaded="";
    // Like Screen22, keep recently submitted textures alive across queued frames.
    readonly Queue<(long due,TextureHandle texture)> retired=new Queue<(long,TextureHandle)>();
    long frame;
    internal void RendererReset(){
        Bounds=default;
        retired.Clear();
        tex=TextureHandle.Invalid;
        track=-1;
        loaded="";
    }
    void Drop(){
        if(tex!=TextureHandle.Invalid)retired.Enqueue((frame+12,tex));
        tex=TextureHandle.Invalid;loaded="";
    }
    static string Time(double value)=>((int)value/60)+":"+((int)value%60).ToString("00");
    internal unsafe void Draw(bool custom){
        Bounds=default;
        try{
            frame++;
            while(retired.Count>0&&retired.Peek().due<=frame)retired.Dequeue().texture.Dispose();
            if(bus==null)bus=new HudBus();
            long now=Stopwatch.GetTimestamp();
            var f=bus.Read(now);
            if(f==null){if(track!=-1){Drop();track=-1;}return;}
            if(f.id!=track){
                // Repeated episodes and retries can share the same immutable
                // cover file. Restart the card animation, keep a valid texture.
                if(tex==TextureHandle.Invalid||loaded!=f.cover)Drop();
                track=f.id;opened=now;
            }
            // Keep this layout in sync with the scaled, draggable preview in hud.js.
            bool cover=(f.fields&1)!=0,title=(f.fields&2)!=0&&f.title.Length>0;
            bool artist=(f.fields&4)!=0&&f.artist.Length>0,source=(f.fields&8)!=0&&f.source.Length>0;
            bool time=(f.fields&16)!=0,bar=(f.fields&32)!=0&&f.len>0;
            bool next=(f.fields&64)!=0&&!string.IsNullOrEmpty(f.next);
            float lines=(title?24:0)+(artist?20:0)+(source||time?18:0);
            float body=Math.Max(cover?68:0,lines);
            if(body==0&&!next&&!bar){
                if(loaded.Length>0||tex!=TextureHandle.Invalid)Drop();
                return;
            }
            // Without a title/artist to keep, a compact card could be empty.
            bool collapse=f.state!=4&&f.details==0&&(title||artist)&&(cover||title&&artist||source||time);
            float t=collapse?Math.Clamp(((now-opened)/(float)Stopwatch.Frequency-2.82f)/.24f,0,1):0;
            float expand=1-t*t*(3-2*t);
            bool big=expand>0;
            if(!cover||f.cover.Length==0||(!big&&loaded!=f.cover)){
                if(loaded.Length>0||tex!=TextureHandle.Invalid)Drop();
            }
            else if(big&&loaded!=f.cover){
                Drop();loaded=f.cover;
                if(Regex.IsMatch(Path.GetFileName(loaded),@"^HMHud5-[a-f0-9]{32}\.png$")&&
                   string.Equals(Path.GetDirectoryName(loaded),Path.TrimEndingDirectorySeparator(Path.GetTempPath()),StringComparison.OrdinalIgnoreCase)&&File.Exists(loaded)){
                    long started=Perf141.Start;
                    tex=Renderer.LoadTexture(loaded,out uint w,out uint h);
                    if(started!=0){
                        bool got=tex!=TextureHandle.Invalid;
                        Perf141.Mark(got&&w==96&&h==96?"cover_load":"cover_error",started,track,retired.Count+(got?1:0));
                    }
                    if(w!=96||h!=96){Drop();loaded=f.cover;}
                }
            }
            var view=ImGui.GetMainViewport();
            var font=custom?Renderer.GetFont("HuntMusic21-CJK"):ImGui.GetFont();
            if(font.NativePtr==null)font=ImGui.GetFont();
            if(font.NativePtr==null)return;
            var d=ImGui.GetBackgroundDrawList();
            var visible=WorldAspect13.Visible(view.Size,WorldAspect13.Ratio);
            float baseScale=Math.Min(visible.X/1920f,visible.Y/1080f);
            if(baseScale<=0)return;
            float k=baseScale*Math.Clamp(f.scale,60,175)/100f;
            float width=cover&&lines==0&&!next?88:302;
            float height=body+20+(next?22:0);
            var start=view.Pos+(view.Size-visible)*.5f+
                Vector2.Clamp(new Vector2(f.x,f.y)*baseScale,Vector2.Zero,visible-new Vector2(width,height)*k);
            Vector2 P(float x,float y)=>start+new Vector2(x,y)*k;
            float Width(string label,float em)=>font.CalcTextSizeA(em*k,float.MaxValue,0,label).X/k;
            void Text(float x,float y,float em,uint c,string s,float width){
                if(string.IsNullOrEmpty(s)||width<em)return;
                if(Width(s,em)>width){
                    int lo=0,hi=s.Length;
                    while(hi-lo>1){
                        int mid=(lo+hi)/2;
                        if(Width(s.Substring(0,mid)+"…",em)<=width)lo=mid;
                        else hi=mid;
                    }
                    if(lo>0&&char.IsHighSurrogate(s[lo-1]))lo--;
                    s=s.Substring(0,lo).TrimEnd()+"…";
                }
                d.AddText(font,em*k,P(x+1,y+1),(c>>25)<<24,s);
                d.AddText(font,em*k,P(x,y),c,s);
            }
            const uint Gold=0xffa6daff,Mint=0xffc4edd0,White=0xfff3faff;
            float bottom=36+(body-18)*expand+(next?22:0),right=250+(width-252)*expand;
            var origin=view.Pos+(view.Size-visible)*.5f;
            var lo=(start-origin)/visible;
            var hi=(P(right+1,bottom+2)-origin)/visible;
            Bounds=new Vector4(lo.X,lo.Y,hi.X,hi.Y);
            d.AddRectFilled(P(0,0),P(right+1,bottom+2),0x79000000,9*k);
            d.AddRectFilled(P(0,0),P(right,bottom),0xe529211a,8*k);
            d.AddLine(P(10,1),P(right-10,1),0x55b6e4ff,k);
            string status=f.state==2?"暂停":f.state==3?"缓冲":"";
            double at=f.Position(now);
            float x=28+((cover?86:12)-28)*expand;
            uint Fade(uint c)=>(c&0xffffff)|((uint)(255*expand)<<24);
            if(big&&cover){
                float side=64*expand;
                float left=lines>0?10:(right-side)/2;
                if(tex!=TextureHandle.Invalid)d.AddImageRounded(tex,P(left,9),P(left+side,9+side),Vector2.Zero,Vector2.One,Fade(0xffffffff),5*k);
                else{
                    var center=P(left+side/2,9+side/2);
                    d.AddCircleFilled(center,side*.48f*k,Fade(0xff453438),40);
                    d.AddCircleFilled(center,side*.32f*k,Fade(Gold),40);
                    d.AddCircleFilled(center+new Vector2(6,-4)*expand*k,side*.29f*k,Fade(0xff453438),40);
                }
            }
            if(!big){
                for(int j=0;j<3;j++){
                    float h=status!=""?4:j==1?7:j==0?3:5;
                    d.AddLine(P(10+4*j,16-h),P(10+4*j,16+h),status==""?Mint:Gold,2*k);
                }
                if(time&&status!="")Text(right-43,8,14,Gold,status,34);
            }
            float row=7+(1+(body-lines)/2)*expand;
            if(title||artist){
                Text(x,row,17+(title?2:0)*expand,White,title?f.title:f.artist,right-x-(!big&&time&&status!=""?50:12));
                row+=title?24:20;
            }
            if(expand>.92f){
                if(artist&&title){Text(x,row,15,Fade(0xffdfd6ce),f.artist,right-x-12);row+=20;}
                float limit=right-12;
                if(time){
                    string progress=status.Length>0?status:Time(at)+(f.len>0?" / "+Time(f.len):"");
                    float px=source?Math.Max(x,limit-Width(progress,13)):x;
                    Text(px,row,13,Fade(Mint),progress,right-px-10);
                    limit=px-8;
                }
                if(source)Text(x,row,13,Fade(Gold),f.source,limit-x);
            }
            if(next){
                float left=f.predicted?86:59;
                Text(11,bottom-31,13,Gold,f.predicted?"预计下一首":"下一首",left-15);
                Text(left,bottom-32,14,0xffdfd6ce,f.next,right-left-11);
            }
            if(bar){
                float end=11+(right-22)*Math.Clamp((float)(at/f.len),0,1);
                float y=bottom-5-expand;
                d.AddLine(P(11,y),P(right-11,y),0x48ffffff,2*k);
                d.AddLine(P(11,y),P(end,y),Mint,2*k);
                d.AddCircleFilled(P(end,y),2.5f*k,Gold,12);
            }
        }catch{} // The HUD must never suppress the existing lyric render.
    }
    public void Dispose(){
        Drop();
        while(retired.Count>0){try{retired.Dequeue().texture.Dispose();}catch{}}
        bus?.Dispose();
    }
}
