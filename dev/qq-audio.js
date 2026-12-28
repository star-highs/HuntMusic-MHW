// Adapted from the QQ media hook in 弦月听风 MHW v1.3.11.
// One final gain per real-time context. Never leave a parallel connection
// to the hardware destination and never attenuate a media source twice.
const routes13=new Set(),installed13=new WeakSet(),sources13=new WeakSet();
output.cast13=false;
output.inGraph13=el=>sources13.has(el);
output.level13=(cast,vol)=>{
 output.cast13=cast;
 output.vol=vol;
 for(const sync of routes13)sync();
};
output.install13=win=>{
 const proto=win.AudioNode?.prototype;
 if(!proto||installed13.has(proto))return;
 installed13.add(proto);
 const connect=proto.connect,disconnect=proto.disconnect;
 const outputs=new WeakMap(),controls=new Set(),media=new Set(),saved=new WeakMap();
 const target=()=>output.cast13?output.vol:1;
 function adjust(el){
  if(!output.cast13)return;
  if(!saved.has(el))saved.set(el,el.volume);
  const level=sources13.has(el)?1:output.vol;
  if(Math.abs(el.volume-level)>1e-9)el.volume=level;
 }
 function restore(el){
  if(saved.has(el)){
   const level=saved.get(el);saved.delete(el);
   if(el.volume!==level)el.volume=level;
  }
 }
 function sync(){
  for(const gain of controls){
   if(gain.context.state==='closed'){controls.delete(gain);continue}
   if(Math.abs(gain.gain.value-target())>1e-8)gain.gain.value=target();
  }
  for(const el of media){
   if(el.ended||el.paused&&!el.isConnected){
    restore(el);media.delete(el);
   }else if(output.cast13)adjust(el);
   else restore(el);
  }
 }
 routes13.add(sync);
 if(win!==window)win.addEventListener('pagehide',()=>{
  routes13.delete(sync);media.clear();controls.clear();
 },{once:true});
 const known=new WeakSet();
 function monitor(el){
  if(el.tagName!=='AUDIO'&&el.tagName!=='VIDEO')return;
  if(win===window&&el.tagName==='AUDIO')return;
  if(!known.has(el)){
   known.add(el);
   el.addEventListener('ended',()=>{media.delete(el);restore(el)});
   el.addEventListener('volumechange',()=>{if(media.has(el))adjust(el)});
  }
  media.add(el);adjust(el);
 }
 win.document.addEventListener('play',e=>monitor(e.target),true);
 const basePlay=win.HTMLMediaElement.prototype.play;
 win.HTMLMediaElement.prototype.play=function(...args){monitor(this);return basePlay.apply(this,args)};
 proto.connect=function(dest,...args){
  const ctx=this.context,el=this.mediaElement;
  if(el instanceof win.HTMLMediaElement){
   sources13.add(el);
   if(output.cast13){
    if(win===window&&el.tagName==='AUDIO')output.adjust(el);
    else monitor(el);
   }
  }
  if(!ctx||dest!==ctx.destination||!(ctx instanceof win.AudioContext))return connect.call(this,dest,...args);
  let gain=outputs.get(dest);
  if(!gain){
   gain=ctx.createGain();gain.gain.value=target();
   connect.call(gain,dest);
   outputs.set(dest,gain);controls.add(gain);
  }
  connect.call(this,gain,...args);
  return dest;
 };
 proto.disconnect=function(...args){
  if(args.length&&outputs.has(args[0]))args[0]=outputs.get(args[0]);
  return disconnect.apply(this,args);
 };
};
output.install13(window);
