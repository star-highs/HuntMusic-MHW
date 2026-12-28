p=sub(p,'private readonly DesktopPipe desktop5','private readonly PlayerHud hud5=new PlayerHud();\n    private readonly DesktopPipe desktop5')
p=sub(p,'private bool punctuationHeld;', '''private bool hudHeld;
    internal bool HudToggle(bool enabled,bool pressed){
        bool fresh=pressed&&!hudHeld;
        hudHeld=pressed;
        return enabled&&fresh;
    }
    private bool punctuationHeld;''')
p=sub(p,'if(shift!=0&&site!=null',r'''if(hot.HudToggle(flag&&!Pressed(16)&&text==null&&shift==0,Pressed(72))&&site!=null&&!site.IsDisposed)
            site.Tell("{\"hudToggle5\":true}");
        if(shift!=0&&site!=null''')
p=sub(p,'public async void Paint22(IntPtr game, bool show)\n\t{','''private IntPtr hudGame;
    public async void Paint22(IntPtr game, bool show)
    {
        hudGame=game;''')
p=sub(p,'if(cmd=="watch7:on"','''if(cmd=="hudview5"){
            if(hudGame!=IntPtr.Zero&&Client22(hudGame,out var area5)&&area5.Width>0&&area5.Height>0)
                Post(js.Serialize(new {hudView5=new[]{area5.Width,area5.Height}}));
            return;
        }
        if(cmd.StartsWith("hud5:",StringComparison.Ordinal)||cmd.StartsWith("hudpref5:",StringComparison.Ordinal)){
            try{
                if(cmd.StartsWith("hud5:"))hud5.Publish(cmd.Substring(5));
                else PlayerHud.Save(cmd.Substring(9));
            }catch{if(cmd.StartsWith("hudpref5:")) Post(js.Serialize(new {hudSaveError5=true}));}
            return;
        }
        if(cmd=="watch7:on"''')
p=sub(p,'desktop5.Dispose(); // shutdown','desktop5.Dispose();\n\t\thud5.Dispose();')
p=sub(p,'Read("coop").Replace','Read("coop").Replace("INIT_HUD5",PlayerHud.Settings()).Replace')
ui=sub(ui,"||!$('lyricsMenu').hidden;", "||!$('lyricsMenu').hidden||$('hudMenu5')?.hidden===false;")
coop=sub(coop,'window.biliAhead=()=>{', '''window.hudEpisode5=t=>{
  const n=sibling(1);
  if(n)return piece(whole.row,n);
  if(!t||t===queue[index]||queueRoute==='coop'||count(t)<2)return t;
  const picked=order==='shuffle'?drawn.get(t[0]):1;
  return picked?piece(t,Math.min(picked,count(t))):null
 };
 window.biliAhead=()=>{''')
