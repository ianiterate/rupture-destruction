#!/usr/bin/env python3
"""Says how Unity's tests went, for tools/test.sh. Ends with 1 if one failed or a result is missing.

    test-report.py [--times FILE] RESULT.xml ... [--again RESULT.xml]    --times keeps what each class took; --again: those that failed, run once more
    test-report.py --failed RESULT.xml ...                               a filter for the tests that failed, or nothing
"""
import collections
import os
import re
import sys
import xml.etree.ElementTree as E

args = sys.argv[1:]


def option(name):
    if name not in args: return None
    at = args.index(name)
    value = args[at + 1]
    del args[at:at + 2]
    return value


def cases(file):
    if not os.path.exists(file): sys.exit(f'no result: {file} (see the .log beside it; is the project open in Unity?)')
    root = E.parse(file).getroot()
    return {c.get('fullname'): c for c in root.iter('test-case')}, float(root.get('duration'))


if args[0] == '--failed':
    bad = [name for file in args[1:] if os.path.exists(file) for name, c in cases(file)[0].items() if c.get('result') == 'Failed']
    print('^(%s)$' % '|'.join(re.escape(n).replace(';', '.') for n in bad) if bad else '')
    sys.exit()
times, again = option('--times'), option('--again')
all_, longest, ran = {}, 0.0, 0
for file in args:
    found, took = cases(file)
    ran += len(found)
    all_.update(found)
    longest = max(longest, took)
if ran != len(all_): sys.exit(f'{ran - len(all_)} tests ran twice: the shares are wrong')
if again: all_.update(cases(again)[0])
count = collections.Counter(c.get('result') for c in all_.values())
print({'total': len(all_), 'passed': count['Passed'], 'failed': count['Failed'], 'skipped': len(all_) - count['Passed'] - count['Failed']}, 'seconds', round(longest, 1))
for name, c in all_.items():
    if c.get('result') != 'Passed': print(c.get('result'), name, (c.findtext('.//message') or '')[:600])
if times and not count['Failed']:
    took = collections.Counter()
    for c in all_.values(): took[c.get('classname').rsplit('.', 1)[-1]] += float(c.get('duration'))
    with open(times, 'w', encoding='utf-8') as f: f.writelines(f'{name} {s:.2f}\n' for name, s in sorted(took.items()))
sys.exit(1 if count['Failed'] or not all_ else 0)
