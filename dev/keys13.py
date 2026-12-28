# Inject only in the local panel. Account and media WebViews never dispatch
# settings messages, even if they use the same WebView2 profile.
p=sub(p,'if(open)Fit();','''if(!open)deferLogin13=false;
        if(open&&bindings!=null&&(bindings.First||bindings.Dialog)){
            deferLogin13=true;
            return;
        }
        if(open)Fit();''')
p=sub(p,'private readonly ControlKeys hot = new ControlKeys();','''private readonly ControlKeys hot = new ControlKeys();
    private readonly PlayerKeys binding13 = new PlayerKeys();
    private static readonly Func<int,bool> pressed13=Pressed;
    private ScreenBus guide13;
    private long nextGuide13;

    private bool FirstOpen13(bool active){
        if(!binding13.First||binding13.Opened){
            if(guide13!=null){guide13.Dispose();guide13=null;}
            return false;
        }
        if(!active||wanted||clock.ElapsedMilliseconds<nextGuide13)return false;
        nextGuide13=clock.ElapsedMilliseconds+250;
        try{
            if(guide13==null)guide13=new ScreenBus();
            long pulse=guide13.mem.ReadInt64(0);
            long age=ScreenBus.Now-pulse;
            return binding13.ShouldOpen(active,pulse>0&&age>=0&&age<Stopwatch.Frequency/3,wanted);
        }catch{return false;}
    }''')
p=sub(p,'timer.Stop();\n\t\tShutdown33();','timer.Stop();\n        guide13?.Dispose();\n\t\tShutdown33();')
p=sub(p,'musicSite2.Restart = Reopen;', 'musicSite2.Restart = Reopen;\n            musicSite2.bindings=binding13;')
p=sub(p,'site.Restart = Reopen;', 'site.Restart = Reopen;\n                site.bindings=binding13;')
p=sub(p,'site.closing31 = false;','''site.closing31 = false;
        binding13.Opened=true;''')
p=sub(p,'bool flag = foreground && (Pressed(162) || Pressed(163)) && (Pressed(164) || Pressed(165));','''int mask13=(Pressed(17)?1:0)|(Pressed(18)?2:0)|(Pressed(16)?4:0);
        bool usable13=foreground&&!Pressed(91)&&!Pressed(92);
        bool flag=usable13&&mask13==3&&!binding13.Dialog&&!binding13.Typing;''')
p=sub(p,'hot.Step(foreground, Pressed(36), flag, flag && Pressed(37), flag && Pressed(39), flag && Pressed(38), flag && Pressed(40), clock.ElapsedMilliseconds)',
      'binding13.Poll(hot,pressed13,usable13,mask13,clock.ElapsedMilliseconds)')
p=sub(p,'if (!PollKeys(id == self))','if (!PollKeys(id == self) && !FirstOpen13(id == self))')
p=sub(p,'Command(e.TryGetWebMessageAsString(), dismiss);','''var message13=e.TryGetWebMessageAsString();
                if(message13.StartsWith("keys:",StringComparison.Ordinal))KeyMessage(message13);
                else Command(message13,dismiss);''')
p=sub(p,'html27 = e.IsSuccess;','''html27 = e.IsSuccess;
            if(html27&&bindings!=null){
                bindings.Typing=false;
                bindings.Dialog=bindings.First;
                KeyMessage("keys:init");
            }''')
p=sub(p,'if (!done27 && online && html27 && access != "checking"', 'if(!done27 && html27 && bindings!=null && bindings.First)Reached27();\n        if (!done27 && online && html27 && access != "checking"')
p=sub(p,'，或按 Home 收起。','，或按已设置的菜单键收起。',2)
ui=sub(ui,'<small>Home　收起</small>', '<small id="keyHint13">Home　收起</small>')
ui=sub(ui,'<button id="lyricStyle"', '<button id="settings13" aria-label="设置与更新" title="设置与更新" aria-haspopup="dialog">设置</button><button id="lyricStyle"')
ui=sub(ui,"e=>update(e.data)", "e=>window.receiveSettings13?.(e.data)||update(e.data)")
coop+='<style>\n'+read(dev/'keys13.css')+'\n</style><script>\n'+read(dev/'keys13.js')+'\n</script>\n'
