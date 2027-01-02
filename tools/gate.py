#!/usr/bin/env python3
"""May this version of Rupture be published, as far as its speed goes? It judges from the raw numbers of every run, never from a verdict somebody wrote down.

    python3 tools/gate.py record unity|godot --before COMMIT   keeps what tools/bench.sh ENGINE --against OLD.app --record measured, in speed/ENGINE.json
    python3 tools/gate.py check [--public FOLDER] [--report FILE]
                                                               the verdict, for this workspace, or for the public copy that is in FOLDER

It ends with 0 if nothing got slower, with 4 if something did or the check itself was changed (the owner has to be shown that by name before approving the
release), and with 1 if it cannot tell: a measurement that is missing, of other code, incomplete or not believable. Only the owner approves a release,
on GitHub; see speed/README.md. An error in here is never a yes.
"""
import datetime
import glob
import hashlib
import json
import math
import os
import re
import statistics
import subprocess
import sys

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ENGINES = {'unity': 'Unity', 'godot': 'Godot'}
LEAST_RUNS = 5
# What must be there. Leaving one out, or allowing more, is a change of the check, and is shown to the owner as one.
SCENES = {
    'unity': {'objects': 'blocks of 30 pieces, all broken at once', 'towers': 'towers of 12 storeys come down', 'street': 'tower comes down, 24 more stand by',
              'marked': 'tower with 500 bullet marks comes down', 'loaded': 'towers with strain, bending and large to small come down', 'struck': 'rubble of towers struck by 15 balls each',
              'house': 'brick houses come down', 'bricks': 'towers all of brick come down', 'mills': 'brick mills come down', 'foot': 'brick mills lose the foot of a wall',
              'wall': 'brick walls get one blow', 'balls': 'brick walls get 15 heavy balls each', 'layers': 'walls in layers get one blow',
              'first': 'brick walls that stood a while get their first blow', 'firstlayers': 'walls in layers that stood a while get their first blow'},
    'godot': {'objects': 'blocks of 30 pieces, all broken at once', 'towers': 'towers of 12 storeys come down', 'street': 'tower comes down, 24 more stand by',
              'marked': 'tower with 500 bullet marks comes down', 'loaded': 'towers with strain, bending and large to small come down', 'struck': 'rubble of towers struck by 15 balls each',
              'house': 'brick houses come down', 'wall': 'brick walls get one blow', 'first': 'brick walls that stood a while get their first blow'},
}
# How many at once, for each scene; and what the published version cannot do, so that there is nothing to compare it with.
COUNTS = {'objects': ('10', '100', '200'), 'street': ('1',), 'marked': ('1',)}
NEW_THINGS = {'unity': (), 'godot': ()}
# The longest the first blow may take, ms, however long it took before (the owner, 2027-01-01): its own frame and those in which the first rubble meets the wall. Longer, and nothing is published.
MOST = {'unity': {'first': {'1': 9, '4': 40}, 'firstlayers': {'1': 16, '4': 85}}, 'godot': {}}
FIRST = {'unity': 'first_ms', 'godot': 'break_ms'}
# A time counts as slower when it grew by more than this share and by more than this many ms: what two measurements of one and the same program differ by (speed/README.md).
LIMITS = {'mean_ms': ('average frame', 0.05, 0.1), 'one_percent_worst_ms': ('slowest 1 % of frames', 0.10, 0.8), 'worst_ms': ('slowest frame', 0.15, 1.8),
          'standing_ms': ('standing still', 0.10, 0.1)}
OFF = re.compile(r'^(|0f?|0\.0f?|false|null|default|"")$')


class Blocked(Exception):
    """It cannot tell, so the answer is no."""


def git(repository, *words):
    return subprocess.run(['git', *words], cwd=os.path.join(HERE, repository), check=True, capture_output=True).stdout.decode()


def fingerprint(engine):
    return subprocess.run([sys.executable, os.path.join(HERE, 'tools/speed-files.py'), engine], check=True, capture_output=True).stdout.decode().strip()


