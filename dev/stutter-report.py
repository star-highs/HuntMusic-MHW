"""Summarize one local HM-stutter log. Reads only the supplied file."""
import argparse
import json
import re
from bisect import bisect_left, bisect_right
from datetime import datetime, timedelta
from pathlib import Path
from typing import NamedTuple


class Event(NamedTuple):
    us: int
    side: str
    tag: str
    duration: int
    number: int
    value: int


REASON = ("未知", "渲染间隔", "渲染回调", "更新回调", "纹理加载", "界面心跳",
          "异步截图", "比对或写入", "切歌命令")
DURATIONS = ("gap", "render", "sample", "texture_load", "cover_load", "glyph_load",
             "ui_gap", "capture", "compare", "publish", "ack", "bind", "warm_bind",
             "web_probe", "probe")
SAMPLE_KEYS = {"game", "game_cpu", "web", "web_cpu", "system_cpu", "web_gpu_cpu",
               "web_handles", "system_memory", "game_read", "game_write", "web_read", "web_write"}
MARKERS = {"menu_key", "media_key", "menu", "close", "switch", "qq_play", "epoch",
           "device", "warm_create", "warm_ready", "focus", "branch", "relay_signal"}
ROW = re.compile(r"(-?\d{1,20}),(player|world|monitor),([a-z_0-9]{1,32}),(\d{1,20}),(-?\d{1,20}),(-?\d{1,20})", re.ASCII)
COLUMNS = "us,side,event,duration_us,number,value"


def read_log(path):
    limit = 8 * 1024 * 1024
    with path.open("rb") as f:
        raw = f.read(limit + 1)
    if len(raw) > limit:
        raise ValueError("日志超过 8 MiB，请确认文件来源")
    lines = raw.decode("utf-8-sig", errors="replace").splitlines()
    if not lines or lines[0] != "# HuntMusic-MHW stutter 1" or COLUMNS not in lines[:10]:
        raise ValueError("需要 HM-stutter 格式 1 的完整文件头")
    meta = re.search(r"^# version=([0-9a-zA-Z.+-]{1,50}) start=([0-9T:+.\-Z]{1,50}) logical_cpus=(\d{1,5}) ", lines[1])
    if not meta:
        raise ValueError("缺少版本、启动时间或处理器数量")
    start = datetime.fromisoformat(meta[2].replace("Z", "+00:00"))
    rows, skipped = [], 0
    for line in lines[lines.index(COLUMNS) + 1:]:
        if not line or line.startswith("#"):
            continue
        m = ROW.fullmatch(line)
        if not m:
            skipped += 1
            continue
        event = Event(int(m[1]), m[2], m[3], int(m[4]), int(m[5]), int(m[6]))
        if not (-10_000_000 <= event.us <= 366 * 86_400_000_000):
            skipped += 1
            continue
        rows.append(event)
    return meta[1], start, int(meta[3]), rows, skipped


def snapshot(at, values, trigger):
    out = {"offset_s": round((at - trigger) / 1e6, 3)}
    for name, event in values.items():
        v, n = event.value, event.number
        if name == "game":
            out["game_handles"] = n
        elif name == "web":
            out["web_processes"] = n
        elif name == "system_memory":
            out["ram_used_pct"] = n
        if v < 0:
            continue
        if name in ("game", "web"):
            out[name + "_private_MiB"] = round(v / 2**20, 2)
        elif name == "system_memory":
            out["available_MiB"] = round(v / 2**20, 2)
        elif name == "system_cpu":
            out["system_cpu_pct"] = v / 1000
            out["period_ms"] = n
        elif name.endswith("_cpu"):
            out[name + "_cores"] = v / 1000
            if name == "web_cpu":
                out["web_matched_processes"] = n
        elif name == "web_handles":
            out[name] = v
        else:
            out[name + "_bytes"] = v
    return out


