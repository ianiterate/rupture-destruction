#!/usr/bin/env python3
"""The addon as a game gets it: addons/rupture with a copy of the shared code in it, in a folder of its own. Needs neither Godot nor a Mac.

    python3 tools/godot-addon.py FOLDER [--branch]

With --branch FOLDER becomes what the branch godot-addon of the public repository holds: also the README, the licence and git's own files at its top.
"""
import glob
import os
import shutil
import sys
import xml.etree.ElementTree as X

out_folder = os.path.abspath(sys.argv[1])
os.chdir(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'godot'))
out = os.path.join(out_folder, 'addons', 'rupture')
if os.path.isdir(out): shutil.rmtree(out)
shutil.copytree('addons/rupture', out, ignore=shutil.ignore_patterns('*.uid~'))
# what Rupture.csproj links is what is copied: one list, not two
roots = {'$(R)': '../unity/Runtime/', '$(B)': '../unity/Editor/'}
def files(patterns):
    found = set()
    for p in filter(None, (patterns or '').split(';')):
        for k, v in roots.items(): p = p.replace(k, v)
        found.update(glob.glob(p, recursive=True))
    return found
n = 0
for c in X.parse('Rupture.csproj').getroot().iter('Compile'):
    if not (c.get('Include') or '').startswith('$('): continue
    for f in sorted(files(c.get('Include')) - files(c.get('Exclude'))):
        to = os.path.join(out, c.get('LinkBase'))
        os.makedirs(to, exist_ok=True)
        to = os.path.join(to, os.path.basename(f))
        assert not os.path.exists(to), 'two files named ' + to
        text = open(f, encoding='utf-8-sig').read()
        open(to, 'w').write('// Shared with Rupture for Unity: change it there.\n#pragma warning disable\n' + text)
        n += 1
for f in ('LICENSE.md', 'LICENSE'):
    if os.path.exists('../unity/' + f): shutil.copy('../unity/' + f, out)
shutil.copy('../tools/godot-addon/README.md', out)
if '--branch' in sys.argv:
    shutil.copy('../unity/LICENSE.md', out_folder)
    for f, name in (('README.md', 'README.md'), ('gitignore', '.gitignore'), ('gitattributes', '.gitattributes')):
        shutil.copy('../tools/godot-addon/' + f, os.path.join(out_folder, name))
print(n, 'shared files in', out)
