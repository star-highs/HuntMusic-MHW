// Purely local: exercise the generated selection branch and the two real
// account scripts with fake DOM buttons, events and a synthetic clock.
const fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const assert=require('node:assert/strict');
const dir=process.argv[2]||path.join(__dirname,'bin');
const read=name=>fs.readFileSync(path.join(dir,name),'utf8').replaceAll('\r\n','\n');
const ui=read('res_ui'),bridge=read('res_bridge'),media=read('res_media10').replaceAll('INIT_VOLUME','50');
function between(start,end){
 const a=ui.indexOf(start),b=ui.indexOf(end,a+start.length);
 assert(a>=0&&b>a,start);return ui.slice(a,b)
}
const selection=new vm.Script([
 between('function canStream143(){','function playSource143('),
 between('function clearEvents(a){','// Only mutate the shuffle'),
 between('const previous=engine,prior=previous.dataset.id;', 'if(a.currentTime>0)'),
 '({reused:engine===cached,fresh:!picked&&!knownFailed})'
].join('\n'));
class Audio{
 constructor(){this.dataset={};this.readyState=0;this.seeking=false;this.error=null;this.networkState=2}
 pause(){this.paused=true}
 removeAttribute(){this.cleared=true}
 load(){this.released=true}
}
for(const [src,state,reuse] of [
 ['ne',{readyState:0},false],['ne',{readyState:2},false],
 ['ne',{readyState:3,seeking:true},false],['ne',{readyState:4,networkState:3},false],
 ['ne',{readyState:4,error:{code:2}},false],['ne',{readyState:3},true],
 ['bi',{readyState:0},true]
]){
 const id=src==='ne'?'77':'BV1000000001';
 const cached=Object.assign(new Audio(),state,{dataset:{id,standard:'1',load142:'12345'}});
 const warm=new Map([[id,cached]]);
 const env={Audio,warm,cached,src,t:[id],engine:new Audio(),cleanup(){}};
 const result=selection.runInNewContext(env);
 assert.equal(result.reused,reuse);assert.equal(result.fresh,!reuse);
 assert.equal(warm.size,0);
 if(!reuse){
  assert(cached.released&&cached.cleared&&cached.paused);
  assert.equal(env.engine.dataset.standard,undefined);
  assert.equal(env.engine.dataset.load142,undefined)
 }
}

function page(){
 const state={button:null,clicks:0,shown:'77',frameURL:'https://music.163.com/song?id=77',player:true};
 class Element{
  constructor(){
   this.tagName='AUDIO';this.events={};this.paused=true;
   this.currentTime=0;this.readyState=4;this.duration=150;this.volume=1
  }
  addEventListener(name,fn){this.events[name]=fn}
  play(){this.paused=false;return Promise.resolve()}
  pause(){this.paused=true}
 }
 const frame={get URL(){return state.frameURL},querySelector:s=>s.includes('data-res-id')?state.button:null};
 const player={querySelector:s=>s==='.words .name'&&state.shown?{href:'https://music.163.com/song?id='+state.shown}:null};
 const doc={
  querySelector(s){
   if(s==='#g_iframe')return {contentDocument:frame};
   if(s==='#g_player'&&state.player)return player;
   if(s==='.m-tophead [data-action=login]'&&state.login)return {};
   return null
  },
  querySelectorAll:()=>[],addEventListener(){}
 };
 const context={HTMLMediaElement:Element,document:doc,location:{origin:'https://music.163.com',hash:''}};
 context.window=context.top=context;vm.createContext(context);
 vm.runInContext(media,context);
 const run=vm.runInContext(bridge,context);
 const button=(flags={})=>{state.button={closest:()=>null,click(){state.clicks++},...flags}};
 assert.equal(run('prepare:1:50:order'),true);
 return {run,state,button,context,a:new Element(),confirm:()=>run('confirm143:77:1')}
}

for(const flags of [{disabled:true},{closest:()=>({})},{className:'u-btn-openvip'}]){
 const {state,button,run}=page();
 button(flags);assert.equal(run('song:77:1'),'blocked');
 assert.equal(run('song:77'),false);
 state.button=null;assert.equal(run('song:77:1'),'wait');
 button(flags);assert.equal(run('checksong:77:1'),'blocked');
 assert.equal(run('checksong:77'),false);assert.equal(state.clicks,0)
}
{
 const {state,button,run,a,confirm,context}=page();
 state.player=false;assert.equal(run('song:77:1'),'loading');
 state.player=true;assert.equal(run('song:77:1'),'wait');
 button();state.frameURL+='1';assert.equal(run('checksong:77:1'),'wait');
 state.frameURL='https://music.163.com/song?id=77&from=play';
 assert.equal(run('checksong:77:1'),true);assert.equal(state.clicks,1);
 assert.equal(confirm(),'wait','a click is not a playing event');
 a.play();assert.equal(confirm(),'wait');a.events.playing();
 state.shown='123';assert.equal(confirm(),'wait','old media');
 state.shown='77';a.currentTime=.12;
 const packet={ok:true};context.__hmHearts38.packet=packet;
 assert.equal(confirm(),'wait');assert.equal(confirm(),'wait','frozen clock');
 a.currentTime=.33;assert.equal(confirm(),true);
 assert.equal(run('pulse').hearts38,packet,'startup check must not consume other packets');
 assert.equal(state.clicks,1);
 assert.equal(run('prepare:2:50:order'),true);
 assert.equal(confirm(),'stale');assert.equal(run('checksong:77:1'),'stale');
 assert.equal(state.clicks,1)
}
for(const end of [true,false]){
 const {state,button,run,a,confirm}=page();
 button();assert.equal(run('song:77:1'),true);
 a.play();a.events.playing();if(end)a.events.ended();else a.pause();
 assert.equal(confirm(),true);assert.equal(state.clicks,1);
 assert.equal(run('pulse').finished,end)
}
{
 const {state,button,run,confirm}=page();button();state.login=true;
 assert.equal(run('song:77:1'),'login');assert.equal(confirm(),'login');assert.equal(state.clicks,0);
 run('pauseweb');assert.equal(confirm(),'stale')
}
console.log('PASS cloud warm selection, offline play controls, disabled/login, clock, switch, pause, finish and independent notifications')
