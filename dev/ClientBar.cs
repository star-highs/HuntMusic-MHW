using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Read the client's own thin, horizontal progress indicator. Never bring it to the front.
internal static class ClientBar {
    const string U="user32.dll";
    [DllImport(U,CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport(U)] static extern bool GetClientRect(IntPtr w,out Rectangle rect);
    [DllImport(U)] static extern bool IsIconic(IntPtr w);
    [DllImport(U)] static extern bool IsWindowVisible(IntPtr w);
    [DllImport(U)] static extern bool PrintWindow(IntPtr w,IntPtr dc,int flags);
    [DllImport(U)] static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
    [DllImport(U)] internal static extern bool SetProcessDPIAware();
    static Bitmap surface;
    static int[] data;
    static int Dist(int a,int b)=>Math.Abs((a&255)-(b&255))+Math.Abs(((a>>8)&255)-((b>>8)&255))+Math.Abs(((a>>16)&255)-((b>>16)&255));
    // A near-solid accent on the left, a distinct near-solid rail to the right.
    // Require consecutive matching rows to avoid treating text and controls as progress.
    internal static double Read(int[] pixels,int width,int height){
        int last=-1,chosen=-1,run=0;
        for(int y=height-44;y>=0;y--){
            int row=y*width,head=pixels[row+2],tail=pixels[row+width-4];
            if(Dist(head,tail)<90){last=-1;run=0;continue;}
            int x=0,bad=0,tailRun=0;
            for(int i=0;i<width;i++){
                int a=Dist(pixels[row+i],head),b=Dist(pixels[row+i],tail);
                if(a<b&&a<=82){
                    if(tailRun>10)bad++;
                    else { x=i+1; tailRun=0; }
                }else if(b<45)tailRun++;
                else bad++;
            }
            if(bad>24||x<4||x>=width-4){last=-1;run=0;continue;}
            run=Math.Abs(last-x)<=2?run+1:1;last=x;
            if(run>=2)chosen=x;
            if(run>14)return -1;
        }
        return chosen<0?-1:chosen/(double)width;
    }
    internal static double Sample(){
        IntPtr w=IntPtr.Zero;
        while((w=FindWindowEx(IntPtr.Zero,w,"OrpheusBrowserHost",null))!=IntPtr.Zero){
            GetWindowThreadProcessId(w,out var pid);
            using(var p=Process.GetProcessById(pid))if(!p.ProcessName.Equals("cloudmusic",StringComparison.OrdinalIgnoreCase))continue;
            if(!IsWindowVisible(w)||IsIconic(w)||!GetClientRect(w,out var r)||r.Width<680||r.Width>8192||r.Height<300)continue;
            int h=Math.Min(200,r.Height);
            if(r.Height>4320||r.Width*r.Height>18000000)return -1;
            if(surface==null||surface.Width!=r.Width||surface.Height!=r.Height){
                surface?.Dispose();
                surface=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
                data=new int[r.Width*h];
            }
            var b=surface;
            try{
                using(var g=Graphics.FromImage(b)){
                    var dc=g.GetHdc();
                    try{
                        if(!PrintWindow(w,dc,3))return -1;
                    }finally{g.ReleaseHdc(dc);}
                }
                var bits=b.LockBits(new Rectangle(0,b.Height-h,b.Width,h),ImageLockMode.ReadOnly,b.PixelFormat);
                try{
                    Marshal.Copy(bits.Scan0,data,0,data.Length);
                    return Read(data,b.Width,h);
                }finally{b.UnlockBits(bits);}
            }finally{
                // Retain the allocation, never retain the client surface or pixel samples.
                using(var g=Graphics.FromImage(b))g.Clear(Color.Black);
                Array.Clear(data,0,data.Length);
            }
        }
        return -1;
    }
}
