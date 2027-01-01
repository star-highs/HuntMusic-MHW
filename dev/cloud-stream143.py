# Run after the WebView/account and direct playback patches.
ui=sub(ui,'media-src https://audio.huntmusic.invalid',
       'connect-src https://audio.huntmusic.invalid; media-src blob: https://audio.huntmusic.invalid')
ui=sub(ui,'const warm=new Map();','const warm=new Map();\n'+read(dev/'cloud-stream143.js'))
ui=sub(ui,'function dispose(a){clearEvents(a);','function dispose(a){closeStream143(a);clearEvents(a);')
ui=sub(ui,'||engine.dataset.id===t[0]||deferPrime142())return;',
       '||engine.dataset.id===t[0]||quietQueue143(t)||deferPrime142())return;')
ui=sub(ui,' const reusable142=src!==',' const reusable142=!previous.pipe143&&(src!==')
ui=sub(ui,'previous.readyState>=3&&!previous.seeking;\n if(prior===',
       'previous.readyState>=3&&!previous.seeking);\n if(prior===')
ui=sub(ui,'else if(prior&&prior!==t[0]&&previous.readyState>=2',
       'else if(!previous.pipe143&&prior&&prior!==t[0]&&previous.readyState>=2')
ui=sub(ui,' engine=picked||new Audio();const a=engine;',
       ''' if(src==='ne'&&canStream143()){
  // A previous hover or a different queue must not keep an active transfer.
  discardNext();watch13.begin143=performance.now()
 }
 engine=picked||new Audio();const a=engine;''')
ui=sub(ui,' function fallback(){\n  if(token!==stream||a!==engine',
       ''' function fallback(why='wait',status=0){
  if(token!==stream||a!==engine''')
ui=sub(ui,'  resetClock13(0);watch13.started=false;\n  if(!a.dataset.standard',
       '''  resetClock13(0);watch13.started=false;
  if(a.pipe143){
   closeStream143(a);
   if(why==='range'||why==='decode'||(a.dataset.standard&&why!=='api')){
    note143(a,'direct',why,status);
    a.dataset.direct143='1';watch13.route142=undefined;
    delete a.dataset.kbps142;delete a.dataset.high;
    notice('网易云 · 正在重试直连…');
    playSource143(a,t[0],!!a.dataset.standard,fallback);play142();return
   }
  }
  if(!a.dataset.standard''')
ui=sub(ui,"   a.dataset.standard='1';\n   delete a.dataset.load142;",
       """   note143(a,'quality',why,status);
   a.dataset.standard='1';
   delete a.dataset.load142;""")
ui=sub(ui,"watch13.route142=undefined;a.src=sourceUrl142(a,t[0],true);",
       "watch13.route142=undefined;playSource143(a,t[0],true,fallback);")
ui=sub(ui,"raw('lystart:'+token+':'+t[0]);local=false;webTrack=true;",
       "note143(a,'web',why,status);raw('lystart:'+token+':'+t[0]);local=false;webTrack=true;")
ui=sub(ui,' if(!picked&&!knownFailed)a.src=sourceUrl142(a,t[0]);',
       """ if(!picked&&!knownFailed){
  const low=src==='ne'&&canStream143()&&performance.now()<preferStandardUntil143;
  if(low)a.dataset.standard='1';
  playSource143(a,t[0],low,fallback)
 }""")
ui=sub(ui,'resume142();sync11();adjust(a);resumePrime142();',
       """resume142();sync11();adjust(a);resumePrime142();
   if(watch13?.notes143?.size)note143(a,'recovered','resume');
   else if(watch13?.begin143!==undefined&&performance.now()-watch13.begin143>3500)note143(a,'slow','start');""")
ui=sub(ui,"const fail=()=>{if(attempt===attempt142)fallback()};",
       "const fail=()=>{if(attempt===attempt142)fallback('decode')};")
