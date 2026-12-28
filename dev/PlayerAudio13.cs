using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;

// Audio routing adapted from the author's 1.3.11 QQ and Stereo40 changes.
// The browser attenuates before loopback. Never amplify full-level input.
internal sealed class RelayAudio13 {
    const float Peak = .32f;
    float gain;
    internal bool Input, Rejected;

    // The two official engines consume different units (linear QQ, squared
    // cloud). The local engine and the co-op mix use the same squared curve.
    internal static string Volume(int level,bool qq,bool cast) {
        var value=cast?level*(qq?.0068:Math.Sqrt(.0068)):level;
        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }
    internal static float Limit(int level,bool qq) {
        float linear=level/100f;
        return .68f*(qq?linear:linear*linear);
    }

    internal void Process(float[] data,int n,float target,float limit,bool reset,bool echo) {
        if(n<0||n>data.Length||(n&1)!=0)throw new ArgumentOutOfRangeException(nameof(n));
        Input=Rejected=false;
        if(reset)gain=0;
        if(!(target>0)||!(limit>0)) {
            Array.Clear(data,0,n);gain=0;return;
        }
        float peak=0;
        // Co-op sums the player's track and a separately limited peer bus.
        float maxInput=echo?.0202f:.0101f;
        for(int i=0;i<n;i++) {
            float sample=Math.Abs(data[i]);
            if(!(sample<=maxInput)) {
                Input=Rejected=true;Array.Clear(data,0,n);gain=0;return;
            }
            if(sample>peak)peak=sample;
        }
        if(peak==0)return;
        Input=true;
        target=Math.Min(target,100f);
        if(peak*target>limit*(echo?2.90f:1.45f)+1e-5f) {
            Rejected=true;Array.Clear(data,0,n);gain=0;return;
        }
        float ceiling=Math.Min(Peak,limit)/peak;
        target=Math.Min(target,ceiling);
        gain=Math.Min(gain,ceiling);
        for(int i=0;i<n;i+=2) {
            gain+=(target-gain)*(gain>target?.004f:.0008f);
            data[i]*=gain;data[i+1]*=gain;
        }
    }

    internal static bool Pack(float[] data,short[] output,int n,int fade) {
        if(n<0||n>data.Length||n>output.Length||(n&1)!=0)
            throw new ArgumentOutOfRangeException(nameof(n));
        bool audible=false;
        for(int i=0;i<n;i++) {
            float sample=data[i];
            if(float.IsNaN(sample)||float.IsInfinity(sample)){
                Array.Clear(output,0,n);return false;
            }
            if(i/2<fade)sample*=(float)(i/2)/fade;
            output[i]=(short)Math.Round(Math.Max(-Peak,Math.Min(Peak,sample))*32767f);
            audible|=output[i]!=0;
        }
        return audible;
    }

    internal static string Meter(int now,int level,int heard,int input,int rejected) {
        bool Recent(int when)=>when!=0&&(uint)(now-when)<1200u;
        if(level==0)return "已静音";
        if(Recent(heard))return "有信号";
        if(Recent(rejected))return "电平异常";
        return Recent(input)?"信号微弱":"等待信号";
    }
}

internal partial class MusicSite {
    volatile int input13,rejected13;
    string WebLevel=>RelayAudio13.Volume(Root10.level,false,Root10.relay);
    string QQLevel=>RelayAudio13.Volume(Root10.level,true,Root10.relay);
    string QFlag13=>Root10.relay?":1":":0";
    void RelayGain(){
        limiter23=RelayAudio13.Limit(level,Audio10.qq);
        relayVolume=level>0?100f:0f;
    }
    void ResetMeter13(){
        heard23=input13=rejected13=0;
        meter23="";
    }

    // A preloaded page may have been created several tracks or volume changes
    // ago. Apply its own route and current level before unmuting it.
    async Task OpenQQ13(int ticket,WebView2 view) {
        bool Current()=>ticket==songSerial&&Playing10&&CanUse10&&player==view&&!view.IsDisposed;
        if(!Current())return;
        var root=Root10;
        if(root.relay&&!root.connecting23&&root.relayBrowser10!=root.AudioBrowser10())
            await root.Switch23(true,false);
        if(!Current())return;
        for(int i=0;i<3;i++) {
            var command="vol:"+QQLevel+QFlag13;
            var result=await PlayerRun(command);
            if(!Current())return;
            if(command!="vol:"+QQLevel+QFlag13)continue;
            if(root.relay&&result!="true")break;
            root.ResetMeter13();
            webSelected=matched=true;
            ApplyMute();
            await QPulse();
            return;
        }
        QError("QQ 音乐未同步音量，请重新播放");
    }
}