def noise(engine):
    """How far two measurements of the same program lie apart: the old version's runs, the even ones against the odd ones, and off against old where both do the same."""
    with open(os.path.join(HERE, 'speed', engine + '.json')) as f: kept = json.load(f)
    apart = {column: [] for column in LIMITS}
    for name in ('new', 'old'):
        for scene, runs in kept[name].items():
            for e in compared(scene, runs[::2], runs[1::2]):
                column = next(c for c, limit in LIMITS.items() if limit[0] == e['what'])
                apart[column].append((abs(e['now'] / e['was'] - 1) if e['was'] else 0.0, abs(e['now'] - e['was']), e['where']))
    for column, all_of_it in apart.items():
        shares, times = sorted(a[0] for a in all_of_it), sorted(a[1] for a in all_of_it)
        over = [a[2] for a in all_of_it if a[0] > LIMITS[column][1] and a[1] > LIMITS[column][2]]
        print(f'{LIMITS[column][0]}: half within {statistics.median(shares):.1%}, 9 of 10 within {shares[int(len(shares) * 0.9)]:.1%} or {times[int(len(times) * 0.9)]:.2f} ms, at most {shares[-1]:.1%}; over the limit: {", ".join(over) or "none"}')


def rows(path):
    with open(path) as f: lines = [line.strip().split(',') for line in f if line.strip()]
    return {line[0]: dict(zip(lines[0], line)) for line in lines[1:]}


def runs_in(folder):
    """The raw tables of every run in a folder: scene, then a list with one table for each run."""
    found = {}
    for path in sorted(glob.glob(os.path.join(folder, '*', '*.csv'))):
        kept = {count: {c: row[c] for c in (*LIMITS, 'break_ms', 'median_ms', 'first_ms', 'pieces', 'checksum') if c in row} for count, row in rows(path).items()}
        found.setdefault(os.path.basename(path)[:-4], []).append(kept)
    return found


def code(repository, engine, commit=None):
    """The files that hold settings, with their text: of a commit, or of a folder as it is (the public copy, where both engines stand side by side)."""
    wanted = re.compile(r'^(Runtime/.*\.cs|Editor/AddedByHand\.cs)$' if engine == 'unity' else r'^addons/rupture/(nodes|editor)/.*\.cs$')
    if commit:
        for name in git(engine, 'ls-tree', '-r', '--name-only', commit).split('\n'):
            if wanted.search(name): yield name, git(engine, 'show', f'{commit}:{name}')
        return
    top = os.path.join(repository, engine)
    for at, _, files in os.walk(top):
        for file in files:
            name = os.path.relpath(os.path.join(at, file), top)
            if wanted.search(name):
                with open(os.path.join(top, name), encoding='utf-8-sig') as f: yield name, f.read()


def defaults(files):
    """Every setting with what it is when nobody touched it: from the fields and properties in the code, and from what the Editor sets as something is added by hand."""
    found = {}
    for name, text in files:
        kind = os.path.basename(name).split('.')[0]
        for one in re.finditer(r'(?m)^\s*(?:\[[^\n]*\]\s*)*(?:public|const|internal const) (?!static|class|event|override|const)[\w<>\[\].]+ (\w+)(?: \{ get; set; \})?(?: = ([^;\n]+))?(?:;|$)', text):
            found[f'{kind}.{one[1]}'] = (one[2] or '').strip()
        if re.search(r'(^|/)[Ee]ditor/', name):      # (what a menu or a button switches on for the person)
            for one in re.finditer(r'\.(\w+) = true;|\.Set\("(\w+)", true\)', text): found[f'{kind}, sets {one[1] or one[2]}'] = 'true'
    return found


def switched_on(old, new):
    """What is on by default now and was not, or is another number than it was."""
    if not old or not new: raise Blocked('the settings of one of the two versions cannot be read')
    # (A number that came with a new switch is measured with that switch.)
    return [[name, old.get(name, 'did not exist'), value] for name, value in sorted(new.items())
            if value == 'true' and old.get(name) != 'true' or name in old and old[name] != value and not (OFF.match(value) and OFF.match(old[name]))]


def record(engine, before):
    made = os.path.join(HERE, '.bench', engine)
    about = {'engine': engine, 'date': datetime.date.today().isoformat(), 'files': fingerprint(engine), 'before': git('unity' if engine == 'unity' else 'godot', 'rev-parse', before).strip(),
             'machine': subprocess.run(['sysctl', '-n', 'machdep.cpu.brand_string'], check=True, capture_output=True).stdout.decode().strip(), 'screen': '1920 x 1080',
             'new': runs_in(f'{made}/new'), 'old': runs_in(f'{made}/old'), 'off': {os.path.basename(f): runs_in(f) for f in sorted(glob.glob(f'{made}/off/*'))}}
    os.makedirs(os.path.join(HERE, 'speed'), exist_ok=True)
    with open(os.path.join(HERE, 'speed', engine + '.json'), 'w') as f:
        json.dump(about, f, indent=1)
        f.write('\n')
    print(f'speed/{engine}.json: {sum(len(r) for r in about["new"].values())} runs of the new version, {sum(len(r) for r in about["old"].values())} of the old')


