# Run last, before the generated P/W and HTML are written. Each replacement is
# unique so upstream changes fail the build instead of dropping the fix.
p=sub(p,'base.StartPosition = FormStartPosition.Manual;\n\t\tbase.ShowInTaskbar = false;\n\t\tBackColor',
          'base.StartPosition = FormStartPosition.Manual;\n\t\tVisibleChanged += (s,e)=>MirrorState141();\n\t\tbase.ShowInTaskbar = false;\n\t\tBackColor')
p=sub(p,'html27 = e.IsSuccess;','html27 = e.IsSuccess;\n            panel141=-1;MirrorState141();')
p=sub(p,'capture33 = (shown33 = null);', '''if(!shutting33){
                capture33=saving?null:Recycle141(capture33);
                shown33=Recycle141(shown33);
            }else capture33=shown33=null;
            if(panel141==2)MirrorState141();''')
p=sub(p,'backed = false;\n\t\t\tif (!base.IsDisposed)', 'backed = false;\n            MirrorState141();\n\t\t\tif (!base.IsDisposed)')
p=sub(p,'backed = true;\n\t\t\t\tdouble num2', '''backed = true;
                MirrorState141(snapshot!=0&&mem.ReadInt32(2004L)==snapshot);
                double num2''')
# 2000..2003 is opacity and 2008..2015 is the opening timestamp. An old
# World never writes the new word and the original visual behavior is retained.
w=sub(w,'bus.mem.Write(24L, 0L);','bus.mem.Write(24L, 0L);\n        bus.mem.Write(2004L,0);')
w=sub(w,'if (num10 != 0L && mem.ReadInt32(2028L) == 1)',
          'bool bars141=false;\n            if (num10 != 0L && mem.ReadInt32(2028L) == 1)')
w=sub(w,'!Controls36(now, vector2 - vector, vector2 + vector, num27, num28)',
          '!(bars141=Controls36(now, vector2 - vector, vector2 + vector, num27, num28))')
w=sub(w,'\n\t\t\tmem.Write(20L, id);\n\t\t\tmem.Write(24L, ScreenBus.Now);',
          '\n            mem.Write(2004L,bars141?id:0);\n\t\t\tmem.Write(20L, id);\n\t\t\tmem.Write(24L, ScreenBus.Now);')

ui=sub(ui,'const period36=1000/90;',read(dev/'perf141.js')+'\nconst period36=1000/90;')
ui=sub(ui,'.track{border-radius:7px;', '''.closed141 .track,.closed141 button{transition:none!important}
.track{border-radius:7px;''')
ui=sub(ui,'e=>window.receiveUpdate13?.(e.data)','e=>mirror141(e.data)||window.receiveUpdate13?.(e.data)')
ui=sub(ui,'requestAnimationFrame(frame36);','frame141=requestAnimationFrame(frame36);',2)
ui=sub(ui,'function frame36(now){','function frame36(now){\n if(!panel141)return;')
ui=sub(ui,'function bars36(now,rate){','function bars36(now,rate,seek141){')
ui=sub(ui,'a.valueAsNumber/1000,rate,b.valueAsNumber/100','seek141??a.valueAsNumber/1000,rate,b.valueAsNumber/100')
ui=sub(ui,'let rate=0,at=0;','let rate=0,at=0,seek141;')
ui=sub(ui,'if(Math.abs(a.valueAsNumber-pos)>.0001)a.value=pos;', '''seek141=at/len;
  // The World already draws the live rail. Keep feeding it the exact clock;
  // update the fallback raster alongside the seconds label or on interaction.
  if((panel141!==2||shown36!==Math.floor(at)||dragging||document.activeElement===a)&&
     Math.abs(a.valueAsNumber-pos)>.0001)a.value=pos;''')
ui=sub(ui,')bars36(now,rate);',')bars36(now,rate,seek141);')
ui=sub(ui,"shown36=sec;put('at',stamp(at));dirty36=true", """shown36=sec;put('at',stamp(at));
   if(panel141===2&&!dirty36&&!dragging)trailing10=now+34;else dirty36=true""")
ui=sub(ui,"if(dragging!=='seek'&&Date.now()-lastSeek>180)$('seek').value=", "if(panel141===1&&dragging!=='seek'&&Date.now()-lastSeek>180)$('seek').value=")
ui=sub(ui,"put('at',stamp(webTime));$('seek').value=", "put('at',stamp(webTime));if(panel141===1)$('seek').value=")

p=sub(p,'warmRun23++;\n\t\twarmed23 = "";','warmRun23++;\n        wanted141="";\n\t\twarmed23 = "";')
p=sub(p,'warmed23 == id || (!matched && mid != "")','warmed23 == id || wanted141 == id || (!matched && mid != "")')
p=sub(p,'int ticket = songSerial;\n\t\tCancelWarm23();\n\t\tint epoch = warmRun23;', '''int ticket = songSerial;
        bool burst=Retarget141(id,Environment.TickCount);
        int epoch = warmRun23;''')
