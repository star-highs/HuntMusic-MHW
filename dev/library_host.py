# Keep a single local player page, even when the startup library is QQ or Bilibili.
p=sub(p,"Bili.Allow(bili ? Bili.Dress(Interface36()) : Interface36())","Bili.Allow(Interface36()).Replace(\"INIT_BILI\",bili?\"true\":\"false\")")
p=rewrite_between(p,"\n\t\tif (!qq)\n\t\t{\n\t\t\treturn text;\n\t\t}\n\t\treturn text.Replace(\"用网易云音乐 App", "\n\t}\n\n\tprivate void StopQQ()", "\n\t\treturn text;")

p=sub(p,'internal bool Ready\n','internal bool AccountReady10\n')
p=sub(p,'base.Controls.Add(p);','Root10.Controls.Add(p);',2)
p=sub(p,'private async void Command(string cmd, Action dismiss)','private async void Dispatch10(string cmd, Action dismiss)')
p=sub(p,'private void Post(string json)','private void SendPacket10(string json)')
# Navigation or a concurrent command can initialize the bridge after Run's
# first probe. Recheck in the destination document before assigning it.
p=sub(p,'ExecuteScriptAsync("window.__huntRun8=" + bridge',
        'ExecuteScriptAsync("if(typeof window.__huntRun8!==\'function\')window.__huntRun8=" + bridge')
p=sub(p,'Post(text2);','PostCatalog10(text2);',2)
p=sub(p,'Post(text);\n\t\t\t\t\t}\n\t\t\t\t\tpass++;','PostCatalog10(text);\n\t\t\t\t\t}\n\t\t\t\t\tpass++;')
p=sub(p,'text2.StartsWith("{\\"guest17\\":true,")','text2.Contains("\\"guest17\\":true")')
p=sub(p,'if (!shutting33 && html27)','if (!shutting33 && Root10.html27)')
p=sub(p,'song = new { ask.n, ask.by, ask.key, ask.text, rows }','song = new { ask.n, ask.by, ask.key, ask.text, rows, qq10=true }')
p=sub(p,'if (online && access == "ready" && !shutting33 && !reopening && !leaving)','if (CanUse10 && (Ready||owner10!=null))')
p=sub(p,'desktopKeys5 ? "timingClient7.txt" : qq ? "timingQQ24.txt" : (bili ?', 'desktopKeys5 ? "timingClient7.txt" : (owner10??Catalog10).qq ? "timingQQ24.txt" : ((owner10??Catalog10).bili ?')
# The session created first can be any of the three. Select by track ID, not that session.
p=sub(p,'if (reply.parts != null && site.bili)','if (reply.parts != null)')
p=sub(p,'if (qq || bili || shutting33 || base.IsDisposed || web == null || web.CoreWebView2 == null)', '''if(qq||bili){
            var net=Service10("ne");
            return await net.CloudReady10()?await net.CoopPage(script):null;
        }
        if (shutting33 || base.IsDisposed || web == null || web.CoreWebView2 == null)''')
p=rewrite_between(p,'\t\t\tswitch (cmd)\n\t\t\t{\n\t\t\tcase "platform:qq":','\t\t\tif (cmd.StartsWith("coop:",','')
p=rewrite_between(p,'\t\t\tif (cmd.StartsWith("ly", StringComparison.Ordinal))','\t\t\tif (cmd.StartsWith("vol:"))','')
p=sub(p,'if (access != "ready")\n\t\t\t{\n\t\t\t\tif (cmd == "qqLogin"', '''if (cmd.StartsWith("ly",StringComparison.Ordinal)){Lyrics.Message(cmd);return;}
            if (access != "ready" && !cmd.StartsWith("bind:") && cmd!="pauseweb" && cmd!="relay22" &&
                !cmd.StartsWith("alpha:") && !cmd.StartsWith("align24:") && cmd!="smooth37:0" &&
                cmd!="smooth37:1" && cmd!="smooth37:2" && !cmd.StartsWith("font30:"))
            {
                if (cmd == "qqLogin"''')
# WebView creation, login state and the QQ player live in their own session.
p=sub(p,'\t\tstep = "加载登录页";\n\t\tweb = new WebView2', '''        await PrepareLibrary10(env);
        if(!online||shutting33||IsDisposed)return;
        pump.Interval = 100;
        pump.Tick += (sender,args)=>Tick10();
        pump.Start();
    }

    private async Task PrepareLibrary10(CoreWebView2Environment env)
    {
        step = "加载登录页";
        web = new WebView2''')
