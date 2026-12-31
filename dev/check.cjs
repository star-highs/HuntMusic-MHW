const fs=require('fs'),{chromium}=require('playwright'),assert=require('node:assert/strict');
process.chdir(__dirname+'/bin');
(async()=>{
 const b=await chromium.launch({channel:'msedge',headless:true});
 try{
 for(const service of ['ne','bi','qq']){
 const p=await b.newPage({viewport:{width:1280,height:720}});
 const errors=[];p.on('pageerror',e=>errors.push(e.message));
 await p.route('**/*',r=>r.abort());
 await p.evaluate(()=>{
   window.messages=[];window.chrome=window.chrome||{};window.chrome.webview={postMessage:s=>messages.push(s),addEventListener:(t,f)=>window.receive=m=>f({data:m})};
   const proto=HTMLMediaElement.prototype;
   proto.play=async function(){this.active=true};proto.pause=function(){this.active=false};proto.load=()=>{};
   Object.defineProperties(proto,{src:{set(v){this.url=v},get(){return this.url||''}},paused:{get(){return !this.active}},readyState:{get(){return 4}},duration:{get(){return 240}}});
 });
 await p.setContent(fs.readFileSync(service+'.html','utf8'));
 assert.deepEqual(errors,[]);
 async function hide(){
  const count=await p.evaluate(()=>messages.length);
  await p.getByRole('button',{name:/收起.*×/}).click({timeout:2500});
  assert.deepEqual(await p.evaluate(i=>messages.slice(i).filter(x=>!/^(hud5:|lytime7:|bars36:|paint22$)/.test(x)),count),['hide']);
  assert.equal(await p.evaluate(()=>client7.active),true);
 }
 assert.equal(await p.evaluate(()=>messages.includes('live:ready')),true);
 // The desktop tab also works before web login.
 await p.click('#clientTab7');
 assert.equal(await p.isVisible('#clientView7'),true);
 await hide();await hide();await p.screenshot({path:service+'-idle.png'});
 await p.evaluate(()=>[...$('services').children].find(x=>x.id!=='clientTab7'&&x.textContent===(BILI?'哔哩哔哩':QQ?'QQ 音乐':'云音乐')).click());
 await p.evaluate(()=>messages.length=0);
 await p.evaluate(s=>{
   receive({access17:'ready'});receive({ready:true,user:'测试',uid:'123'});
   window.rows5=n=>Array.from({length:n},(_,i)=>[(s==='bi'?'BV':s==='qq'?'qq':'')+String(1000000000+i),'曲目 '+i,'作者','4:00',false,'','open']);
   window.list5=(n,r='list:50')=>{route=r;render({title:'测试歌单',route,rows:rows5(n),cards:[]})};
   list5(7);choose(0);
 },service);
 assert.equal(await p.evaluate(()=>index),0);
 await p.click('#openHud5');
 assert.equal(await p.evaluate(()=>JSON.parse(messages.filter(s=>s.startsWith('hud5:')).at(-1).slice(5)).next),'曲目 1 · 作者');
 await p.click('#fields5 input[value="4"]');
 assert.equal(await p.evaluate(()=>JSON.parse(messages.filter(s=>s.startsWith('hud5:')).at(-1).slice(5)).next),'曲目 1');
 await p.click('#fields5 input[value="4"]');await p.click('#fields5 input[value="64"]');
 assert.equal(await p.evaluate(()=>JSON.parse(messages.filter(s=>s.startsWith('hud5:')).at(-1).slice(5)).next),'');
 await p.click('#fields5 input[value="64"]');await p.click('#closeHud5');
 if(service==='ne'){
  assert.deepEqual(await p.evaluate(()=>{
   receive({hearts38:{owner:'123',ok:true,ids:[]}});
   $('heart38').click();
   const id=queue[0][0],ok=messages.includes('like38:123:'+id+':add');
   receive({hearts38:{owner:'123',track:id,op:'add',ok:true,ids:[id]}});
   const liked=$('heart38').getAttribute('aria-pressed');$('heart38').click();
   receive({hearts38:{owner:'123',track:id,op:'del',ok:true,ids:[]}});
   receive({relay:true});
   return [ok,liked,$('heart38').getAttribute('aria-pressed'),$('relay22').classList.contains('active')]
  }),[true,'true','false',true]);
  await p.evaluate(()=>{enqueue38(queue[4],true);send('next')});
  assert.equal(await p.evaluate(()=>queue[index][1]),'曲目 4');
  await p.evaluate(()=>{
   receive({coop:{state:2,self:'2',others:1,peers:[['1','同行']]}});coopTest.setMode(1);choose(0);
  });
  assert.equal(await p.evaluate(()=>coopTest.together.leading()),true);
 }else if(service==='bi'){
  await p.evaluate(()=>{receive({bili:{id:queue[0][0],parts:[['一',82],['二',95]]}});completed()});
  assert.equal(await p.evaluate(()=>queue[index][0].endsWith('p2')),true);
 }else assert.equal(await p.evaluate(()=>webTrack&&messages.some(x=>x.startsWith('bind:'))),true);
 assert.equal(await p.evaluate(()=>messages.some(x=>x.startsWith('watch7'))),false);
 await require('./coop-test.cjs')(p,assert,service);
 assert.equal(await p.evaluate(()=>[...document.querySelectorAll('body > header > button:not([hidden]),#services button')].every(b=>{
  const rect=b.getBoundingClientRect();return !rect.width||rect.right<=innerWidth&&rect.left>=0
 })),true);
 await p.click('#liveOpen');await p.fill('#liveRoom','123456');await p.click('#liveGo');
 assert.equal(await p.evaluate(()=>messages.includes('live:on:123456')),true);
 await p.evaluate(()=>receive({live:{state:{on:true,room:'123456',phase:'ok'}}}));
 await p.screenshot({path:service+'-live.png'});
 const old=await p.evaluate(()=>document.querySelector('#services button[aria-pressed=true]').textContent);
 await p.click('#clientTab7');
 await p.click('#confirm button:first-of-type');
 assert.equal(await p.evaluate(()=>!client7.active&&liveTest.cfg.on),true);
 await p.click('#clientTab7');await p.click('#yes');
 assert.equal(await p.isVisible('#liveOpen'),false);
 assert.equal(await p.evaluate(()=>messages.includes('live:off')),true);
 assert.deepEqual(await p.evaluate(()=>[local,webTrack,coopTest.mode,client7.active,messages.includes('watch7:on')]),[false,false,0,true,true]);
 await p.evaluate(()=>{
   window.observe=(serial,id,at,playing=true)=>receive({desktop7:{state:'track',sample:'12345',title:'测试曲目 '+serial,artist:'测试歌手',album:'测试专辑',id,at,len:210,playing,serial,timing:'bar'}});
   window.hud7=()=>JSON.parse(messages.filter(x=>x.startsWith('hud5:')).at(-1).slice(5));
   messages.length=0;
   observe(1,'444',88);receive({line11:'示例行'});receive({offset7:50});receive({delay7:18});change24(50);
 });
 assert.deepEqual(await p.evaluate(()=>[hud7().title,hud7().state,$('words7').textContent]),['测试曲目 1',1,'示例行']);
 assert.equal(await p.evaluate(()=>$('sync7').textContent.includes('18 ms')&&ms24===100),true);
 await hide();
 await p.evaluate(()=>observe(1,'444',88,false));await hide();
 await p.evaluate(()=>observe(1,'444',88));
 await p.waitForTimeout(320);
 await p.screenshot({path:service+'-client.png'});
 await p.evaluate(()=>{put('title7','山の向こうへ · 晚风与夏日的漫长回忆 '.repeat(6));put('words7','雨过天晴，远山如黛。'.repeat(6))});
 assert.equal(await p.evaluate(()=>$('title7').getBoundingClientRect().top>68&&document.querySelector('.clock7').getBoundingClientRect().bottom<document.querySelector('.foot7').getBoundingClientRect().top&&$('keys7').getBoundingClientRect().bottom<=innerHeight),true);
 await p.screenshot({path:service+'-long.png'});
 assert.deepEqual(await p.evaluate(()=>{
  receive({offset7:150,hot7:true});const early=hud7().title;
  receive({offset7:-50,hot7:true});const late=hud7().title;
  return [early,late,$('ms24').textContent]
 }),['歌词提前 150 ms','歌词延后 50 ms','-50 ms']);
 await p.click('#adjust7');assert.equal(await p.isVisible('#hudMenu5'),true);
 await p.click('#closeHud5');
 await p.click('#lyricStyle');assert.equal(await p.isVisible('#lyricsMenu'),true);
 const follow=await p.evaluate(()=>messages.length);
 for(const mode of [1,2,2,0])await p.click('[data-follow="'+mode+'"]');
 assert.deepEqual(await p.evaluate(i=>messages.slice(i).filter(x=>x.startsWith('smooth37:')),follow),
   service==='qq'?['smooth37:2','smooth37:0']:['smooth37:1','smooth37:2','smooth37:0']);
 assert.equal(await p.evaluate(()=>client7.active),true);
 await p.click('#lyricStyle');
 assert.deepEqual(await p.evaluate(()=>{
   const i=index,vol=level,seq=stream;
   const before=JSON.stringify([queue,priority38,liveTest.list]);
   receive({live:{state:{on:false,phase:'off'}}});
   const late={by:'晚到',rows:[rows5(23)[22]]};
   receive({live:{song:late,tick:true}});liveTest.take(late);liveTest.tick();liveTest.settle();completed();
   receive({coop:{mode:1,state:2,self:'2',peers:[],rx:[['1',JSON.stringify({t:'add',song:late.rows[0]})]]}});
   if(before!==JSON.stringify([queue,priority38,liveTest.list]))throw Error('queue changed');
   receive({mediaKey:'next'});receive({mediaKey:'up'});send('next');send('play');
   receive({pulse:true,finished:true,seq});coopTest.setMode(1);
   observe(2,'555',.12);observe(3,'666',1);observe(2,'555',7);observe(3,'666',120,false);
   const f=[$('title7').textContent,$('words7').textContent,level===vol,index===i,coopTest.mode,local,webTrack,hud7().state,
    messages.some(x=>x==='lytime7:'+stream+':120000:0:666:12345'),messages.some(x=>/^(bind:|vol:|desktop5:|play$|song:)/.test(x))];
   receive({desktop7:{state:'missing'}});f.push(!client7.current,client7.active,hud7().state);
   observe(6,'',1);f.push(hud7().title);observe(6,'777',2);f.push(messages.includes('lytime7:'+stream+':2000:1:777:12345'));
   return f
 }),['测试曲目 3','',true,true,0,false,false,2,true,false,true,true,0,'测试曲目 6',true]);
 await p.evaluate(old=>[...$('services').children].find(x=>x.textContent===old).click(),old);
 assert.deepEqual(await p.evaluate(()=>{observe(7,'888',1);return [client7.active,client7.current,messages.includes('watch7:off')]}),[false,null,true]);
 assert.equal(await p.evaluate(()=>ms24),0);
 assert.deepEqual(await p.evaluate(()=>{
   for(let i=0;i<5;i++)receive({live:{tick:true}});
   return [local,webTrack,client7.suspended]
 }),[false,false,true]);
 await p.evaluate(()=>{list5(7);choose(1)});
 assert.equal(await p.evaluate(()=>client7.suspended),false);
 assert.equal(await p.evaluate(()=>local||webTrack),true);
 for(const n of [0,49,50,51,500,5000]){
  await p.evaluate(n=>list5(n,'list:'+n),n);
  const size=await p.evaluate(async n=>{
   const view=document.querySelector('main'),seen=new Set();
   // The DOM contains only the visible window; visit every row using real scroll events.
   for(let pos=0;pos<Math.max(1,n);pos+=16){
    view.scrollTop=pos*(tall40||52);
    view.dispatchEvent(new Event('scroll'));
    const ids=[...$('tracks').children].map(t=>Number(t.dataset.row));
    if(new Set(ids).size!==ids.length||ids.some(i=>i>=n))throw Error('duplicate or invalid row');
    ids.forEach(i=>seen.add(i))
   }
   view.scrollTop=view.scrollHeight;await new Promise(r=>setTimeout(r,40));
   return [seen.size,Number($('tracks').lastElementChild?.dataset.row??-1)]
  },n);assert.deepEqual(size,[n,n-1])
 }
 await p.evaluate(()=>{list5(500);document.querySelector('main').scrollTop=1e6;list5(7)});
 await p.waitForTimeout(115);assert.equal(await p.evaluate(()=>$('tracks').children.length),7);
 if(service==='ne'){
  assert.deepEqual(await p.evaluate(()=>{
   list5(50);choose(1);enqueue38(queue[3],true);
   enqueue38(rows5(70)[69],true);enqueue38(rows5(500)[499],true);
   pageData({route,rows:rows5(100),cards:[],partial23:true});
   remove38(7);pageData({route,rows:rows5(150),cards:[]});
   return [index,queue.length,priority38[0],new Set(queue.map(t=>t[0])).size,queue[priority38[2]][1]]
  }),[1,100,3,100,'曲目 499']);
 }
 await p.evaluate(()=>{$('openHud5').click();$('restore5').click()});
 assert.equal(await p.evaluate(()=>messages.some(x=>x.startsWith('hud5:')&&JSON.parse(x.slice(5)).x===97&&JSON.parse(x.slice(5)).y===646)),true);
 await p.screenshot({path:service+'-hud.png'});
 await p.evaluate(()=>{$('enabled5').click();$('closeHud5').click()});
 assert.equal(await p.evaluate(()=>JSON.parse(messages.filter(x=>x.startsWith('hud5:')).at(-1).slice(5)).state),0);
 await p.screenshot({path:service+'.png'});
 assert.deepEqual(errors,[]);
 console.log('PASS '+service+' combined');
 await p.close();
 }
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