def analyze(path):
    version, start, cpus, rows, skipped = read_log(path)
    incidents, tails, context = [], {}, {}
    current = None
    for r in rows:
        if r.side != "monitor":
            continue
        if r.tag == "incident":
            if r.value in context or len(incidents) >= 4096:
                raise ValueError("重复的事件编号或单文件事件过多，请检查是否拼接过日志")
            incidents.append(r)
            current = context[r.value] = {}
        elif r.tag in ("tail", "exit"):
            tails[r.number] = r
            current = None
        elif current is not None:
            if r.tag == "state":
                current.update(branch=r.number, last_source=r.value)
            elif r.tag == "size":
                current.update(width=r.number, height=r.value)
            elif r.tag == "web_age":
                current.update(web_age_ms=r.duration/1000)
    events = sorted(rows, key=lambda e: e.us)
    if not incidents:
        raise ValueError("没有完整的 incident 行，请稍后再复制日志")
    result = {"version": version, "start": start.isoformat(), "logical_cpus": cpus,
              "skipped_lines": skipped, "incidents": []}
    times = [e.us for e in events]
    processed = 0
    for trigger in incidents:
        t = trigger.us
        end = tails.get(trigger.value)
        stop = min(t + 12_000_000, end.us if end else t + 12_000_000)
        first, last = bisect_left(times, t - 9_000_000), bisect_right(times, stop)
        processed += last - first
        if processed > 10 * len(events):
            raise ValueError("日志窗口异常重叠，请使用原始单份记录")
        window = events[first:last]
        reason = trigger.number if 0 < trigger.number < len(REASON) else 0
        peaks, samples, actions = {}, {}, []
        for e in window:
            if e.tag in DURATIONS and e.duration > 0:
                if e.tag not in peaks or e.duration > peaks[e.tag].duration:
                    peaks[e.tag] = e
            if e.side == "monitor" and e.tag in SAMPLE_KEYS:
                samples.setdefault(e.us, {})[e.tag] = e
            if e.tag in MARKERS and abs(e.us - t) <= 2_000_000:
                actions.append({"offset_ms": round((e.us-t)/1000, 1), "tag": e.tag,
                                "number": e.number, "value": e.value})
        local = (start + timedelta(microseconds=t)).isoformat(sep=" ", timespec="milliseconds")
        result["incidents"].append({
            "id": trigger.value, "local": local, "reason": REASON[reason],
            "context": context[trigger.value],
            "trigger_ms": trigger.duration / 1000, "tail": end.tag if end else None,
            "lost": sum(max(0, e.number) for e in window if e.tag == "lost"),
            "frame_intervals": sum(e.number for e in window if e.tag == "frames"),
            "over_33ms": sum(e.value for e in window if e.tag == "frames"),
            "window_peaks": {k: {"ms": v.duration/1000, "offset_ms": (v.us-t)/1000}
                             for k, v in peaks.items()},
            "actions": actions,
            "samples": [snapshot(at, group, t) for at, group in samples.items()]})
    return result


def display(report):
    print(f"v{report['version']}  {len(report['incidents'])} 次事件，跳过 {report['skipped_lines']} 行")
    for d in report["incidents"]:
        label = "" if d["tail"] else "  未收到尾段"
        print(f"\n#{d['id']}  {d['local']}  {d['reason']} {d['trigger_ms']:.1f} ms{label}")
        ctx = d["context"]
        branch = {0:"收起", 1:"本机窗口", 2:"游戏内镜像", 3:"开场"}.get(ctx.get("branch"), "未知")
        source = {1:"网易云", 2:"QQ", 3:"哔哩哔哩"}.get(ctx.get("last_source"), "未记录")
        size = f" {ctx['width']}×{ctx['height']}" if "width" in ctx else ""
        print(f"记录时的菜单状态  {branch}{size}  最近切歌平台  {source}")
        print(f"渲染间隔 {d['frame_intervals']} 次，超过 33.3 ms 的有 {d['over_33ms']} 次，丢弃记录 {d['lost']} 条")
        print("窗口峰值（毫秒）  " + "  ".join(
            f"{k} {v['ms']:.2f} (@{v['offset_ms']:+.0f})" for k, v in d["window_peaks"].items()))
        print("附近操作（毫秒）  " + "  ".join(f"{e['tag']} {e['offset_ms']:+.0f}" for e in d["actions"]))
        for s in d["samples"]:
            cpu = f"{s['system_cpu_pct']:.2f}%" if "system_cpu_pct" in s else "—"
            print(f"  {s['offset_s']:+.2f}s  整机 CPU {cpu}  "
                  f"游戏 / WebView2（逻辑核） {s.get('game_cpu_cores', '—')} / {s.get('web_cpu_cores', '—')}  "
                  f"私有内存（MiB） {s.get('game_private_MiB', '—')} / {s.get('web_private_MiB', '—')}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("file", type=Path)
    parser.add_argument("--json", action="store_true", help="Print machine-readable output")
    options = parser.parse_args()
    try:
        report = analyze(options.file)
    except (ValueError, OSError, OverflowError, IndexError) as error:
        parser.error(str(error))
    if options.json:
        print(json.dumps(report, ensure_ascii=False, indent=2))
    else:
        display(report)
