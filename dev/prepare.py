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

put('P.cs',p)
put('W.cs',w)
put('res_ui',ui)
put('res_coop',coop)
