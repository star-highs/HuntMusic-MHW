"""Integrate upstream v1.3.11 relay fixes without replacing the three-library player."""
from pathlib import Path
import hashlib, sys


def qq_audio13(src, dev):
    def original(name, expected):
        raw = (src / name).read_bytes()
        if hashlib.sha256(raw).hexdigest() != expected:
            raise ValueError('Unexpected QQ resource ' + name)
        return raw.decode('utf-8-sig').replace('\r\n', '\n')

    media = original('res_qqmedia','2b36de959bbdd82079f8ba2c85f80076f6f7e3c8bb75e19a04f8337e9ee301c7')
    media = media.replace("window.top!==window||", "").replace(
        " // Each in-mod", """ if(window.top!==window){
  try{if(window.top.location.origin===location.origin)window.top.__huntOutput?.install13(window)}catch{}
  return;
 }
 // Each in-mod""")
    media = media.replace('const v=this.vol;', 'const v=this.cast13&&this.inGraph13(a)?1:this.vol;')
    hook = (dev / 'qq-audio.js').read_text(encoding='utf-8-sig')
    media = media.replace(' const original=HTMLMediaElement', hook + '\n const original=HTMLMediaElement')
    yield 'res_qqmedia', media

    play = original('res_qqplay','da41f7d9c7f74f49939890d39981d299f8a780fc0c77655ceee0b25b162ed00b')
    play = play.replace('[,id,volume,seq]', "[,id,volume,seq,cast='0']").replace(
        "window.__hmAction20('vol:'+volume);",
        "if(!window.__hmAction20('vol:'+volume+':'+cast)&&cast==='1')return false;")
    play = play.replace("if(!cur)return null;", "if(!cur&&!cmd.startsWith('vol:'))return null;")
    left = play.index("  if(cmd==='vol:-1'")
    right = play.index("  window.__gain21=v;", left)
    play = play[:left]+"""  const [,level,cast]=cmd.split(':');
  if(!Number.isFinite(+level))return false;
  const v=Math.max(0,Math.min(100,+level))/100;
  if(cast==='1'&&!out?.level13)return false;
  out?.level13?.(cast==='1',v);
  if(cast==='1'){
   window.__gain21=null;out.viaBar=false;out.apply();return true;
  }
"""+play[right:]
    play = play.replace("  const [,seq,id]=cmd.split(':');", """  const [,seq,id,level,cast]=cmd.split(':');
  if(cur===id&&out&&cast==='1'&&Number.isFinite(+level)&&(out.seq===+seq||!out.seq)){
   const want=Math.min(100,Math.max(0,+level))/100;
   if(!out.cast13||out.viaBar||Math.abs(out.vol-want)>1e-9)window.__hmAction20('vol:'+level+':1');
   else if(!out.checkAt13||performance.now()-out.checkAt13>=800){
    out.checkAt13=performance.now();out.level13(true,want);out.adjust(a);
   }
  }""")
    yield 'res_qqplay', play


if '--verify' in sys.argv and Path(__file__).name == 'audio13.py':
    root13 = Path(__file__).resolve().parent
    for name13, expected13 in qq_audio13(root13/'bin/review/coop8', root13):
        if (root13/'bin'/name13).read_bytes() != expected13.encode('utf8'):
            raise ValueError('Unexpected QQ changes ' + name13)
        print('PASS verified QQ patch', name13)
    sys.exit()

for name13, script13 in qq_audio13(src, dev):
    put(name13, script13)

# Match relay attenuation everywhere, including peer voices and Bilibili.
ui=sub(ui, 'window.cast22 && level>0 ? (1/16777216) : (level/100)**2',
       '(level/100)**2*(window.cast22 ? .0068 : 1)')
ui=sub(ui, 'OBS 只采集游戏时请使用游戏输出。点击切换网页直放，选择自动保存。',
       '只采集游戏时请选择游戏输出。“有信号”表示本机已写出音频，请录制一小段确认。点击切换网页直放，选择自动保存。')
coop=sub(coop, '网页音量被压到 1/16777216', '网页音量乘以 0.0068')
coop=sub(coop, 'if(ac)near(out.gain,level===0?0:window.cast22?1/16777216:(level/100)**2);',
         'if(ac)near(out.gain,echoLevel13());')
coop=sub(coop, ' function echoTick(){', ''' const echoLevel13=()=>(level/100)**2*(window.cast22 ? .0068 : 1);
 window.syncEcho13=()=>{
  if(!ac)return;
  out.gain.cancelScheduledValues(ac.currentTime);
  out.gain.setValueAtTime(echoLevel13(),ac.currentTime);
 };
 function echoTick(){''')

