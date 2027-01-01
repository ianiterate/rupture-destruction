#!/usr/bin/env python3
"""Shares Rupture's Unity tests out over several Unitys, for tools/test.sh: a filter for each, one a line, that take about as long as each other.

    test-shares.py HOW-MANY FOLDER-OF-TESTS TIMES       TIMES: what each class took the last time (test-report.py --times), if there is one

The last filter is "all that is in none of the others", so no test can be left out, whatever it is called.
"""
import collections
import glob
import os
import re
import sys

many, folder, times = int(sys.argv[1]), sys.argv[2], sys.argv[3]
took = {}
if os.path.exists(times):
    with open(times, encoding='utf-8') as f: took = {name: float(s) for name, s in (line.split() for line in f)}
classes = collections.Counter()
for file in glob.glob(folder + '/*.cs'):
    with open(file, encoding='utf-8-sig') as f: text = f.read()
    names = re.findall(r'public (?:sealed |partial )*class (\w+)', text)
    tests = len(re.findall(r'\[(?:Unity)?Test(?:Case)?\b', text))
    if names and tests: classes[names[0]] += tests
# (Of a class that never ran, a test takes as long as they do on average.)
for name, tests in classes.items(): took.setdefault(name, 1.4 * tests)
shares = [[0.0, []] for _ in range(many)]
for name in sorted(classes, key=lambda n: (-took[n], n)):
    least = min(shares, key=lambda s: s[0])
    least[0] += took[name]
    least[1].append(name)
filters = [r'^Rupture\.Tests\.(%s)\.' % '|'.join(names) for _, names in shares[:-1]]
print('\n'.join(filters))
# (With a "!" of its own Unity leaves tests out. A regular expression that says "not these" also matches the groups they are in, and Unity runs all of a group.)
print(r'!^Rupture\.Tests\.(%s)\.' % '|'.join(n for _, names in shares[:-1] for n in names))
