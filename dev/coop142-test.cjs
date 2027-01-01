// Offline only. Execute the real room wrapper, queue operations and seek path
// against four independent media clocks. No WebView, network, audio or sleeps.
const fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const assert=require('node:assert/strict');
const dir=process.argv[2]||path.join(__dirname,'bin'),baseline=process.argv[3];
function part(s,start,end){
 const a=s.indexOf(start),b=s.indexOf(end,a+start.length);
 assert(a>=0&&b>a,start);return s.slice(a,b)
}
function load(folder){
 const asset=name=>fs.readFileSync(path.join(folder==='-'?baseline:folder,name),'utf8').replaceAll('\r\n','\n');
 const coop=folder==='-'?fs.readFileSync(0,'utf8').replaceAll('\r\n','\n'):asset('res_coop');
 const ui=asset('res_ui');
 return new vm.Script([
  part(ui,'function source10(t){','const label10='),
  part(ui,'const idOK=t=>','function clearEvents('),
  part(ui,'function ordered38(i){','function play38(i){'),
  part(ui,'function jump(v,done){','let cancelDrag35='),
  part(ui,'function mix32(items){','let pagePrefix8='),
  part(coop,'function coopTogether(env){'," raw('coop:ready')")+'})();'
 ].join('\n'))
}
const current=load(dir),previous=baseline&&load(baseline);
const row=n=>[String(n),'曲目 '+n,'成员','3:00',false,'','open'];
const heavy=n=>[String(n),'很'.repeat(80),'长'.repeat(60),'3:00',false,'https://example.invalid/'+'x'.repeat(164),'open'];
const noop=()=>{},node={insertAdjacentHTML:noop,classList:{toggle:noop},hidden:true};
function room(scripts=[current,current,current,current],leader=3,tracks=60,make=row){
 let now=100,bytes=0;
 const wire=[],peers=[];
 const player=(script,i)=>{
  const id=String(i+1);
  let clock=0;
  const engine={paused:false,ended:false,error:null,duration:180,readyState:4,seeking:false,playbackRate:1,
   play(){this.paused=false;return Promise.resolve()},pause(){this.paused=true},
   get currentTime(){return clock},set currentTime(t){p.seeks.push(t);clock=t}};
  const p={id,engine,TextEncoder,performance:{now:()=>now},document:{querySelector:()=>node,querySelectorAll:()=>[],addEventListener:noop},
   available10:new Set(['ne','bi']),qqRows10:new WeakSet(),library10:()=>'ne',QQ:false,$:()=>node,
   watch13:{hold:false},hold13(on){p.watch13.hold=on},clock11:noop,put:noop,stamp:noop,smooth37:0,redraw22:noop,notice:noop,mark:noop,prepareNext:noop,discardNext:noop,
   update:noop,choose:noop,completed:noop,modeButtons:noop,resetAccount:noop,extend32:noop,webSeen:false,webTrack:false,
   order:'order',queue:[],index:-1,queueRoute:'own',random32:null,priority38:[],local:false,stream:0,seeks:[],resets:0,plays:0,
   resetClock13(){p.resets++},
   audioCommand(cmd){if(cmd==='next')p.playAt(p.advance32(1));return true},
   playAt(n){p.local=true;p.index=n;p.stream++;p.watch13={hold:false};clock=0;engine.paused=engine.ended=false;engine.error=null;engine.readyState=4},
   raw(s){
    if(s==='play')p.plays++;
    const parts=/^coop:send:(\d):(\d+):(.*)$/s.exec(s);if(!parts)return;
    const [,reliable,to,txt]=parts;
    bytes=Math.max(bytes,Buffer.byteLength(txt));assert(bytes<=8192,'HL_Send limit');
    wire.push({id,to,txt,reliable})
   },
   receive(rx=[],tick=false){p.update({coop:{state:2,tick,self:id,peers:peers.filter(x=>x.id!==id).map(x=>[x.id,x.id]),rx}})},
   step(){if(p.local&&!engine.paused&&!engine.error&&!engine.ended&&engine.readyState>=3)clock+=.2*engine.playbackRate;p.receive([],true)}
  };
  p.window=p;
  script.runInNewContext(p);
  peers.push(p);
  return p
 };
 const flush=()=>{
  let count=0;
  while(wire.length){
   assert(++count<256,'unexpected feedback');
   const {id,to,txt}=wire.shift();
   for(const p of peers)if(p.id!==id&&(to==='0'||p.id===to))p.receive([[id,txt]])
  }
 };
 const step=n=>{for(let i=0;i<n;i++){now+=200;for(const p of peers)p.step();flush()}};
 const join=p=>{p.receive();p.coopTest.setMode(1)};
 scripts.forEach(player);peers.forEach(join);flush();
 const owner=peers[leader],guests=peers.filter(p=>p!==owner);
 owner.queue=Array.from({length:tracks},(_,i)=>make(i+1));
 owner.playAt(3);flush();step(10);
 return {owner,peers,guests,flush,step,join,maxBytes:()=>bytes}
}
function compare(version){
 const {owner,guests:[a,b,c],peers,flush,step}=room(Array(4).fill(version));
 const baseline=a.seeks.length;
 b.engine.readyState=1;step(8);b.engine.readyState=4;step(7);
 const ordinary=a.seeks.length-baseline;
 for(let i=0;i<3;i++){owner.engine.readyState=1;step(12);owner.engine.readyState=4;step(17)}
 const rebuffers=a.seeks.length-baseline-ordinary;
 c.enqueue38(row(77),false);flush();
 const visible=peers.filter(p=>p.queue.some(x=>x[0]==='77')).length;
 b.audioCommand('play');flush();
 return {ordinary,rebuffers,visible,retained:owner.queue.length}
}
if(previous)console.log('baseline',compare(previous));
const result=compare(current);console.log('current',result);
assert.deepEqual(result,{ordinary:0,rebuffers:0,visible:4,retained:61});
for(const leader of [0,3]){
 const {owner,guests:[a,b,c],peers,flush,step}=room(undefined,leader);
 // Same revision: a guest pauses while another adds and the owner appends.
 a.audioCommand('play');b.enqueue38(row(71),false);owner.enqueue38(row(72),false);flush();
 assert(peers.every(p=>p.engine.paused&&!p.coopTest.together.state.pl));
 assert(peers.every(p=>p.queue.some(t=>t[0]==='71')&&p.queue.some(t=>t[0]==='72')));
 assert(a.coopLater142(a.queue.at(-1)));
 assert.equal(owner.index,3);assert.equal(owner.queue.length,62);assert.equal(owner.queueRoute,'own');
 owner.audioCommand('play');c.enqueue38(row(73),true);flush();step(2);
 assert(peers.every(p=>!p.engine.paused&&p.stream===1));
 assert.equal(owner.queue[owner.priority38[0]][0],'73');assert.equal(b.queue[1][0],'73');
 const n=c.seeks.length;c.engine.duration=NaN;
 a.jump(500,true);flush();assert.equal(c.seeks.length,n);
 c.engine.duration=180;step(2);assert.equal(c.seeks.length,n+1);
 assert(peers.every(p=>Math.abs(p.engine.currentTime-90.4)<.25));
 b.audioCommand('next');flush();assert(peers.every(p=>p.queue[p.index][0]==='73'));
 owner.remove38(owner.queue.findIndex(x=>x[0]==='71'));flush();
 assert(peers.every(p=>p.queue.every(t=>t[0]!=='71')));
 owner.trim38();flush();assert(peers.every(p=>p.queue.length===1))
}
{
 const {owner,guests:[a,b,c],step,join,flush}=room();
 a.coopTest.setMode(0);flush();step(50);join(a);flush();
 a.engine.readyState=1;step(6);assert.equal(a.seeks.length,0);
 a.engine.readyState=4;step(12);assert.equal(a.seeks.length,1);
 assert(Math.abs(a.engine.currentTime-owner.engine.currentTime)<.3);
 // An ended or unavailable track must not be restarted by queue traffic.
 b.local=false;c.engine.ended=true;c.completed();const starts=[b.stream,c.stream];
 a.enqueue38(row(90),false);flush();step(15);
 assert.deepEqual([b.stream,c.stream],starts);
 b.audioCommand('play');flush();step(8);
 assert.equal(b.stream,starts[0]+1);assert.equal(b.coopTest.together.state.o,owner.id);
 assert.equal(c.stream,starts[1]);
 owner.coopTest.setMode(0);flush();step(37);
 assert([a,b,c].every(p=>p.coopTest.together.state.o===a.id))
}
{
 const {owner,guests:[a],flush,step}=room();
 a.local=false;a.webTrack=true;a.webSeen=false;
 owner.audioCommand('play');flush();step(5);assert.equal(a.plays,0);
 a.webSeen=true;a.webRunning36=true;a.webTime=2;a.webStamp36=3000;a.webLen=180;
 step(10);assert.equal(a.plays,1);
 a.update({pulse:true,seq:a.stream,live:true,playing:true}); // stale after pause
 owner.audioCommand('play');flush();step(10);assert.equal(a.plays,2)
}
{
 const {owner,guests,flush,maxBytes}=room(undefined,3,80,heavy);
 for(let i=0;i<16;i++){guests[i%3].enqueue38(heavy(500+i),false);flush()}
 for(const p of guests){
  assert.equal(p.queue.length,33);
  for(let i=0;i<16;i++)assert.equal(p.queue[i+17][0],String(500+i))
 }
 assert.equal(owner.queue.length,96);assert.equal(owner.queue.at(-1)[1].length,80);
 console.log('maximum synthetic state size',maxBytes(),'bytes')
}
if(previous){
 const {owner,guests:[legacy],flush}=room([previous,current,current,current]);
 legacy.enqueue38(row(88),false);flush();assert.equal(legacy.queue.at(-1)[0],'88');
 legacy.audioCommand('play');flush();assert.equal(owner.queue.length,61);assert(owner.engine.paused)
}
console.log('PASS four peers, pause/add races, retry, late join, deferred seek, web pause, priority, large rows, handover')