def believable(where, scene, runs):
    """Whether these are runs of a program that really ran."""
    if len(runs) < LEAST_RUNS: raise Blocked(f'{where}: {len(runs)} runs, {LEAST_RUNS} are needed')
    for run in runs:
        if set(run) != set(COUNTS.get(scene, ('1', '4'))): raise Blocked(f'{where}: a run with {", ".join(run) or "nothing"} at once, not with {", ".join(COUNTS.get(scene, ("1", "4")))}')
    for count in runs[0]:
        for column in LIMITS:
            values = [float(run[count][column]) for run in runs]
            if not all(math.isfinite(v) and v < 10_000 for v in values): raise Blocked(f'{where}, {count}: {column} is not a time')
            if min(values) <= 0 and column != 'standing_ms': raise Blocked(f'{where}, {count}: {column} is not a time')
            if column == 'mean_ms' and len(set(values)) == 1: raise Blocked(f'{where}, {count}: every run took exactly as long, which no real run does')
        for run in runs:
            if not float(run[count]['mean_ms']) <= float(run[count]['one_percent_worst_ms']) <= float(run[count]['worst_ms']): raise Blocked(f'{where}, {count}: its slowest frame is quicker than its average')


def quickest(runs, count, column):
    """(Two runs do the same work, so what makes one of them slower is another program: the middle of the three quickest counts.)"""
    return statistics.median(sorted(float(run[count][column]) for run in runs)[:3])


def compared(where, now, was):
    for count in now[0]:
        for column, (name, share, least) in LIMITS.items():
            a, b = quickest(now, count, column), quickest(was, count, column)
            slower = a > b * (1 + share) and a - b > least
            yield {'where': f'{count} {where}' if count != '1' else where, 'what': name, 'was': b, 'now': a, 'slower': slower, 'quicker': b > a * (1 + share) and b - a > least}


def judge(kept, engine, changed_defaults, switches):
    """What got slower, what is measured for the first time, and everything that was compared."""
    if kept['engine'] != engine: raise Blocked(f'speed/{engine}.json is of {kept["engine"]}')
    slower, first, every = [], [], []
    for scene, words in SCENES[engine].items():
        if scene not in kept['new']: raise Blocked(f'{ENGINES[engine]}: {scene} ({words}) was not measured')
        now, was = kept['new'][scene], kept['old'].get(scene)
        believable(f'{engine} {scene}', scene, now)
        for count, most in MOST[engine].get(scene, {}).items():
            took = quickest(now, count, FIRST[engine])
            if not took <= most: raise Blocked(f'{ENGINES[engine]}, {count} {words}: the first blow takes {took:.1f} ms, and {most} is the most it may take')
        if was is None:
            if scene not in NEW_THINGS[engine]: raise Blocked(f'{ENGINES[engine]}: {scene} ({words}) was not measured with the published version')
            first += [f'{ENGINES[engine]}, {count} {words}: {quickest(now, count, "mean_ms"):.1f} ms on average, {quickest(now, count, "worst_ms"):.0f} ms the slowest frame' for count in now[0]]
            continue
        believable(f'{engine} {scene}, old', scene, was)
        every += compared(f'{ENGINES[engine]}, {words}', now, was)
    measured = {name.split('=')[0]: scenes for name, scenes in kept['off'].items()}
    for name, old, new in changed_defaults:
        setting = re.split(r'[. ]', name)[-1]
        same = next((m for m in measured if m.lower().replace('_', '') == setting.lower().replace('_', '')), None)
        if not same or not measured[same]: raise Blocked(f'{name} is {new} when nobody touches it (it was: {old or "off"}), and what that costs was not measured (tools/speed-switches.txt)')
    for line in switches:
        of, setting, *scenes = line.split()
        missing = [] if of != engine else [scene for scene in scenes if scene not in kept['off'].get(setting, {})]
        if missing: raise Blocked(f'{ENGINES[engine]}: {", ".join(missing)} not measured with {setting}')
    for setting, scenes in kept['off'].items():
        for scene, off in scenes.items():
            believable(f'{engine} {scene} with {setting}', scene, off)
            every += compared(f'{ENGINES[engine]}, {SCENES[engine][scene]}, against {setting}', kept['new'][scene], off)
    return [e for e in every if e['slower']], first, every


