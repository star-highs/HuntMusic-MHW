"""Test the SPL texture call on private D3D11 and D3D12 devices. Local pinned inputs only."""
import argparse
import csv
from hashlib import sha256
import json
import math
from pathlib import Path
import re
import shutil
import subprocess
import tarfile
from zipfile import ZipFile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BIN = ROOT/"dev/bin"
FILES = {"TextureManager.cpp", "TextureManager11.cpp", "TextureManager12.cpp",
         "TextureManager.h", "HResultHandler.h"}
SIZES = {"menu": (1920,1080), "small": (1616,909), "wide": (2520,1080),
         "cover": (96,96), "atlas": (1536,192)}
CASES = tuple(api+"-"+case for api in ("dx11","dx12") for case in ("idle","same8","same40","other40","copy512"))


def require(ok, message):
    if not ok:
        raise ValueError(message)


def prepare(inputs, folder):
    deps = json.loads((HERE/"deps.json").read_bytes())
    used = {}
    for name in ("spl2", "directxtk", "directxtk12", "directxmath", "d3dx12.h",
                 "directxtk12_desktop_2019.2024.1.1.1.nupkg", "directxtk_desktop_2019.2024.1.1.1.nupkg"):
        path = inputs/name
        used[name] = sha256(path.read_bytes()).hexdigest()
        require(used[name]==deps[name]["sha256"], "Unexpected input "+name)
        if name.endswith(".nupkg"):
            lib = "DirectXTK12.lib" if "12_" in name else "DirectXTK.lib"
            with ZipFile(path) as package:
                (folder/lib).write_bytes(package.read("native/lib/x64/Release/"+lib))
        elif name=="d3dx12.h":
            shutil.copyfile(path, folder/name)
        else:
            with tarfile.open(path, "r:gz") as package:
                for member in package:
                    if not member.isfile():
                        continue
                    rel = member.name.split("/",1)[-1]
                    if name=="spl2":
                        if rel not in {"mhw-cs-plugin-loader/"+f for f in FILES}:
                            continue
                        dest = folder/Path(rel).name
                    else:
                        if not rel.startswith("Inc/") or not rel.lower().endswith((".inl",".h",".hpp")):
                            continue
                        dest = folder/name/rel[4:]
                    require(dest.resolve().is_relative_to(folder.resolve()),"Unsafe source entry")
                    dest.parent.mkdir(parents=True,exist_ok=True)
                    dest.write_bytes(package.extractfile(member).read())
    require(all((folder/n).is_file() for n in FILES),"Incomplete texture sources")
    # No loader startup, game hooks or game logging. Only the common integer
    # type and logger are replaced. All three TextureManager sources are stock.
    (folder/"SharpPluginLoader.h").write_text(
        "#pragma once\n#include <Windows.h>\n#include <cstdint>\n#include <string>\n"
        "#include <string_view>\n#include <exception>\nusing u32=std::uint32_t;\n", encoding="ascii")
    (folder/"Log.h").write_text(
        "#pragma once\n#include <stdexcept>\nnamespace dlog {\n"
        "template<class... T> void debug(const char*,T&&...) {}\n"
        "template<class... T> void error(const char* s,T&&...) {throw std::runtime_error(s);}\n}\n", encoding="ascii")
    shutil.copyfile(HERE/"TextureProbe.cpp",folder/"TextureProbe.cpp")
    used["TextureProbe.cpp"] = sha256((folder/"TextureProbe.cpp").read_bytes()).hexdigest()
    (folder/"inputs.json").write_text(json.dumps(used,indent=2)+"\n",encoding="ascii")


def compile_probe(folder):
    subprocess.run(["cl","/nologo","/std:c++latest","/permissive-","/EHsc","/utf-8","/MD","/O2","/Gy",
                    "/GL","/DNDEBUG","/D_UNICODE","/DUNICODE","/DWIN32_LEAN_AND_MEAN","/DNOMINMAX","/I.",
                    "TextureProbe.cpp","TextureManager.cpp","TextureManager11.cpp","TextureManager12.cpp",
                    "/link","/machine:x64","/LTCG","/incremental:no","/opt:ref,icf",
                    "DirectXTK.lib","DirectXTK12.lib","d3d12.lib","d3d11.lib","dxgi.lib","dxguid.lib",
                    "d3dcompiler.lib","windowscodecs.lib","ole32.lib","uuid.lib","user32.lib","gdi32.lib",
                    "/out:TextureProbe.exe"], check=True, cwd=folder, timeout=180)


