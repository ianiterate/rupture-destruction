#!/bin/zsh
# The addon as a game gets it: addons/rupture with a copy of the shared code in it, in a folder of its own.
# godot-release.sh [folder]   (default: godot/build, which git leaves out)
source ${0:A:h}/godot.sh
OUT=${1:-$GODOT_PROJECT/build}; OUT=${OUT:A}
cd $GODOT_PROJECT
python3 - "$OUT" <<'P'
import glob, os, re, shutil, sys, xml.etree.ElementTree as X
out = os.path.join(sys.argv[1], 'addons', 'rupture')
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
print(n, 'shared files in', out)
P
