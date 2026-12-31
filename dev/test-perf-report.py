"""Numeric fixtures for the offline trace reader. No desktop or game needed."""
from pathlib import Path
import json
import runpy
import tempfile

api = runpy.run_path(str(Path(__file__).with_name("perf-report.py")))
timing, trace = api["timing"], api["trace"]
assert timing([]) == {}
assert timing([33.3, 34, 50, 100, 110]) == {
    "n": 5, "p50": 50, "p95": 110, "p99": 110, "max": 110,
    "gt33": 4, "gt50": 2, "gt100": 1}
header = "ticks,event,duration,number,value\n0,frequency,0,1,1000\n"
with tempfile.TemporaryDirectory() as d:
    root = Path(d)
    (root/"player0.csv").write_text(header+"""17000,switch,0,3,2
17020,relay_signal,0,3,0
17110,clock,0,4,0
17200,clock,0,3,0
17300,dropped,0,2,0
truncated
""", encoding="ascii")
    (root/"player1.csv").write_text(header+"""9950,menu_key,0,0,0
10000,menu,0,0,0
10090,publish,6,8,1048576
10100,ack,10,8,0
10400,request,0,0,0
10410,close,0,0,0
10440,publish,5,9,1024
10450,ack,10,9,0
11000,game_gpu,0,97500,-1
11000,game_cpu_us,0,0,3000000
12000,game_cpu_us,0,0,4500000
12000,system_cpu,0,0,94475
12000,game_write,0,12,1048576
12000,desktop,0,56,2097152
12000,desktop_cpu_us,0,1,50000
13000,desktop_cpu_us,0,1,150000
14000,desktop_cpu_us,0,2,4500000
11500,web_gpu,0,-1,5242880
12000,web_gpu,0,3500,4194304
12900,media_key,0,1,0
12940,media_key,0,2,0
13000,switch,0,1,1
13500,switch,0,2,2
13600,clock,0,2,0
""", encoding="ascii")
    (root/"world0.csv").write_text(header+"""9850,epoch,0,1,0
9901,render,1,1,0
9917,render,1,1,0
9995,render,4,1,0
10094,texture_load,2,8,4
10103,render,3,1,0
11500,device,0,1,0
12101,render,1,1,0
16001,render,1,2,0
16034,render,1,2,0
""", encoding="ascii")
    (root/"world1.csv").write_bytes(b'')
    out = trace(root)
    times, player = out["timings"], out["channels"]["player"]
    assert out["invalidRows"] == 1 and player["rowsDropped"] == 2
    assert times["switchToClock"]["n"] == 2 and times["switchToClock"]["max"] == 200
    assert times["publishToUpload"]["max"] == 4 and times["menuToNextAck"]["max"] == 100
    assert "requestToNextAck" not in times
    assert times["menuKeyToReveal"]["max"] == 50 and times["mediaKeyToSwitch"]["max"] == 60
    assert times["renderInterval"]["n"] == 4 and times["renderInterval"]["max"] == 109
    assert out["windows"][0]["event"] == "epoch" and out["windows"][1]["event"] == "menu"
    assert out["windows"][1]["publish"] == [0, 2] and out["windows"][1]["game_gpu"] == [[1000, 97500, -1]]
    assert len(out["spikes"]) == 1 and out["spikes"][0]["ms"] == 109
    assert player["gameGpuBusyPercent"]["max"] == 97.5 and not player["gameGpuDedicatedMiB"]
    assert player["gameCores"]["max"] == 1.5
    assert player["systemCpuPercent"]["max"] == 94.475 and player["gameWriteMiB"] == 1
    assert player["gameWriteOps"] == 12 and player["desktopMiB"]["max"] == 2
    assert player["desktopHandles"]["max"] == 56 and player["desktopCores"]["max"] == .1
    assert player["desktopCores"]["n"] == 1 and out["windows"][1]["system_cpu"] == [[2000,0,94475]]
    assert player["webGpuBusyPercent"]["n"] == 1 and player["webGpuDedicatedMiB"]["max"] == 5
    print("PASS trace rotation, interrupted rows, paired actions, frame gaps, epoch/device boundaries, GPU availability")

examine = runpy.run_path(str(Path(__file__).with_name("test-perf-timeline.py")))["examine"]
with tempfile.TemporaryDirectory() as d:
    root = Path(d)
    source = """scene,kind,view,start_ms,end_ms
test,queue,0,-0.01,0
test,gap,0,0,33.3
test,queue,0,30.3,33.3
test,gap,0,33.3,73.3
test,queue,0,68.3,73.3
test,bind,0,32,35
test,ready,0,33.3,33.3
test,created,1,39,39
test,created,2,41,41
test,disposed,1,73.3,73.3
"""
    def measure(rows, ui=(33.3,40), enqueue=(.01,3,5)):
        stage = dict(name="test",ui=ui,enqueue=enqueue)
        (root/"timeline.csv").write_text(rows, encoding="ascii")
        (root/"result.json").write_text(json.dumps(dict(version="fixture",sha256="test",scene=[stage])), encoding="ascii")
        return examine(root)["scenes"]["test"]

    report = measure(source)
    assert report["ui"]["gt33"] == 1 and report["overlap"] == dict(created=1,bind=1,disposed=1)
    slow, = report["longIntervals"]
    assert (slow["untilPost"],slow["untilDispatch"],slow["preGap"]) == (35,5,0)
    early, = measure(source.replace(",68.3,",",32.3,"), enqueue=(.01,3,41))["longIntervals"]
    assert (early["untilPost"],early["untilDispatch"],early["preGap"]) == (0,40,1)
    for invalid in (
        (source.replace("test,queue,0,68.3,73.3\n",""),),
        (source.replace("33.3,73.3","32.3,72.3"),),
        (source.replace(",32,35",",35,32"),),
        (source.replace(",32,35",",32,inf"),),
        (source.replace(",32,35",",nan,35"),),
        (source.replace("test,created","other,created"),),
        (source,(33.3,float("nan"))),
        (source,(33.3,40),(.01,3,10)),
    ):
        try:
            measure(*invalid)
        except ValueError:
            continue
        raise AssertionError("Accepted inconsistent timeline")
    print("PASS timeline threshold, overlapping events, reader preemption and eight malformed inputs")
