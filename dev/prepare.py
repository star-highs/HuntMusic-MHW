from pathlib import Path
import sys, shutil, hashlib, json

dev=Path(__file__).resolve().parent
root=dev.parent
out=dev/'bin'
stock='--stock' in sys.argv
src=out/'review/coop8'
def read(f):return f.read_text(encoding='utf-8-sig')
def put(name,s):(out/name).write_text(s,encoding='utf8',newline='\n')
def sub(s,a,b,n=1):
    if s.count(a)!=n: raise ValueError((a,s.count(a)))
    return s.replace(a,b)
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
vendor=root/'vendor'
manifest=json.loads(read(vendor/'manifest.json'))
for name,h in manifest['files'].items():
    f=vendor/name
    if not f.resolve().is_relative_to(vendor.resolve()) or digest(f)!=h:
        raise ValueError('Unexpected build input: '+name)
    if stock or not name.startswith('runtime/'):continue
    target=out/'release'/name.removeprefix('runtime/')
    if not target.resolve().is_relative_to((out/'release').resolve()):raise ValueError(name)
    target.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(f,target)
for name,h in manifest['resources'].items():
    if not name.startswith('res_') or not name[4:].isalnum() or digest(src/name)!=h:
        raise ValueError('Unexpected embedded asset: '+name)
    if not stock:shutil.copyfile(src/name,out/name)

p=read(vendor/'coop8/HuntMusicPlayer.decompiled.cs')
p=p[:p.index('[assembly: Debuggable')].replace('using Microsoft.CodeAnalysis;\n','')+p[p.index('internal class PanelMusic'):]
if stock:
    put('Stock.cs',p)
    sys.exit()
p=sub(p,'task.ContinueWith((Task<WebResponse>', '_ = task.ContinueWith((Task<WebResponse>')
w=read(dev/'LyricsBase.cs')
ui=read(src/'res_ui')
coop=read(src/'res_coop')
exec(read(dev/'client.py'))
exec(read(dev/'pages.py'))
exec(read(dev/'hud.py'))
exec(read(dev/'wishes.py'))
exec(read(dev/'responsive.py'))
exec(read(dev/'libraries.py'))
exec(read(dev/'stall13.py'))
exec(read(dev/'keys13.py'))
exec(read(dev/'aspect13.py'))
exec(read(dev/'audio13.py'))
exec(read(dev/'bili-pages.py'))
exec(read(dev/'follow39.py'))
exec(read(dev/'netease142.py'))
exec(read(dev/'cloud-stream143.py'))
exec(read(dev/'coop142.py'))
version=read(root/'VERSION').strip()
import re
if not re.fullmatch(r'[0-9]+\.[0-9]+\.[0-9]+(?:-rc\.[0-9]+)?', version):
    raise ValueError('Invalid VERSION')
put('Version.cs','[assembly:System.Reflection.AssemblyInformationalVersion("'+version+'")]\n'
    'internal static partial class ReleaseInfo { internal const string Current="'+version+'"; }\n')
p=sub(p,'else Command(message13,dismiss);','''else if(message13.StartsWith("update13:",StringComparison.Ordinal))UpdateCommand(message13);
                else Command(message13,dismiss);''')
ui=sub(ui,'e=>window.receiveSettings13?.(e.data)', 'e=>window.receiveUpdate13?.(e.data)||window.receiveSettings13?.(e.data)')
coop+='<style>\n'+read(dev/'update13.css')+'\n</style><script>\n'+read(dev/'update13.js').replace('INIT_VERSION13',version)+'\n</script>\n'

exec(read(dev/'perf.py'))
from heart143 import patch_player143
from recover143 import patch_recover143
p,ui,coop=patch_player143(p,ui,coop,dev,sub,rewrite_between)
p,ui,coop=patch_recover143(p,ui,coop,dev,sub,rewrite_between)
put('P.cs',p)
put('W.cs',w)
put('res_ui',ui)
put('res_coop',coop)
