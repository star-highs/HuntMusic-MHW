"""Make a standalone offline viewer with one short, numeric WebView2 test session."""
import argparse
import csv
from hashlib import sha256
import json
from pathlib import Path
import re
import runpy

base = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("lab", type=Path, help="fresh -Scene menu -Trace lab directory from test-perf.ps1")
parser.add_argument("output", type=Path, help="separate HTML next to the player test notes")
opts = parser.parse_args()


def check(ok, why):
    if not ok:
        raise ValueError(why)


check(opts.output.suffix.lower() == ".html" and opts.output.resolve() != (base/"perf-view.html").resolve(),
      "Specify a separate HTML output")
check((opts.lab/"PerfBench.exe").is_file(), "Only use the local, silent WebView2 test")
result = json.loads((opts.lab/"result.json").read_text(encoding="utf8"))
version = (base.parent/"VERSION").read_text(encoding="ascii").strip()
player = base/"bin/release/nativePC/HuntMusicMod/HuntMusicPlayer.dll"
check(result["version"] == version and result["sha256"].lower() == sha256(player.read_bytes()).hexdigest(),
      "Re-run the benchmark with the current build")
root = opts.lab/"profile/HuntMusic/MHW/performance"
files = list(root.glob("*/player0.csv"))
check(len(files) == 1 and files[0].stat().st_size < 400000, "Use one short test run")
api = runpy.run_path(str(base/"perf-report.py"))
check(api["trace"](files[0])["invalidRows"] == 0, "Incomplete data")
header = "ticks,event,duration,number,value"
rows = []
with files[0].open("r",encoding="utf-8-sig",newline="") as stream:
    data = csv.reader(stream)
    check(next(data) == header.split(","), "Wrong format")
    for tick, tag, duration, number, value in data:
        check(tag in api["TAGS"] and re.fullmatch("[a-z_0-9]+",tag), "Unexpected tag")
        if tag in ("thread_us","gc"):
            continue
        rows.append((int(tick),tag,int(duration),int(number),int(value)))
check(rows and rows[0][1] == "frequency" and any(t[1] == "capture" for t in rows), "Missing menu trace")
zero = min(t-d for t,_,d,_,_ in rows)
sample = header+"\n"+"\n".join(f"{t-zero},{tag},{d},{n},{v}" for t,tag,d,n,v in rows)+"\n"
template = (base/"perf-view.html").read_text(encoding="utf8")
marker = '<script id="sample" type="text/plain">'
check(template.count(marker) == 1, "Expected one empty sample")
text = template.replace(marker,marker+sample)
opts.output.write_text(text, encoding="utf8", newline="\n")
print("PASS standalone viewer",len(rows),"relative numeric rows, version",version)
