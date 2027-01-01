// The embedded player receives both synthetic and sanitized service replies.
const fs=require('node:fs'),assert=require('node:assert/strict'),{chromium}=require('playwright');
const samples=require('./wish-samples.json');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const platform of ['ne','bi']){
   const page=await browser.newPage({viewport:{width:1280,height:720}});
   page.setDefaultTimeout(3500);
   const errors=[];
   page.on('pageerror',e=>errors.push(e.message));
   await page.route('**/*',r=>r.abort());
   await page.evaluate(()=>{
    window.sent=[];
    window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:s=>sent.push(s),addEventListener:(e,fn)=>window.receive=data=>fn({data})};
    // The mock replaces src and cannot emit MediaSource events. The real
    // streaming path runs in the isolated WebView2 integration suite.
    window.MediaSource=undefined;
    const proto=HTMLMediaElement.prototype;
    proto.play=async function(){this.on=true};proto.pause=function(){this.on=false};proto.load=()=>{};
    Object.defineProperties(proto,{src:{get(){return this.url},set(v){this.url=v}},readyState:{get:()=>4},paused:{get(){return !this.on}},duration:{get:()=>189}});
   });
   await page.setContent(fs.readFileSync(platform+'.html','utf8'));
   await page.evaluate(()=>{
    receive({access17:'ready'});receive({ready:true,user:'测试账号',uid:'211'});
    window.search=()=>JSON.parse(sent.filter(m=>m.startsWith('wish9:')).at(-1).slice(6));
    window.reply=(rows,failed=[])=>receive({wish9:{n:search().n,rows,failed}});
    window.song=(id,name,artist='风铃')=>[id,name,artist,'3:09',false,'','open'];
    window.lastRequest=()=>liveTest.list.at(-1);
    window.video='BV1xx411c7mD';
    window.chat=(text,key='A')=>receive({live:{wish9:{key,text,by:'观众 '+key}}});
    window.now=()=>queue[index]?.[0];
    window.next=()=>priority38.map(i=>queue[i][0])
   });
   assert.deepEqual(errors,[]);
   await page.fill('#q','点歌 浅夏の海辺 风铃');await page.press('#q','Enter');
   assert.deepEqual(await page.evaluate(()=>[search().query,search().source]),['浅夏の海辺 风铃','']);
   assert.deepEqual(await page.evaluate(()=>{
    reply([song(video,'浅夏の海辺','风铃'),song('2','浅夏の海辺','青空'),song('1','浅夏の海辺')]);
    return [now(),lastRequest().state,local,sent.some(m=>m.startsWith('platform:'))]
   }),['1','now',true,false]);
   await page.evaluate(()=>receive({live:{state:{on:true,room:'9988',phase:'ok'}}}));
   assert.deepEqual(await page.evaluate(()=>{
    chat('白昼');chat('B站 星夜 风铃','B');
    reply([song('3','白昼'),song('4','白昼','青空')]);
    const s=search();reply([song(video,'星夜')]);
    return [liveTest.list.at(-2).state,s.query,s.source,lastRequest().state,next()]
   }),['pick','星夜 风铃','bili','wait',['BV1xx411c7mD']]);
   await page.getByRole('button',{name:'选版本',exact:true}).last().click();
   assert.equal(await page.locator('.versions9 button').count(),2);
   await page.screenshot({path:platform+'-requests.png'});
   await page.locator('.versions9 button').last().click();
   assert.deepEqual(await page.evaluate(()=>next()),['BV1xx411c7mD','4']);
   assert.deepEqual(await page.evaluate(()=>{
    panel38(true);
    const labels=[...$('items38').querySelectorAll('.item38 small')].map(el=>el.textContent);
    panel38(false);
    return labels
   }),['网易云 · 风铃','B 站 · 风铃','网易云 · 青空']);
   await page.waitForFunction(()=>warm.has(video));
   assert.deepEqual(await page.evaluate(()=>{
    const prev=engine;engine.onended();
    client7.publish();
    const source=JSON.parse(sent.filter(x=>x.startsWith('hud5:')).at(-1).slice(5)).source;
    return [now(),prev.paused,engine.paused,source,engine.src.endsWith(video),next()]
   }),['BV1xx411c7mD',true,false,'哔哩哔哩 · 内置',true,['4']]);
   assert.deepEqual(await page.evaluate(()=>{
    engine.onerror();
    const expected='bind:'+stream+':'+level+':order:'+video;
    const retry=sent.includes(expected);
    receive({bili:{again:stream}});
    const result=[retry,local,now()];engine.onended();client7.publish();
    return [...result,now(),JSON.parse(sent.filter(x=>x.startsWith('hud5:')).at(-1).slice(5)).source,queue.some(t=>t[0]===video)]
   }),[true,true,'BV1xx411c7mD','4','网易云 · 内置',false]);
   assert.deepEqual(await page.evaluate(()=>{
    chat('网易云 清风');const src=search().source;reply([song('5','清风')]);
    chat('白昼 青空','C');reply([song('4','白昼','青空')]);
    const same=lastRequest().state;
    chat('水面 日向','D');reply([song('6','水面','日向')],['B 站']);
    chat('青空 歌手甲','E');reply([song('7','青空','歌手乙')]);
    return [src,same,next(),lastRequest().state,sent.some(m=>m.startsWith('platform:'))]
   }),['cloud','same',['5','6'],'pick',false]);
   await page.fill('#wishText9','夏末');await page.click('#wishChoose9');
   await page.evaluate(()=>reply([song('7','夏末'),song(video,'夏末 (Live)')]));
   assert.equal(await page.locator('.versions9 button').count(),2);
   await page.locator('.versions9 button').last().click();
   assert.deepEqual(await page.evaluate(()=>next()),['5','6','BV1xx411c7mD']);
   assert.deepEqual(await page.evaluate(()=>{
    chat('最后一首','F');const delayed=search().n;
    $('liveGo').click();receive({live:{state:{on:false,phase:'off'}}});
    receive({wish9:{n:delayed,rows:[song('999','最后一首')]}});
    return [lastRequest().state,next().includes('999')];
   }),['cancel',false]);
   await page.fill('#wishText9','夜空');await page.press('#wishText9','Enter');
   await page.click('#clientTab7');
   assert.deepEqual(await page.evaluate(()=>{
    const n=search().n;receive({wish9:{n,rows:[song('888','夜空')]}});
    return [client7.active,local,webTrack,lastRequest().state,next().includes('888')];
   }),[true,false,false,'cancel',false]);
   assert.deepEqual(await page.evaluate(()=>{
    [...$('services').children].find(x=>x.textContent===(BILI?'哔哩哔哩':'云音乐')).click();
    resetAccount();receive({access17:'ready'});
    send('search:点歌 夏末 风铃');
    reply([song('42','夏末'),song(video,'夏末')]);
    const a=[now()];local=false;webTrack=false;
    for(let i=0;i<3;i++)liveTest.tick();
    a.push(now(),local,lastRequest().state,queue.length);
    local=false;webTrack=false;for(let i=0;i<3;i++)liveTest.tick();
    return [...a,lastRequest().state,now()]
   }),['42','BV1xx411c7mD',true,'now',1,'fail','BV1xx411c7mD']);
   // Play the same recorded requests through the point box and live route.
   // Keep the actual queue and retry handlers. Media/network stay stubbed.
   for(const live of [false,true])for(const i of [0,2,4]){
    const sample=samples[i];
    const outcome=await page.evaluate(({sample,live})=>{
     resetAccount();receive({access17:'ready'});
     if(live){
      receive({live:{state:{on:true,room:'9988',phase:'ok'}}});
      chat(sample.query,'real')
     }else{
      $('wishText9').value=sample.query;$('wishGo9').click()
     }
     const input=search();
     reply(sample.rows);
     return [input.query,input.source,lastRequest().manual,lastRequest().state,now(),queue[index]?.length]
    },{sample,live});
    assert.deepEqual(outcome,[sample.query,'',!live,'now',sample.expected,7]);
   }
   await page.evaluate(()=>{
    resetAccount();receive({access17:'ready'});
    receive({live:{state:{on:true,room:'9988',phase:'ok'}}});
    if($('liveMenu').hidden)$('liveOpen').click()
   });
   const list=samples[2],disabled=structuredClone(list.rows);
   disabled[2][4]=true;disabled[2][8].blocked='当前账号不可播';
   await page.fill('#wishText9',list.query);await page.click('#wishChoose9');
   await page.evaluate(rows=>reply([...rows,[video,'其他视频','投稿者','4:00',false,'','',1,{rank:1}]]),disabled);
   const choices=page.locator('.versions9 button');
   assert.equal(await choices.first().locator('i').getAttribute('data-art'),list.expected);
   assert.ok((await choices.first().innerText()).includes('メカクシティレコーズ'));
   assert.equal(await choices.locator('i').count(),5);
   await page.screenshot({path:platform+'-versions.png'});
   await page.getByRole('button',{name:'网易云原序'}).click();
   assert.deepEqual(await choices.locator('i').evaluateAll(a=>a.map(i=>i.dataset.art)),list.rows.map(t=>t[0]));
   assert.equal(await choices.nth(2).isDisabled(),true);
   await choices.nth(2).evaluate(b=>b.click());
   assert.equal(await page.evaluate(()=>lastRequest().state),'pick');
   await page.getByRole('button',{name:'B 站原序'}).click();
   assert.equal(await choices.count(),1);
   await page.getByRole('button',{name:'智能排序'}).click();
   await choices.first().click();
   assert.deepEqual(await page.evaluate(()=>[now(),lastRequest().note]),[list.expected,'手动选择']);
   assert.deepEqual(await page.evaluate(([uncertain,clear])=>{
    chat(uncertain.query,'A');chat(clear.query,'B');
    reply(uncertain.rows);reply(clear.rows);
    return [liveTest.list.at(-2).state,lastRequest().state,next()]
   },[samples[5],samples[4]]),['pick','wait',[samples[4].expected]]);
   assert.deepEqual(errors,[]);
   console.log('PASS '+platform+' manual + chat, recorded releases, platform order, restricted rows, mixed FIFO, candidate review, warm-up, retry, HUD, deduplication, partial search and cancellation');
   await page.close();
  }
 }finally{await browser.close()}
})().catch(err=>{console.error(err);process.exitCode=1});
