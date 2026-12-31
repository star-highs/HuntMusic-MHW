"""Summarize offline WebView2 lab runs or one numeric in-game trace.
Use a single build and browser per lab group. No third-party packages.
"""
import argparse
from bisect import bisect_left, bisect_right
from collections import Counter, defaultdict
import csv
import json
import math
from pathlib import Path
from statistics import median


def timing(data):
    data = sorted(data)
    if not data:
        return {}
    def q(p):
        return round(data[math.ceil(p * len(data)) - 1], 3)
    return dict(n=len(data), p50=q(.50), p95=q(.95), p99=q(.99), max=q(1),
                gt33=len(data)-bisect_right(data, 33.3),
                gt50=len(data)-bisect_right(data, 50), gt100=len(data)-bisect_right(data, 100))


def peaks(data):
    if not data:
        return {}
    return dict(n=len(data), start=round(data[0], 3), end=round(data[-1], 3),
                median=round(median(data), 3), max=round(max(data), 3))


def residence(rows):
    def area(group):
        out = {key: peaks([r[key] for r in group]) for key in (
            'live', 'browsers', 'processes', 'renderers', 'gpus',
            'hostPrivateMiB', 'webPrivateMiB', 'handles', 'webHandles')}
        if len(group) >= 2:
            start, end = group[0], group[-1]
            seconds = end['seconds']-start['seconds']
            out['seconds'] = round(seconds, 1)
            out['gc'] = [end['g'+s]-start['g'+s] for s in '012']
            if seconds > 0:
                for key in ('hostMs', 'webMs', 'gpuProcMs'):
                    out[key[:-2]+'Cores'] = round((end[key]-start[key])/seconds/1000, 4)
        return out
    return dict(all=area(rows), first5min=area(rows[:30]), last5min=area(rows[-30:]),
                byMinute=[area(rows[i:i+6]) for i in range(0, len(rows)-5, 6)])


def lab(paths):
    runs = [json.loads(p.read_text(encoding='utf-8-sig')) for p in paths]
    groups = defaultdict(list)
    out = {'runs': len(runs)}
    for field in ('version', 'browser', 'cores', 'sha256', 'qhd', 'light'):
        values = {r.get(field) for r in runs}
        if len(values) != 1:
            raise ValueError('Different '+field+' in this group. Compare separate reports.')
        out[field] = values.pop()
    for run in runs:
        for scene in run.get('scene', run.get('assets', [])):
            groups[scene['name']].append(scene)
    out['residency'] = [residence(r['residency']) for r in runs if r.get('residency')]
    out['scenes'] = summaries = {}
    for name, rows in groups.items():
        if 'samples' in rows[0]:
            summaries[name] = dict(runs=len(rows), samples=timing(t for r in rows for t in r['samples']),
                                   bytes=sum(r['bytes'] for r in rows))
            continue
        total = sum(r['ms'] for r in rows)
        item = summaries[name] = dict(runs=len(rows), ms=round(total, 2))
        if name == 'cold':
            if len({r.get('splash') for r in rows}) > 1:
                raise ValueError('Compare -Animation cold runs separately.')
            item['opening'] = timing(r['ms'] for r in rows)
            item['splash'] = rows[0].get('splash')
            continue
        for key in ('dirty', 'imgs', 'bytes', 'created', 'qqPages', 'switches', 'allocated'):
            item[key] = sum(r[key] for r in rows)
        item['gc'] = [sum(r['gc'][i] for r in rows) for i in range(3)]
        for key in ('hostCPU', 'webCPU', 'uiCPU', 'gpuProcessCPU', 'systemCPU'):
            if all(key in r for r in rows):
                item[key] = round(sum(r[key]*r['ms'] for r in rows)/total, 3)
        for key in ('peakLive', 'browsers', 'processes', 'renderers', 'gpus', 'hostPrivateMiB',
                    'webPrivateMiB', 'handles', 'webHandles'):
            item[key] = max(r[key] for r in rows)
        for key in ('open', 'clock', 'input', 'ui', 'enqueue', 'raf', 'decode', 'latestPulse'):
            item[key] = timing(t for r in rows for t in r.get(key, ()))
        item['perRun'] = [
            dict(ms=round(r['ms']), dirty=r['dirty'], imgs=r['imgs'], created=r['created'],
                 hostCPU=r['hostCPU'], webCPU=r['webCPU'], systemCPU=r.get('systemCPU'),
                 **{key: timing(r[key]) for key in ('clock', 'open', 'input', 'ui', 'raf')})
            for r in rows]
    return out


