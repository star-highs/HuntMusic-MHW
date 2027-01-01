"""Patch music requests and cloud playlist loading in the verified coop8 resources."""
from pathlib import Path
from hashlib import sha256
import sys

dev = Path(__file__).resolve().parent
out = dev / 'bin'
src = out / 'review/coop8'

# Publish the first 100 playlists without waiting for all remaining pages.
# Check both at delivery and at each fetch boundary, including before the next account sync.
SHELF_EDITS = [
    ('put(rows,got.some(x=>!x)?{limited:true}:{})',
     'put(rows,rows.length<Math.max(ids.length,list.trackCount||0)?{limited:true}:{})'),
    (' const live=()=>lib.ctrl===ctrl&&lib.cmd===route;', r''' lib.shelfOwner10=type==='mine'?uid:'';
 const live=()=>lib.ctrl===ctrl&&lib.cmd===route&&(type!=='mine'||
  uid===$('.m-tophead a[href*="/user/home?id="]')?.href.match(/id=(\d+)/)?.[1]);
 const collection=[],ids=new Set();let shown=0;
 function preview(limited=false){
  shown=collection.length;
  lib.packet={route,rows:[],cards:collection.slice(),partial23:true,limited}
 }'''),
    (' const collection=[],ids=new Set();\n for(let offset=', ' for(let offset='),
    (' const items=data.playlist||[];let count=0;', ''' if(!Array.isArray(data.playlist)||data.code&&data.code!==200)throw Error('offline');
 const items=data.playlist;let count=0;'''),
    ("String(a.userId)===uid?'创建':'收藏'", "group"),
    (' collection.push([String(a.id)', r''' const author=String(a.userId||a.creator?.userId||'');
 const group=author===uid?'创建':/^[1-9]\d*$/.test(author)||a.subscribed===true?'收藏':'';
 collection.push([String(a.id)'''),
    (' if(!count||!data.more||items.length<100)break;', ''' if(!data.more)break;
 if(!count||items.length<100||offset>=4900)throw Error('incomplete');
 if(!shown||collection.length>=shown*2)preview();'''),
    ('load().catch(()=>{if(live())go(route,path)})', '''load().catch(()=>{
  if(!live())return;
  if(collection.length)preview(true);else go(route,path)
 })'''),
    ('function library(){', '''function library(){
 if(lib.cmd==='mine'&&lib.shelfOwner10&&lib.shelfOwner10!==uid){
  lib.ctrl?.abort();lib.ctrl=lib.packet=null;lib.sent=true;lib.shelfOwner10=''
 }''')]


def resource(name, digest, start, end, replacement, edits):
    data = (src / name).read_bytes()
    if sha256(data).hexdigest() != digest:
        raise ValueError(f'Unexpected base resource {name}')
    script = data.decode('utf-8-sig').replace('\r\n', '\n')
    for before, after in edits:
        if script.count(before) != 1:
            raise ValueError(before)
        script = script.replace(before, after)
    left = script.index(start)
    right = script.index(end, left)
    body = (dev / replacement).read_text(encoding='utf-8-sig').rstrip()
    return (script[:left] + body + '\n' + script[right:]).encode('utf8')


def bili_favorites(script):
    # resource() has already checked the original coop8 digest and normalized lines.
    s = script.decode('utf8')
    left = s.index(' const usable=m=>')
    right = s.index(' async function album(', left)
    start = s.index(' async function shelf(put){', right)
    end = s.index(' const AREA=', start)
    directory = (dev / 'bili-favorites.js').read_text(encoding='utf-8-sig').rstrip()
    return (s[:left] + directory + '\n' + s[right:start] + s[end:]).encode('utf8')


def patches():
    from heart143 import cloud_patch143
    from recover143 import cloud_recover143
    cloud = resource('res_bridge',
        '74bdf27a21cd5ae7ddb90255af69e729199eac76af8508ac8aaacea1a3e8e38b',
        '// 直播点歌：按歌名', "if(key==='got')", 'wish-cloud.js', SHELF_EDITS + [
            ('out.vol=+v===-1 ? 1/16777216 : ', 'out.vol='),
            ('function call40(path,body,again=2)', 'function call40(path,body,again=2,ms=9000)'),
            ('t=setTimeout(()=>c.abort(),9000)', 't=setTimeout(()=>c.abort(),ms)')])
    yield 'res_bridge', cloud_recover143(cloud_patch143(cloud, dev), dev)
    bili = resource('res_bili',
        '4c3e53b71b514fedc211b8f91ee84838566f8da8302b1d928fc15cf7e37aeba2',
        '  const one=more=>again(', ' }\n const answers=new Map()', 'wish-bili.js', [
            ("if(key==='mine')return open('mine',shelf);",
             "if(key==='mine')return favorites143('mine');"),
            (r"if(/^s\d+$/.test(id))return open(route,put=>season(id.slice(1),put));",
             "if(id==='followed')return favorites143(route);"),
            (r"return /^\d+$/.test(id)?open(route,put=>folder(id,put)):false",
             r"return /^[sf]?[1-9]\d{0,18}$/.test(id)?favorites143(route,id):false"),
            ("async function counts(rows){", "async function counts(rows,live=()=>true){"),
            ("while(i<rows.length){", "while(i<rows.length&&live()){"),
            ("if(id==='later')return open(route,later);",
             "if(id==='later'||id==='history'||id==='historyMore')return personal13(id);"),
            (""" async function later(put){
  const d=await get('/x/v2/history/toview');
  const rows=(d.list||[]).map(v=>row(v.bvid,v.title,v.owner?.name,v.duration,v.state<0,v.pic,v.videos));
  if(!rows.length)throw fail(-404);
  put({title:'稍后再看',rows})
 }""", (dev/'bili-history.js').read_text(encoding='utf-8-sig').rstrip()),
            ("if(key==='sync'){\n    check();\n    const page=out.shift();",
             """if(key==='sync'){
    check();
    if(history13&&history13.owner13!==me?.uid)history13=null;
    let page=out.shift();
    while(page?.owner13&&page.owner13!==me?.uid)page=out.shift();"""),
            ("{credentials:path.startsWith('https:')?", "{cache:path.includes('/history/')||path.includes('/fav/')||path.endsWith('/nav')?'no-store':'default',credentials:path.startsWith('https:')?"),
            ('// 直播点歌：按歌名找几个视频，不要太长的合集，单集的排在前面', '// 点歌与普通搜索共用视频排序，BV 号直达'),
            ('if(n>=3||[-404,-400,-403,', 'if(n>=3||[-352,-412,412,429,-404,-400,-403,')])

    yield 'res_bili', bili_favorites(bili)


if __name__ == '__main__':
    for filename, expected in patches():
        if '--verify' in sys.argv:
            if (out / filename).read_bytes() != expected:
                raise ValueError(filename + ' differs from the verified patch')
            print('PASS', filename, 'verified service changes')
        else:
            (out / filename).write_bytes(expected)
