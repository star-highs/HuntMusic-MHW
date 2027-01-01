const fs=require('fs'),path=require('path'),assert=require('node:assert/strict'),{chromium}=require('playwright');
const dir=process.argv[2]||path.join(__dirname,'bin');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  for(const service of ['ne','qq','bi']){
   const p=await browser.newPage({viewport:{width:1440,height:765}});
   p.setDefaultTimeout(4000);
   const errors=[];
   p.on('pageerror',e=>errors.push(e.message));
   await p.route('**/*',r=>r.abort());
   await p.evaluate(()=>{
    window.sent=[];window.chrome=window.chrome||{};
    window.chrome.webview={postMessage:x=>sent.push(x),addEventListener:(_,f)=>window.receive=m=>f({data:m})}
   });
   await p.setContent(fs.readFileSync(path.join(dir,service+'.html'),'utf8'));
   await p.evaluate(()=>{
    receive({access17:'ready'});receive({ready:true,user:'听歌的人',uid:'123'});
    window.samples=(made=48,saved=176,unknown=0)=>({
     route:'mine',owner13:account,rows:[],cards:Array.from({length:made+saved+unknown},(_,i)=>[
      String(10000+i),['喜欢的音乐','夏日回声','我的年度歌单 · 2026','月度歌单','夜行列车','雨天的咖啡馆 · 和风轻音乐'][i%6]+' '+(i+1),
      '',i<made?'创建':i<made+saved?'收藏':'',i*3
     ])
    });
    window.shelfState=()=>[...$('shelf10').children].filter(b=>!b.hidden).map(b=>[b.textContent,b.getAttribute('aria-pressed')==='true',b.disabled]);
    window.openShelf=(...args)=>{route='mine';pageData(samples(...args))};
    window.scrollShelf=async y=>{
     const view=document.querySelector('main');view.scrollTop=y;view.dispatchEvent(new Event('scroll'));
     await new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r)));
     return view.scrollTop
    };
    openShelf()
   });
   if(service==='bi'){
    assert.deepEqual(await p.evaluate(()=>[shelfState(),$('grid').childElementCount<32]),[
     [['我创建的224',true,false],['我追的合集/收藏夹',false,false]],true]);
    assert.deepEqual(errors,[]);await p.close();continue
   }
   if(service==='qq'){
    assert.deepEqual(await p.evaluate(()=>[$('shelf10').hidden,$('grid').childElementCount]),[true,224]);
    assert.deepEqual(errors,[]);await p.close();continue
   }
   assert.deepEqual(await p.evaluate(()=>shelfState()),[['我创建的48',true,false],['我收藏的176',false,false]]);
   assert.equal(await p.evaluate(()=>$('grid').childElementCount<32&&$('grid').firstChild.lastChild.textContent==='0 首'),true);
   if(process.env.SHELF_PREVIEW)await p.screenshot({path:path.join(dir,'created.png')});
   await p.click('#shelf10 button:nth-child(2)');
   assert.deepEqual(await p.evaluate(()=>shelfState()),[['我创建的48',false,false],['我收藏的176',true,false]]);
   assert.equal(await p.evaluate(()=>$('grid').firstChild.title.endsWith(' 49')),true);
   if(process.env.SHELF_PREVIEW)await p.screenshot({path:path.join(dir,'saved.png')});
   for(const [width,height] of [[1440,765],[800,600],[1960,810]]){
    await p.setViewportSize({width,height});
    const info=await p.evaluate(async()=>{
     const view=document.querySelector('main'),grid=$('grid'),seen=new Set();
     await scrollShelf(0);
     for(let y=0;y<view.scrollHeight+view.clientHeight;y+=view.clientHeight*.9){
      await scrollShelf(y);
      const tiles=[...grid.children].map(b=>+b.dataset.tile);
      if(new Set(tiles).size!==tiles.length||tiles.length>64)throw Error('bad tile window '+tiles);
      if([...grid.children].some(b=>b.offsetWidth<115))throw Error('clipped columns');
      for(const n of tiles)seen.add(n);
      if(view.scrollTop+view.clientHeight>=view.scrollHeight-1)break
     }
     return [seen.size,+grid.lastChild.dataset.tile,view.scrollWidth<=view.clientWidth+1,$('shelf10').getBoundingClientRect().top>=view.getBoundingClientRect().top-1]
    });
    assert.deepEqual(info,[176,175,true,true]);
    if(process.env.SHELF_PREVIEW&&width===800)await p.screenshot({path:path.join(dir,'narrow.png')})
   }
   await p.setViewportSize({width:1440,height:765});
   // Reflow by the width of a narrow scrollbar, halfway through a row.
   const anchor=await p.evaluate(()=>scrollShelf(590));
   await p.setViewportSize({width:1445,height:765});
   await p.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));
   assert.ok(Math.abs(await p.evaluate(()=>document.querySelector('main').scrollTop)-anchor)<3,'sub-row scroll position');
   await p.setViewportSize({width:1440,height:765});
   await p.evaluate(()=>scrollShelf(1e6));
   const switching=await p.evaluate(()=>typeof library10==='function');
   if(switching)assert.deepEqual(await p.evaluate(async()=>{
    const observations=[];
    for(const key of ['qq','bi','ne']){
     receive({library10:key});receive({access17:'ready'});
     receive({ready:true,user:'听歌的人',uid:key==='ne'?'123':'456'});
     if(key!=='ne')openShelf(3,5);
     await new Promise(resolve=>requestAnimationFrame(resolve));
     observations.push([library10(),$('shelf10').hidden,route,+($('grid').lastChild?.dataset.tile??-1)])
    }
    return observations
   }),[['qq',true,'mine',-1],['bi',false,'mine',7],['ne',false,'mine',175]]);
   await p.click('#grid .card:last-child');
   await p.waitForFunction(()=>sent.includes('list:10223'));
   assert.equal(await p.evaluate(()=>$('shelf10').hidden),true);
   await p.evaluate(()=>{sent.length=0;send('return')});await p.waitForTimeout(100);
   assert.deepEqual(await p.evaluate(()=>[route,shelfState()[1][1],+$('grid').lastChild.dataset.tile,sent.includes('mine')]),['mine',true,175,false]);
   await p.evaluate(()=>send('refresh'));await p.waitForFunction(()=>sent.includes('mine'));
   assert.equal(await p.evaluate(()=>!$('shelf10').hidden&&shelfState()[1][1]),true);
   assert.deepEqual(await p.evaluate(()=>{
    pageData({...samples(48,52),partial23:true,limited:true});
    return [shelfState()[1][0],$('state').textContent.includes('已保留上次结果')]
   }),['我收藏的176',true]);
   await p.evaluate(()=>{openShelf(2,3,1);$('shelf10').children[2].click()});
   assert.deepEqual(await p.evaluate(()=>[shelfState()[2],$('grid').firstChild.title.endsWith(' 6')]),[['未分类1',true,false],true]);
   await p.evaluate(()=>{account='456';openShelf(2,1)});
   assert.deepEqual(await p.evaluate(()=>[shelfState()[0][1],document.querySelector('main').scrollTop]),[true,0]);
   assert.deepEqual(await p.evaluate(()=>{openShelf(0,3);return shelfState()}),[['我创建的0',false,true],['我收藏的3',true,false]]);
   assert.deepEqual(await p.evaluate(()=>{
    pageData({...samples(48,52),partial23:true});
    const text=$('state').textContent;
    $('shelf10').children[1].click();
    pageData({...samples(48,152),partial23:true});
    const n=shelfState()[1][0];openShelf();
    return [text.includes('100'),n,shelfState()[1],$('state').textContent]
   }),[true,'我收藏的152',['我收藏的176',true,false],'']);
   await p.evaluate(()=>{
    const s=samples(1,0);s.cards[0][2]='http://p1.music.126.net/path/cover.jpg?foo=1';
    pageData(s)
   });
   assert.match(await p.evaluate(()=>$('grid').querySelector('img')?.src),/^https:\/\/p1\.music\.126\.net\/path\/cover\.jpg\?foo=1&param=320y320$/);
   assert.deepEqual(await p.evaluate(async()=>{
    openShelf(5000,0);await scrollShelf(1e7);
    return [+$('grid').lastChild.dataset.tile,$('grid').childElementCount<40]
   }),[4999,true]);
   for(const [width,height] of [[800,600],[1920,800]]){
    await p.setViewportSize({width,height});
    assert.equal(await p.evaluate(async()=>{
     await new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r)));
     return +$('grid').lastElementChild?.dataset.tile>4960
    }),true);
    await p.evaluate(()=>scrollShelf(1e7))
   }
   await p.evaluate(()=>{send('home');pageData({...samples(3,1),route:'home'})});
   assert.deepEqual(await p.evaluate(()=>[$('shelf10').hidden,$('grid').childElementCount,$('grid').style.cssText]),[true,4,'']);
   assert.deepEqual(errors,[]);await p.close()
  }
  console.log('PASS cloud created/saved groups, virtual cards, resize, account, tab and cache isolation, explicit refresh and unknown groups')
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
