  // Use the same first video page as ordinary search. Keep parts and clips
  // visible for manual review. The resolver handles automatic eligibility.
  const page=await again(async()=>get('/x/web-interface/wbi/search/type',await signed({search_type:'video',keyword:word,page:1})));
  const rows=unique((page?.result||[]).filter(v=>v.type==='video').map(v=>row(v.bvid,v.title,v.author,v.duration,false,v.pic,1))).slice(0,20);
  await counts(rows);
  rows.forEach((t,i)=>t[8]={rank:i+1});
  return {rows}