# Media levels and the active PID belong to the selected track, not the catalog.
p=rewrite_between(p,'\tprivate int WebLevel','\tprivate string TimePref24','')
p=sub(p,'+ QQLevel + ":" + key)', '+ QQLevel + ":" + key + QFlag13)',2)
p=sub(p,'PlayerRun("vol:" + QQLevel)', 'PlayerRun("vol:" + QQLevel + QFlag13)')
p=sub(p,'PlayerRun("pulse:" + key + ":" + mid)',
      'PlayerRun("pulse:" + key + ":" + mid + (Root10.relay ? ":"+QQLevel+":1" : ""))')
p=sub(p,'webSelected = true;\n\t\t\t\t\tmatched = true;\n\t\t\t\t\tApplyMute();\n\t\t\t\t\tawait QPulse();',
      'await OpenQQ13(ticket,p);',2)
p=rewrite_between(p,'\t\t\tstring text = ((level == 0) ? "已静音"', '\n\t\t\tif (!(text == meter23))',
                  '            string text=RelayAudio13.Meter(Environment.TickCount,level,heard23,input13,rejected13);')
p=rewrite_between(p,'\tprivate void RelayGain()', '\tprivate void AudioOff22()', '')
p=sub(p,'heard23 = 0;\n\t\tmeter23 = "";','ResetMeter13();')

# Retain the public Mix22 contract. Signal readiness when the endpoint starts,
# even when paused, and release the capture buffer before processing it.
loop='public static void Loop(int pid, Func<bool> active, Action<float[], int> accept, WaitHandle halt = null)'
p=sub(p,loop,loop+'''
    {
        Loop13(pid,active,(data,n,reset)=>accept(data,n),halt,null);
    }

    internal static void Loop13(int pid, Func<bool> active, Action<float[],int,bool> accept, WaitHandle halt, Action ready)''')
p=sub(p,'flag = true;\n\t\t\tfloat[] array = new float[48000];',
        'flag = true;\n            ready?.Invoke();\n            float[] array = new float[48000];')
p=sub(p,'accept(array, n * 2);','')
p=sub(p,'capture.Release(n);\n\t\t\t\t\t}', '''capture.Release(n);
                    }
                    if(n>0&&n<=array.Length/2)accept(array,n*2,(flags&3)!=0);''')
p=sub(p,'TaskCompletionSource<bool> opened = new TaskCompletionSource<bool>();',
        'TaskCompletionSource<bool> opened = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);')
p=rewrite_between(p,'\t\t\t\t\t\tfloat gain = 0f;\n\t\t\t\t\t\tMix22.Loop(', '\n\t\t\t\t\t}\n\t\t\t\t\tfinally', '''                        var dsp=new RelayAudio13();
                        Mix22.Loop13(browser,()=>ticket==relayId,(samples,n,reset)=>{
                            if(ticket!=relayId||!relay)return;
                            dsp.Process(samples,n,relayVolume,limiter23,reset,Coop.Echo);
                            if(ticket!=relayId||!relay)return;
                            if(dsp.Input){
                                input13=Environment.TickCount;
                                if(dsp.Rejected)rejected13=input13;
                            }
                            if(sink.Write(samples,n)&&sink.Audible13&&ticket==relayId)
                                heard23=Environment.TickCount;
                        },halt,()=>opened.TrySetResult(true));''')
p=sub(p,'if (ticket == relayId)\n\t\t\t\t\t\t\t\t\t{\n\t\t\t\t\t\t\t\t\t\tawait ChangeRoute(enabled: false);',
      '''while(connecting23&&ticket==relayId&&!shutting33)await Task.Delay(40);
                                    if(ticket==relayId&&!shutting33)
                                    {
                                        await Switch23(false,false);''')

# Report only non-silent samples actually written to a started render endpoint.
p=sub(p,'Format format = PCM();\n\t\t\t\tclient.Init(0, 2282225664u',
      'Format format = new Format {tag=1,channels=2,rate=48000,bps=192000,align=4,bits=16};\n                client.Init(0, 2282225664u')
p=rewrite_between(p,'\t\tpublic bool Write(float[] buffer, int len)','\n\t\tpublic void Dispose()', '''        readonly short[] pcm13=new short[48000];
        internal bool Audible13;
        public bool Write(float[] buffer,int len)
        {
            Audible13=false;
            int frames=len/2;
            if(frames<=0||frames>max||(len&1)!=0||len>pcm13.Length)return false;
            client.Padding(out var p);
            if(started&&p==0){
                client.Stop();
                client.Reset();
                started=false;
            }
            if(frames>max-p)return false;
            bool heard=RelayAudio13.Pack(buffer,pcm13,len,p==0?Math.Min(frames,144):0);
            render.Buffer(frames,out var ptr);
            try{
                if(heard)Marshal.Copy(pcm13,0,ptr,len);
                Audible13=heard;
            }finally{
                render.Release(frames,Audible13?0:2);
            }
            if(!started&&p+frames>=Math.Min(max,960)){
                client.Start();
                started=true;
            }
            return started;
        }
''')
