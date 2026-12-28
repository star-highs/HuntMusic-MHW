// Isolated, synthetic Bilibili UI packets. All requests and media are mocked.
const fs=require('node:fs'),assert=require('node:assert/strict'),{chromium}=require('playwright');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  const page=await browser.newPage({viewport:{width:960,height:540}});
  const errors=[];
  page.setDefaultTimeout(4000);
  page.on('pageerror',e=>errors.push(e.message));
  await page.route('**/*',r=>r.abort());
  await page.evaluate(()=>{
   window.sent=[];window.chrome=window.chrome||{};
   chrome.webview={postMessage:m=>sent.push(m),addEventListener:(t,f)=>window.receive=m=>f({data:m})};
   const media=HTMLMediaElement.prototype;
   media.play=async function(){this.on13=true};media.pause=function(){this.on13=false};media.load=()=>{};
   Object.defineProperties(media,{
    src:{set(v){this.url13=v},get(){return this.url13||''}},paused:{get(){return !this.on13}},
    readyState:{get(){return 4}},duration:{get(){return 300}},
    currentTime:{get(){return this.at13||0},set(t){this.at13=t}}
   })
  });
  await page.setContent(fs.readFileSync('bi.html','utf8'));
  const test=(fn,arg)=>page.evaluate(fn,arg);
  const history='aside [data-tab="list:history"]',later='aside [data-tab="list:later"]';
  const click=s=>page.locator(s).click();
  const waitFor=cmd=>page.waitForFunction(x=>sent.includes(x),cmd);
  assert.equal(await page.locator(history).isVisible(),false);
  await test(()=>{
   window.login13=(key,uid='73')=>{
    receive({library10:key});receive({access17:'checking'});receive({access17:'ready'});
    receive({ready:true,user:'离线账号',uid,vip24:'normal'})
   };
   window.packet13=(n,flags={},kind='history')=>({
    route:'list:'+kind,owner13:'73',cards:[],title:kind==='history'?'历史记录':'稍后再看',
    rows:Array.from({length:n},(_,i)=>[
     'BV'+String(i+1000).padStart(10,'0')+(kind==='history'&&i===0?'p2':''),
     (kind==='history'?'历史专属':'稍后再看')+' <b>'+i+'</b>','测试作者','3:15',false,'','open',
     kind==='history'?-1:i===0?3:1
    ]),...flags
   });
   window.emit13=(...args)=>receive({page:packet13(...args)});
   window.noHistory13=()=>!sent.some(x=>x.startsWith('list:history'));
   login13('bi');receive({page:{route:'mine',rows:[],cards:[]}})
  });
  await page.waitForTimeout(400);
  assert.equal(await test(()=>noHistory13()),true);
  for(const [width,height] of [[960,540],[1024,571],[1280,651],[1280,720],[1280,746],[1440,851],[2520,1080]]){
   await page.setViewportSize({width,height});
   await page.waitForTimeout(350);
   const bounds=await test(()=>{
    const a=document.querySelector('aside'),f=document.querySelector('footer').getBoundingClientRect();
    const nodes=[...a.querySelectorAll('button[data-tab],#relay22,#openHud5,#keyHint13,label,input')];
    return [a.scrollHeight-a.clientHeight,...nodes.filter(x=>{
     const r=x.getBoundingClientRect();
     return !r.width||r.height<(x.type==='range'?4:10)||r.bottom>f.top+1||r.top<a.getBoundingClientRect().top
    }).map(x=>x.id||x.dataset.tab||x.tagName)]
   });
   assert.deepEqual(bounds,[0],width+'x'+height+' sidebar')
  }
  await page.setViewportSize({width:960,height:540});
  await click(history);await waitFor('list:history');
  await test(()=>{emit13(30,{partial23:true});emit13(90,{older13:true})});
  await page.locator('.track[data-row="0"]').hover();await page.waitForTimeout(450);
  assert.deepEqual(await test(()=>[$('big25').textContent,document.querySelector('aside [data-tab].active').textContent,
   $('heading').textContent,warm.size,catalog.size,cache.has(route),$('tracks').querySelectorAll('b').length]),
   ['历史记录','历史记录','视频 · 90',0,0,false,0]);
  await click('.track[data-row="0"]');
  assert.deepEqual(await test(()=>[queue.length,queue[index][0],engine.dataset.id,queueRoute]),
    [90,'BV0000001000p2','BV0000001000p2','list:history']);
  await click('#older13');await waitFor('list:historyMore');
  const before=await test(()=>[document.querySelector('main').scrollTop,stream]);
  assert.ok(before[0]>100);
  await test(()=>{$('older13').click();emit13(0,{owner13:'',error:'离线测试'})});
  assert.deepEqual(await test(()=>[sent.filter(x=>x==='list:historyMore').length,activePage.rows.length,$('older13').disabled]),
    [1,90,false]);
  await click('#older13');
  await test(()=>{emit13(120,{partial23:true});emit13(180,{older13:true});emit13(210,{owner13:'96'})});
  assert.deepEqual(await test(()=>[document.querySelector('main').scrollTop,stream,queue.length,activePage.rows.length,
    $('older13').hidden,cache.has(route),matches('历史专属').length]),[...before,180,180,false,false,0]);
  await test(()=>{sent.length=0});
  await click('button[onclick*="refresh"]');await waitFor('list:history');
  await test(()=>{emit13(7);sent.length=0;receive({tick5:true})});
  assert.deepEqual(await test(()=>[route,queue.length,index,$('older13').hidden,$('tracks').textContent.includes('历史专属')]),
    ['mine',180,0,true,false]);
  await click(later);await waitFor('list:later');
  await test(()=>emit13(3,{},'later'));
  await click('.track[data-row="0"] .fee24');await waitFor('list:BV0000001000');
  await click('#return');
  assert.deepEqual(await test(()=>[route,activePage.rows.length,queue.length,noHistory13()]),['list:later',3,180,true]);
  await click(history);await waitFor('list:history');
  await test(()=>{emit13(180);sent.length=0;login13('qq','17')});
  assert.equal(await page.locator(history).isVisible(),false);
  assert.equal(await page.locator(later).isVisible(),false);
  await test(()=>{
   send('list:history');send('list:later');
   receive({background10:'bi',packet10:{page:packet13(230,{owner13:'96'})}});
   receive({background10:'bi',packet10:{page:packet13(190)}});
   login13('ne','34')
  });
  assert.equal(await page.locator(history).isVisible(),false);
  assert.equal(await page.locator(later).isVisible(),false);
  await test(()=>login13('bi'));await page.waitForTimeout(100);
  assert.deepEqual(await test(()=>[route,activePage.rows.length,queue.length,noHistory13(),sent.includes('list:later')]),
    ['list:later',3,190,true,false]);
  await click(history);await waitFor('list:history');
  await test(()=>{emit13(9);sent.length=0;receive({resetAccount:true});login13('bi','96');emit13(99);emit13(5,{},'later')});
  await page.waitForTimeout(100);
  assert.deepEqual(await test(()=>[cache.has('list:later'),queue.length,history8.includes('list:history'),catalog.size,
    noHistory13(),$('tracks').textContent.includes('历史专属')]),[false,0,false,0,true,false]);
  assert.deepEqual(errors,[]);
  console.log('PASS Bilibili personal lists, 7 layouts, explicit history, episodes, older paging, refresh, private account transitions')
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
