# Run after the library, retry and live request hooks. Keep the old transport
# and packet layout so both versions can share the same lobby.
coop=rewrite_between(coop,'function coopTogether(env){','// 「混响模式」里队友音箱',
                     read(dev/'coop-sync142.js')+'\n')
coop=rewrite_between(coop,' const clip=t=>',' function mine(){',r''' const clip=t=>{
  const text=(i,n)=>(typeof t[i]==='string'||typeof t[i]==='number'?String(t[i]):'').replace(/[\x00-\x1f]/g,' ').slice(0,n);
  const art=typeof t[5]==='string'?t[5].replace(/^http:/,'https:'):'';
  return [String(t[0]),text(1,80),text(2,60),text(3,8),false,/^https:\/\/[^"'\s]{1,200}$/.test(art)?art:'',text(6,8)]
 };
'''+read(dev/'coop-queue142.js')+'\n')
coop=sub(coop,'ready:age<1500,fine:false','ready:age<1500&&(!webPlaying||webRunning36),fine:false')
coop=sub(coop,'platform:()=>source9(queue[index])','platform:()=>mismatch?"":source9(queue[index])')
coop=sub(coop,'if(s.pulse&&webTrack&&s.seq===stream&&s.live)webPlaying=!!s.playing;',
         'if(s.pulse&&webTrack&&s.seq===stream&&s.live&&!(watch13?.hold&&s.playing))webPlaying=!!s.playing;')
coop=sub(coop,' function setPlaying(on){\n  hold13(!on);',
         ' function setPlaying(on){\n  if(webTrack&&!webSeen)return false;\n  hold13(!on);')
coop=sub(coop,'if(local){if(on)engine.play().catch(()=>{});else engine.pause()}',
         'if(local){if(on&&engine.paused&&!engine.ended)engine.play().catch(()=>{});else if(!on)engine.pause()}')
coop=rewrite_between(coop,' function seekTo(t){',' // 「单曲循环」由联机层',""" function seekTo(t){
  const len=local?engine.duration:webLen;
  if(!Number.isFinite(len)||len<=0)return;
  // Call the unwrapped jump. Only a player's own slider publishes a seek.
  base.jump(Math.max(0,Math.min(len-.3,t))/len*1000,true)
 }
""")
coop=sub(coop,'found(){if(mine()&&idOK(queue[index]))together.play(source9(queue[index]),clip(queue[index]),upcoming(),order),together.seek(mine().at)}',
         'found(){const m=mine();if(m&&idOK(queue[index]))together.play(source9(queue[index]),clip(queue[index]),upcoming(),order,m.at,m.playing)}')
coop=sub(coop,'  apply(s,how){\n   mismatch=', '  apply(s,how){\n   const rejoin=mismatch;\n   mismatch=')
coop=rewrite_between(coop,'   if(how.fresh||queue[index]?.[0]!==s.song[0]','   base.modeButtons();mark();redraw22();paintMenu()',"""   const restart=how.fresh||rejoin||s.pl&&(how.seek||how.play)&&!mine();
   if(restart){
    // A follower may join after the track started. Never replace the
    // leader's library or shuffle bag with the small wire preview.
    if(s.o!==self||how.fresh){order='order';take(s);queueTitle='一起听 · 播放列表预览'}
    remote=true;try{playNow(index)}finally{remote=false}
    notice(nameOf(s.by)+(s.o===s.by?' 点了 ':' 切到了 ')+s.song[1])
   }else{
    if(how.queue&&s.o!==self){order='order';take(s)}
    if(how.play)notice(nameOf(s.by)+(s.pl?' 继续播放':' 暂停了'))
   }
""")
coop=sub(coop,' function take(s){\n  queue=[s.song,...s.up];index=0;',""" function take(s){
  recent142.clear();
  for(const row of s.up.slice(16)){
   later142.add(row);
   if(s.o===self)recent142.add(row)
  }
  queue=[s.song,...s.up];index=0;""")
coop=sub(coop,'  playNow(i);\n  if(together.on&&!remote)',"""  recent142.delete(queue[i]);
  playNow(i);
  if(together.on&&!remote)""")
coop=sub(coop,'  base.choose(n)\n };',"""  if(idOK(activePage?.rows?.[n]))recent142.clear();
  base.choose(n)
 };""")
coop=sub(coop,'if(!m){if(index>=0){playAt(index);return true}return base.audioCommand(x)}',"""if(!m){
    if(index<0)return base.audioCommand(x);
    if(!together.leading()&&together.alive(s.o)){
     if(s.pl&&together.ended)notice('等待下一首');
     else{playNow(index);if(!s.pl)together.pause(true,s.at);together.retry()}
    }else playAt(index);
    return true
   }""")
coop=sub(coop,'const on=!s.pl;setPlaying(on);together.pause(on,m.at);',
         'const on=!s.pl,defer=setPlaying(on)===false;together.pause(on,m.at,defer);')
coop=sub(coop,'const to=guest();if(!to){base.enqueue38(t,first);share();return}',
         'const to=guest();if(!to){base.enqueue38(t,first);remember142(t);share();return}')
coop=sub(coop,'!together.leading()||!Array.isArray(m.song))return;',
         '!together.leading()||!Array.isArray(m.song)||typeof m.song[0]!=="string")return;')
coop=sub(coop,'  share();notice(nameOf(from)', '  remember142(t);share();notice(nameOf(from)')
coop=sub(coop,'}base.remove38(i);share()', '}recent142.delete(queue[i]);base.remove38(i);share()')
coop=sub(coop,'}base.trim38();share()', '}recent142.clear();base.trim38();share()')
coop=sub(coop,'if(old===1){together.leave();', 'if(old===1){recent142.clear();together.leave();')
coop=sub(coop,"window.queueCaption9=t=>source(t)+' · '+t[2];",
         "window.queueCaption9=t=>(window.coopLater142(t)?'稍后 · 最近添加 · ':'')+source(t)+' · '+t[2];")
ui=sub(ui,"put('total38',queue.length+' 首');",
       """const room142=window.coopTest?.together;
   const preview142=queueRoute==='coop'&&room142?.on&&room142.state&&!room142.leading();
   put('total38',(preview142?'预览 · ':'')+queue.length+' 首');""")