p=sub(p,'base.Controls.Add(web);\n\t\t_ = web.Handle;', 'Root10.Controls.Add(web);\n\t\t_ = web.Handle;')
p=sub(p,'Fit();\n\t\t\tApplyMute();\n\t\t\tnavigated = false;', '''Root10.Fit();
            core.IsMuted=true;
            ApplyMute();
            navigated = false;''')
p=rewrite_between(p,'\t\t\tpump.Interval = (qq ? 110 : 190);','\n\t\t}\n\t}\n\n\tprivate bool Official','')
p=sub(p,'\t\t\tif (web != null && web.CoreWebView2 != null)\n\t\t\t{\n\t\t\t\tint num = (int)Math.Round(60.0', '''            var web=Catalog10.web;
            if (web != null && web.CoreWebView2 != null)
            {
                int num = (int)Math.Round(60.0''')
p=sub(p,'web.SetBounds(0, num, base.Width, base.Height - num);','web.SetBounds(0, num, base.Width, Math.Max(1,base.Height - num - (int)Math.Round(98.0*ui.ZoomFactor*DeviceScale())));')
p=sub(p,'private void View(bool open)\n\t{','''private void View(bool open)
    {
        if(!Viewing10||web==null||web.IsDisposed)return;
        if(host10!=null){host10.View10(web,open);return;}
        View10(web,open);
    }
    private void View10(WebView2 web,bool open)
    {
        if(open)Fit();''')
p=sub(p,'Post(open ? "{\\"panel\\":true}" : "{\\"panel\\":false}");',
        'SendPacket10(open ? "{\\"panel\\":true}" : "{\\"panel\\":false}");')
p=sub(p,'BeginInvoke(new Action(BrowserStopped26));','''if(host10!=null)host10.BeginInvoke(new Action(LibraryFailed10));
                else BeginInvoke(new Action(BrowserStopped26));''')
p=sub(p,'private void MonitorBrowser(CoreWebView2 core)','private void MonitorBrowser(CoreWebView2 core,bool catalog=false)')
p=sub(p,'MonitorBrowser(core);','MonitorBrowser(core,true);')
p=sub(p,'\t\t\tfailed = true;\n\t\t\ttry\n\t\t\t{\n\t\t\t\tif(host10!=null)', '''            if(catalog&&host10==null&&!Playing10&&e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited){
                try{BeginInvoke(new Action(()=>RestoreCatalog10(core)));}catch(InvalidOperationException){}
                return;
            }
            failed = true;
            try
            {
                if(host10!=null)''')
p=sub(p,'f.ShowDialog(this)','f.ShowDialog(Root10)')
p=sub(p,'privateDisplay = true;\n\t\t\tClear22();','privateDisplay = true;\n\t\t\tRoot10.Clear22();')
# QQ playback callbacks need the visible host's WinForms message loop.
i=p.index('private async Task<WebView2> InitPlayer23')
j=p.index('private async Task<WebView2> ReadyPlayer23()',i)
p=p[:i]+sub(p[i:j],'BeginInvoke((Action)delegate','Root10.BeginInvoke((Action)delegate',2)+p[j:]
p=sub(p,'Lyrics.Message("lystop:" + Lyrics.generation);','if(Playing10)Lyrics.Message("lystop:" + Lyrics.generation);',2)
p=sub(p,'StopQQ();\n\t\t\tLyrics.Message("lystop:" + key);\n\t\t\trequest++;',
        'StopQQ();\n\t\t\tif(Playing10)Lyrics.Message("lystop:" + key);\n\t\t\trequest++;')
p=sub(p,'if (before != access || leaving)','if (!Viewing10 || before != access || leaving)')
p=sub(p,'if (before != access || leaving || base.IsDisposed)','if (!Viewing10 || before != access || leaving || base.IsDisposed)')
p=sub(p,'if (desktopKeys5 || leaving || !online || busy || (!base.Visible && !webSelected && !biliMore))','if (!CanUse10 || leaving || !online || busy || (!Root10.Visible && !webSelected && !biliMore && !PagePending10))')
p=sub(p,'if (access != "ready")\n\t\t\t{\n\t\t\t\tawait GateTick();','if (access != "ready")\n\t\t\t{\n\t\t\t\tif(Viewing10)await GateTick();')
p=sub(p,'Meter23();\n\t\t\tif (qq && webSelected)','if (qq && webSelected)')
p=sub(p,'web.Visible || (qq && !base.Visible) || (qq && ++memberPulse24 % 3 != 0)','web.Visible || (qq && (!Viewing10||!Root10.Visible)) || (qq && ++memberPulse24 % 3 != 0)')
p=sub(p,'(base.Visible || bili || biliMore) ? "sync" : "pulse"','(Root10.Visible && Viewing10 || bili || biliMore || PagePending10) ? "sync" : "pulse"')
p=sub(p,'biliMore = text2?.Contains("\\"more\\":true") ?? false;',r'''biliMore = text2?.Contains("\"more\":true") ?? false;
            if(text2!=null&&text2.Contains("\"page\":")){
                bool more=text2.Contains("\"partial23\":true");
                pollUntil10=more?unchecked(Environment.TickCount+12000):Environment.TickCount;
                biliMore|=more;
            }''')
