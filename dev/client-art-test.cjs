// Run after test.ps1 has rendered the embedded UI. All network requests are intercepted.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {chromium}=require('playwright');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  const page=await browser.newPage({viewport:{width:1280,height:720}});
  const errors=[],calls=[],base='https://p3.music.126.net/';
  page.on('pageerror',e=>errors.push(e.message));
  page.setDefaultTimeout(2500);
  const jpeg=await page.evaluate(()=>{
   window.messages=[];window.chrome=window.chrome||{};
   window.chrome.webview={postMessage:s=>messages.push(s),addEventListener:(t,f)=>window.receive=m=>f({data:m})};
   const image=(n,type)=>{
    const c=document.createElement('canvas');c.width=c.height=n;
    const ctx=c.getContext('2d'),g=ctx.createLinearGradient(0,0,n,n);g.addColorStop(0,'#325171');g.addColorStop(1,'#faab62');
    ctx.fillStyle=g;ctx.fillRect(0,0,n,n);
    return c.toDataURL('image/'+type).split(',')[1]
   };
   window.small=image(96,'png');window.medium=image(520,'jpeg');return image(1200,'jpeg')
  });
  let release;
  const pending=new Promise(resolve=>release=resolve);
  await page.route('**/*',async route=>{
   const url=route.request().url();
   calls.push(url);
   if(!url.startsWith(base))return route.abort();
   if(url===base+'slow.jpg')await pending;
   if(url.includes('fail.jpg')||url===base+'medium.jpg')return route.abort();
   await route.fulfill({contentType:'image/jpeg',body:Buffer.from(jpeg,'base64')})
  });
  await page.setContent(fs.readFileSync(path.join(process.argv[2]||path.join(__dirname,'bin'),'ne.html'),'utf8'));
  await page.click('#clientTab7');
  await page.evaluate(()=>{
   window.track7=(serial,picture='',preview=false,id=String(serial))=>receive({desktop7:{
    state:'track',sample:'u1234',title:'歌曲 '+serial,artist:'歌手',album:'专辑',id,at:22,len:218,playing:true,serial,timing:'smtc',
    picture,...(preview?{art:small,preview:medium}:{})
   }});
   window.lastRequest7=()=>messages.filter(x=>x.startsWith('artwork7:')).at(-1)?.split(':');
   track7(1,'http://p3.music.126.net/full.jpg?param=96y96#old',true)
  });
  const ready=n=>page.waitForFunction(n=>$('art7').complete&&$('art7').naturalWidth===n,n);
  await ready(1200);
  assert.equal(await page.evaluate(()=>$('art7').src),base+'full.jpg');
  assert.equal(await page.evaluate(()=>messages.includes('cover7:'+small)&&client7.current.cover.startsWith('client7:')&&!lastRequest7()),true);
  await page.click('#sleeve7');
  assert.equal(await page.isVisible('#preview7'),true);
  await page.keyboard.press('Escape');
  assert.equal(await page.isVisible('#preview7'),false);
  await page.evaluate(b=>track7(2,b+'slow.jpg',true),base);
  await ready(520);
  await page.evaluate(b=>track7(3,b+'medium.jpg'),base);
  await ready(1200);release();
  await page.waitForTimeout(70);
  assert.equal(await page.evaluate(()=>$('art7').src),base+'medium.jpg?param=1024y1024');
  assert.ok(calls.includes(base+'slow.jpg')&&calls.includes(base+'medium.jpg'));
  await page.evaluate(b=>track7(4,b+'fail.jpg',true),base);
  await ready(520);
  await page.waitForFunction(()=>lastRequest7()?.[2]==='4');
  await page.evaluate(b=>{
   const [,ticket,trackId]=lastRequest7();
   track7(5,'https://p3.music.126.net.example.org/invalid.jpg');
   receive({artwork7:{ticket:Number(ticket),trackId,picture:b+'late.jpg'}});
   for(let i=0;i<8;i++)track7(5);
   const [,key,id]=lastRequest7();
   receive({artwork7:{ticket:Number(key),trackId:id,picture:b+'resolved.jpg?param=90y90'}})
  },base);
  await ready(1200);
  assert.equal(await page.evaluate(()=>$('art7').src),base+'resolved.jpg');
  assert.equal(await page.evaluate(()=>messages.filter(x=>/^artwork7:\d+:5$/.test(x)).length),1);
  assert.equal(calls.some(x=>/late\.jpg|invalid\.jpg/.test(x)),false);
  await page.click('#sleeve7');
  await page.evaluate(()=>receive({desktop7:{state:'missing'}}));
  assert.equal(await page.evaluate(()=>!client7.current&&$('preview7').hidden&&$('art7').hidden&&$('aura7').hidden&&$('sleeve7').disabled),true);
  await page.evaluate(()=>track7(6,'',true,''));
  await ready(520);
  assert.equal(await page.evaluate(()=>messages.some(x=>/^(play$|vol:|song:|bind:)/.test(x))),false);
  assert.deepEqual(errors,[]);
  console.log('PASS desktop original, SMTC preview, 96px HUD, zoom, stale requests, fallback, missing session')
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