def stats(data, *, timing=True):
    values = sorted(data)
    require(values and all(math.isfinite(x) for x in values), "Empty or nonfinite sample")
    def q(p):
        return round(values[math.ceil(p*len(values))-1],4)
    result = dict(n=len(values), p50=q(.5), p95=q(.95), p99=q(.99), max=q(1))
    if timing:
        result.update(gt16=sum(v>1000/60 for v in values), gt33=sum(v>33.3 for v in values),
                      gt50=sum(v>50 for v in values), gt100=sum(v>100 for v in values))
    return result


def report(source, count):
    with source.open(encoding="ascii", newline="") as f:
        rows = list(csv.DictReader(f))
    expect = {(i,a,k) for i in range(count) for a in SIZES for k in CASES}
    require(len(rows)==len(expect) and {(int(r["round"]),r["asset"],r["case"]) for r in rows}==expect,
            "Missing, extra or duplicate sample")
    for row in rows:
        require((int(row["width"]),int(row["height"]))==SIZES[row["asset"]],"Wrong dimensions")
        for key in ("load_ms","release_ms","gate_ms","gpu_work_ms","drained_ms"):
            value=float(row[key])
            require(math.isfinite(value) and value>=0,"Invalid time "+key)
            row[key]=value
        api,case=row["case"].split("-")
        require(row["drained_ms"]>=row["load_ms"]>0,"Completion cannot precede load")
        row["post_ms"]=row["drained_ms"]-row["load_ms"]
        require((row["gpu_work_ms"]>0)==(case=="copy512"),"GPU query mismatch")
        require((row["gate_ms"]>0)==(case in ("same8","same40","other40")),"Queue gate mismatch")
        if case.startswith("same"):
            require(row["drained_ms"]>=row["gate_ms"],"Completed before the same queue was released")
            if api=="dx12":
                require(row["load_ms"]>=row["gate_ms"],"DX12 load returned before the same queue was released")
    output={}
    for key in SIZES:
        group = [r for r in rows if r["asset"]==key]
        sizes = {int(r["bytes"]) for r in group}
        require(len(sizes)==1 and min(sizes)>0, "Inconsistent test file")
        output[key] = {"bytes": min(sizes)}
        for case in CASES:
            samples = [r for r in group if r["case"]==case]
            measures = {m:stats(r[m] for r in samples) for m in
                        ("load_ms","release_ms","gate_ms","gpu_work_ms","drained_ms","post_ms")}
            if measures["gate_ms"]["p50"]>0:
                measures["returnedBeforeGate"]=sum(r["load_ms"]<r["gate_ms"] for r in samples)
            output[key][case]=measures
            t=measures["load_ms"]
            print(key,case, "load P50/P95/max",t["p50"],t["p95"],t["max"],"over 33.3",t["gt33"],
                  "gate/GPU P50",measures["gate_ms"]["p50"],measures["gpu_work_ms"]["p50"])
    output["retention"]=report_retention(source.with_name("retention.csv"))
    device = source.with_name("device.txt")
    if device.is_file():
        label, numbers = device.read_text(encoding="utf8").splitlines()
        vendor, adapter, dedicated = map(int, numbers.split())
        output["device"]=dict(label=label,vendor=vendor,adapter=adapter,dedicatedBytes=dedicated)
    elif source.with_name("device.json").is_file():
        output["device"]=json.loads(source.with_name("device.json").read_bytes())
    return output


