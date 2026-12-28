# Run after wishes.py. Reuse its row actions, source captions and platform logic.
# With thousands of tracks, starting a fresh key iterator for each eviction
# repeatedly walks the deleted prefix. Keep one iterator for the whole batch.
ui=sub(ui,"while(catalog.size>3000)catalog.delete(catalog.keys().next().value)", """if(catalog.size>3000){
   const oldest=catalog.keys();
   while(catalog.size>3000)catalog.delete(oldest.next().value)
  }""")
ui=sub(ui,'#items38{overflow:auto;min-height:0}', '#items38{overflow:auto;min-height:0;flex:1;overflow-anchor:none}')
ui=sub(ui,"refresh38();$('items38').scrollTop=Math.max(0,(index-2)*62);planFees24()",
          'refresh38(Math.max(0,(index-2)*62))')
begin=ui.index('function drawRows38(list){')
end=ui.index('function refresh38(){',begin)
ui=ui[:begin]+read(dev/'responsive.js')+'\n'+ui[end:]
ui=sub(ui,'function refresh38(){','function refresh38(anchor){')
ui=sub(ui,'drawRows38(list);planFees24()','drawRows38(list,anchor);planFees24()')
ui=sub(ui,"b.classList.toggle('queued38',!!rank);","""const state=rank||(current?-1:0);
   if(b.rank38===state)continue;
   b.rank38=state;
   b.classList.toggle('queued38',!!rank);""")
ui=sub(ui,"$('items38').onscroll=()=>{","""window.addEventListener('resize',()=>{
 if(!$('drawer38').hidden)refresh38()
});
$('items38').onscroll=()=>{""")
ui=sub(ui,'if(row<first+2||row>first+12)','if(first>0&&row<first+2||row>first+12)')

# Every paint22 can mean a full JPEG capture and an upload by the game.
# Keep input at display cadence. Sample decorative transitions separately and
# send a trailing frame after input, once the compositor has had time to paint.
ui=sub(ui,'function redraw22(){dirty36=true}',"""let nextMotion10=0,trailing10=0;
function redraw22(){dirty36=true}""")
ui=sub(ui,"if(e.type==='pointerover'||e.type==='pointerout'||e.type==='transitionrun'||e.type==='animationstart'){",
          "if(e.type==='transitionrun'||e.type==='animationstart'){")
ui=sub(ui,"'keyup','transitionrun','animationstart'", "'keyup','transitionrun','transitionend','animationstart','animationend'")
ui=sub(ui,"if(dirty36||now<motion36){dirty36=false;raw('paint22')}", """if(dirty36)trailing10=now+34;
 const tail=trailing10&&now>=trailing10;
 if(dirty36||tail||now<motion36&&now>=nextMotion10){
  if(tail)trailing10=0;
  dirty36=false;nextMotion10=now+32;raw('paint22')
 }""")