coop+="""
<style>
#sourceRow5{position:relative;display:flex;flex-direction:column;flex:none}
#openHud5{box-sizing:border-box;display:flex;width:100%;align-items:center;gap:9px;white-space:nowrap;
 padding:10px 13px;margin:2px 0 5px;background:linear-gradient(110deg,#c52251,#e13d63);color:#fff;
 font-size:14px;font-weight:650;border-radius:11px;box-shadow:0 3px 9px #86153c22}
#openHud5 svg,#hudMenu5 .row5 svg{width:19px;height:19px;stroke-width:1.8;stroke:currentColor;fill:none;stroke-linecap:round;stroke-linejoin:round}
#openHud5 span{font:21px/16px Arial;margin-left:auto}
body[data-q="1"] #openHud5{background:linear-gradient(110deg,#66f2be,#53dfd9);color:#08343d}
body.bili #openHud5{background:linear-gradient(110deg,#c92960,#e33c79)}
#openHud5:hover,#openHud5:focus-visible{filter:brightness(1.09);box-shadow:0 3px 14px var(--hair),inset 0 0 0 1px #fff8}
#hudMenu5{position:fixed;z-index:44;top:50%;left:50%;transform:translate(-50%,-50%);width:min(532px,96vw);
 max-height:calc(100vh - 24px);overflow:auto;padding:16px 21px;color:var(--fg);background:linear-gradient(155deg,var(--panel),var(--base));
 border:1px solid var(--hair);border-radius:20px;box-shadow:0 20px 88px #0b071858,0 0 0 100vmax #0b07184d}
#hudMenu5 .row5,#hudMenu5 .option5{display:flex;align-items:center;justify-content:space-between;gap:8px}
#hudMenu5 .row5>b{font-size:17px;display:flex;align-items:center;gap:9px}#hudMenu5 .option5{cursor:pointer;padding:6px 0}
#hudMenu5 .row5 svg{color:var(--tint)}
#fieldHead5{border-top:1px solid var(--hair);margin-top:5px;padding:9px 0 7px;font-weight:600;font-size:13px}
#fieldTip5{font-size:12px;color:var(--muted);font-weight:400}
#fields5{display:grid;grid-template-columns:repeat(4,1fr);gap:6px}
#fields5 label{font-size:13px;color:var(--muted);border:1px solid var(--hair);border-radius:8px;display:flex;align-items:center;gap:7px;padding:6px 10px;cursor:pointer}
#fields5 label:last-child{grid-column:span 2}
#fields5 label:has(:checked){background:var(--glass);color:var(--tint);font-weight:600}
#fields5 label:hover{border-color:var(--tint)}
#hudMenu5 #fields5 input{width:14px;height:14px}
#fields5 label:has(:disabled){cursor:default}
#hudMenu5 .option5 small,#caption5{font-size:12px;color:var(--muted)}
#hudMenu5 .option5 kbd{font:12px "Segoe UI",sans-serif;border:1px solid var(--hair);padding:2px 6px;border-radius:5px;background:var(--glass);margin-left:6px}
#hudMenu5 input[type=checkbox]{margin:0;width:17px;height:17px;accent-color:var(--accent)}
#hudMenu5 button,#lyricsMenu #resetLyrics5{font-size:13px;color:var(--tint);padding:6px 9px;border:0;border-radius:8px;background:var(--glass);width:auto;margin:0}
#hudMenu5 button:hover,#lyricsMenu #resetLyrics5:hover{box-shadow:inset 0 0 0 1px var(--tint)}
#hudMenu5 #closeHud5{padding-inline:16px}
#stage5{position:relative;overflow:hidden;touch-action:none;cursor:crosshair;margin:10px auto;border-radius:6px;
 background:linear-gradient(#ffffff12 1px,transparent 1px) center/100% 33.33%,linear-gradient(90deg,#ffffff12 1px,transparent 1px) center/33.33% 100%,radial-gradient(ellipse at 28% 80%,#3e5166,#19263b);
 box-shadow:inset 0 0 0 1px #16142726}
#stage5:before{content:'';position:absolute;inset:50% auto auto 50%;width:10px;height:10px;border-radius:50%;border:1px solid #fffc;transform:translate(-50%,-50%)}
#marker5{display:flex;align-items:center;position:absolute;background:#142034;outline:1px solid #ffdb99;border-radius:4px;cursor:grab;box-shadow:0 3px 8px #0e142950;touch-action:none}
#marker5 svg{display:block;width:100%;height:100%;pointer-events:none}
#stage5.grab5,#stage5.grab5 #marker5{cursor:grabbing}
#marker5:focus-visible{outline:2px solid white}#stage5.grab5 #marker5{outline-color:#9cf4de}
#ranges5{display:grid;grid-template-columns:1fr 1fr;column-gap:22px;margin:8px 0 12px}
#ranges5 label:last-child{grid-column:1/-1}
.range5{display:grid;grid-template-columns:auto minmax(0,1fr) 40px;gap:9px;align-items:center;font-size:13px;color:var(--fg);padding:6px 0;font-variant-numeric:tabular-nums}
.range5 input[type=range]{cursor:pointer;width:100%;min-width:0;margin:0;padding:0;accent-color:var(--accent)}
.range5 output{color:var(--tint);text-align:right}
#lyricControls5{margin:7px 3px 10px;padding:5px 6px;border-block:1px solid var(--hair)}
#lyricControls5 .range5{grid-template-columns:64px minmax(0,1fr) 42px}
#lyricControls5 .sample5{display:flex;justify-content:space-between;align-items:center;height:39px}
#previewLyrics5{color:var(--tint);font-family:"Microsoft YaHei UI";font-weight:600}
#hudError5,#lyricError5{font-size:12px;color:var(--tint)}
aside{min-height:0;overflow-y:auto}
@media(max-height:630px){
 #hudMenu5{padding:10px 18px}
 #hudMenu5 .option5,#hudMenu5 .range5{padding:3px 0}
 #stage5,#ranges5{margin-block:5px}
 #fieldHead5{padding:5px 0}
 #fields5 label{padding-block:4px}
 #openHud5{margin:0;padding-block:7px}
}
</style>
<script>
$('relay22').insertAdjacentHTML('beforebegin','<div id="sourceRow5"><span id="source5"></span></div>');
"""+read(dev/'hud-next.js')+'\n'+read(dev/'hud.js')+'\n</script>\n'
p=sub(p,'pump.Tick += delegate\n\t\t\t{\n\t\t\t\tSync();',"""pump.Tick += delegate
            {
                if(!base.Visible&&online&&!shutting33)Post("{\\"tick5\\":true}");
                Sync();""")