def report_retention(source):
    with source.open(encoding="ascii",newline="") as stream:
        rows=list(csv.DictReader(stream))
    result={}
    require(len(rows)==108*3, "Incomplete retention test")
    with source.with_name("cooldown.csv").open(encoding="ascii",newline="") as stream:
        cooldown=list(csv.DictReader(stream))
    require(len(cooldown)==12,"Incomplete idle samples")
    for key in ("menu","small","wide"):
        samples=[r for r in rows if r["asset"]==key]
        require([int(r["frame"]) for r in samples]==list(range(108)), "Unexpected retained frame")
        for frame,row in enumerate(samples):
            require((int(row["width"]),int(row["height"]))==SIZES[key],"Wrong menu dimensions")
            expected=1 if frame<15 else min(13,frame-13) if frame<75 else max(1,87-frame) if frame<102 else 0
            require(int(row["active"])==expected, "Unexpected texture lifetime")
            require(int(row["loaded"])==int(frame==0 or 15<=frame<75),"Unexpected refresh")
            for k in ("load_ms","drop_ms"):
                require(math.isfinite(float(row[k])) and float(row[k])>=0, "Invalid timing")
            require((float(row["load_ms"])>0)==bool(int(row["loaded"])), "Menu load mismatch")
            require(int(row["local_bytes"])>=0 and int(row["base_bytes"])>=0,"Invalid memory reading")
        fmt={int(r["format"]) for r in samples}
        mips={int(r["mips"]) for r in samples}
        baseline={int(r["base_bytes"]) for r in samples}
        require(len(fmt)==len(mips)==len(baseline)==1,"Texture layout or reference changed")
        w,h=SIZES[key]
        count=min(mips)
        require(1<=count<=max(w,h).bit_length(),"Invalid mip count")
        nominal=None
        if min(fmt) in (28,29,87,88,91,93):  # 32-bit RGBA or BGRA variants
            nominal=sum(4*max(1,w>>i)*max(1,h>>i) for i in range(count))
        def sizes(window):
            return stats((int(r["local_bytes"])/1048576 for r in window), timing=False)
        summary=dict(mips=count, format=min(fmt), nominalBytesPerTexture=nominal,
                     activePeak=max(int(r["active"]) for r in samples),
                     load=stats(float(r["load_ms"]) for r in samples[15:75]),
                     release=stats(float(r["drop_ms"]) for r in samples[27:87]),
                     baseLocalMiB=min(baseline)/1048576, peakLocalMiB=sizes(samples)["max"],
                     oneLocalMiB=sizes(samples[1:15]), thirteenLocalMiB=sizes(samples[27:75]),
                     oneAgainMiB=sizes(samples[87:90]), retiredLocalMiB=sizes(samples[102:]))
        starts=[float(r["start_ms"]) for r in samples]
        intervals=[t-s for s,t in zip(starts,starts[1:])]
        require(all(math.isfinite(t) and t>=0 for t in starts) and min(intervals)>0,
                "Timestamps are not monotonic")
        summary["cadenceMs"]=stats(intervals[15:75])
        summary["retirementMs"]=stats(starts[i+12]-starts[i] for i in range(15,75))
        summary["meanUpdatesHz"]=round(60000/(starts[75]-starts[15]),3)
        idle=[r for r in cooldown if r["asset"]==key]
        require([int(r["goal_ms"]) for r in idle]==[250,500,1000,2000], "Unexpected cooldown schedule")
        require(all(math.isfinite(float(r["actual_ms"])) and
                    float(r["actual_ms"])>=int(r["goal_ms"])-2 and int(r["local_bytes"])>=0 for r in idle),
                "Invalid idle memory sample")
        summary["idleMiB"]={r["goal_ms"]:round(int(r["local_bytes"])/1048576,4) for r in idle}
        result[key]=summary
        print(key,"mips/format/nominal bytes",count,min(fmt),nominal,
              "load P95",summary["load"]["p95"],"local MiB (1/13/1/0)",
              *(summary[k]["p50"] for k in ("oneLocalMiB","thirteenLocalMiB","oneAgainMiB","retiredLocalMiB")))
    return result


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--inputs",type=Path,default=BIN/"native-inputs",help="verified local cache used for native/build.py")
    p.add_argument("--name",required=True,help="new subfolder of dev/bin/texture")
    p.add_argument("--count",type=int,default=20)
    p.add_argument("--build-only",action="store_true")
    p.add_argument("--summary-only",action="store_true",help="read an existing texture.csv without compiling or executing")
    p.add_argument("--evidence",type=Path,help="read-only run parent for --summary-only")
    args=p.parse_args()
    require(re.fullmatch(r"[A-Za-z0-9_-]+",args.name) and 1<=args.count<=40,"Invalid run name or count")
    require(not (args.build_only and args.summary_only),"Choose one mode")
    require(args.evidence is None or args.summary_only,"--evidence is for reading existing runs")
    folder=(args.evidence or BIN/"texture")/args.name
    require(folder.resolve()==folder.absolute(),"Use an unlinked directory")
    if not args.summary_only:
        folder.mkdir(parents=True,exist_ok=False)
        prepare(args.inputs.resolve(),folder)
        compile_probe(folder)
        if args.build_only:
            return
        subprocess.run(["pwsh","-NoProfile","-NonInteractive","-Command",
                        "if(Get-Process -Name MonsterHunterWorld -ErrorAction SilentlyContinue){"
                        "throw 'Close MonsterHunterWorld before running this isolated probe'}"],check=True,timeout=15)
        subprocess.run([str(folder/"TextureProbe.exe"),str(args.count)],cwd=folder,check=True,timeout=125)
    output=report(folder/"texture.csv",args.count)
    summary=folder/"summary.json"
    if args.summary_only and (summary.exists() or args.evidence is not None):
        require(json.loads(summary.read_bytes())==output,"Summary and CSV disagree")
        print("PASS stored summary matches the individual samples")
    else:
        with summary.open("x",encoding="utf8") as dest:
            json.dump(output,dest,indent=2)
            dest.write("\n")


if __name__=="__main__":
    main()