# Input is a directory for just one pid and process start. Never accept arbitrary
# columns as output labels, even from a file submitted by a third party.
TAGS = set("""frequency dropped gc thread_us game game_cpu_us web web_cpu_us game_gpu web_gpu
system_cpu game_write desktop desktop_cpu_us glyph_error cover_error texture_error
web_gpu_cpu_us web_probe branch display menu menu_key media_key close request ack capture compare
publish splash warm_create player_create warm_dispose warm_request warm_navigate
warm_ready qq_play relay_empty relay_full relay_signal clock switch epoch device
sample render glyph_load glyph_prepare texture_load verse cover_prepare cover_load""".split())


def records(root):
    if root.is_file():
        root = root.parent
    channels = {}
    frequencies = set()
    invalid = 0
    for side in ('player', 'world'):
        events = defaultdict(list)
        for i in range(2):
            f = root/(side+str(i)+'.csv')
            if not f.is_file() or not f.stat().st_size:
                continue
            with f.open(encoding='utf-8-sig', newline='') as stream:
                reader = csv.reader(stream)
                if next(reader, None) != ['ticks', 'event', 'duration', 'number', 'value']:
                    raise ValueError('Unexpected CSV format in '+f.name)
                for row in reader:
                    try:
                        t, tag, elapsed, n, v = row
                        t, elapsed, n, v = map(int, (t, elapsed, n, v))
                        if t < 0 or elapsed < 0 or tag not in TAGS:
                            raise ValueError
                        if tag == 'frequency':
                            frequencies.add(v)
                        events[tag].append((t, elapsed, n, v))
                    except ValueError:
                        invalid += 1
        if events:
            for group in events.values():
                group.sort()
            channels[side] = events
    if len(frequencies) != 1 or min(frequencies) < 1:
        raise ValueError('Need one trace session containing a valid Stopwatch frequency.')
    return channels, frequencies.pop(), invalid


