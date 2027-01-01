// Use the generated UI with a memory-only media element and virtual clock.
// No browser, service, player profile or network traffic.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const ui=fs.readFileSync(process.argv.includes('--stdin')?0:__dirname+'/bin/res_ui','utf8');
function part(start,end){
 const a=ui.indexOf(start),b=ui.indexOf(end,a+start.length);
 assert.ok(a>=0&&b>a,start);return ui.slice(a,b)
}
const code=[
 part('const library10=','const label10='),
 part('function clock11(','let index=-1,queue=[]'),
 part('function jump(','let cancelDrag35='),
 part('let local=false,order=', 'function setLevel('),
 part('let watch13=null,round13=null;', 'function choose(n)'),
 part('function audioCommand(x)', 'function send(x)'),
 part('function update(s){',' if(s.mediaKey){')+'}',
].join('\n');
function fixture(){
 let now=0;
 const performance={now:()=>now},window={client7:{active:false,suspended:false}};
 const measure141=false,panel141=0,QQ=false,BILI=false,lyricStyle=0,smooth37=0;
 const messages=[],notices=[],covers38=new Map(),noop=()=>{},timers=new Set();
 const raw=m=>messages.push(m),notice=m=>notices.push(m),stamp=String;
 const $=()=>({replaceChildren:noop}),paint=noop,pic=noop,put=noop,mark=noop,cancelDrag35=noop,redraw22=noop;
 const setTimeout=fn=>(timers.add(fn),fn),clearTimeout=fn=>timers.delete(fn);
 const liveTest={recover:f=>f()};
 const flush=()=>{for(const f of [...timers])if(timers.delete(f))f()};
 class Audio{
  constructor(){this.dataset={};this.paused=true;this.duration=200;this.currentTime=0;this.readyState=0}
  set src(v){this.url=v;this.currentTime=0;this.readyState=0;this.error=null}
  get src(){return this.url}
  play(){this.paused=false;return Promise.resolve()}
  pause(){this.paused=true}
  load(){}
  removeAttribute(){this.url=''}
 }
 let index=-1,queue=['100','101','102'].map(n=>[n,'测试 '+n,'测试','3:20',false,'','open']);
 let priority38=[],dragging='',engine=new Audio(),level=50,seekLater=null,webLen=0,lastSeek=0,tried=0;
 let webRunning36=false,webStamp36=0,phase23='',lyWebMismatch=false,lastCover='';
 const advance=ms=>{now+=ms;tick13(now)};
 const result=kbps142=>update({route142:engine.dataset.id,load142:engine.dataset.load142,kbps142});
 const playing=at=>{engine.readyState=4;engine.currentTime=at;engine.onplaying()};
 const waiting=()=>{engine.readyState=2;engine.onwaiting()};
 const pulse=(at,mediaId='100',seq=stream)=>webUpdate({pulse:true,live:true,playing:true,seq,mediaId,at,len:200});
}
function cases(){
 const baseJump=jump;let broadcast=0;
 jump=(v,done)=>{broadcast++;baseJump(v,done)};
 playAt(0);const old=engine,first=engine.dataset.load142;
 assert.equal(engine.src,'https://audio.huntmusic.invalid/100?hm142='+first);
 flush();assert.equal(warm.size,0,'do not compete with a buffering track');
 playAt(0);assert.notEqual(engine,old);
 update({route142:'100',load142:first,kbps142:0});
 assert.equal(engine.dataset.standard,undefined,'stale preload for same id');
 const activeLoad=engine.dataset.load142;
 result(128);playing(31);assert.match(notices.at(-1),/128 kbps/);
 flush();assert.ok(warm.has('101'),'resume preloading after playing');
 const original=engine.onerror,token=stream;
 waiting();advance(7999);assert.ok(!engine.dataset.standard);
 engine.currentTime=31.2;engine.ontimeupdate();advance(1);
 assert.equal(engine.src,'https://audio.huntmusic.invalid/100?hm142='+engine.dataset.load142+'&standard');
 assert.notEqual(engine.dataset.load142,activeLoad,'retry carries its own request nonce');
 update({route142:'100',load142:activeLoad,kbps142:320});
 assert.equal(engine.dataset.kbps142,undefined,'a late range reply cannot overwrite the fallback');
 result(128);assert.equal(engine.dataset.kbps142,'128','authorized standard quality returned by the account');
 original();assert.equal(local,true,'duplicate failure stays on standard');
 engine.onloadedmetadata();assert.equal(engine.currentTime,31.2);assert.equal(broadcast,0);
 playing(32);waiting();advance(8001);assert.ok(webTrack&&!local);
 assert.equal(stream,token);assert.equal(messages.filter(x=>x.startsWith('bind:')).length,1);
 pulse(0,'101');pulse(1,'101');pulse(0,'100',stream-1);
 assert.equal(webSeen,false,'stale web media cannot consume the pending seek');
 pulse(.01);pulse(.13);pulse(32.1);
 assert.equal(messages.filter(x=>x.startsWith('seek:')).join(','),'seek:160');
 assert.equal(broadcast,0);assert.equal(index,0);assert.equal(webSeen,true);
 advance(16001);assert.equal(index,1,'one transition when the final route stalls');
 pulse(45,'100',token);original();assert.equal(index,1);

 result(0);const bad=engine.onerror;engine.error={code:4};bad();
 assert.ok(webTrack&&!local,'public route already attempted, no duplicate request');
 playAt(2);result(320);playing(27);waiting();audioCommand('play');
 advance(90000);assert.ok(watch13.hold&&local);assert.ok(!engine.dataset.standard);
 audioCommand('play');advance(7999);assert.ok(!engine.dataset.standard);advance(1);
 assert.ok(engine.dataset.standard);jump(500,true);engine.onloadedmetadata();
 assert.equal(engine.currentTime,100,'manual seek overrides pending recovery');
 assert.equal(broadcast,1);
 playing(101);waiting();const cb=engine.onerror;
 playAt(0);cb();assert.ok(local&&!engine.dataset.standard,'new song ignores stale failures');
 playing(1);flush();assert.ok(warm.has('101'));
 warm.get('101').error={code:2};playAt(1);
 assert.match(engine.src,/^https:\/\/audio\.huntmusic\.invalid\/101\?hm142=\d+$/,'retry a failed preload as a fresh choice');
 advance(9499);assert.equal(engine.dataset.standard,undefined);advance(1);
 assert.equal(engine.dataset.standard,'1','unresolved cold route has a deadline');
 advance(8001);assert.ok(webTrack);advance(16001);
 assert.equal(index,2);assert.equal(messages.filter(x=>x.startsWith('bind:')).length,3);
 result(320);playing(24);advance(15999);assert.ok(!engine.dataset.standard);
 advance(1);assert.equal(engine.dataset.standard,'1','ready but frozen clock also falls back');
 engine.onloadedmetadata();assert.equal(engine.currentTime,24);
 warm.delete('100');playAt(0);result(320);advance(4499);
 assert.equal(engine.dataset.standard,undefined);result(320);advance(1);
 assert.equal(engine.dataset.standard,'1','no first audio data, duplicate route did not reset the clock');
 queue.push(['BV1xx411c7mD','测试','测试','3:00',false]);
 playAt(3);assert.ok(engine.src.endsWith('BV1xx411c7mD'));engine.onerror();assert.ok(webTrack);
}
const body=f=>f.toString().slice(f.toString().indexOf('{')+1,-1);
vm.runInNewContext([body(fixture),code,body(cases)].join('\n'),{assert},{timeout:1000});
console.log('PASS cloud route ownership, quality, progress, pause, local recovery, preloading, deadlines and video isolation');

