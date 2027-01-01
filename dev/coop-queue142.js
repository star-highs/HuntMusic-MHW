 // Keep the normal lookahead and include recent manual requests beyond it.
 // Only the bounded preview is shared. The owner's full queue stays local.
 const recent142=new Set(),later142=new WeakSet(),encoder142=new TextEncoder();
 window.coopLater142=t=>together.on&&!together.leading()&&later142.has(t);
 function remember142(t){
  if(!inRoom()||!together.leading()||!idOK(t))return;
  const row=queue.find(x=>x[0]===t[0]&&idOK(x));
  if(!row||row===queue[index])return;
  recent142.delete(row);recent142.add(row);
  if(recent142.size>16)recent142.delete(recent142.values().next().value)
 }
 function pack142(rows){
  // HL_Send allows 8192 UTF-8 bytes including the current track and envelope.
  // First shed thumbnails, then shorten only the preview's display strings.
  const fits=()=>encoder142.encode(JSON.stringify(rows)).length<=6000;
  if(fits())return rows;
  for(const t of rows)t[5]='';
  if(fits())return rows;
  for(const n of [32,16,8]){
   for(const t of rows){
    t[1]=[...t[1]].slice(0,n).join('');
    t[2]=[...t[2]].slice(0,n/2).join('')
   }
   if(fits())return rows
  }
  while(rows.length&&!fits())rows.pop();
  return rows
 }
 function upcoming(){
  const out=(window.biliAhead?.()||[]).slice(0,16).map(clip),first=new Set(priority38);
  // Scan the play order only on a real queue change. Do not shuffle, redraw
  // an episode or advance the underlying plan while building a preview.
  const visit=i=>{
   const row=queue[i];
   if(i!==index&&(out.length<16||recent142.has(row))&&idOK(row))out.push(clip(row))
  };
  for(const i of first)visit(i);
  if(order==='shuffle'&&random32){
   for(const bag of [random32.ahead,random32.left]){
    for(let j=bag.length-1;j>=0;j--){
     if(out.length>=16&&!recent142.size)break;
     if(!first.has(bag[j]))visit(bag[j])
    }
   }
  }else{
   for(let n=1;n<queue.length;n++){
    if(out.length>=16&&!recent142.size)break;
    const i=(index+n)%queue.length;
    if(!first.has(i))visit(i)
   }
  }
  return pack142(out)
 }