p=sub(p,'AutoRelay23();','if(!Root10.relayStarted10){Root10.relayStarted10=true;Root10.AutoRelay23();}')
# Keep private account pages off the mirrored game surface, even when a
# different catalog was the first one opened.
i=p.index('private void Mirror27(')
i=p.rindex('private void ',0,i)
j=p.index('private void Meter23()',i)
section=p[i:j]
section=section.replace('web != null && web.Visible','Catalog10.web?.Visible==true')
section=section.replace('web == null || web.Visible','Catalog10.web==null || Catalog10.web.Visible')
section=section.replace('access != "ready" || web.Visible','access != "ready" || Catalog10.web==null || Catalog10.web.Visible')
section=section.replace('access != "ready"','Catalog10.access != "ready"').replace('privateDisplay','Catalog10.privateDisplay')
section=section.replace('mem.Write(2024L, qq ?', 'mem.Write(2024L, Catalog10.qq ?')
p=p[:i]+section+p[j:]
# Keep one volume preference, one capture loop and one audible engine.
p=sub(p,'if (!relay || level <= 0)','if (!Root10.relay || Root10.level <= 0)')
p=sub(p,'private void SetVolume(int value)\n\t{','''private void SetVolume(int value)
    {
        if(host10!=null){if(value!=host10.level)host10.SetVolume(value);return;}
        foreach(var s in services10)s.level=Math.Max(0, Math.Min(100,value));''')
p=rewrite_between(p,'\tprivate void ApplyMute()','\tprivate async Task BeginOfficial', '''    private void ApplyMute()
    {
        if(shutting33)return;
        if(host10!=null){host10.ApplyMute();return;}
        bool silent=desktopKeys5||level==0;
        if(ui?.CoreWebView2!=null)ui.CoreWebView2.IsMuted=silent||(Audio10.webSelected&&!Coop.Echo);
        MuteService10(silent);
        foreach(var s in services10)s.MuteService10(silent);
    }

    private void MuteService10(bool silent)
    {
        if(shutting33)return;
        silent|=!Playing10||!webSelected;
        if(web?.CoreWebView2!=null)web.CoreWebView2.IsMuted=silent||qq;
        if(qq&&player?.CoreWebView2!=null)player.CoreWebView2.IsMuted=silent||!matched;
    }

''')
p=rewrite_between(p,'\tprivate async Task BeginOfficial(string cmd)','\tprivate async Task AccountAction(bool change)','')
p=sub(p,'int n = ++biliSerial;', 'int n = ++Root10.biliSerial;')
p=sub(p,'if (cmd == "pauseweb")\n\t\t\t\t{\n\t\t\t\t\tif (online)',
        'if (cmd == "pauseweb")\n\t\t\t\t{\n                    if(Playing10)Root10.FollowAudio10();\n\t\t\t\t\tif (online)')
p=sub(p,'limiter23 = (qq ? num :','limiter23 = (Audio10.qq ? num :')
p=sub(p,'int browser = (int)ui.CoreWebView2.BrowserProcessId;', 'int browser = relayBrowser10 = AudioBrowser10();')
p=sub(p,'if (!flag)\n\t\t\t{\n\t\t\t\tAudioOff22();\n\t\t\t\tPost("{\\"relay\\":false,',
        'if (!flag)\n\t\t\t{\n\t\t\t\tAudioOff22();\n                try{await OutputLevel10();}catch{}\n\t\t\t\tPost("{\\"relay\\":false,')
p=rewrite_between(p,'\t\t\tif (!qq)\n\t\t\t{\n\t\t\t\tawait ui.ExecuteScriptAsync("window.cast22=', '\n\t\t\tif (ticket != relayId)', '            await OutputLevel10();')
p=rewrite_between(p,'\t\t\t\tif (!qq)\n\t\t\t\t{\n\t\t\t\t\tawait ui.ExecuteScriptAsync("window.cast22=false;', '\n\t\t\t}\n\t\t\tcatch', '                await OutputLevel10();')
p=sub(p,'connecting23 = false;\n\t\t\tmeter23 = "";', 'connecting23 = false;\n            FollowAudio10();\n\t\t\tmeter23 = "";')
