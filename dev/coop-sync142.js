// The wire format is shared with v1.4.1. Only a reliable control event can
// arm a seek. Heartbeats supply the first live clock and detect disconnects.
function coopTogether(env){
 const BEAT=1000,PING=4000,GONE=7000,HB_OLD=4500;
 let on=false,S=null,hb=null,pending=null,ended=false,steady=false,joinAt=0,bornAt=0,nextBeat=0,nextPing=0,syncAt=-1e9,controlRev=0;
 const seen=new Map(),lag=new Map();
 const newer=(a,b)=>!b||a.r>b.r||a.r===b.r&&a.by>b.by;
 const me=()=>env.self();
 const delay=id=>{const l=lag.get(id);return l&&l.length?Math.min(...l):0};
 const alive=id=>id===me()||env.now()-(seen.get(id)??-1e9)<GONE;
 const mates=()=>[...seen.keys()].filter(alive);
 const expected=()=>hb&&S&&hb.k===S.k&&env.now()-hb.t<=HB_OLD?
  hb.at+(S.pl?(env.now()-hb.t)/1000:0):null;
 const changed=(a,b)=>a.od!==b.od||JSON.stringify(a.up)!==JSON.stringify(b.up);
 const newKey=()=>(S?S.r+1:1)+'.'+me().slice(-6)+'.'+Math.floor(env.rand()*1e6);
 const timeOK=t=>Number.isFinite(t)&&t>=0&&t<36000;
 function valid(s){
  const song=x=>Array.isArray(x)&&x.length<=8&&typeof x[0]==='string'&&/^[A-Za-z0-9]{1,32}$/.test(x[0])&&typeof x[1]==='string'&&typeof x[2]==='string'&&
   [3,5,6].every(i=>x[i]==null||typeof x[i]==='string'&&x[i].length<=220);
  return s&&Number.isInteger(s.r)&&s.r>0&&s.r<1e9&&/^\d{1,20}$/.test(s.by)&&/^\d{1,20}$/.test(s.o)&&['ne','qq','bi'].includes(s.p)&&
   typeof s.k==='string'&&s.k.length<40&&song(s.song)&&Array.isArray(s.up)&&s.up.length<=40&&s.up.every(song)&&
   ['one','order','shuffle'].includes(s.od)&&typeof s.pl==='boolean'&&timeOK(s.at)&&Number.isInteger(s.q)
 }

 function align(now,mine){
  if(!pending||!mine||S.p!==env.platform())return;
  // A web player may not have sent its first live pulse. Defer the user's
  // pause until we can actually deliver it. Never toggle on every tick.
  if(pending.control){
   if(env.setPlaying(S.pl)===false)return;
   if(pending.local){pending=null;return}
   pending.control=false
  }
  if(!mine.len||!Number.isFinite(mine.len))return;
  const join=pending.join;
  let target=pending.at;
  if(join){
   target=expected();
   if(!mine.ready||!mine.playing||target===null)return
  }else if(S.pl){
   target+=Math.min(HB_OLD,now-pending.t)/1000
  }
  const seek=pending.seek;
  pending=null; // consume before touching the media clock
  const d=target-mine.at;
  // On entry only catch up to an already playing leader. A leader whose
  // own source loaded late must never rewind players who started earlier.
  if(join&&(d<(mine.fine?.60:1.3)||target>mine.len-1.5))return;
  if(!join&&!seek&&Math.abs(d)<(mine.fine?.18:.65))return;
  env.seek(target)
 }

 function publish(change){
  const control='k' in change||'q' in change||'pl' in change||'o' in change;
  if(control){pending=null;hb=null;steady=false}
  S=Object.assign({p:'',o:me(),k:'',song:null,up:[],od:'order',pl:false,at:0,q:0},S,change,{r:(S?S.r:0)+1,by:me()});
  if(control){controlRev=S.r;nextBeat=env.now()+BEAT}
  env.send({t:'s',s:S},'0',true)
 }
 function reply(to){
  // A guest's local position may be stuck at zero. It is never the room clock.
  if(!S||S.o!==me()&&alive(S.o))return;
  const at=S.o===me()?env.mine()?.at:expected();
  env.send({t:'s',s:{...S,at:timeOK(at)?at:S.at}},to,true)
 }
 function accept(s,from){
  if(!valid(s))return;
  const old=S,fresh=!old||old.k!==s.k||old.p!==s.p||old.song[0]!==s.song[0];
  const seek=!fresh&&old.q!==s.q,play=!fresh&&old.pl!==s.pl;
  // An in-flight guest control can race one or more queue-only revisions.
  // Merge that command once, but never replay it after a newer control.
  const owner=!fresh&&old.o===me()&&s.o===me();
  const merge=owner&&s.by===from&&(play||seek)&&s.r>controlRev&&s.r<=old.r;
  if(!merge&&!newer(s,old))return;
  // A guest can pause or seek using a snapshot sent before a concurrent
  // addition. Only the owner can change the actual queue or its order.
  const restore=merge||owner&&changed(old,s);
  S=restore?{...s,r:Math.max(old.r,s.r),od:old.od,up:old.up}:s;
  if(fresh||seek||play){
   controlRev=S.r;
   hb=null;
   if(fresh||S.pl)ended=false;
   pending={join:fresh&&S.pl,seek,control:play||!S.pl,
            at:S.at+(S.pl?delay(from):0),t:env.now()}
  }
  env.apply(S,{fresh,seek,play,queue:fresh||old.o!==S.o||changed(old,S)});
  if(pending)align(env.now(),env.mine());
  if(restore){publish({at:S.at});controlRev=S.r}
 }

 return {
  get on(){return on},get state(){return S},get ended(){return ended},mates,alive,expected,delay,
  leading:()=>!!S&&S.o===me(),
  join(){
   if(on)return;
   on=true;S=hb=pending=null;ended=steady=false;joinAt=env.now();bornAt=0;nextBeat=nextPing=0;syncAt=-1e9;
   env.send({t:'q'},'0',true)
  },
  leave(){if(!on)return;on=false;S=hb=pending=null;ended=false;seen.clear();lag.clear();env.rate(1);env.send({t:'l'},'0',true)},
  play(p,song,up,od,at=0,pl=true){publish({o:me(),p,k:newKey(),song,up,od,pl,at,q:0});ended=false},
  pause(pl,at,defer=false){
   if(!S)return;
   publish({pl,at});
   if(defer)pending={local:true,control:true}
  },
  retry(){ended=false;pending={join:true}},
  seek(at){if(S&&timeOK(at))publish({at,q:S.q+1})},
  order(od,up){if(S&&S.o===me())publish({od,up,at:env.mine()?.at??S.at})},
  extend(up){if(S&&S.o===me()&&JSON.stringify(up)!==JSON.stringify(S.up))publish({up,at:env.mine()?.at??S.at})},
  ask(cmd){if(!S||S.o===me()||!alive(S.o))return false;env.send({t:'c',c:cmd,k:S.k},S.o,true);return true},
  finish(){ended=true;pending=null},
  on_packet(from,m){
   if(!on||from===me())return;
   if(m.t==='l'){seen.delete(from);lag.delete(from);return}
   if(m.t==='q'){seen.set(from,env.now());reply(from);return}
   if(m.t==='s'){seen.set(from,env.now());accept(m.s,from);return}
   if(m.t==='h'){
    const now=env.now();
    seen.set(from,now);
    if(!S||m.r>S.r){if(m.r>0&&now-syncAt>1500){syncAt=now;env.send({t:'q'},'0',true)}return}
    if(m.r===S.r&&from===S.o&&m.k===S.k){
     hb=!m.w&&m.pl===S.pl&&timeOK(m.at)&&(!m.pl||m.at>0)?
      {k:m.k,at:m.at+(m.pl?delay(from):0),t:now}:null
    }
    if(m.r<S.r&&now-syncAt>1500){syncAt=now;reply(from)}
    return
   }
   if(m.t==='pi'){env.send({t:'po',x:m.x},from,false);return}
   if(m.t==='po'){const d=(env.now()-m.x)/2000;if(d>=0&&d<3){const l=lag.get(from)||[];l.push(d);while(l.length>6)l.shift();lag.set(from,l)}return}
   if(m.t==='c'&&S&&S.o===me()&&m.k===S.k&&['next','prev','one','order','shuffle'].includes(m.c))env.command(m.c)
  },
  tick(){
   if(!on)return;
   const now=env.now(),mine=env.mine();
   if(now>=nextPing){nextPing=now+PING;env.send({t:'pi',x:now},'0',false)}
   const wait=!!mine&&mine.playing&&!mine.ready;
   if(!wait&&!steady&&mine)nextBeat=now;
   steady=!!mine&&!wait;
   if(now>=nextBeat){nextBeat=now+BEAT;const h={t:'h',r:S?S.r:0,k:S?S.k:'',at:mine?mine.at:0,pl:!!mine&&mine.playing};if(wait)h.w=1;env.send(h,'0',false)}
   if(!S){if(!bornAt&&now-joinAt>900){bornAt=now;env.found()}return}
   if(S.o!==me()&&!alive(S.o)&&now-joinAt>GONE&&!mates().some(id=>id<me())){
    const od=S.od==='one'?'one':'order';
    publish({o:me(),od,at:mine?mine.at:expected()??S.at});env.adopt(S);
    if(ended){ended=false;env.command('next')}
    return
   }
   align(now,mine)
  }
 }
}
