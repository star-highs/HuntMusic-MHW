"""Bounded cloud startup checks layered over the standard verified assets."""


def cloud_recover143(resource, dev):
    binary = isinstance(resource, bytes)
    text = resource.decode('utf-8') if binary else resource

    def replace(before, after):
        nonlocal text
        if text.count(before) != 1:
            raise ValueError('Unexpected cloud bridge: ' + before)
        text = text.replace(before, after)

    replace('out.prepare(+seq);out.repeat=', 'out.prepare(+seq);out.start143=null;out.repeat=')
    replace("if(key==='mode'){", (dev/'recover143-confirm.js').read_text(encoding='utf-8-sig').rstrip()
            + "\nif(key==='mode'){")
    start = "if(key==='song'&&/^\\d+$/.test(id)){"
    end = 'function library(){'
    if text.count(start) != 1 or text.count(end) != 1:
        raise ValueError('Unexpected cloud play controls')
    a = text.index(start)
    b = text.index(end, a)
    replace(text[a:b], r"""if((key==='song'||key==='checksong')&&/^\d+$/.test(id)){
 const token=cmd.split(':')[2],checking=key==='checksong';
 // While the song frame is changing, a matching button on the old page
 // is not a second chance to click. Only the exact target page can finish.
 if(checking&&d?.URL?.match(/\/song\?id=(\d+)(?:[&#]|$)/)?.[1]!==id)return token?'wait':false;
 const b=playButton(id);
 if(b){
  if(b.disabled||/openvip/i.test(b.className)||b.closest('.js-dis,.js-disable,.ply-dis,[aria-disabled="true"]'))
   return token?'blocked':false;
  b.click();return true
 }
 if(checking)return token?'wait':false;
 lib.play=id;lib.until=Date.now()+10000;lib.sent=true;location.hash='/song?id='+id;return 'wait'
}
""")
    return text.encode('utf-8') if binary else text


def patch_recover143(p, ui, coop, dev, sub, rewrite_between):
    # A hung preload often has no error. Claim only media already able to
    # advance, otherwise the new selection inherits the old route and timer.
    ui = sub(ui, 'if(picked?.error){dispose(picked);picked=null}', """if(picked&&(picked.error||src==='ne'&&
    (picked.readyState<3||picked.seeking||picked.networkState===3))){
  dispose(picked);picked=null
 }""")
    return p, ui, coop
