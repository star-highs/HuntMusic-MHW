// Synthetic catalog and queue in the HTML exported from the built DLL.
const assert=require('node:assert/strict'),{chromium}=require('playwright');
const mock=require('./bili-ui-fixture.cjs');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio']});
 try{
  const p=await browser.newPage({viewport:{width:960,height:540}}),errors=await mock(p);
  const test=(f,x)=>p.evaluate(f,x),click=s=>p.locator(s).click();
  const wait=x=>p.waitForFunction(t=>sent.includes(t),x);
  const first='#shelf10 button:nth-child(1)',second='#shelf10 button:nth-child(2)';
  const followed='list:followed';
  await test(()=>{
   window.loginFav=(key,uid='73')=>{
    receive({library10:key});receive({access17:'checking'});receive({access17:'ready'});
    receive({ready:true,uid,user:'离线测试',vip24:'normal'})
   };
   window.directory=(n,flags={},made=false)=>({route:made?'mine':'list:followed',owner13:'73',rows:[],
    cards:Array.from({length:n},(_,i)=>{
     const type=i%3===1?'收藏夹':'合集';
     return [(made?'':type==='合集'?'s':'f')+(Math.floor(i/3)*10+(i%3===2?2:1)),
      made?'自建收藏夹 '+(i+1):['春日来信 · 旅行随拍','周末的露营计划','海岸线延时摄影','山路观星指南','林间散步 · 自然观察','长标题测试 <b>文字</b>'][i%6]+' '+(i+1),
      '',made?'创建':type,i*2+8,i%2?'很长很长的作者名称示例':'示例作者']
    }),...flags});
   window.emitFav=(...args)=>receive({page:directory(...args)});
   window.videos=(key,n,flags={})=>receive({page:{route:key,title:'示例视频列表',owner13:'73',cards:[],
     rows:Array.from({length:n},(_,i)=>['BV'+String(50000+i).padStart(10,'0'),'视频 '+i,'测试作者','3:05',false,'','open',i===0?3:1]),...flags}});
   window.labels=()=>[...$('shelf10').children].filter(b=>!b.hidden).map(b=>[b.textContent,b.getAttribute('aria-pressed'),b.disabled]);
   window.viewFav=document.querySelector('main');
   window.scrollFav=async y=>{
    viewFav.scrollTop=y;await new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r)));
    return viewFav.scrollTop
   };
   loginFav('bi')
  });
  await wait('mine');
  assert.equal(await test(()=>sent.some(x=>/^list:(followed|later|history)/.test(x))),false);
  await test(()=>emitFav(32,{},true));
  assert.deepEqual(await test(()=>labels()),[['我创建的32','true',false],['我追的合集/收藏夹','false',false]]);
  const pos=await test(()=>scrollFav(425));assert.ok(pos>100);
  await click(second);await wait(followed);
  await test(()=>emitFav(19,{partial23:true}));
  assert.deepEqual(await test(()=>[history8.length,route,$('big25').textContent,$('all').hidden,$('grid').firstChild.firstChild.dataset.kind,
   $('grid').children[1].firstChild.dataset.kind,$('grid').firstChild.lastChild.textContent]),
   [0,followed,'我的收藏夹',true,'合集','收藏夹','示例作者8 个视频']);
  assert.match(await test(()=>$('state').textContent),/19/);
  const filter='#biliFilter143';
  await p.locator(filter).fill('示例作者');
  await test(()=>emitFav(30,{partial23:true}));
  assert.deepEqual(await test(()=>[document.activeElement===document.querySelector('#biliFilter143'),$('state').textContent.includes('15 项')]),[true,true]);
  await click('#grid .card[data-tile="0"]');await wait('list:s1');
  assert.equal(await p.isVisible(filter),false);
  await test(()=>{emitFav(302,{skipped143:22});videos('list:s1',3,{partial23:true})});
  assert.equal(await test(()=>activePage.rows.length),3);
  await click('.track[data-row="0"] .fee24');await wait('list:BV0000050000');
  await click('#return');
  await click('#all');
  await test(()=>videos('list:s1',8));
  assert.deepEqual(await test(()=>[queue.length,index,queueRoute]),[8,0,'list:s1']);
  await click('#return');await p.waitForTimeout(100);
  assert.deepEqual(await test(()=>[route,activePage.cards.length,labels()[1][0],sent.filter(x=>x==='list:followed').length,queue.length]),
   [followed,302,'我追的合集/收藏夹302',1,8]);
  assert.equal(await p.locator(filter).inputValue(),'示例作者');
  assert.match(await test(()=>$('state').textContent),/151 项.*跳过 22/);
  await p.locator(filter).fill('无匹配词');
  assert.deepEqual(await test(()=>[$('grid').childElementCount,$('state').textContent.includes('没有匹配')]),[0,true]);
  await p.locator(filter).fill('春日来信');
  assert.equal(await test(()=>$('grid').firstChild.title.includes('春日来信')),true);
  await p.locator(filter).fill('');
  assert.equal(await test(()=>sent.some(x=>x.startsWith('search:'))),false);
  assert.match(await test(()=>$('state').textContent),/跳过 22/);
  assert.equal(await test(()=>$('grid').childElementCount<40&&!$('grid').querySelector('span b')),true);
  for(const [width,height] of [[960,540],[1280,720],[1920,810]]){
   await p.setViewportSize({width,height});await p.waitForTimeout(200);
   const bounds=await test(async()=>{
    await scrollFav(0);
    const bar=$('shelf10'),view=viewFav.getBoundingClientRect(),bb=bar.getBoundingClientRect();
    const bad=[...$('grid').children].filter(b=>b.scrollWidth>b.clientWidth+1||b.offsetHeight>parseFloat($('grid').style.gridAutoRows)+2);
    const input=$('biliFilter143').getBoundingClientRect();
    return [bb.left>=view.left,bb.right<=input.left&&input.right<=$('open38').getBoundingClientRect().left&&input.top<bb.bottom,bb.bottom<view.bottom,viewFav.scrollWidth<=viewFav.clientWidth+1,bad.length,
     !!document.querySelector('aside [data-tab="mine"].active')]
   });
   assert.deepEqual(bounds,[true,true,true,true,0,true],width+'x'+height+' fit');
   if(process.env.SHELF_PREVIEW)await p.screenshot({path:__dirname+'/bin/followed-'+width+'.png'});
   const last=await test(async()=>{
    await scrollFav(1e6);
    return [+$('grid').lastChild.dataset.tile,$('shelf10').getBoundingClientRect().top>=viewFav.getBoundingClientRect().top-1]
   });assert.deepEqual(last,[301,true]);
  }
  await p.setViewportSize({width:960,height:540});await p.waitForTimeout(200);
  const far=await test(()=>scrollFav(1700));
  await click(first);assert.ok(Math.abs(await test(()=>viewFav.scrollTop)-pos)<3);
  await click(second);assert.ok(Math.abs(await test(()=>viewFav.scrollTop)-far)<3);
  assert.equal(await test(()=>history8.length),0);
  await test(()=>scrollFav(0));
  await click('#grid .card[data-tile="1"]');await wait('list:f1');
  await test(()=>videos('list:f1',12));
  await click('.track[data-row="9"] button[title="加入播放列表"]');
  await click('.track[data-row="10"] .next38');
  assert.deepEqual(await test(()=>[queue.length,queue[index][0],queue[priority38[0]][0]]),[10,'BV0000050000','BV0000050010']);
  await test(()=>audioCommand('next'));await p.waitForFunction(()=>queue[index]?.[0]==='BV0000050010');
  await click('#return');
  await test(()=>{sent.length=0;send('refresh')});await wait(followed);
  await test(()=>{emitFav(8,{limited:true});emitFav(90,{owner13:'45'})});
  assert.deepEqual(await test(()=>[activePage.cards.length,$('state').textContent.includes('保留'),sent.includes('mine')]),[302,true,false]);
  await test(()=>emitFav(0));
  assert.match(await test(()=>$('state').textContent),/还没有/);
  await click(first);assert.equal(await test(()=>activePage.cards.length),32);
  await test(()=>{cache.delete('list:followed');sent.length=0});
  await click(second);await wait(followed);await test(()=>emitFav(0,{error:'暂时没有读到内容，请重试'}));
  assert.match(await test(()=>$('state').textContent),/重试/);
  await test(()=>{emitFav(14,{partial23:true});loginFav('ne','12')});
  await test(()=>{receive({background10:'bi',packet10:{page:directory(55)}});receive({background10:'bi',packet10:{page:directory(98,{owner13:'45'})}})});
  assert.equal(await test(()=>$('shelf10').hidden),true);
  await test(()=>loginFav('bi'));
  assert.deepEqual(await test(()=>[route,activePage.cards.length,queue.length]),[followed,55,10]);
  await p.locator(filter).fill('旧账号');
  await test(()=>{receive({resetAccount:true});loginFav('bi','96');emitFav(300);emitFav(94,{},true)});
  assert.equal(await test(()=>!cache.has('list:followed')&&!$('grid').textContent.includes('示例作者')&&!history8.length),true);
  await click(second);assert.equal(await p.locator(filter).inputValue(),'');
  assert.deepEqual(errors,[]);
  console.log('PASS Bilibili tabs, progressive cache, scroll, three layouts, folders, seasons, parts, queue, refresh, background and logout')
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
