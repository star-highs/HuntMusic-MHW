"""Relate the isolated WebView2 reader's long intervals to UI-thread events."""
from collections import Counter, defaultdict
from pathlib import Path
import argparse
import csv
import json
import math
import runpy

timing = runpy.run_path(str(Path(__file__).with_name("perf-report.py")))["timing"]


def examine(folder):
    raw = json.loads((folder/"result.json").read_text(encoding="utf-8-sig"))
    stages = [s for s in raw["scene"] if "ui" in s]
    by_name = {s["name"]:s for s in stages}
    if not stages or len(by_name)!=len(stages):
        raise ValueError("Missing or repeated timeline scene")
    groups = defaultdict(list)
    with (folder/"timeline.csv").open(encoding="utf-8-sig",newline="") as source:
        for row in csv.DictReader(source):
            a,b = float(row["start_ms"]),float(row["end_ms"])
            # The reader can take the first timestamp just before scene zero
            # and then observe the new Stats reference before posting.
            if (not math.isfinite(a) or not math.isfinite(b) or a>b or b<0
                    or (a<0 and row["kind"]!="queue")):
                raise ValueError("Invalid time interval")
            groups[row["scene"]].append((row["kind"],a,b))
    if groups.keys() != by_name.keys():
        raise ValueError("Timeline is incomplete")
    output = {"version":raw["version"],"sha256":raw["sha256"],"scenes":{}}
    for name, rows in groups.items():
        stage = by_name[name]
        if not all(math.isfinite(v) and v>=0 for key in ("ui","enqueue") for v in stage[key]):
            raise ValueError("Invalid latency in "+name)
        spans = [(a,b) for kind,a,b in rows if kind=="gap"]
        # Rounding the two timestamps separately may move the difference by
        # one microsecond. Keep the exact same threshold decisions as the lab.
        if len(spans)!=len(stage["ui"]) or any(abs((b-a)-v)>.0011 for (a,b),v in zip(spans,stage["ui"])):
            raise ValueError("Timeline does not match the UI samples in "+name)
        posts = [(a,b) for k,a,b in rows if k=="queue"]
        if len(posts)!=len(spans)+1 or len(posts)!=len(stage["enqueue"]):
            raise ValueError("Unexpected post count in "+name)
        if any(abs((b-a)-v)>.0011 for (a,b),v in zip(posts,stage["enqueue"])):
            raise ValueError("Unexpected post latency in "+name)
        marks = [(k,a,b) for k,a,b in rows if k not in ("gap","queue")]
        operations = {k:timing(y-x for key,x,y in marks if key==k)
                      for k in ("preview","track","bind","route")}
        overlap,slow = Counter(),[]
        for (a,b),(_,prior),(sent,done),delta in zip(spans,posts,posts[1:],stage["ui"]):
            if a!=prior or b!=done or sent<0:
                raise ValueError("Inconsistent timestamps in "+name)
            if delta<=33.3:
                continue
            # An interval can cover both a command and events raised inside
            # it. Count each label at most once; do not add them as causes.
            tags = sorted({k for k,x,y in marks if a < y and x <= b})
            overlap.update(tags)
            # The reader can be preempted after its timestamp but before it
            # acquires the pending flag. Count only time inside this gap;
            # stage["enqueue"] still holds the full latency.
            split=max(a,sent)
            slow.append({"begin":a,"end":b,"duration":delta,"untilPost":round(split-a,3),
                         "untilDispatch":round(b-split,3),"preGap":round(split-sent,3),
                         "overlap":tags})
        output["scenes"][name] = dict(ui=timing(stage["ui"]),enqueue=timing(stage["enqueue"]),
                                      events=dict(Counter(k for k,_,_ in marks)),
                                      operations=operations,overlap=dict(overlap),longIntervals=slow)
    return output


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("lab",type=Path,help="isolated -Timeline benchmark directory")
    parser.add_argument("--json",type=Path,help="save the complete quantitative summary")
    opts = parser.parse_args()
    result = examine(opts.lab)
    print(result["version"],result["sha256"])
    for key,item in result["scenes"].items():
        print(key,"UI > 33.3 ms",len(item["longIntervals"]),"of",item["ui"].get("n",0),
              "overlap",item["overlap"])
        for name,values in item["operations"].items():
            if values:
                print(name,"n/p50/p95/max",*[values[k] for k in ("n","p50","p95","max")])
    if opts.json:
        opts.json.write_text(json.dumps(result,indent=2)+"\n",encoding="utf8")
