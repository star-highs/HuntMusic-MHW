// Offline navigation, per-track routing and continuity on all three startup
// pages. The instrumented audio calls below are also an interruption counter.
const fs=require('fs'),assert=require('node:assert/strict'),{chromium}=require('playwright');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const initial of ['ne','bi','qq']){
   const p=await browser.newPage({viewport:{width:1440,height:765}});
   const errors=[];p.on('pageerror',e=>errors.push(e.message));
   await p.route('**/*',r=>r.abort());
   await p.evaluate(()=>{
    window.sent=[];window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:m=>sent.push(m),addEventListener:(t,f)=>window.receive=m=>f({data:m})};
    const proto=HTMLMediaElement.prototype;
    proto.play=async function(){this.starts=(this.starts||0)+1;this.active=true};
    proto.pause=function(){this.stops=(this.stops||0)+1;this.active=false};
    proto.load=function(){this.loads=(this.loads||0)+1};
    Object.defineProperties(proto,{
      src:{set(v){this.url=v},get(){return this.url||''}},paused:{get(){return !this.active}},
      readyState:{get(){return 4}},duration:{get(){return 300}},
      currentTime:{get(){return this.at||0},set(t){this.at=t}}
    });
   });
   await p.setContent(fs.readFileSync(initial+'.html','utf8'));
   await p.evaluate(()=>{
    window.names={ne:'云音乐',bi:'哔哩哔哩',qq:'QQ 音乐'};
    window.forKey=(k,id)=>[
     k==='ne'?String(28760+id):k==='bi'?'BV1xx411c7m'+id:'001abcdxyz'+id,
     names[k]+' · '+id,'歌手','5:00',false,
     k==='bi'?'https://i0.hdslb.com/bfs/archive/test'+id+'.jpg@160w_160h_1c.webp':'','open'
    ];
    window.open10=(k,n=5,more=false)=>{
     route='list:17';pageData({route,title:names[k]+'歌单',rows:Array.from({length:n},(_,i)=>forKey(k,i)),cards:[],partial23:more});
    };
    window.login10=k=>{
     receive({access17:'ready'});
     receive({ready:true,user:'测试 '+names[k],uid:k==='ne'?'1001':k==='bi'?'1002':'',vip24:'normal'});
    };
    window.switch10=(k,access=true)=>{
     const b=[...$('services').children].find(x=>x.textContent===names[k]);
     const start=sent.length;b.click();
     const goal='platform:'+({ne:'netease',bi:'bili',qq:'qq'})[k];
     if(!sent.slice(start).includes(goal))throw Error('missing '+goal);
     receive({library10:k});receive({access17:'checking'});
     if(access)login10(k)
    };
    window.pulse10=playing=>receive({pulse:true,live:true,playing,seq:stream,at:53,len:300});
    window.hud10=()=>{client7.publish();return JSON.parse(sent.filter(x=>x.startsWith('hud5:')).at(-1).slice(5))};
    window.probe10=()=>[queue.map(t=>t[0]),queueTitle,queueRoute,index,order,stream,priority38.slice(),JSON.stringify(random32),
      engine===savedEngine,engine.currentTime,engine.paused,engine.starts,engine.stops,engine.loads,webTrack,webTime,webSeen,
      webRunning36,level,hud10().title,hud10().source,hud10().art,hud10().state];
    const k=library10();login10(k);open10(k);choose(1);audioCommand('shuffle');enqueue38(queue[4],true);
    if(k==='qq')pulse10(true);else engine.currentTime=53;
    $('q').value='独立搜索 '+k;
    window.savedEngine=engine;
    window.before10=probe10();sent.length=0
   });
   const others=['ne','bi','qq'].filter(k=>k!==initial);
   for(const k of [...others,initial]){
    const results=await p.evaluate(k=>{
     switch10(k,false);const locked=probe10();
     login10(k);
     const restored=[$('q').value,route,activePage?.title];
     if(k!==source10(queue[index])){
      open10(k,7);$('q').value='独立搜索 '+k
     }
     const commands=sent.filter(x=>/^(pauseweb|watch7:|bind:|track10:|lystop:|play$|seek:|live:off|coop:mode:)/.test(x));
     return {locked,playing:probe10(),before:before10,commands,tab:library10(),restored}
    },k);
    assert.deepEqual(results.locked,results.before,'loading '+k);
    assert.deepEqual(results.playing,results.before,'browse '+k);
    assert.deepEqual(results.commands,[]);
    assert.equal(results.tab,k);
    if(k===initial)assert.deepEqual(results.restored,['独立搜索 '+k,'list:17',({ne:'云音乐',bi:'哔哩哔哩',qq:'QQ 音乐'})[k]+'歌单']);
   }
   const paused=await p.evaluate(to=>{
    audioCommand('play');if(webTrack)pulse10(false);
    sent.length=0;
    const before=probe10();
    switch10(to,false);receive({access17:'out'});
    const onGate=probe10();
    jump(250,true);
    const seek=webTrack?sent.includes('seek:250:'+stream):engine.currentTime===75;
    login10(to);
    return [before,onGate,seek,hud10().state,$('play').inert||document.querySelector('footer').inert]
   },others[0]);
   assert.deepEqual(paused[0],paused[1]);assert.deepEqual(paused.slice(2),[true,2,false]);
   const result=await p.evaluate(([first,second,original])=>{
    priority38=[];audioCommand('order');trim38();
    open10(first);enqueue38(activePage.rows[2],true);
    switch10(second);open10(second);enqueue38(activePage.rows[3],true);
    const srcs=queue.map(source10);const tracks=[];
    function step(){
     const old=engine,wasLocal=local;
     sent.length=0;audioCommand('next');
     const t=queue[index],k=source10(t);
     if(k==='qq')pulse10(true);
     tracks.push([k,local,webTrack,sent.includes('track10:'+k+':'+stream),k==='qq'?sent.some(x=>x.startsWith('bind:')&&x.endsWith(t[0])):engine.dataset.id===t[0],!wasLocal||old.paused]);
    }
    step();switch10(original);step();
    return [srcs,tracks]
   },[...others,initial]);
   assert.deepEqual(result[0],[initial,...others]);
   assert.deepEqual(result[1],others.map(k=>[k,k!=='qq',k==='qq',true,true,true]));
   if(initial==='ne'){
    assert.deepEqual(await p.evaluate(()=>{
     cache.delete('list:17');open10('ne',3,true);choose(0);
     const more=Array.from({length:6},(_,i)=>forKey('ne',i));
     switch10('bi');open10('bi',6);
     const n=queue.length;
     receive({background10:'ne',packet10:{page:{route:'list:17',title:'续页',rows:more,cards:[]}}});
     return [n,queue.length,source10(queue[5]),activePage.title,$('nick').textContent]
    }),[3,6,'ne','哔哩哔哩歌单','测试 哔哩哔哩']);
    assert.deepEqual(await p.evaluate(()=>{
     open10('bi');activePage.rows[0][7]=3;choose(0);
     receive({bili:{id:queue[0][0],parts:[['第一集',100],['第二集',110],['第三集',115]]}});
     switch10('qq');completed();
     const current=[queue[index][0],hud10().title,hud10().source];
     receive({live:{song:{qq10:true,by:'测试',text:'QQ',rows:[forKey('qq',3)]}}});
     audioCommand('next');pulse10(true);switch10('ne');
     return [...current,source10(queue[index]),webSeen,webTime]
    }),['BV1xx411c7m0p2','第二集','哔哩哔哩 · 内置','qq',true,53]);
    assert.deepEqual(await p.evaluate(()=>{
     // Keep a QQ track running while a different library changes owner.
     const checkpoint=JSON.stringify(probe10());
     const personal={route:'mine',rows:[],cards:[['900','个人收藏','','收藏',8]]};
     route='mine';pageData(personal);
     switch10('bi');
     const detached=!shelf10.active&&$('shelf10').hidden;
     switch10('ne',false);receive({access17:'ready'});
     const gated=document.body.classList.contains('locked')&&!activePage;
     receive({ready:true,user:'新账号',uid:'9001'});
     const safe=!cache.has('mine')&&account==='9001'&&route==='home'&&$('grid').textContent.indexOf('个人收藏')<0;
     route='mine';pageData(personal);
     switch10('bi');switch10('ne',false);receive({resetAccount:true});receive({access17:'out'});
     login10('ne');
     const reset=!cache.has('mine')&&account==='1001'&&route==='home';
     return [detached,gated,safe,reset,JSON.stringify(probe10())===checkpoint]
    }),[true,true,true,true,true]);
    assert.deepEqual(await p.evaluate(()=>{
     route='mine';pageData({route,rows:[],cards:[['910','心动','','创建',8]]});
     const r={owner:owner38,track:'82',pid:'17',op:'add',ids:['82'],ok:true};
     pending38={track:r.track,op:r.op};
     switch10('bi');open10('bi',3);
     const cached=cache.get(route);
     receive({background10:'ne',packet10:{ready:true,uid:r.owner,hearts38:r}});
     const same=cache.get('list:17')===cached&&activePage===cached&&liked38.has('82');
     switch10('ne');
     panel38(true);hearts38();panel38(false);
     return [same,route,cache.has('mine'),source10(queue[index])]
    }),[true,'mine',false,'qq']);
   }
   assert.deepEqual(await p.evaluate(()=>{
    if(!QQ)switch10('qq');open10('qq');audioCommand('order');choose(0);
    switch10('ne');
    const old=stream;sent.length=0;tick13(watch13.last+32001);
    receive({fail20:old,notice:'过期的超时通知'});liveTest.tick();
    return [webTrack,index,source10(queue[index]),sent.includes('pauseweb'),sent.filter(x=>x.startsWith('track10:')).length]
   }),[true,1,'qq',true,1]);
   assert.deepEqual(errors,[]);
   console.log('PASS '+initial+' tab continuity, login gate, shuffle, pause/seek, HUD, library isolation and mixed queue');
   await p.close()
  }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