// Run the embedded request with fake deadlines, never a network connection.
// The host polls for 3.6 s. A successful reply must live beyond the 3.5 s abort.
async function checkDeadline(){
 const host=fs.readFileSync(__dirname+'/bin/P.cs','utf8');
 const line=host.split(/\r?\n/).find(s=>s.includes('abort=new AbortController()')).trim();
 const script=JSON.parse(line.slice('string script = '.length,-1)
    .replaceAll('" + tag + "','__test').replaceAll('" + id + "','100'));
 for(const expires of [false,true]){
  const timers=new Map(),window={};let release,signal;
  const fetch=(_,opts)=>{signal=opts.signal;return new Promise(resolve=>{release=resolve})};
  const env={location:{origin:'https://music.163.com'},window,fetch,AbortController,
             setTimeout:(fn,ms)=>timers.set(ms,fn)};
  assert.equal(vm.runInNewContext(script,env,{timeout:500}),true);
  assert.equal(window.__test,'pending');
  if(expires)timers.get(3500)();
  release({ok:true,json:()=>({data:[{id:100}]})});
  await new Promise(resolve=>setImmediate(resolve));
  if(!expires)timers.get(3500)();
  assert.equal(signal.aborted,expires);
  if(expires)assert.equal(window.__test,null);
  else assert.equal(window.__test.id,100);
  timers.get(5000)();assert.equal('__test' in window,false)
 }
 console.log('PASS account response survives final poll and late replies stay expired')
}
if(!process.argv.includes('--stdin'))checkDeadline().catch(e=>{console.error(e);process.exitCode=1});