p=sub(p,'bool spare = matched;\n\t\t\tWebView2 webView', '''bool spare = matched;
            if(burst){
                await Task.Delay(180);
                if(ticket!=songSerial||epoch!=warmRun23||!matched||!Playing10||
                   !CanUse10||leaving||access!="ready")return;
            }
            WebView2 webView''')
p=sub(p,'\n\t}\n\n\tprivate void Idle23()', '''
        finally{if(epoch==warmRun23)wanted141="";}
    }

    private void Idle23()''')

# Perf capture is opt-in at startup, independent of the existing stage log.
p=sub(p,'Console27.Start();','Perf141.Begin("player");\n                    Console27.Start();')
p=sub(p,'panelMusic.Finish33();','Perf141.Stop();\n                        panelMusic.Finish33();')
p=sub(p,'if (text == "home")\n\t\t{\n\t\t\treturn true;',
          'if (text == "home")\n\t\t{\n            Perf141.Mark("menu_key",0,wanted?1:0);\n\t\t\treturn true;')
p=sub(p,'site.MediaKey(text);','if(text=="next"||text=="prev")Perf141.Mark("media_key",0,text=="next"?1:2);\n            site.MediaKey(text);')
p=sub(p,'site.Fade26(1.0);','Perf141.Mark("menu");\n        site.Fade26(1.0);')
p=sub(p,'site.Paint22(game, show: false);','Perf141.Mark("close");\n            site.Paint22(game, show: false);')
p=sub(p,'hudGame=game;\n','hudGame=game;\n        if(!show)Branch141(0);\n')
p=sub(p,'Mirror27(game);','Branch141(3);\n                Mirror27(game);')
p=sub(p,'if (saving || backed || lastPath != null ||','if(show)Branch141(1);\n                if (saving || backed || lastPath != null ||')
p=sub(p,'if (!bus.Fresh(0))\n\t\t\t{\n\t\t\t\tClear22();',
          'if (!bus.Fresh(0))\n\t\t\t{\n                Branch141(1);\n\t\t\t\tClear22();')
p=sub(p,'backed = true;\n                MirrorState141','''backed = true;
                Branch141(2);
                if(Perf141.Enabled&&ack141!=snapshot){
                    ack141=snapshot;
                    Perf141.Mark("ack",cacheAt,snapshot);
                }
                MirrorState141''')
p=sub(p,'await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, ms);',
     '''RecordSize142(base.Width,base.Height);
                long capture141=Perf141.Start;
                await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, ms);
                Perf141.Mark("capture",capture141,snapshot,ms.Length);''')
p=sub(p,'if (Same33(ms, area))','''long compare141=Perf141.Start;
                bool equal141=Same33(ms,area);
                Perf141.Mark("compare",compare141,snapshot,equal141?1:0);
                if(equal141)''')
p=sub(p,'string path = (lastPath = Path.Combine(text, "HMPanel22-"','long write141=Perf141.Start;\n                string path = (lastPath = Path.Combine(text, "HMPanel22-"')
p=sub(p,'capture33 = shown33;','Perf141.Mark("publish",write141,snapshot,ms.Length);\n                capture33 = shown33;')
p=sub(p,'Render(dest, chars, name);','''long glyph141=Perf141.Start;
                Render(dest, chars, name);
                Perf141.Mark("glyph_prepare",glyph141,ticket);''')
p=sub(p,'using (Stream stream = moon.ImageData())','long splash141=Perf141.Start;\n            using (Stream stream = moon.ImageData())')
p=sub(p,'bus.Show(snapshot, Short22(text) + Path.DirectorySeparatorChar + Path.GetFileName(lastPath), area.Width, area.Height, alpha);',
     '''bus.Show(snapshot, Short22(text) + Path.DirectorySeparatorChar + Path.GetFileName(lastPath), area.Width, area.Height, alpha);
            Perf141.Mark("splash",splash141,snapshot);''')

p=sub(p,'audioHost34.Controls.Add(p);','Perf141.Mark(spare?"warm_create":"player_create");\n            audioHost34.Controls.Add(p);')
p=sub(p,'spare23 = null;\n\t\tif (webView != null)','spare23 = null;\n        if(webView!=null)Perf141.Mark("warm_dispose");\n\t\tif (webView != null)')
p=sub(p,'bool burst=Retarget141(id,Environment.TickCount);','bool burst=Retarget141(id,Environment.TickCount);\n        Perf141.Mark("warm_request",0,burst?1:0);')
p=sub(p,'warmed23 = id;','warmed23 = id;\n            Perf141.Mark("warm_navigate");')
p=sub(p,'primed34 = true;','primed34 = true;\n                    Perf141.Mark("warm_ready");')
p=sub(p,'bool primed = warm && primed34;','''bool primed = warm && primed34;
            Perf141.Mark("qq_play",0,key,primed?2:prepared?1:0);''')
