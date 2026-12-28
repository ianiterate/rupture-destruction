#!/usr/bin/env python3
"""Fits the numbers of godot/addons/rupture/impact/RuptureImpact.Costs.cs to runs of godot/tests/impact_runs.tscn.
  tools/godot-impact-fit.py runs1.csv runs2.csv runs3.csv memory.csv
Of several runs of the same case the fastest counts: what else a computer does only makes one slower."""
import csv
import math
import sys


def solve(rows, wanted):
    """The factors that come nearest, by least squares."""
    n = len(rows[0])
    a = [[sum(r[i] * r[j] for r in rows) for j in range(n)] + [sum(r[i] * w for r, w in zip(rows, wanted))] for i in range(n)]
    for i in range(n):
        p = max(range(i, n), key=lambda k: abs(a[k][i]))
        a[i], a[p] = a[p], a[i]
        for k in range(n):
            if k != i:
                f = a[k][i] / a[i][i]
                a[k] = [x - f * y for x, y in zip(a[k], a[i])]
    return [a[i][n] / a[i][i] for i in range(n)]


def power(name, cases, wanted, *of):
    """wanted = factor x falling^a x of[0]^b x of[1]^c"""
    rows = [[1, math.log(c['objects'])] + [math.log(c[o]) for o in of] for c in cases]
    logs = [math.log(max(.02, wanted(c))) for c in cases]
    f = solve(rows, logs)
    off = sorted(abs(math.exp(sum(x * y for x, y in zip(f, r)) - w) - 1) for r, w in zip(rows, logs))
    print(f'{name}: {math.exp(f[0]):.4g} x falling^{f[1]:.3f} ' + ' '.join(f'x {o}^{x:.3f}' for o, x in zip(of, f[2:])) + f'   off by {off[len(off) // 2]:.0%} in the middle, {off[int(len(off) * .9)]:.0%} for nine in ten, {off[-1]:.0%} at most')


def memory(path, cases):
    """What tests/ImpactRuns.Others.cs measured, each building in a run of its own: name, pieces, stored corners, bytes of the shapes, of one more copy, of one falling."""
    size = {c['name']: c for c in cases}
    with open(path) as f:
        rows = [(size[r[0]], [float(x) / 1048576 for x in r[3:]]) for r in csv.reader(f)]
    for i, (what, by) in enumerate((('shapes', 'stored'), ('each copy', 'elements'), ('each that falls', 'elements'))):
        a, b = solve([[1, c[by]] for c, _ in rows], [mb[i] for _, mb in rows])
        off = max(abs(a + b * c[by] - mb[i]) for c, mb in rows)
        print(f'memory, {what}: {a:.1f} MB + {b * (1048576 if by == "stored" else 1):.4g} {"bytes" if by == "stored" else "MB"} x {by}   off by {off:.0f} MB at most')


def main():
    best = {}
    measured = [a for a in sys.argv[1:] if 'memory' in a]
    for path in [a for a in sys.argv[1:] if 'memory' not in a]:
        with open(path) as f:
            for row in csv.DictReader(f):
                row = {k: v if k == 'name' else float(v) for k, v in row.items()}
                key = (row['name'], row['objects'], row['standing_n'])
                had = best.setdefault(key, row)
                for k in ('standing_ms', 'mean_ms', 'slow_ms', 'worst_ms'):
                    had[k] = min(had[k], row[k])
    cases = list(best.values())
    print(len(cases), 'cases of', len({c['name'] for c in cases}), 'buildings')
    alone = [c for c in cases if c['standing_n'] == c['objects']]
    for of in (('elements', 'corners'), ('corners',), ('pieces',), ('elements', 'pieces')):
        power('mean, less what stands', cases, lambda c: c['mean_ms'] - c['standing_ms'], *of)
    for of in (('corners',), ('pieces',), ('elements', 'corners')):
        power('slow', cases, lambda c: c['slow_ms'] - c['standing_ms'], *of)
        power('worst', cases, lambda c: c['worst_ms'] - c['standing_ms'], *of)
    one = {c['name']: c['standing_ms'] for c in alone if c['objects'] == 1}
    many = [(c['standing_n'] - 1, c['standing_ms'] - one[c['name']]) for c in cases if c['name'] in one and c['standing_n'] > 1]
    print(f"each more that stands: {sum(n * ms for n, ms in many) / sum(n * n for n, _ in many):.4f} ms; the empty scene with one: {min(one.values()):.3f} to {max(one.values()):.3f} ms")
    print(f"on disk for each stored corner: {sum(c['bytes'] for c in alone) / sum(c['stored'] for c in alone):.1f} bytes")
    print(f"a bake, for each corner: {sum(c['bake_s'] for c in alone) / sum(c['corners'] for c in alone) * 1e6:.2f} us")
    for path in measured:
        memory(path, cases)


main()
