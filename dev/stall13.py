# Apply after libraries.py. The clock follows the playing source, even if
# another tab is waiting at a login prompt or a library refresh is in flight.
ui=sub(ui,'<div id="lyricNow" hidden></div>',
       '<div style="height:26px;overflow:hidden;display:flex;align-items:center;justify-content:center">'
       '<div id="lyricNow" hidden></div></div>')
ui=sub(ui,'webSeen=false,webDeadline=0;', 'webSeen=false;')
ui=sub(ui,'function stopLocal(){',read(dev/'stall13.js')+'\nfunction stopLocal(){watch13=null;')
ui=sub(ui,'const src=source10(t);\n raw(\'track10:',"const src=source10(t);start13(token,src);\n raw('track10:")
ui=sub(ui,'webDeadline=Date.now()+32000;', '')
ui=sub(ui,'webDeadline=Date.now()+16000;', 'watch13.fallback=null;')
ui=sub(ui,'if(token!==stream||!local)return;',"""if(token!==stream||!local||!watch13||watch13.hold)return;
  resetClock13(0);watch13.started=false;""")
ui=sub(ui,'const sync11=()=>{if(local&&a===engine)clock11',
       """watch13.fallback=fallback;
 const sync11=()=>{
  if(local&&a===engine&&stream===token)progress13(a.currentTime,a.duration,!a.paused,a.seeking||a.readyState<3);
  if(local&&a===engine)clock11""")
ui=sub(ui,'a.onended=()=>{if(local&&stream===token)completed()};',
       'a.onended=()=>{if(local&&a===engine)finish13(token)};')
ui=sub(ui,'if(!done)return;\n lastSeek=Date.now();','if(!done)return;\n resetClock13();lastSeek=Date.now();')
ui=rewrite_between(ui,'  if(local){if(engine.paused)engine.play().catch(', '  else if(index>=0)playAt(index);',"""  if(local){
   const token=stream;
   if(engine.paused||watch13?.hold){
    hold13(false);
    if(engine.ended)finish13(token);
    else engine.play().catch(e=>{if(e.name!=='AbortError')failed13(token,'当前歌曲无法播放')})
   }else{hold13(true);engine.pause()}
  }
  else if(webTrack){
   if(!webSeen||!watch13){stop13('已取消加载');return true}
   const pause=!watch13.hold&&$('play').textContent==='Ⅱ';
   hold13(pause);raw('play');put('play',pause?'▶':'Ⅱ');
   if(pause){webRunning36=false;if(watch13.source!=='qq')clock11(stream,webTime,false)}
  }
""")
ui=sub(ui,"if(s.finished){webTrack=false;completed();return}", """if(!watch13)return;
 // A seek while paused still needs the authoritative clock from the source.
 // A delayed playing/ended pulse cannot resume the UI or advance the queue.
 if(watch13.hold&&(!s.live||s.playing||s.finished||s.mediaId&&s.mediaId!==queue[index]?.[0]))return;
 if(s.finished){finish13(s.seq);return}
 if(s.needsLogin&&(!s.playing||s.stalled)){stop13('请确认登录状态');return}
 if(s.live&&(QQ||!s.mediaId||s.mediaId===queue[index]?.[0]))progress13(s.at,s.len,s.playing,s.stalled);""")
ui=sub(ui,"webTrack=false;raw('pauseweb');completed();return",
       "webTrack=false;raw('pauseweb');finish13(s.seq);return")
ui=rewrite_between(ui,' if(!webSeen&&Date.now()>webDeadline){',' if(!webSeen)return;','')
ui=rewrite_between(ui,'if(s.fail20!==undefined){','loading24=false;gate17(s.access17);',"""if(s.fail20!==undefined){
  if(webTrack)failed13(s.fail20,s.notice||'歌曲暂时不可用',s.login51||/登录/.test(s.notice||''));
  return
 }
 if(s.access17){
  if(watch13&&watch13.source===library10()&&['out','login'].includes(s.access17))stop13('请确认登录状态');
  """)

# Bilibili's address refresh opens another Audio object and changes the stream
# token. Carry failures over the retry, and mark unavailable rows *before* the
# shared handler moves to another video. There is no second skip timer.
coop=sub(coop,'if(b.again===stream&&webTrack){','if(b.again===stream&&webTrack&&watch13&&!watch13.hold){')
coop=sub(coop,'webTrack=false;begin(index);','webTrack=false;continue13(watch13.missed,()=>begin(index));')
coop=sub(coop,'let whole=null,skipped=0;', 'let whole=null;')
coop=sub(coop,'skipped=0;last.at=', 'last.at=')
coop=rewrite_between(coop,'  const lost=s.gone&&s.fail20===stream', ' // 原版放不出来',"""  if(s.gone&&s.fail20===stream&&webTrack&&watch13&&!watch13.hold&&whole&&queueRoute!=='coop'&&order!=='one'){
   whole.row[4]=true;updateBadges24()
  }
  base.update(s)
 };
""")
coop=sub(coop,' function setPlaying(on){',' function setPlaying(on){\n  hold13(!on);')
coop=sub(coop,' function seekTo(t){',' function seekTo(t){\n  resetClock13();')
coop=sub(coop,'client7.tick();publish()', 'poll13();client7.tick();publish()',2)
