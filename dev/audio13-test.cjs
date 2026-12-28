// Run the generated QQ hook and command script with synthetic media nodes.
// No web requests, browser profile, audio playback or system-volume changes.
const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const read=name=>fs.readFileSync(__dirname+'/bin/res_'+name,'utf8');
const media=read('qqmedia').replace('INIT_VOLUME','60').replace('INIT_PARK34','false');
let time=100,song='trackA';
function context(parent,origin='https://y.qq.com'){
 class Media extends EventTarget {
  constructor(tag){super();this.tagName=tag;this.paused=true;this.volume=.45;this.duration=120;this.currentTime=0;this.readyState=4;this.isConnected=true}
  play(){this.paused=false;this.dispatchEvent(new Event('playing'));return Promise.resolve()}
  pause(){this.paused=true}
 }
 class Node {
  constructor(ctx){this.context=ctx;this.links=new Set()}
  connect(dest){this.links.add(dest);return dest}
  disconnect(dest){if(dest)assert.ok(this.links.delete(dest));else this.links.clear()}
 }
 class AudioContext {
  constructor(){this.destination=new Node(this);this.state='running';this.gains=[]}
  createGain(){const gain=new Node(this);gain.gain={value:1};this.gains.push(gain);return gain}
 }
 const win=new EventTarget(),doc=new EventTarget();
 doc.querySelector=sel=>sel.startsWith('.player_music__info')?{pathname:'/songDetail/'+song}:null;
 doc.querySelectorAll=()=>[];
 Object.assign(win,{top:parent||win,document:doc,location:{origin},HTMLMediaElement:Media,AudioNode:Node,AudioContext});
 const sandbox={...win,window:win,performance:{now:()=>time}};
 vm.runInNewContext(media,sandbox);
 win.__hmAction20=vm.runInNewContext(read('qqplay'),sandbox);
 return win;
}
const win=context(),out=win.__huntOutput,cmd=win.__hmAction20;
const audio=new win.HTMLMediaElement('AUDIO'),video=new win.HTMLMediaElement('VIDEO');
audio.play();video.play();
assert.equal(audio.volume,.6);
assert.equal(video.volume,.45);
assert.equal(cmd('go34:trackA:0.34:8:1'),true);
assert.equal(audio.volume,.0034000000000000002);
assert.equal(video.volume,audio.volume);
video.volume=.95;video.dispatchEvent(new Event('volumechange'));
assert.equal(video.volume,audio.volume);
assert.equal(cmd('play'),true);assert.ok(audio.paused);
cmd('play');assert.ok(!audio.paused);
const ctx=new win.AudioContext(),src=new win.AudioNode(ctx),filter=new win.AudioNode(ctx);
src.mediaElement=audio;
assert.equal(src.connect(filter),filter);
assert.equal(audio.volume,1);
assert.equal(filter.connect(ctx.destination),ctx.destination);
const gain=ctx.gains[0];
assert.equal(gain.gain.value,out.vol);
assert.deepEqual([...filter.links],[gain]);
assert.deepEqual([...gain.links],[ctx.destination]);
filter.disconnect(ctx.destination);assert.equal(filter.links.size,0);
filter.connect(ctx.destination);
assert.equal(ctx.gains.length,1);
const child=context(win),inner=new child.HTMLMediaElement('AUDIO');
inner.play();assert.equal(inner.volume,out.vol);
const third=context(win,'https://example.invalid'),separate=new third.HTMLMediaElement('AUDIO');
separate.play();assert.equal(separate.volume,.45);
cmd('vol:0:1');
assert.equal(gain.gain.value,0);assert.equal(inner.volume,0);assert.equal(video.volume,0);
cmd('vol:0.68:1');
assert.ok(Math.abs(gain.gain.value-.0068)<1e-9);
assert.equal(video.volume,out.vol);
child.dispatchEvent(new Event('pagehide'));
song='trackB';cmd('go34:trackB:0.51:9:1');
assert.ok(Math.abs(inner.volume-.0068)<1e-9);
assert.ok(Math.abs(gain.gain.value-.0051)<1e-9);
cmd('pulse:8:trackA:0.34:1');
cmd('pulse:8:trackB:0.34:1');
assert.ok(Math.abs(gain.gain.value-.0051)<1e-9);
gain.gain.value=1;
cmd('pulse:9:trackB:0.51:1');
assert.ok(Math.abs(gain.gain.value-.0051)<1e-9);
gain.gain.value=1;time+=900;cmd('pulse:9:trackB:0.51:1');
assert.ok(Math.abs(gain.gain.value-.0051)<1e-9);
cmd('vol:30:0');
assert.equal(gain.gain.value,1);assert.equal(video.volume,.45);assert.equal(audio.volume,.3);
cmd('pulse:9:trackB:0.34:1');
assert.equal(audio.volume,1);assert.equal(gain.gain.value,out.vol);
assert.equal(cmd('vol:NaN:1'),false);
assert.equal(cmd('replay34:trackB:0.68:10:1'),true);
assert.equal(out.seq,10);assert.ok(Math.abs(gain.gain.value-.0068)<1e-9);
console.log('PASS QQ play, pause, replay, video restoration, same-origin frames, one destination, stale pulse and periodic resync');
const ui=read('ui'),coop=read('coop'),level=47;
const engine=vm.runInNewContext('('+ui.match(/function adjust\(a\)\{[^}]*\}/)[0]+')',{window:{cast22:true},level});
const local={};engine(local);
const echo=vm.runInNewContext(coop.match(/const echoLevel13=([^;]+);/)[1],{window:{cast22:true},level});
assert.equal(echo(),local.volume);
assert.equal(local.volume,(level/100)**2*.0068);
console.log('PASS local player and co-op relay curves');
