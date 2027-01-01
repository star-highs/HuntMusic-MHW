// Run on the UI exported from the compiled Player. No clocks, credentials
// or media from a real player are involved.
const assert=require('node:assert/strict'),fs=require('node:fs'),{chromium}=require('playwright');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const service of ['ne','qq','bi']){
   const page=await browser.newPage({viewport:{width:1280,height:720}}),errors=[];
   page.on('pageerror',e=>errors.push(e.message));
   await page.route('**/*',r=>r.abort());
   await page.evaluate(()=>{
    window.sent=[];window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:m=>sent.push(m),addEventListener:(e,f)=>window.receive=m=>f({data:m})};
    // This test replaces the media src setter. MSE and its real sourceopen
    // events are covered by test-cloud-stream143.cs in WebView2.
    window.MediaSource=undefined;
    const proto=HTMLMediaElement.prototype;
    proto.play=async function(){this.active=true};proto.pause=function(){this.active=false};proto.load=()=>{};
    Object.defineProperties(proto,{
     src:{set(v){this.url=v;this.at=0},get(){return this.url||''}},paused:{get(){return !this.active}},
     readyState:{get(){return 4}},duration:{get(){return 200}},
     currentTime:{get(){return this.at||0},set(x){this.at=x}}
    })
   });
   await page.setContent(fs.readFileSync(service+'.html','utf8'));
   await page.evaluate(()=>{
    receive({access17:'ready'});receive({ready:true,uid:'91',user:'测试'});
    window.list13=(n=3,start=0,disabled=-1)=>{
     audioCommand('order');route='list:20';
     const rows=Array.from({length:n},(_,i)=>[(QQ?'qq':BILI?'BV':'')+String(1000000000+i),'测试 '+i,'歌手','3:20',i===disabled,'','open']);
     render({route,rows,cards:[]});choose(start);sent.length=0
    };
    window.current13=()=>queue[index][1];
    window.progress=(at,playing=true)=>{
     if(webTrack)receive({pulse:true,live:true,seq:stream,playing,at,len:200});
     else {engine.currentTime=at;if(!playing)engine.pause();engine.ontimeupdate()}
    };
    window.elapse=ms=>tick13(watch13.last+ms);
    // A cloud track may recover locally on standard and official playback
    // before failing. Never advance the clock of the next selection.
    window.exhaust13=()=>{
     const seq=stream;
     for(let n=0;n<3&&watch13?.token===seq;n++)elapse(16001)
    };
    window.toWeb=()=>{
     if(local&&!BILI)engine.onerror();
     if(local)engine.onerror();
     if(!webTrack)throw Error('missing official player / address refresh')
    };
    window.failure=()=>{toWeb();receive({fail20:stream,notice:'暂时不可用'})};
    window.starts=()=>sent.filter(m=>m.startsWith('track10:')).length
   });
   assert.deepEqual(await page.evaluate(()=>{
    list13(4,3,0);
    const seq=stream,cb=engine.onended;
    progress(10);elapse(15999);
    const before=current13();
    exhaust13();
    receive({pulse:true,finished:true,seq});receive({fail20:seq,notice:'延迟回包'});cb?.();
    return [before,current13(),starts()]
   }),['测试 3','测试 1',1],'stalled clock, wrap, disabled row, stale events');
   assert.deepEqual(await page.evaluate(()=>{
    list13();const first=queue[0][0];progress(5);
    const seq=stream;
    for(let n=0;n<3&&watch13?.token===seq;n++){
     watch13.last-=17000;watch13.nextPoll=0;receive({tick5:true});receive({tick5:true})
    }
    return [index,starts(),warm.has(first)]
   }),[1,1,false],'hidden player uses the host heartbeat without reusing stuck media');
   assert.deepEqual(await page.evaluate(()=>{
    list13();progress(8);audioCommand('play');const seq=stream;
    elapse(60000);receive({pulse:true,finished:true,seq});receive({fail20:seq,notice:'延迟回包'});
    const paused=[watch13.hold,index,starts()];
    audioCommand('play');progress(9);dragging='seek';elapse(60000);
    const during=index;dragging='';jump(500,true);progress(100);elapse(15999);
    return [...paused,during,index,watch13.hold]
   }),[true,0,0,0,0,false],'intentional pause and seek');
   if(service==='qq'){
    assert.deepEqual(await page.evaluate(()=>{
     list13();progress(2);audioCommand('play');jump(270,true);
     const pulse={seq:stream,pulse:true,live:true,playing:false,mediaId:queue[index][0],at:54,len:200};
     receive(pulse);
     receive({...pulse,at:97,playing:true});receive({...pulse,at:120,mediaId:'old'});receive({...pulse,finished:true});
     elapse(60000);
     return [webTime,webRunning36,watch13.hold,index,starts()]
    }),[54,false,true,0,0],'paused QQ seek accepts the source clock and ignores stale playback')
   }
   assert.deepEqual(await page.evaluate(()=>{
    list13();progress(199.7);progress(199.7,false);
    tick13(watch13.tail+1499);const a=index;
    tick13(watch13.tail+1501);return [a,index,starts()]
   }),[0,1,1],'missing ended signal');
   assert.deepEqual(await page.evaluate(()=>{
    list13();progress(2);audioCommand('one');exhaust13();
    const old=[index,!!watch13,local||webTrack,starts()];audioCommand('play');
    return [...old,index,!!watch13,starts()]
   }),[0,false,false,0,0,true,1],'single repeat stops without skipping and accepts a manual retry');
   assert.deepEqual(await page.evaluate(()=>{
    list13();toWeb();receive({fail20:stream,notice:'请先登录'});
    const f=[index,!!watch13,local||webTrack];audioCommand('play');
    receive({access17:'out'});const g=[index,!!watch13,local||webTrack];
    receive({access17:'ready'});return [...f,...g]
   }),[0,false,false,0,false,false],'login loss');
   assert.deepEqual(await page.evaluate(()=>{
    list13(5,1,3);enqueue38(queue[4],true);enqueue38(queue[2],true);
    const seen=[];
    while(watch13&&seen.length<7){seen.push(current13());failure()}
    const last=[!!watch13,starts(),$('queueInfo').textContent.includes('本轮')];
    audioCommand('play');return [seen,...last,!!watch13]
   }),[['测试 1','测试 4','测试 2','测试 0'],false,3,true,true],'priority queue changes indices and exhaustion stops once');
   assert.deepEqual(await page.evaluate(()=>{
    list13(8);audioCommand('shuffle');const names=[];
    while(watch13&&names.length<=9){names.push(current13());failure()}
    return [new Set(names).size,names.length,!!watch13,starts()]
   }),[8,8,false,7],'bounded shuffle');
   assert.deepEqual(await page.evaluate(()=>{
    list13(2);failure();progress(1);progress(4);exhaust13();
    return [index,!!watch13,starts()]
   }),[0,true,2],'healthy playback starts a new round');
   assert.deepEqual(await page.evaluate(()=>{
    list13();elapse(QQ?31999:15999);
    const before=[index,local,webTrack];elapse(QQ?32001:16001);
    if(!QQ){
     if(!BILI){
      if(!engine.src.endsWith('&standard'))throw Error('standard retry missing');
      elapse(16001)
     }
     if(!webTrack)throw Error('bind missing');
     elapse(16001)
    }
    return [...before,index,starts()]
   }),[0,service!=='qq',service==='qq',1,1],'first load timeout with per-service fallback');
   if(service==='bi'){
    assert.deepEqual(await page.evaluate(()=>{
     list13(2);failure();toWeb();
     receive({bili:{again:stream}});const old=stream;
     toWeb();receive({fail20:stream,gone:true,notice:'已失效'});
     receive({bili:{again:old}});
     return [index,!!watch13,queue[1][4],starts()]
    }),[1,false,true,2],'Bilibili refresh preserves failures and a late reply cannot restart playback')
   }
   if(service==='ne'){
    assert.deepEqual(await page.evaluate(()=>{
     const join=(rx=[])=>receive({coop:{state:2,self:'2',others:3,peers:[['1','甲'],['3','乙'],['4','丙']],rx}});
     join();coopTest.setMode(1);
     const row=n=>[String(n),'曲目 '+n,'测试','3:20',false,'','open'];
     const s={r:10,o:'1',by:'1',p:'ne',k:'k1',song:row(1),up:Array.from({length:16},(_,i)=>row(i+2)),pl:true,od:'order',at:2,q:0};
     const packet=s=>join([['1',JSON.stringify({t:'s',s})]]);
     packet(s);panel38(true);const before=stream;engine.currentTime=23;sent.length=0;
     enqueue38(row(61),false);packet({...s,r:11,up:[...s.up,row(61)]});
     $('items38').scrollTop=9999;refresh38($('items38').scrollTop);
     const result=[$('total38').textContent,$('items38').textContent.includes('曲目 61'),
       $('items38').textContent.includes('稍后'),queue.length,stream===before,engine.currentTime,sent.some(x=>x.includes('"t":"add"'))];
     panel38(false);coopTest.setMode(0);return result
    }),['预览 · 18 首',true,true,18,true,23,true],'a late request appears in the open drawer without interrupting playback');
    assert.deepEqual(await page.evaluate(()=>{
     receive({coop:{state:2,self:'2',others:1,peers:[['1','队友']]}});coopTest.setMode(1);
     list13();const room=coopTest.together;
     const snapshot={...room.state,by:'1',o:'1',r:30,k:'recovery'};
     room.on_packet('1',{t:'s',s:snapshot});sent.length=0;
     const seq=stream,id=queue[index][0],load=engine.dataset.load142;
     receive({route142:id,load142:'stale',kbps142:0});
     receive({route142:id,load142:load,kbps142:128});
     const kbps=engine.dataset.kbps142;
     progress(31);elapse(15999);const before=engine.currentTime;
     elapse(16001);const normal=engine.src.endsWith('&standard');
     engine.onloadedmetadata();const restored=engine.currentTime;
     elapse(16001);const web=webTrack;
     const packet={pulse:true,seq,live:true,playing:true,mediaId:id,len:200,at:0};
     receive(packet);receive({...packet,at:31});
     const f=[kbps,before,normal,restored,web,sent.filter(m=>m==='seek:155').length,
       sent.some(m=>m.startsWith('coop:send:1:')),room.state.r,room.state.q,starts(),stream===seq];
     coopTest.setMode(0);return f
    }),['128',31,true,31,true,1,false,30,0,0,true],'ready but frozen decoder recovers locally without publishing a follower seek');
    assert.deepEqual(await page.evaluate(()=>{
     list13();const id=queue[index][0],load=engine.dataset.load142;
     receive({library10:'bi'});receive({route142:id,load142:load,kbps142:0});
     const marked=engine.dataset.standard;engine.onerror();
     const f=[marked,webTrack,sent.filter(m=>m.startsWith('bind:')).length];
     receive({library10:'ne'});receive({access17:'ready'});receive({ready:true,uid:'91',user:'测试'});
     return f
    }),['1',true,1],'a cloud route remains owned by its song across library changes, no repeated public lookup');
    assert.deepEqual(await page.evaluate(()=>{
     resetAccount();receive({access17:'ready'});
     const row=id=>[id,'夏末','风铃','3:09',false,'','open'];
     liveTest.take({manual:true,text:'夏末 风铃',rows:[row('42'),row('BV1xx411c7mD')]});
     const a=[queue[index][0]];sent.length=0;
     const prev=stream;failure();receive({fail20:prev,notice:'延迟回包'});
     a.push(queue[index][0],liveTest.list.at(-1).state,starts());
     failure();for(let i=0;i<5;i++)liveTest.tick();
     return [...a,!!watch13,liveTest.list.at(-1).state,starts()]
    }),['42','BV1xx411c7mD','now',1,false,'fail',1],'one alternate before skipping, no second timer');
    assert.deepEqual(await page.evaluate(()=>{
     receive({coop:{state:2,self:'2',others:1,peers:[['1','队友']]}});coopTest.setMode(1);
     list13();progress(1);audioCommand('play');elapse(60000);const paused=index;
     audioCommand('play');progress(3);exhaust13();
     const room=coopTest.together,leader=[index,room.state.song[1]];
     const s={...room.state,by:'1',o:'1',r:99,k:'remote'};
     room.on_packet('1',{t:'s',s});sent.length=0;progress(4);exhaust13();
     const f=[paused,...leader,room.state.o,!!watch13,starts()];
     coopTest.setMode(0);return f
    }),[0,1,'测试 1','1',false,0],'only the leader advances shared playback')
   }
   assert.deepEqual(await page.evaluate(()=>{
    const pos=text=>{receive({line11:text});return ['play','seek'].map(id=>$(id).getBoundingClientRect().y)};
    const a=pos(''),b=pos('验证歌词占位'.repeat(50));
    return [a[0]===b[0],a[1]===b[1],$('seek').getBoundingClientRect().bottom<=innerHeight]
   }),[true,true,true],'footer controls stay fixed');
   assert.deepEqual(errors,[]);
   console.log('PASS '+service+' load, progress, tail, priority, pause, login, single, shuffle and failure limits');
   await page.close()
  }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
