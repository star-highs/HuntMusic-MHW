// Test the UI exported by test-player, with no external media or logged-in WebViews.
const assert=require('node:assert/strict'),fs=require('node:fs'),{chromium}=require('playwright');
process.chdir(__dirname+'/bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const service of ['ne','bi','qq']){
   const p=await browser.newPage(),errors=[];
   p.on('pageerror',e=>errors.push(e.message));
   p.setDefaultTimeout(3500);
   await p.route('**/*',r=>r.abort());
   await p.evaluate(()=>{
    window.chrome=window.chrome||{};
    chrome.webview={postMessage(){},addEventListener:(t,f)=>window.receive=m=>f({data:m})};
   });
   await p.setContent(fs.readFileSync(service+'.html','utf8'));
   await p.evaluate(()=>{
    receive({access17:'ready'});receive({ready:true,user:'Test',uid:'123'});
    route='list:5';
    render({title:'测试歌单',route,cards:[],rows:Array.from({length:500},(_,i)=>[String(1000000000+i),'Test '+i,'Artist','4:00',false,'','open'])});
    window.points=[];
    addEventListener('pointerdown',e=>{if(window.probe){points.push([e.clientX,e.clientY]);e.stopImmediatePropagation()}},true);
    addEventListener('click',e=>{if(window.probe)e.stopImmediatePropagation()},true);
   });
   // Physical panel pixels; the last two sizes model the Fit() zoom at a 762 CSS pixel height.
   for(const [width,height] of [[1616,909],[1920,1080],[2520,1080],[2121,909],[2163,927],[1072,603],[1355,762],[1778,762]]){
    await p.setViewportSize({width,height});
    const corners=[[26,26],[width-26,26],[26,height-26],[width-26,height-26]];
    await p.evaluate(()=>window.probe=true);
    for(const [x,y] of corners)await p.mouse.click(x,y);
    assert.deepEqual(await p.evaluate(()=>{window.probe=false;return points.splice(0)}),corners);
    const hidden=await p.evaluate(()=>{
     const controls=['#play','#seek','#volume','#lyricStyle','#clientTab7','#q'];
     return controls.filter(selector=>{
      const el=document.querySelector(selector),b=el.getBoundingClientRect();
      const hit=document.elementFromPoint(b.left+b.width/2,b.top+b.height/2);
      return !b.width||!b.height||b.left<0||b.right>innerWidth||b.top<0||b.bottom>innerHeight||!el.contains(hit)
     })
    });
    assert.deepEqual(hidden,[],service+' clipped controls '+width+' '+hidden);
    await p.evaluate(()=>{const m=document.querySelector('main');m.scrollTop=0});
    await p.locator('main').hover();await p.mouse.wheel(0,640);
    await p.waitForFunction(()=>document.querySelector('main').scrollTop>100);
    await p.click('#openHud5');
    const box=await p.locator('#hudMenu5').boundingBox();
    assert.ok(box&&box.x>=0&&box.y>=0&&box.x+box.width<=width+1&&box.y+box.height<=height+1);
    await p.click('#closeHud5');
    await p.click('#lyricStyle');await p.waitForSelector('#lyricsMenu');
    const group=p.getByRole('group',{name:'世界歌词位置'});
    const choices=group.getByRole('button');
    assert.deepEqual(await choices.allTextContents(),['世界固定','平滑跟随','范围跟随']);
    assert.equal(await group.locator('[aria-pressed=true]').getAttribute('data-follow'),String({ne:0,qq:1,bi:2}[service]));
    assert.ok(await choices.evaluateAll(els=>els.every(el=>{
      const r=el.getBoundingClientRect(),hit=document.elementFromPoint(r.x+r.width/2,r.y+r.height/2);
      return r.width>60&&r.height>25&&el===hit&&el.scrollWidth<=el.clientWidth+1
    })));
    for(const mode of [2,0,1,{ne:0,qq:1,bi:2}[service]]){
      await choices.nth(mode).click();
      assert.equal(await group.locator('[aria-pressed=true]').getAttribute('data-follow'),String(mode));
    }
    await p.click('#lyricStyle');
    if(width===2520)await p.screenshot({path:service+'-21x9.png'});
    assert.deepEqual(errors,[]);
   }
   await p.close();
   console.log('PASS '+service+' 8 layouts, four corners, controls, wheel, HUD and lyric menus');
  }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
