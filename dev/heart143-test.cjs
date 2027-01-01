// No browser, service or account. The only two JavaScript contexts are the
// generated panel and the matching cloud bridge, joined by fake host messages.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const bin=process.argv[2]||path.join(__dirname,'bin');
const read=file=>fs.readFileSync(path.join(bin,file),'utf8');
const ui=read('res_ui'),cloud=read('res_bridge'),host=read('P.cs');
const start=ui.indexOf('let owner38='),end=ui.indexOf('function thumb38(',start);
assert.ok(start>=0&&end>start);
assert.ok(host.includes('PostCatalog10(js.Serialize(new {hearts38=')&&host.includes('!qq&&!bili&&CanUse10&&Viewing10&&AccountReady10'));
const turn=()=>new Promise(r=>setImmediate(r));
const timers=()=>({
 setTimeout(fn,ms){const t={fn,ms};if(ms<1000)queueMicrotask(()=>t.fn?.());return t},
 clearTimeout(t){if(t)t.fn=null}
});
function panel(){
 const sent=[],notices=[],pages=[],song=['77'],cache=new Map([['mine',1],['list:88',2]]);
 const make=()=>({classList:{toggle(){}},setAttribute(k,v){this[k]=v},click(){if(!this.disabled)this.onclick({stopPropagation(){}})}});
 const footer=make(),row=make(),drawer=make(),toast={set textContent(s){notices.push(s)}};
 const scope=vm.createContext({
  ...timers(),window:{client7:{active:false}},QQ:false,BILI:false,account:'12',index:0,route:'list:88',
  cache,activePage:{rows:[song]},queue:[song],source10:()=> 'ne',redraw22(){},
  raw:m=>sent.push(m),notice:m=>notices.push(m),navigate:r=>pages.push(r),
  document:{querySelectorAll:()=>[{dataset:{row:0},querySelector:()=>row}]},
  $:s=>s==='heart38'?footer:s==='heartNotice143'?toast:{querySelectorAll:()=>[{dataset:{pos:0},querySelector:()=>drawer}]}
 });
 const run=code=>vm.runInContext(code,scope);
 run(ui.slice(start,end));scope.sync38(scope.account);
 return {sent,notices,pages,scope,cache,footer,row,drawer,run,
  reply:r=>scope.receive38({owner:'12',ok:true,ids:[],...r}),
  assertState:state=>{for(const b of [footer,row,drawer])assert.equal(b['aria-pressed'],state)}
 }
}
function service(){
 const state={owner:'12',ids:new Set(),posted:0,requests:[],missing:false};
 const win={__vip24:{owner:'12',since:Date.now(),kind:'normal'}},document={cookie:'__csrf=fixture',
  querySelector:s=>s==='.m-tophead .head img'?{isConnected:true,src:''}:
    s==='#g_player'&&!state.noBar?{querySelector:()=>null}:
    s==='.m-tophead a[href*="/user/home?id="]'?{href:'/user/home?id='+state.owner}:null};
 const fetch=async(url,options)=>{
  assert.equal(options.credentials,'same-origin');assert.equal(options.mode,'same-origin');
  assert.equal(options.redirect,'error');assert.equal(options.cache,'no-store');
  state.requests.push(url);const response=(data={},code=200)=>({ok:true,json:async()=>({code,...data})});
  const fav={id:88,userId:12,specialType:5};
  if(url==='/api/song/like/get?uid=12'){
   if(state.block)return new Promise((r,j)=>options.signal.addEventListener('abort',()=>j(Error('aborted'))));
   if(state.verify400)return response({},400);
   if(state.limit)return response({},429);
   if(state.missing)return response({},404);
   return response({userId:12,ids:state.stale?[]:Array.from(state.ids)})
  }
  if(url==='/api/user/playlist?uid=12&limit=100&offset=0'){
   if(state.change)state.owner='45';
   return response({playlist:[{...fav,userId:22,id:91},{...fav,specialType:0,id:90},
    ...state.noFav?[]:[state.creator?{id:88,creator:{userId:12},specialType:'5'}:fav]]})
  }
  if(url==='/api/v6/playlist/detail?id=88&n=0&s=0'){
   if(state.verify400)return response({},400);
   if(state.applyLater){state.ids.add(state.applyLater);state.applyLater=0;return response({playlist:{...fav,trackCount:0,trackIds:[]}})}
   return response({playlist:{...fav,trackCount:state.ids.size+(state.partial?1:0),trackIds:Array.from(state.ids,id=>({id}))}})
  }
  assert.equal(url,'/api/playlist/manipulate/tracks');assert.equal(options.method,'POST');
  assert.equal(options.body.get('trackIds'),'[77]');assert.equal(options.body.get('pid'),'88');
  assert.equal(options.body.get('csrf_token'),'fixture');
  state.posted++;
  if(state.deny)return response({},403);
  if(state.reject400)return response({},400);
  if(!state.ignore){
   if(options.body.get('op')==='add')state.ids.add(77);
   else{assert.equal(options.body.get('op'),'del');state.ids.delete(77)}
  }
  return response({},state.applied400?400:200)
 };
 const context=vm.createContext({...timers(),window:win,document,location:{origin:'https://music.163.com'},
   AbortController,URLSearchParams,fetch});
 // Use Run(cmd)'s persistent in-document function and the same JSON boundary
 // as WebView2. Calling sync must neither drop nor redeliver a heart receipt.
 const run=cmd=>{
  if(typeof win.__huntRun8!=='function')vm.runInContext('window.__huntRun8='+cloud,context);
  return JSON.parse(JSON.stringify(win.__huntRun8(cmd)))
 };
 const command=async(cmd,missingBar=false)=>{
  assert.equal(run(cmd),true);
  state.noBar=missingBar;
  assert.equal(run('sync').more,true,'in-flight work keeps the hidden pump alive');
  await turn();const reply=run('sync');state.noBar=false;
  assert.equal(reply.more,false);
  assert.equal(run('pulse').hearts38,null,'completion consumed once');
  assert.ok(!JSON.stringify(reply).includes('fixture'));
  return reply.hearts38
 };
 return {state,command,run,win}
}
// The web client's callback interface is a separate transport from fetch.
// Record the public arguments only. A write may never spill into the form.
function webService(mode='ok'){
 const s=service(),{win,state}=s,seen=[];
 win.nej={j:{bc0a(path,opt){
  const body=new URLSearchParams(opt.data);
  seen.push([path,opt.method,opt.type,opt.cookie,body]);
  const reply=(code,extra={})=>queueMicrotask(()=>{
   const packet={code,...extra};
   (mode==='callbackError'?opt.onerror:opt.onload)(packet);
   if(mode==='duplicate')opt.onload(packet)
  });
  if(path==='/api/user/playlist'){
   if(mode==='ownerChange')state.owner='45';
   if(mode==='lookup400')return reply(400);
   if(mode==='wait'){
    state.release=()=>reply(200,{playlist:[{id:88,userId:12,specialType:5}]});
    return
   }
   return reply(200,{playlist:[{id:99,userId:54,specialType:5},
    {id:88,userId:mode==='other'?'13':'12',specialType:5}]});
  }
  if(path!=='/api/playlist/manipulate/tracks')throw Error('Unexpected path');
  const id=Number(JSON.parse(body.get('trackIds'))[0]);
  if(mode==='verify400')state.verify400=true;
  if(mode==='verifyLimit')state.limit=true;
  if(mode==='rejected400')return reply(400);
  if(mode==='delayed'){
   state.applyLater=id;
   return reply(400)
  }
  if(mode==='throw')throw Error('dropped response');
  if(body.get('op')==='add')state.ids.add(id);else state.ids.delete(id);
  return reply(mode==='applied400'?400:200)
 }}};
 return {...s,seen}
}
async function checkWebHearts(){
 for(const mode of ['ok','duplicate','applied400','delayed']){
  const s=webService(mode),id='3000000001';
  const a=await s.command('like38:12:'+id+':add');
  assert.equal(a.ok,true,mode);assert(a.ids.includes(id));
  assert.equal(s.seen.length,2);assert.equal(s.state.posted,0);
  const [look,write]=s.seen;
  assert.equal(look[0],'/api/user/playlist');assert.equal(look[4].get('uid'),'12');
  assert.deepEqual(write.slice(0,4),['/api/playlist/manipulate/tracks','post','json',true]);
  assert.deepEqual([...write[4].entries()],[['pid','88'],['op','add'],['trackIds','[3000000001]']]);
  if(mode==='delayed'){
   assert.equal(s.state.requests.filter(x=>x.includes('song/like/get')).length,2);continue
  }
  const d=await s.command('like38:12:'+id+':del');
  assert.equal(d.ok,true);assert(!d.ids.includes(id));
  assert.equal(s.seen[3][4].get('op'),'del');assert.equal(s.seen.length,4);assert.equal(s.state.posted,0)
 }
 for(const [mode,why,calls] of [
  ['other','list',1],['lookup400','lookup400',1],
  ['rejected400','rejected400',2],['verify400','verify400',2],['verifyLimit','verifyLimit',2],
  ['throw','network',2],['callbackError','rejected',1]
 ]){
  const s=webService(mode);
  const r=await s.command('like38:12:77:add');
  assert.equal(r.ok,false,mode);assert.equal(r.why,why,mode);
  assert.equal(s.seen.length,calls,mode);assert.equal(s.state.posted,0,mode);
  if(mode==='verifyLimit')assert.equal(s.state.requests.length,1);
  if(why.includes('400')||why==='verifyLimit'){
   const u=panel();u.reply({});u.row.click();u.reply(r);
   const note=u.notices.at(-1);
   if(mode==='lookup400')assert.match(note,/读取.*400.*尚未提交/);
   else if(mode==='rejected400')assert.match(note,/未接受添加.*400/);
   else{
    assert.match(note,/已提交.*(复查失败|限制查询)/);
    u.row.click();assert.equal(u.sent.at(-1),'likes38:12');
    u.reply({ids:[77]});u.assertState('true');
    assert.equal(u.sent.filter(x=>x.startsWith('like38:')).length,1);
    assert.equal(u.cache.size,0)
   }
  }
 }
 const changed=webService('ownerChange');
 assert(changed.run('like38:12:77:add'));
 await turn();assert.equal(changed.run('sync').hearts38,null);
 assert.equal(changed.seen.length,1);assert.equal(changed.state.posted,0);
 const s=webService('wait');
 assert(s.run('like38:12:77:add'));s.state.owner='13';s.run('pulse');
 s.state.release();await turn();assert.equal(s.seen.length,1);
 assert.equal(s.run('pulse').hearts38,null);
 const u=panel();u.reply({ids:[77]});u.drawer.click();
 u.reply({track:'77',op:'del',ok:false,why:'verifyLimit',pid:'88'});
 u.drawer.click();assert.equal(u.sent.at(-1),'likes38:12');u.reply({ids:[]});
 assert.equal(u.sent.filter(x=>x.startsWith('like38:')).length,1);
 u.assertState('false');
 console.log('PASS web client add/remove, 400 by phase, stale status, one submission, changed owner and read-only reconciliation')
}
(async()=>{
 await checkWebHearts();
 const u=panel(),s=service(),initial=s.run('sync');
 assert.equal(initial.ready,true);assert.equal(initial.uid,'12');assert.equal(initial.hearts38,null);
 assert.deepEqual(u.sent,['likes38:12']);u.assertState('mixed');
 u.footer.click();u.row.click();u.drawer.click();
 assert.equal(u.sent.length,1);assert.match(u.notices.at(-1),/确认/);
 u.reply(await s.command(u.sent[0],true));
 assert.deepEqual(u.sent,['likes38:12','like38:12:77:add']);
 u.footer.click();assert.equal(u.sent.length,2);
 s.state.stale=true;s.state.creator=true;
 u.reply(await s.command(u.sent[1]));u.assertState('true');
 assert.equal(s.state.posted,1);assert.equal(u.cache.size,0);assert.deepEqual(u.pages,['list:88']);
 assert.ok(s.state.requests.some(x=>x.startsWith('/api/v6/playlist/detail')));
 s.state.stale=false;
 u.drawer.click();assert.equal(u.sent[2],'like38:12:77:del');
 s.state.reject400=true;
 u.reply(await s.command(u.sent[2]));u.assertState('true');assert.equal(s.state.posted,2);
 assert.match(u.notices.at(-1),/未接受.*400.*稍后重试/);
 assert.ok(s.state.requests.at(-1).includes('/api/v6/playlist/detail?'));
 s.state.reject400=false;u.drawer.click();assert.equal(u.sent[3],u.sent[2]);
 u.reply(await s.command(u.sent[3]));u.assertState('false');assert.equal(s.state.posted,3);
 const applied=service();applied.state.applied400=true;
 assert.equal((await applied.command('like38:12:77:add')).ok,true,'ambiguous POST confirmed by read only');
 assert.equal(applied.state.posted,1);
 u.row.click();u.reply({owner:'99',track:'77',op:'add',ids:['77']});
 assert.equal(u.footer.disabled,true,'different user cannot satisfy pending operation');
 u.reply({track:'77',op:'add',ids:[]});u.assertState('false');
 assert.match(u.notices.at(-1),/尚未确认/);
 const liked=panel();liked.row.click();liked.reply({ids:[77]});liked.assertState('true');
 assert.equal(liked.sent.length,1,'unknown membership cannot accidentally delete an existing like');
 const background=panel();background.row.click();background.reply({background10:true});
 assert.equal(background.sent.length,1,'no delayed writes after leaving the cloud tab');
 const desktop=panel();desktop.scope.window.client7.active=true;desktop.footer.click();
 desktop.reply({});desktop.footer.click();assert.equal(desktop.sent.length,1);
 const retry=panel();retry.reply({ok:false,why:'network'});retry.footer.click();
 assert.equal(retry.sent[1],'likes38:12');retry.reply({});assert.equal(retry.sent[2],'like38:12:77:add');
 retry.run('timer38.fn()');assert.match(retry.notices.at(-1),/超时/);
 retry.reply({track:'77',op:'add',ids:[77]});retry.assertState('false');
 for(const [mode,why,posts] of [['deny','rejected',1],['ignore','unconfirmed',1],['noFav','list',0]]){
  const x=service();x.state[mode]=true;
  const r=await x.command('like38:12:77:add');assert.equal(r?.ok,false,mode);
  assert.equal(r.why,why,mode);assert.equal(x.state.posted,posts,mode)
 }
 const changed=service();changed.state.change=true;
 assert.equal(changed.run('like38:12:77:add'),true);await turn();
 assert.equal(changed.run('pulse').hearts38,null);assert.equal(changed.state.posted,0);
 const t=service();t.state.missing=true;t.state.ids.add(77);
 assert.equal((await t.command('likes38:12')).ids[0],'77');
 t.state.partial=true;assert.equal((await t.command('likes38:12')).why,'incomplete');
 const limited=service();limited.state.limit=true;
 assert.equal((await limited.command('likes38:12')).why,'limit');assert.equal(limited.state.requests.length,1);
 const switched=service();switched.state.block=true;
 assert.equal(switched.run('likes38:12'),true);assert.equal(switched.run('like38:12:77:add'),false);
 switched.state.owner='13';switched.run('pulse');await turn();assert.equal(switched.run('pulse').hearts38,null);
 assert.equal(switched.run('like38:12:77:add'),false);assert.equal(switched.state.posted,0);
 console.log('PASS cloud hearts: initial click, single writes, identity, hidden delivery, readback, incomplete list and recovery')
})().catch(e=>{console.error(e);process.exitCode=1});
