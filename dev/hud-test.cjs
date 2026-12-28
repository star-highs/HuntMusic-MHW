const assert=require('node:assert/strict'),fs=require('node:fs'),{chromium}=require('playwright');
process.chdir(process.argv[2]||__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const service of ['ne','bi','qq']){
   const p=await browser.newPage({viewport:{width:1280,height:720}});
   const errors=[];p.on('pageerror',e=>errors.push(e.message));
   await p.route('**/*',r=>r.abort());
   await p.evaluate(()=>{
    window.messages=[];window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:s=>messages.push(s),addEventListener:(t,f)=>window.receive=m=>f({data:m})};
    window.hudPacket=()=>JSON.parse(messages.filter(x=>x.startsWith('hud5:')).at(-1).slice(5));
    window.savedHud=()=>messages.filter(x=>x.startsWith('hudpref5:')).at(-1);
   });
   await p.setContent(fs.readFileSync(service+'.html','utf8'));
   p.setDefaultTimeout(3100);
   assert.deepEqual(errors,[]);
   await p.click('#clientTab7');
   await p.click('#adjust7');
   assert.equal(await p.evaluate(()=>messages.includes('hudview5')),true);
   await p.evaluate(()=>receive({hudView5:[3440,1440]}));
   await p.click('#details5');
   const stage=await p.locator('#stage5').boundingBox(),card=await p.locator('#marker5').boundingBox();
   assert.ok(Math.abs(stage.width/stage.height-3440/1440)<.01);
   assert.ok(Math.abs(card.width/card.height-302/110)<.01);
   assert.deepEqual(await p.evaluate(()=>[hudPacket().x,hudPacket().y,hudPacket().fields,hudPacket().next]),[97,646,127,'']);
   await p.mouse.move(card.x+card.width*.4,card.y+card.height*.5);
   await p.mouse.down();await p.mouse.move(stage.x+stage.width+25,stage.y+stage.height+10,{steps:8});await p.mouse.up();
   assert.deepEqual(await p.evaluate(()=>[hudPacket().x,hudPacket().y,hudPacket().state,hudPacket().details]),[2278,970,4,1]);
   await p.keyboard.press('ArrowLeft');await p.keyboard.press('Shift+ArrowUp');
   await p.locator('#hs').press('End');
   assert.equal(await p.evaluate(()=>savedHud()),'hudpref5:1,2051,887,175,1,100,100,127');
   await p.click('#restore5');
   assert.equal(await p.evaluate(()=>savedHud()),'hudpref5:1,97,646,100,1,100,100,127');
   for(let bit=1;bit<64;bit*=2)await p.click('#fields5 input[value="'+bit+'"]');
   assert.equal(await p.isDisabled('#fields5 input[value="64"]'),true);
   assert.deepEqual(await p.evaluate(()=>[hudPacket().fields,hudPacket().art,savedHud()]),[64,'','hudpref5:1,97,646,100,1,100,100,64']);
   for(let bit=1;bit<64;bit*=2)await p.click('#fields5 input[value="'+bit+'"]');
   await p.screenshot({path:service+'-hud-client.png'});
   await p.keyboard.press('Escape');
   assert.equal(await p.isVisible('#hudMenu5'),false);
   await p.evaluate(()=>{
    receive({desktop7:{state:'track',sample:'12345',title:'测试曲目',artist:'演唱者',id:'222',at:37,len:210,playing:true,serial:1,timing:'bar'}});
    receive({hudToggle5:true})
   });
   assert.deepEqual(await p.evaluate(()=>[hudPacket().state,savedHud()]),[0,'hudpref5:0,97,646,100,1,100,100,127']);
   await p.click('#lyricStyle');
   const normal=await p.evaluate(()=>parseFloat(getComputedStyle($('words7')).fontSize));
   await p.locator('#ls').press('End');await p.locator('#lo').press('Home');await p.locator('#lo').press('ArrowRight');
   assert.deepEqual(await p.evaluate(()=>[getComputedStyle($('words7')).opacity,getComputedStyle($('lyricNow')).opacity]),['0.01','0.01']);
   assert.ok(Math.abs(await p.evaluate(()=>parseFloat(getComputedStyle($('words7')).fontSize))/normal-1.6)<.01);
   assert.deepEqual(await p.evaluate(()=>[hudPacket().state,hudPacket().lyricSize,hudPacket().lyricOpacity,savedHud()]),[0,160,1,'hudpref5:0,97,646,100,1,160,1,127']);
   await p.locator('#lo').press('End');
   await p.screenshot({path:service+'-lyric-size.png'});
   await p.click('#resetLyrics5');
   assert.equal(await p.evaluate(()=>savedHud()),'hudpref5:0,97,646,100,1,100,100,127');
   await p.evaluate(()=>{
    receive({desktop7:{state:'track',sample:'12345',title:'测试曲目',artist:'演唱者',id:'222',at:38,len:210,playing:true,serial:1,timing:'bar'}});
    receive({hudToggle5:true})
   });
   assert.deepEqual(await p.evaluate(()=>[hudPacket().state,hudPacket().details,hudPacket().title]),[1,1,'测试曲目']);
   await p.click('#lyricStyle');
   const forecast={state:'track',sample:'12345',title:'测试曲目',artist:'演唱者',id:'222',at:39,len:210,playing:true,
      serial:1,timing:'bar',nextTitle:'预告曲目',nextArtist:'下一位歌手'};
   await p.evaluate(d=>receive({desktop7:d}),forecast);
   assert.deepEqual(await p.evaluate(()=>[hudPacket().next,hudPacket().predicted,$('nextTitle7').textContent]),
     ['预告曲目 · 下一位歌手',true,'预告曲目 · 下一位歌手']);
   await p.screenshot({path:service+'-forecast.png'});
   await p.click('#adjust7');
   await p.click('#fields5 input[value="4"]');
   assert.equal(await p.evaluate(()=>hudPacket().next),'预告曲目');
   await p.click('#fields5 input[value="64"]');
   assert.deepEqual(await p.evaluate(()=>[hudPacket().next,hudPacket().predicted]),['',false]);
   await p.click('#fields5 input[value="64"]');await p.click('#closeHud5');
   await p.evaluate(d=>receive({desktop7:d}),{...forecast,serial:2,title:'新曲目',id:'223',nextTitle:'',nextArtist:''});
   assert.deepEqual(await p.evaluate(()=>[hudPacket().next,hudPacket().predicted,$('forecast7').hidden]),['',false,true]);
   await p.setViewportSize({width:920,height:518});
   await p.click('#adjust7');
   await p.click('#enabled5');await p.click('#closeHud5');
   assert.deepEqual(errors,[]);
   console.log('PASS '+service+' HUD drag, edge clamp, details, shortcut, hidden HUD lyric size and opacity');
   await p.close()
  }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