def trace(root):
    chans, hz, invalid = records(root)
    p = chans.get('player', defaultdict(list))
    w = chans.get('world', defaultdict(list))
    out = dict(frequency=hz, invalidRows=invalid, channels={}, timings={})
    ms = lambda t: t*1000/hz
    def add(tag, data):
        values = timing(data)
        if values:
            out['timings'][tag] = values

    for side, events in chans.items():
        data = out['channels'][side] = {
            'events': {k: len(v) for k, v in sorted(events.items())},
            'rowsDropped': sum(row[2] for row in events['dropped']),
            'gc': [],
            'threadCores': {},
        }
        for gen in (0, 1, 2):
            seq = [v for _, _, n, v in events['gc'] if n == gen]
            data['gc'].append(seq[-1]-seq[0] if seq else None)
        for tag in ('capture', 'compare', 'ack', 'publish', 'splash', 'web_probe',
                    'sample', 'render', 'glyph_prepare', 'glyph_load', 'texture_load', 'cover_prepare', 'cover_load',
                    'glyph_error','texture_error','cover_error'):
            add(tag, (ms(elapsed) for t, elapsed, n, v in events[tag]))
        def cores(rows, generation=False):
            return peaks([(v-u)*hz/(t-s)/1e6 for (s, _, prev, u), (t, _, current, v)
                          in zip(rows, rows[1:]) if t>s and v>=u and (not generation or prev==current)])
        for ident in sorted({r[2] for r in events['thread_us']}):
            data['threadCores'][ident] = cores([r for r in events['thread_us'] if r[2] == ident])
        for tag, key in (('web_cpu_us', 'webCores'), ('web_gpu_cpu_us', 'webGpuProcessCores'),
                         ('game_cpu_us', 'gameCores')):
            if events[tag]:
                data[key] = cores(events[tag])
        for tag in ('game', 'web'):
            if events[tag]:
                data[tag+'MiB'] = peaks([r[3]/1048576 for r in events[tag]])
            gpu = events[tag+'_gpu']
            if gpu:
                data[tag+'GpuBusyPercent'] = peaks([n/1000 for _, _, n, _ in gpu if n >= 0])
                data[tag+'GpuDedicatedMiB'] = peaks([v/1048576 for _, _, _, v in gpu if v >= 0])
        for key, tag in (('gameHandles', 'game'), ('webProcesses', 'web'), ('webHandles', 'web_cpu_us')):
            if events[tag]:
                data[key] = peaks([r[2] for r in events[tag]])
        if events['system_cpu']:
            data['systemCpuPercent'] = peaks([r[3]/1000 for r in events['system_cpu'] if 0<=r[3]<=100000])
        if events['game_write']:
            data['gameWriteMiB'] = round(sum(r[3] for r in events['game_write'])/1048576, 3)
            data['gameWriteOps'] = sum(r[2] for r in events['game_write'])
        if events['desktop']:
            data['desktopMiB'] = peaks([r[3]/1048576 for r in events['desktop']])
            data['desktopHandles'] = peaks([r[2] for r in events['desktop']])
            data['desktopCores'] = cores(events['desktop_cpu_us'], True)
    for key in ('texture_load', 'glyph_load', 'cover_load'):
        if w[key]:
            out[key+'_count'] = peaks([r[3] for r in w[key]])
    out['jpegMiB'] = round(sum(r[3] for r in p['publish'])/1048576, 3)
    out['duplicates'] = sum(r[3] for r in p['compare'])
    out['qqModes'] = dict(Counter(r[3] for r in p['qq_play']))
    out['branches'] = dict(Counter(r[2] for r in p['branch']))

    # Pair by ticket, never pair a later track's clock with this switch.
    def paired(starts, ends, timeout):
        finish = defaultdict(list)
        for t, _, n, _ in ends:
            finish[n].append(t)
        for t, _, n, _ in starts:
            seq = finish[n]
            index = bisect_left(seq, t)
            if index < len(seq) and seq[index]-t <= timeout*hz:
                yield ms(seq[index]-t)
    add('switchToClock', paired(p['switch'], p['clock'], 13))
    add('switchToRelaySignal', paired(p['switch'], p['relay_signal'], 13))
    add('publishToUpload', paired(p['publish'], w['texture_load'], 3))
    def consecutive(trigger, response, timeout):
        seq = [r[0] for r in response]
        for i, (t, *_) in enumerate(trigger):
            j = bisect_left(seq, t)
            if j == len(seq) or seq[j]-t > timeout*hz:
                continue
            if i+1 == len(trigger) or seq[j] < trigger[i+1][0]:
                yield ms(seq[j]-t)
    add('menuKeyToReveal', consecutive([r for r in p['menu_key'] if r[2] == 0], p['menu'], 5))
    add('mediaKeyToSwitch', consecutive(p['media_key'], p['switch'], 2))
    # Acknowledgment of the first newly published frame is only a proxy for
    # display latency. Do not count a stale image from before the action.
    writes = [t-elapsed for t, elapsed, n, _ in p['publish']]
    ack_by_id = {n: t for t, _, n, _ in p['ack']}
    barriers = sorted(r[0] for tag in ('menu', 'request', 'close') for r in p[tag])
    for tag in ('menu', 'request'):
        delays = []
        for t, *_ in p[tag]:
            i = bisect_left(writes, t)
            if i == len(writes):
                continue
            target = ack_by_id.get(p['publish'][i][2], 0)
            j = bisect_right(barriers, t)
            if 0 < target-t <= 10*hz and (j == len(barriers) or target < barriers[j]):
                delays.append(ms(target-t))
        add(tag+'ToNextAck', delays)

    # Render callbacks measure cadence of this hook, not GPU present times.
    # Epoch changes and renderer resets separate neighboring samples.
    resets = sorted(r[0] for tag in ('device', 'epoch') for r in w[tag])
    gaps, times = [], []
    prev = None
    for t, elapsed, n, _ in w['render']:
        start = t-elapsed
        group = (n, bisect_right(resets, start))
        if prev and group == prev[1] and start > prev[0]:
            times.append(start)
            gaps.append(ms(start-prev[0]))
        prev = (start, group)
    add('renderInterval', gaps)
    if times:
        windows = out['windows'] = []
        sequences = {tag: [r[0] for r in ch[tag]]
                     for ch, tags in ((p, ('publish', 'capture', 'warm_create', 'relay_empty', 'relay_full', 'switch')),
                                      (w, ('texture_load', 'cover_load', 'glyph_load', 'verse'))) for tag in tags}
        branches = [r[0] for r in p['branch']]
        resources = {tag: [r[0] for r in p[tag]] for tag in
                     ('game', 'web', 'game_gpu', 'web_gpu', 'system_cpu', 'game_write', 'desktop',
                      'desktop_cpu_us', 'game_cpu_us', 'web_cpu_us')}
        def window(t, tag, n):
            a, b = t-5*hz, t+5*hz
            i, j, k = (bisect_left(times, point) for point in (a, t, b))
            if i == k:
                return None
            row = dict(event=tag, number=n, tick=t, before=timing(gaps[i:j]), after=timing(gaps[j:k]))
            branch = bisect_right(branches, t)-1
            if branch >= 0:
                row['branch'] = p['branch'][branch][2]
            for label, seq in sequences.items():
                mid = bisect_left(seq, t)
                row[label] = [mid-bisect_left(seq, a), bisect_left(seq, b)-mid]
            for label, seq in resources.items():
                # Relative ms, number and value have exactly the CSV units.
                rows = p[label][bisect_left(seq, a):bisect_left(seq, b)]
                if rows:
                    row[label] = [[round(ms(at-t)), number, value] for at, _, number, value in rows]
            return row
        for tag in ('epoch', 'menu', 'request', 'switch'):
            for t, _, n, _ in (w if tag == 'epoch' else p)[tag]:
                row = window(t, tag, n)
                if row:
                    windows.append(row)
        windows.sort(key=lambda row: row['tick'])
        # Keep one worst interval per five seconds for stalls away from actions.
        # All long intervals still count towards the main distribution.
        spikes = {}
        for t, gap in zip(times, gaps):
            if gap > 33.3:
                slot = (t-times[0])//(5*hz)
                if slot not in spikes or gap > spikes[slot][1]:
                    spikes[slot] = t, gap
        out['spikes'] = [dict(window(t, 'renderInterval', 0), ms=round(gap, 3)) for t, gap in spikes.values()]
    return out


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('paths', nargs='+', type=Path, help='result.json files, lab directories, or one performance session')
    parser.add_argument('--json', type=Path, help='also save the complete numeric summary with per-event windows')
    args = parser.parse_args()
    paths = [p/'result.json' if p.is_dir() and (p/'result.json').is_file() else p for p in args.paths]
    if all(p.suffix.lower() == '.json' for p in paths):
        obj = lab(paths)
        print(obj['version'], obj['browser'], obj['runs'], 'run(s)')
        print('stage                 JPEG  host  web   metric     n   p50   p95   p99   max    >33.3 / >50 / >100 ms')
        for name, row in obj['scenes'].items():
            for key in ('opening', 'open', 'clock', 'input', 'ui', 'enqueue', 'raf', 'decode', 'samples'):
                value = row.get(key)
                if value:
                    print(f"{name:<21} {row.get('imgs',0):4} {row.get('hostCPU',0):5.2f} {row.get('webCPU',0):5.2f}"
                          f" {key:<7} {value['n']:5} {value['p50']:5.1f} {value['p95']:5.1f} {value['p99']:5.1f}"
                          f" {value['max']:6.1f} {value['gt33']:5} {value['gt50']:5} {value['gt100']:5}")
        for item in obj['residency']:
            print('residency', json.dumps(item['all']))
    elif len(paths) == 1:
        obj = trace(paths[0])
        print(json.dumps({k: v for k, v in obj.items() if k not in ('windows', 'spikes')}, indent=2))
        print(len(obj.get('windows', [])), 'event windows,', len(obj.get('spikes', [])),
              'spike windows. Pass --json PATH to save details.')
    else:
        parser.error('Keep game sessions separate from each other and from lab runs.')
    if args.json:
        args.json.write_text(json.dumps(obj, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


if __name__ == '__main__':
    main()
