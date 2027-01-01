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
