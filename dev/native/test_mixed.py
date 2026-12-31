"""Compare hostfxr's framework selection and the checker's diagnosis.
Move only copies inside a fresh private directory. Never alter system .NET.
"""
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

from probe_host import ROOT, require

BIN = ROOT/"dev/bin"
FOLDERS = {"H":"host/fxr","C":"shared/Microsoft.NETCore.App","D":"shared/Microsoft.WindowsDesktop.App"}
HOST = 0x80008083
FRAMEWORK = 0x80008096


def exercise_mixed(loader, roots):
    complete = {}
    for root in roots:
        versions = [v.name for v in (root/"host/fxr").iterdir() if v.is_dir()]
        if len(versions) == 1:
            v = versions[0]
            if v.split(".")[0] in ("8","9","10","11"):
                complete[int(v.split(".")[0])] = (root,v)
    if len(complete) != 4:
        print("SKIP mixed runtime checks: provide one private root per desktop release 8 to 11")
        return
    with tempfile.TemporaryDirectory(dir=BIN,prefix="dotnet-mix-") as tmp:
        work = Path(tmp)
        root = work/"runtime"
        root.mkdir()
        parts = {}
        for major in (8,10):
            src, v = complete[major]
            for kind, folder in FOLDERS.items():
                tag = kind+str(major)
                parked, active = work/tag, root/folder/v
                active.parent.mkdir(parents=True,exist_ok=True)
                shutil.copytree(src/folder/v, parked)
                parts[tag] = parked, active

        def probe(folder, resolution, state):
            env = dict(os.environ, DOTNET_ROOT=str(folder), DOTNET_ROOT_X64=str(folder))
            for k in ("DOTNET_ROLL_FORWARD","DOTNET_ROLL_FORWARD_ON_NO_CANDIDATE_FX","DOTNET_MULTILEVEL_LOOKUP"):
                env.pop(k,None)
            hr, core = (0,resolution) if resolution in complete else (resolution,0)
            cmd = [sys.executable,"-I",Path(__file__).with_name("probe_host.py"),"--probe",loader,folder,str(hr),str(core)]
            app = subprocess.run(cmd,env=env,cwd=work,capture_output=True,timeout=20)
            require(app.returncode == 0, "Mixed host: "+str(resolution)+" "+repr(app.stderr[-220:]))
            found = subprocess.check_output([BIN/"diagnostics/Tests.exe","--runtime-fixture",folder],cwd=work,timeout=20)
            require(found.strip() == state.encode("ascii"), ("Mixed checker", resolution, state, found[:30]))

        cases = [
            ("",HOST,"Missing"), ("H8 C8",FRAMEWORK,"Missing"), ("H8 C8 D8",8,"Ready"),
            ("H10 C10 D10",10,"Ready"), ("H8 H10 C8 D10",FRAMEWORK,"Damaged"),
            ("H8 H10 C8 C10 D10",10,"Ready"), ("H8 H10 C10 D8 D10",FRAMEWORK,"Damaged"),
            ("H8 C10 D10",10,"Ready"), ("H8 H10 D8 C10",FRAMEWORK,"Damaged"),
            ("H10 C10",FRAMEWORK,"Missing"), ("H10 C8 D8",8,"Ready"), ("H8 H10 C8 D8 D10",8,"Ready"),
            ("H8 H10 D10",FRAMEWORK,"Damaged"), ("H8 H10 C8 C10 D8 D10",8,"Ready")
        ]
        for case,resolution,state in cases:
            for name,(parked,active) in parts.items():
                if name in case.split():
                    if parked.exists():
                        parked.rename(active)
                elif active.exists():
                    active.rename(parked)
            probe(root,resolution,state)
        for major in (9,11):
            probe(complete[major][0],major,"Ready")
        print("PASS 16 actual x64 framework combinations, selected Core and checker classification")
        # A host can resolve successfully even with a missing Forms assembly.
        # Readiness for this mod requires the actual desktop files too.
        for tag,file,resolution,state in [
                ("H10","hostfxr.dll",HOST,"Damaged"),
                ("D8","Microsoft.WindowsDesktop.App.deps.json",10,"Ready"),
                ("D8","Microsoft.WindowsDesktop.App.runtimeconfig.json",HOST,"Damaged"),
                ("D8","System.Windows.Forms.dll",8,"Damaged"),
                ("C8","Microsoft.NETCore.App.deps.json",FRAMEWORK,"Damaged"),
                ("C8","Microsoft.NETCore.App.runtimeconfig.json",8,"Damaged"),
                ("C8","hostpolicy.dll",HOST,"Damaged")]:
            item = parts[tag][1]/file
            parked = work/"missing"
            item.rename(parked)
            try:
                probe(root,resolution,state)
            finally:
                parked.rename(item)
        print("PASS 7 actual missing-component and metadata cases, isolated copies only")


if __name__ == "__main__":
    exercise_mixed(BIN/"native/winmm.dll",[Path(p).resolve(strict=True) for p in sys.argv[1:]])