p=sub(p,'if(started&&p==0){','if(started&&p==0){\n                Perf141.Mark("relay_empty");')
p=sub(p,'if(frames>max-p)return false;','if(frames>max-p){Perf141.Mark("relay_full");return false;}')
p=sub(p,'heard23=Environment.TickCount;', '''{
                                    if(heard23==0)Perf141.Mark("relay_signal",0,playbackTicket10);
                                    heard23=Environment.TickCount;
                                }''')
p=sub(p,'WithLevel("ui")','WithLevel("ui").Replace("INIT_PERF141",Perf141.Detailed?"true":"false").Replace("INIT_LIGHT142",Light142.Enabled?"true":"false")')
p=sub(p,'GetWindowThreadProcessId(foregroundWindow, out var id);',
    'GetWindowThreadProcessId(foregroundWindow, out var id);\n        Light142.Pulse(id==self);')
ui=sub(ui,"raw('track10:'+src+':'+token);","raw('track10:'+src+':'+token);if(measure141)clock141(token);")

w=sub(w,'WorldAspect13.Load();','Perf141.Begin("world");\n            WorldAspect13.Load();')
w=sub(w,'trace.Mark(14, epoch, "unload");','trace.Mark(14, epoch, "unload");\n        Perf141.Stop();')
w=sub(w,'trace.Mark(0, generation, stage);','trace.Mark(0, generation, stage);\n        Perf141.Mark("epoch",0,generation,seconds);')
w=sub(w,'public void OnUpdate(float deltaTime)\n\t{','public void OnUpdate(float deltaTime)\n\t{\n        long sample141=Perf141.Start;')
w=sub(w,'trace.Mark(12, epoch, "update-error");\n\t\t}','''trace.Mark(12, epoch, "update-error");
        }
        finally{if(sample141!=0)Perf141.Mark("sample",sample141,epoch);}''')
w=sub(w,'public void OnImGuiFreeRender()\n\t{','''public void OnImGuiFreeRender()
    {
        long render141=0;
        int epoch141=epoch;''')
w=sub(w,'trace.Mark(18, generation, "renderer-reset");','trace.Mark(18, generation, "renderer-reset");\n                Perf141.Mark("device",0,generation);')
w=sub(w,'trace.Mark(6, generation, "render-resume");','''trace.Mark(6, generation, "render-resume");
            if(Perf141.Enabled){
                render141=Perf141.Start;epoch141=generation;Perf141.ThreadTime();
            }''')
w=sub(w,'trace.Mark(13, epoch, "render-error");\n\t\t}','''trace.Mark(13, epoch, "render-error");
        }
        finally{if(render141!=0)Perf141.Mark("render",render141,epoch141);}''')
w=sub(w,'TextureHandle textureHandle = Renderer.LoadTexture(path, out width, out height);',
    '''long load141=Perf141.Start;
            TextureHandle textureHandle = Renderer.LoadTexture(path, out width, out height);
            if(load141!=0){
                int textures141=textureHandle==TextureHandle.Invalid?0:1;
                foreach(var previous141 in sheets.Values)
                    if(previous141.texture!=TextureHandle.Invalid)textures141++;
                bool valid141=textureHandle!=TextureHandle.Invalid&&width==96*value.columns&&height==96*value.rows;
                Perf141.Mark(valid141?"glyph_load":"glyph_error",load141,line.atlas,textures141);
            }''')
w=sub(w,'TextureHandle textureHandle = Renderer.LoadTexture(text, out num2, out num3);',
    '''long load141=Perf141.Start;
                TextureHandle textureHandle = Renderer.LoadTexture(text, out num2, out num3);
                if(load141!=0){
                    bool got141=textureHandle!=TextureHandle.Invalid;
                    bool valid141=got141&&num2>=200&&num3>=120&&num2<=4096&&num3<=4096;
                    Perf141.Mark(valid141?"texture_load":"texture_error",load141,num,old.Count+
                        (current!=TextureHandle.Invalid?1:0)+(got141?1:0));
                }''')
w=sub(w,'now26 = new Layer26(this','Perf141.Mark("verse",0,epoch);\n                now26 = new Layer26(this')

perf_source=read(dev/'perf141.cs')+'\n'+read(dev/'light142.cs')
p+='\n'+perf_source+'\n'
w+='\n'+perf_source+'\n'
