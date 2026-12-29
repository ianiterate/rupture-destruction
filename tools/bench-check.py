#!/usr/bin/env python3
"""Compares runs of Rupture's benchmark with a reference. Used by tools/bench.sh.

    python3 tools/bench-check.py RUNS REFERENCE [--keep]

Two runs do exactly the same work, so what makes one of them slower is another program: of every time the quickest run counts, of the rest
the middle one. RUNS holds a folder for each run, with a table for each case (objects.csv, towers.csv...); REFERENCE holds the same tables, or
such folders. Ends with 1 if something is slower, or does more, than it may, and with 2 if there is nothing to compare a case with. --keep makes the runs the reference, for the cases that were measured.
"""
import csv
import datetime
import glob
import json
import os
import platform
import statistics
import subprocess
import sys

KINDS = {'objects': 'blocks of 30 pieces, all broken at once', 'towers': 'towers of 12 storeys, brought down whole', 'street': 'tower brought down, 24 more standing by',
         'marked': 'tower with 500 bullet marks, brought down', 'loaded': 'towers with strain, bending and large to small, brought down',
         'struck': 'fallen towers whose rubble breaks again, struck by 15 balls each'}
# (The graphics card turns its own speed up and down with the work, so its time says less than the others.)
# What is compared: the column, its name, by which share it may grow, and by how much it must have grown to count at all.
TIMES = [('ready_s', 'cutting, s', 0.25, 0.15), ('standing_ms', 'standing', 0.10, 0.1), ('break_ms', 'break', 0.20, 1.0), ('mean_ms', 'mean', 0.10, 0.2), ('median_ms', 'median', 0.10, 0.2),
         ('one_percent_worst_ms', '1% worst', 0.15, 0.7), ('gpu_ms', 'graphics card', 0.35, 0.5)]
# (These do not depend on how fast the computer is.)
WORK = [('pieces', 'pieces', 0.0, 0.0), ('draw_calls', 'draw calls', 0.05, 5.0), ('triangles', 'triangles', 0.05, 1000.0), ('debris', 'debris', 0.05, 50.0)]


def rows(path):
    with open(path, newline='') as f:
        return {row['objects']: row for row in csv.DictReader(f)}


def one_of(column, values):
    """What counts of a number over several runs."""
    return min(values) if column.endswith(('_ms', '_s')) and min(values) > 0 else statistics.median(values)


def taken(folder, kind):
    """What counts of every number over the runs in a folder, and how many runs there are."""
    paths = sorted(glob.glob(os.path.join(folder, '*', kind + '.csv')))
    if not paths: paths = [p for p in [os.path.join(folder, kind + '.csv')] if os.path.exists(p)]
    runs = [rows(p) for p in paths]
    if not runs: return {}, 0
    made = {}
    for count, first in runs[0].items():
        made[count] = {}
        for column in first:
            values = [run[count][column] for run in runs if count in run]
            if column == 'checksum': made[count][column] = values[0] if len(set(values)) == 1 else 'differs'
            else: made[count][column] = f'{one_of(column, [float(v or 0) for v in values]):.3f}'.rstrip('0').rstrip('.')
        if float(made[count]['mean_ms']) > 0: made[count]['fps'] = f"{1000 / float(made[count]['mean_ms']):.0f}"
    return made, len(runs)


def machine():
    if platform.system() != 'Darwin': return platform.processor() or platform.machine()
    return subprocess.run(['sysctl', '-n', 'machdep.cpu.brand_string'], capture_output=True, text=True).stdout.strip()


def judge(now, was, allowed, least):
    """How it changed, as text, and whether that is too much."""
    if was <= 0 or now <= 0: return ('-' if now == was else f'{was:g} to {now:g}'), False
    change = now / was - 1
    counts = abs(change) > allowed and abs(now - was) > least
    return f'{change:+.0%}'.replace('+0%', '0%').replace('-0%', '0%') + (' SLOWER' if counts and change > 0 else ' faster' if counts else ''), counts and change > 0


def compare(kind, new, old, same_machine):
    bad = []
    print(f'\n{KINDS[kind]}\n{"at once":>8}  {"":14}{"now":>10}{"was":>10}  change')
    for count, now in new.items():
        was = old.get(count)
        if was is None: continue
        for column, name, allowed, least in (TIMES if same_machine else []) + WORK:
            a, b = float(now.get(column) or 0), float(was.get(column) or 0)
            if a == b == 0: continue
            text, worse = judge(a, b, allowed, least)
            if (column, name) in [w[:2] for w in WORK]: text = text.replace('SLOWER', 'MORE').replace('faster', 'less')
            print(f'{count:>8}  {name:14}{a:>10,.5g}{b:>10,.5g}  {text}' if a < 10000 else f'{count:>8}  {name:14}{a:>10,.0f}{b:>10,.0f}  {text}')
            if worse: bad.append(f'{count} {KINDS[kind]}: {name} {text}')
        if now['checksum'] == 'differs': bad.append(f'{count} {KINDS[kind]}: two runs of the same program did not end the same')
        elif now['checksum'] != was['checksum']: print(f'{count:>8}  the pieces end elsewhere than in the reference: was that meant?')
    return bad


def keep(runs, reference, tables, count):
    os.makedirs(reference, exist_ok=True)
    for kind, table in tables.items():
        with open(os.path.join(reference, kind + '.csv'), 'w', newline='') as f:
            out = csv.DictWriter(f, fieldnames=list(next(iter(table.values()))), lineterminator='\n')
            out.writeheader()
            out.writerows(table.values())
    if len(tables) < len(KINDS): print(f'\nkept beside the others: {reference}'); return
    with open(os.path.join(reference, 'about.json'), 'w') as f:
        json.dump({'machine': machine(), 'system': f'{platform.system()} {platform.release()}', 'date': datetime.date.today().isoformat(), 'runs': count}, f, indent=2)
        f.write('\n')
    print(f'\nkept as the reference: {reference}')


def main():
    runs, reference = sys.argv[1:3]
    tables, count = {}, 0
    for kind in KINDS:
        table, runs_of_it = taken(runs, kind)
        if table: tables[kind], count = table, runs_of_it      # (not each has to be measured: see ONLY in bench.sh)
    if not tables: sys.exit(f'{runs}: nothing was measured')
    about = os.path.join(reference, 'about.json')
    kept = json.load(open(about)) if os.path.exists(about) else {}
    same = kept.get('machine', machine()) == machine()
    if not same: print(f'The reference is from another computer ({kept["machine"]}): only the work is compared, not the times. Use --against for those.')
    bad, alone = [], []
    for kind, table in tables.items():
        old, _ = taken(reference, kind)
        if old: bad += compare(kind, table, old, same)
        else: alone.append(f'{KINDS[kind]}: {reference} holds no reference of it: make one with --keep')
    if '--keep' in sys.argv and len(tables) < len(KINDS) and not (same and kept): sys.exit('some cases can only be kept beside others from the same computer')
    if '--keep' in sys.argv: keep(runs, reference, tables, count); return
    if alone and not bad: print('\n' + '\n'.join(alone)); sys.exit(2)
    print('\n' + ('\n'.join(['NOT GOOD:'] + bad + alone) if bad else f'Good: no slower than the reference (the quickest of {count} runs).'))
    sys.exit(bool(bad))


main()
