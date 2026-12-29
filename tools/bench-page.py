#!/usr/bin/env python3
"""Puts the kept numbers of Rupture's benchmark into the pages that show them, between <!-- name --> and <!-- /name -->.

    python3 tools/bench-page.py           writes them
    python3 tools/bench-page.py --check   ends with 1 if a page shows other numbers than are kept
"""
import csv
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KEPT = {'Unity': 'unity/Documentation~/benchmarks', 'Godot': 'godot/docs/benchmarks'}
ENGINES = {'Unity': 'Unity 6.7 with its Universal Render Pipeline', 'Godot': 'Godot 4.8 with Forward+'}
# The case, how many at once, and what it is called.
LINES = [('objects', '10', '10 blocks of concrete'), ('objects', '100', '100 blocks'), ('objects', '200', '200 blocks'), ('towers', '1', 'A tower of 12 storeys'), ('towers', '4', 'Four towers'),
         ('street', '1', 'A tower, 24 more standing by'), ('marked', '1', 'A tower with 500 bullet marks'), ('loaded', '1', 'An overloaded tower'), ('loaded', '4', 'Four overloaded towers'),
         ('struck', '1', 'A fallen tower whose rubble breaks again, struck by 15 heavy balls')]
SHORT = [('towers', '1', 'A tower of 12 storeys, some 4,700 pieces'), ('towers', '4', 'Four such towers at once'), ('street', '1', 'One tower, with 24 more that stay up'), ('objects', '100', '100 blocks of concrete, 3,000 pieces')]


def kept(engine):
    folder = os.path.join(HERE, KEPT[engine])
    tables = {}
    for kind in {line[0] for line in LINES}:
        with open(os.path.join(folder, kind + '.csv'), newline='') as f: tables.update({(kind, row['objects']): row for row in csv.DictReader(f)})
    with open(os.path.join(folder, 'about.json')) as f: return tables, json.load(f)


def ms(text):
    n = float(text)
    return f'{n:.0f}' if n >= 20 else f'{n:.1f}'


def about(engine, of):
    year, month, day = of['date'].split('-')
    names = 'January February March April May June July August September October November December'.split()
    return f'{ENGINES[engine]}, on an {of["machine"]}, {int(day)} {names[int(month) - 1]} {year}, the quickest of {of["runs"]} runs, in ms:'


def table(engine):
    rows, of = kept(engine)
    text = [about(engine, of), '', '| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest | Graphics card |', '| --- | ---: | ---: | ---: | ---: | ---: | ---: |']
    for kind, count, name in LINES:
        r = rows[kind, count]
        text.append(f'| {name} | {int(float(r["pieces"])):,} | {ms(r["standing_ms"])} | {ms(r["mean_ms"])} | {ms(r["one_percent_worst_ms"])} | {ms(r["worst_ms"])} | {ms(r["gpu_ms"])} |')
    return '\n'.join(text)


def short():
    (unity, of), (godot, _) = kept('Unity'), kept('Godot')
    text = [f'A frame while it falls, on an {of["machine"]} at 1920 x 1080, average and slowest 1 in 100, in ms:', '', '| | Unity | Godot |', '| --- | ---: | ---: |']
    for kind, count, name in SHORT:
        cells = [f'{ms(one[kind, count]["mean_ms"])} / {ms(one[kind, count]["one_percent_worst_ms"])}' for one in (unity, godot)]
        text.append(f'| {name} | {cells[0]} | {cells[1]} |')
    return '\n'.join(text)


def main():
    parts = {'both': f'### Unity\n\n{table("Unity")}\n\n### Godot\n\n{table("Godot")}', 'unity': table('Unity'), 'godot': table('Godot'), 'short': short()}
    old = []
    for page in ('public/BENCHMARKS.md', 'public/README.md', 'unity/Documentation~/performance.md', 'godot/docs/performance.md', 'godot/docs/measurements.md'):
        path = os.path.join(HERE, page)
        with open(path, encoding='utf-8') as f: text = f.read()
        new = re.sub(r'<!-- (\w+) -->\n.*?<!-- /\1 -->', lambda m: f'<!-- {m[1]} -->\n{parts[m[1]]}\n<!-- /{m[1]} -->', text, flags=re.S)
        if new == text: continue
        old.append(page)
        if '--check' not in sys.argv:
            with open(path, 'w', encoding='utf-8') as f: f.write(new)
    print(('other numbers than are kept: ' if '--check' in sys.argv else 'written: ') + ', '.join(old) if old else 'every page shows the kept numbers')
    sys.exit(bool(old) and '--check' in sys.argv)


main()