def changed_rules(root, public):
    """Which files of the check itself are not those of the last release that was approved: its limits, its scenes and its code."""
    names = ('tools/gate.py', 'tools/bench.sh', 'tools/bench-build.sh', 'tools/speed-files.py', 'tools/speed-switches.txt', '.github/workflows/release.yml')
    changed = []
    for name in names:
        # (On GitHub this program is itself the one of the last release, and judges a copy beside it. Here, that is what main holds.)
        try: was = open(os.path.join(HERE, name), 'rb').read() if public else subprocess.run(['git', 'show', f'main:{name}'], cwd=HERE, check=True, capture_output=True).stdout
        except (OSError, subprocess.CalledProcessError): was = None
        at = os.path.join(root, name)
        now = open(at, 'rb').read() if os.path.exists(at) else None
        if now != was: changed.append(name)
    return changed


def content(folder):
    """Everything in the public copy but the numbers themselves, as one number."""
    whole = hashlib.sha256()
    for at, folders, files in os.walk(folder):
        folders[:] = sorted(f for f in folders if f != '.git')
        for name in sorted(files):
            path = os.path.join(at, name)
            short = os.path.relpath(path, folder)
            if short == os.path.join('speed', 'content.txt'): continue
            with open(path, 'rb') as f: whole.update(f'{short}\0{hashlib.sha256(f.read()).hexdigest()}\n'.encode())
    return whole.hexdigest()


def table(lines):
    return ['| Where | What | Was | Now | Change |', '| --- | --- | --- | --- | --- |'] + [
        f'| {e["where"]} | {e["what"]} | {e["was"]:.2f} ms | {e["now"]:.2f} ms | {e["now"] / e["was"] - 1:+.0%} |' for e in lines]


def check(public):
    """The report and the number to end with."""
    root = public or HERE
    slower, first, every, about = [], [], [], []
    for engine in ENGINES:
        path = os.path.join(root, 'speed', engine + '.json')
        if not os.path.exists(path): raise Blocked(f'{ENGINES[engine]}: nothing was measured (speed/{engine}.json is not there)')
        with open(path) as f: kept = json.load(f)
        if not public and kept['files'] != fingerprint(engine): raise Blocked(f'{ENGINES[engine]}: what was measured is not this code. Measure again')
        # (On GitHub: against the code of the last release that was approved, which this program is a part of. Not against what the numbers say they are of.)
        old = defaults(code(HERE, engine) if public else code(None, engine, kept['before']))
        with open(os.path.join(root, 'tools/speed-switches.txt')) as f: switches = [line for line in f if line.strip() and not line.startswith('#')]
        s, f_, e = judge(kept, engine, switched_on(old, defaults(code(root, engine) if public else code(None, engine, 'HEAD'))), switches)
        slower += s; first += f_; every += e
        about.append(f'{ENGINES[engine]}: measured on {kept["date"]}, {kept["machine"]}, {kept["screen"]}, against {kept["before"][:7]}')
    if public:
        with open(os.path.join(root, 'speed', 'content.txt')) as f: said = f.read().strip()
        if said != content(root): raise Blocked('what is here is not what was measured: something was changed after it')
    changed = changed_rules(root, public)
    text = []
    if slower: text += [f'## {len(slower)} numbers got SLOWER', '', 'Approving this release approves these slowdowns.', '', *table(slower), '']
    if changed: text += ['## The speed check itself was changed', '', 'These files are not those of the last release that was approved: ' + ', '.join(changed), '']
    if not text: text = ['## Nothing got slower', '']
    if first: text += ['### Measured for the first time', '', *[f'- {line}' for line in first], '']
    text += [f'### All {len(every)} numbers', '', *table(every), '', *[f'- {a}' for a in about], '']
    return '\n'.join(text), 4 if slower or changed else 0


def main():
    words = sys.argv[1:]
    given = lambda name: words[words.index(name) + 1] if name in words else None
    if words[:1] == ['record']: record(words[1], given('--before') or sys.exit('--before COMMIT: which version is it compared with?')); return 0
    if words[:1] == ['noise']: noise(words[1]); return 0
    if words[:1] != ['check']: print(__doc__); return 2
    try: text, end = check(given('--public'))
    except Exception as wrong:      # (whatever goes wrong in here, the answer is no)
        text, end = f'## NOT ALLOWED\n\n{wrong if isinstance(wrong, Blocked) else f"The check failed: {wrong!r}"}\n', 1
    print(text)
    if given('--report'):
        with open(given('--report'), 'a') as f: f.write(text + '\n')
    return end


if __name__ == '__main__': sys.exit(main())
