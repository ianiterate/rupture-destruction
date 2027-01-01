#!/usr/bin/env python3
"""A fingerprint of everything committed that could make a break slower or faster, for tools/ci.sh: as long as it is the same, the speed check has nothing new to say.

    speed-files.py unity|godot [--list]

It leaves out only what surely plays no part: texts, skills, tests, the testing hall (in Unity also the demos: in Godot the benchmark is built from some), windows and Inspectors, and the version number. All else
counts, also a new file of which nobody thought here.
"""
import hashlib
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
NOTHING = {
    'unity': re.compile(r'\.md(\.meta)?$|^(Documentation~/(?!benchmarks/)|Skills~/|Samples~/|Tests[/.]|Analysis~/)|^\.editorconfig$|^\.github/|'
                        r'^Editor/(\w+Window|\w+Editor|RuptureGUI|RuptureSkills|RuptureCreateMenu|IUpdateNotes|UpdateCheck)(\.\w+)*\.cs(\.meta)?$'),
    'godot': re.compile(r'\.md$|^(docs/(?!benchmarks/)|tests/|analysis/|showcase/|addons/rupture_check/|addons/rupture/(editor|skills|command)/)|^\.editorconfig$|'
                        r'^addons/rupture/RupturePlugin\.cs'),
}
# Of the workspace itself: what builds and runs the benchmark.
OURS = re.compile(r'^tools/(bench[\w-]*|unity|godot|godot-build|godot-runtime-pack)\.(sh|py)$|^unity-project/(Assets/(Bench|Editor|Default|Universal)|Packages|ProjectSettings)')


def files(repository, counts):
    listed = subprocess.run(['git', 'ls-tree', '-r', '-z', 'HEAD'], cwd=repository, check=True, capture_output=True).stdout.decode()
    for line in filter(None, listed.split('\0')):
        about, name = line.split('\t', 1)
        if not counts(name): continue
        blob = about.split()[2]
        if name in ('package.json', 'addons/rupture/plugin.cfg'):  # (all of it but the version)
            text = subprocess.run(['git', 'cat-file', 'blob', blob], cwd=repository, check=True, capture_output=True).stdout.decode()
            blob = hashlib.sha256(re.sub(r'(?m)^\s*"?version"?[=:].*$', '', text).encode()).hexdigest()
        yield f'{blob} {name}'


engine = sys.argv[1]
# (Godot compiles the shared code from the Unity version's folder.)
lines = [f'{e} {line}' for e in ('unity', 'godot') if e in ('unity', engine) for line in files(os.path.join(ROOT, e), lambda n, e=e: not NOTHING[e].search(n))]
lines += [f'here {line}' for line in files(ROOT, OURS.search)]
print('\n'.join(lines) if '--list' in sys.argv else hashlib.sha256('\n'.join(lines).encode()).hexdigest())
