// Used by both the request box and the live queue. Keep the original row objects,
// including their account-specific availability, cover, fee and episode fields.
(function(root){
 'use strict';
 const tidy=s=>String(s??'').normalize('NFKC').replace(/\s+/gu,' ').trim();
 const key=s=>tidy(s).toLowerCase().replace(/[^\p{L}\p{M}\p{N}]/gu,'');
 const video=/^BV[A-Za-z0-9]{10}(?:p[1-9]\d{0,3})?$/;
 const original=/\s+(?:原版|原唱|原曲|原录音|原錄音)$/;
 function parse(text){
  let query=tidy(text).replace(/^点歌(?:[\s:,]+|$)/,'');
  const prefix=/^(?:【|\[)?(网易云音乐|网易云|云音乐|B站|哔哩哔哩|bilibili|bili)(?:[】\]][\s:,]*|[\s:,]+|$)/i.exec(query);
  let source='';
  if(prefix){
   source=/^(?:B|哔)/i.test(prefix[1])?'bili':'cloud';
   query=query.slice(prefix[0].length)
  }
  const bv=/(?:^|\/)(?:bv)(1[A-Za-z0-9]{9})(?=$|[?/#\s])/i.exec(query);
  if(bv&&source!=='cloud')return {query:'BV'+bv[1],source:'bili'};
  query=tidy(query.replace(/[《》「」『』|]/g,' ').replace(/\s+[-—/]\s+|(?<=[\p{Script=Han}ぁ-ヿ])[-—](?=[\p{Script=Han}ぁ-ヿ])/gu,' ')
    .replace(/\s+(?:feat|ft)\.?\s+/gi,' ')).replace(original,'');
  return {query,source}
 }

 // A version tag is significant in either direction. Explicit requests for a
 // cover, live performance, etc. must not silently become a studio recording.
 const tags=[
  /翻唱|翻自|歌ってみた|カバー|翻调|翻調|\bcover(?:ed)?\b/gi,
  /伴奏|卡拉OK|无人声|ニコカラ|\b(?:off\s*vocal|karaoke|inst(?:rumental)?)\b/gi,
  /现场|現場|演唱会|演唱會|ライブ|\blive\b/gi,
  /混音|电音版|\b(?:remix|dj)\b/gi,
  /纯音乐|純音樂|钢琴|鋼琴|吉他|小提琴|弹奏|弾いてみた|翻弹|弹唱|鼓谱|琴谱|乐谱|吹奏楽|\b(?:piano|guitar)\b/gi,
  /加速|慢速|降速|升调|降调|\b(?:slowed|sped\s*up|nightcore)\b/gi,
  /合集|合辑|串烧|串燒|连播|歌单|单曲循环|无限循环|小時|小时|\b(?:playlist|medley|mashup)\b/gi,
  /片段|剪辑|混剪|试听|预告|歌切|教学|教程|解析|乐评|解说|分析|学唱|整活|鬼畜|和弦|挑战|升key|大合唱|杂谈|如何|为什么|\b(?:teaser|reaction|shorts)\b/gi,
  /国语|國語|中文|普通话|汉语|\bmandarin\b/gi,
  /粤语|粵語|广东话|\bcantonese\b/gi,
  /英语|英文|\benglish\b/gi,
  /日语|日文|日本語|\bjapanese\b/gi,
  /韩语|韩文|\bkorean\b/gi,
  /填词|填詞|改词|改詞|翻填|替え歌/gi,
  /新録|新录|重录|重錄|重制版|重新录制|再録|\bre-record(?:ing|ed)?\b/gi,
  /短版|短尺|游戏版|\b(?:(?:game|TV)\s*(?:size|ver(?:sion)?)|short(?:\s*ver(?:sion)?)?)\b/gi,
  /AI翻唱|\bAI\b|夢ノ結唱|人力|Synthesizer V/gi,
  /不插电|\b(?:acoustic|unplugged)\b/gi
 ];
 function version(s){
  let bits=0;
  tags.forEach((tag,i)=>{s=s.replace(tag,()=>{bits|=1<<i;return ' '})});
  if(bits)s=s.replace(/(?:^|\s)(?:版|ver(?:sion)?\.?)(?=[\s)】\]]|$)/gi,' ');
  return {bits,text:tidy(s)}
 }
 function splits(s){
  // Test all word breaks against returned titles and artists. Splitting off
  // the last word alone fails for "A Sky Full of Stars Coldplay" and duets.
  const words=s.split(/\s+/).filter(Boolean),pairs=[];
  for(let i=1;i<words.length;i++){
   const a=words.slice(0,i).join(' '),b=words.slice(i).join(' ');
   // Version words can be part of an artist's name, e.g. DJ Okawari.
   // Interpret them only in the title portion after an artist match.
   for(const [title,artist] of [[a,b],[b,a]]){
    const v=version(title),song=key(v.text)||key(title),singer=key(artist);
    if(song&&singer)pairs.push({song,singer,bits:v.bits})
   }
  }
  return pairs
 }
 // An artist alias must be a complete credit. Do not turn a substring
 // ("王菲" in "王菲菲") or the original singer of a cover into its artist.
 function credits(artist){
  const result=new Set();
  for(const name of [artist,...artist.split(/\s*(?:\/(?=\s)|、|[,&+;]|\bfeat\.?|\bft\.)\s*/i)]){
   const x=tidy(name);
   result.add(key(x));
   const parens=/^(.+?)\s*\(([^()]+)\)$/.exec(x);
   if(parens){result.add(key(parens[1]));result.add(key(parens[2]))}
   const bilingual=/^([A-Za-z][A-Za-z. ]+)(\p{Script=Han}{2,})$/u.exec(x);
   if(bilingual){result.add(key(bilingual[1]));result.add(key(bilingual[2]))}
  }
  result.delete('');
  return result
 }
 const COVER=1,LIVE=1<<2,CLIP=1<<15;
 const cleanVideo=s=>s.replace(/(?:中文|英文|日文|中日|中英|双语)(?:字幕|歌词)|官方|原曲|原版|原声|完整版|高清|双语字幕|中日字幕|歌词版?|无损音质|修复版?|(?:4K|8K|1080P|2160P)(?:\d+FPS)?|MV(?=$|[^\p{L}]|[\u3000-\u9fff])|\b(?:official|music video|audio|lyrics?|HD|Hi-Res)\b/giu,' ');
 const decorations=/\s*\((?:feat\.?\s|ft\.?\s|with\b|(?:\d{4}\s*)?remaster(?:ed)?|唱片版|录音室版|[^()]*?(?:主题曲|片尾曲|插曲|OST\b))[^()]*\)\s*$/i;
 function describe(row,q,pairs,wanted,bv,raw,studio){
  const bili=video.test(row[0]),title=tidy(row[1]),artist=tidy(row[2]),meta=row[8]||{};
  const v=version(bili?cleanVideo(title):title),bare=v.text;
  const full=key(bare)||key(title),names=new Set([full,key(bare.replace(decorations,''))]);
  if(v.bits)names.add(key(bare.replace(/\([^()]*\)\s*$/,'')));
  for(const name of meta.names||[]){
   for(const part of [name,...name.split('/')])names.add(key(part))
  }
  names.delete('');
  // Keep the uploader separate. The performing artist usually appears in
  // the video title, on either side of a delimiter or next to a quoted song.
  const fields=bili?bare.replace(/^\s*(?:【[^】]*】\s*)*\d{6,8}\s+(?=\S)/,'')
    .split(/[《》「」『』【】\[\]()|/·:—&♪“”"]|(?<!\w)'|'(?!\w)| - |(?<![a-z])-(?![a-z])/i).map(key).filter(Boolean):[];
  for(const m of bare.matchAll(/[《「『]([^》」』]+)[》」』]/g))names.add(key(m[1]));
  if(bili){
   names.add(key(bare.replace(/^(?:\s*【[^】]*】)+/,'').replace(/【オリジナル(?:曲)?】\s*$/,'')));
   const tail=/^[^【】]+【([^【】]+)】\s*$/.exec(bare);
   if(tail)names.add(key(tail[1]))
  }
  const artists=credits(artist),aliases=new Set((meta.artists||[]).map(key));
  const cover=!bili&&meta.kind===2;
  const agrees=bits=>bits===v.bits||cover&&bits===(v.bits|COVER);
  const videoSong=bili&&fields.includes(q)&&(wanted||/官方|原声|原版|原曲|修复|無損|无损|\bofficial\b/i.test(title)&&/[(/]/.test(bare));
  let named=false,aliasOnly=false,exact=names.has(q)||!!videoSong,partial=false,other=!agrees(wanted);
  for(const {song,singer,bits} of pairs){
   const match=names.has(song)||fields.includes(song);
   if(match)partial=true;
   const credit=fields.includes(singer)||artists.has(singer)&&(!bili||full===song);
   if(match&&(credit||aliases.has(singer))||bili&&full!==q&&(full===singer+song||full===song+singer)){
    named=true;
    aliasOnly=!bili&&!credit;
    if(agrees(bits)){other=false;break}
   }
  }
  const titleKey=key(title);
  for(const singer of artists){
   if(titleKey+singer===raw||singer+titleKey===raw){named=true;aliasOnly=false;other=false;break}
  }
  const seconds=String(row[3]||'').split(':').reduce((n,v)=>n*60+Number(v),0);
  const long=bili&&(row[7]>1||seconds>600||seconds>0&&seconds<40)||meta.kind===3&&seconds>0&&seconds<60;
  // A requested performer can be the cover artist. A multi-credit cover
  // that merely includes the original artist is much weaker evidence.
  const undesiredCover=cover&&!(wanted&COVER)&&(studio||!named||artist.includes(' / '));
  const dubious=aliasOnly&&!meta.kind&&aliases.size>=4&&meta.rank!==1||bili&&meta.rank>10;
  const featuredLive=!studio&&named&&!aliasOnly&&cover&&meta.rank===1&&meta.hot>=85&&!wanted&&v.bits===LIVE;
  const sure=bv||((named||exact)&&!long&&(!other||featuredLive)&&!undesiredCover&&!dubious);
  const official=bili&&/(?:官方|原声|原版|\bofficial\b)/i.test(title);
  const score=(named?125:exact?110:partial?70:full.includes(q)||q.includes(full)?40:0)+(official?3:0)
              +(bili?0:12)-(featuredLive?6:other?20:0)-(long?15:0)-(undesiredCover?10:0)-(aliasOnly?5:0)-(dubious?15:0);
  return {row,artists,named,exact,sure,score,long,other,bili,seconds,meta,cover,off:!!row[4]}
 }
 function rank(text,rows){
  const {query,source}=parse(text),bv=video.test(query),v=version(query),studio=original.test(tidy(text));
  const raw=key(query),q=key(v.text)||raw,pairs=splits(query),seen=new Set(),matches=[];
  if(v.bits)for(const pair of splits(v.text))pairs.push({...pair,bits:v.bits});
  if(!q)return {choices:[],pick:null,reason:'请输入歌名或 BV 号'};
  for(const row of rows||[]){
   if(!Array.isArray(row)||row[4]&&!row[8]?.blocked||!tidy(row[1])||seen.has(row[0]))continue;
   const type=video.test(row[0])?'bili':/^[1-9]\d{0,14}$/.test(row[0])?'cloud':'';
   if(!type||source&&source!==type||bv&&row[0]!==query)continue;
   seen.add(row[0]);
   matches.push(describe(row,q,pairs,v.bits,bv,raw,studio))
  }
  const overlap=(a,b)=>[...a.artists].some(x=>b.artists.has(x));
  // Only discount a short cut when a comparable full recording exists.
  // A genuinely short song and an explicitly requested cut are still valid.
  if(!bv&&!(v.bits&CLIP))for(const a of matches){
   if(!a.sure||!a.seconds||a.seconds>=150)continue;
   if(matches.some(b=>b.sure&&(a.named&&b.named||a.bili&&b.bili&&a.exact&&b.exact||!a.bili&&!b.bili&&overlap(a,b))&&
      b.seconds>Math.max(165,a.seconds*1.65)&&b.seconds<=600)){
    a.long=true;a.sure=false;a.score-=15
   }
  }
  // Stable sort preserves service order among equally good versions.
  // Disabled matches remain visible, never eligible for playback or retry.
  matches.sort((a,b)=>b.sure-a.sure||a.off-b.off||b.score-a.score);
  const choices=matches.map(m=>m.row),best=matches.find(m=>!m.off);
  const ask=reason=>({choices,pick:null,reason});
  if(!best)return ask(choices.length?'这些版本暂时无法播放':'没有找到可播放的结果');
  if(matches.some(m=>m.off&&m.sure&&m.score>=best.score&&(m.meta.rank||0)<=(best.meta.rank||0)&&(!best.sure||!best.named&&!overlap(m,best))))
   return ask('优先匹配的版本不可用，请选其他版本');
  if(!best.sure){
   // A weak title match must not pull an unrelated short clip ahead of
   // the service's own recommendations when only videos are available.
   if(matches.every(m=>m.bili&&m.meta.rank))choices.sort((a,b)=>a[8].rank-b[8].rank);
   if(matches.some(m=>(m.exact||m.named)&&m.long))return ask('分集或时长异常，请确认版本');
   if(matches.some(m=>(m.exact||m.named)&&(m.other||m.cover)))return ask('请确认演唱者和版本');
   return ask('歌名或歌手不匹配，请补充信息')
  }
  // Do not require every hit on a long page to share an artist. Only a clear
  // lead on the service can resolve a title-only request automatically.
  const leads=m=>best.meta.rank===1&&best.meta.hot>=75&&
    (best.meta.hot-m.meta.hot>=30||best.meta.kind===1&&(m.meta.rank>5||m.meta.kind===0));
  if(!best.named&&!bv&&matches.some(m=>m!==best&&!m.off&&m.sure&&m.bili===best.bili&&
     !overlap(m,best)&&!leads(m))){
   // For a genuinely ambiguous title, keep the service's leading recordings
   // together, including well-ranked covers the requester may want.
   const top=matches.filter(m=>m.bili===best.bili&&m.exact&&!m.off&&!m.other&&!m.long&&m.meta.rank<=3)
                    .sort((a,b)=>a.meta.rank-b.meta.rank).map(m=>m.row);
   return {...ask('同名曲目较多，请补充歌手'),choices:[...top,...choices.filter(t=>!top.includes(t))]}
  }
  const reason=bv?'匹配 BV 号':best.named?'歌名和歌手匹配':'歌名匹配';
  const alternate=best.named&&!best.other&&matches.find(m=>!m.off&&m.sure&&!m.other&&m.named&&m.bili!==best.bili&&
    (!m.meta.rank||m.meta.rank<=5)&&m.seconds>0&&best.seconds>0&&Math.abs(m.seconds-best.seconds)<=Math.min(20,Math.max(8,best.seconds*.10)));
  return {choices,pick:best.row,backup:alternate?.row||null,reason:reason+' · '+(best.bili?'B站':'网易云')}
 }
 const api={parse,rank};
 if(typeof module!=='undefined'&&module.exports)module.exports=api;
 if(root)root.wishRank=api
})(typeof window==='undefined'?null:window);
