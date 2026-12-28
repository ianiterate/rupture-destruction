#!/bin/zsh
# The code analyzers over the Godot version: Sonar, Roslynator, StyleCop and .NET's own, as for the Unity version. It must say 0 findings.
# (The shared code is analyzed with the Unity version, tools/analyze.sh, and left out here.) The list: godot/analysis/reports/findings.txt
source ${0:A:h}/godot.sh
cd $GODOT_PROJECT/analysis
rm -rf reports; mkdir reports
dotnet build Rupture.Analysis.csproj -t:Rebuild -nologo -v:q > reports/build.log 2>&1
grep -E "error [A-Z]+[0-9]+" reports/build.log | sort -u | head -20
python3 - <<'P'
import collections, glob, json, os, sys
root = os.path.abspath('..') + '/'
seen = set()
for run in json.load(open('reports/Rupture.sarif'))['runs']:
    for r in run.get('results', []):
        if r.get('level', 'warning') not in ('warning', 'error') or r.get('suppressions'): continue
        at = r['locations'][0]['physicalLocation'] if r.get('locations') else {}
        file = os.path.abspath(at.get('artifactLocation', {}).get('uri', '?').replace('file://', ''))
        if not file.startswith(root) or '/.godot/' in file: continue
        seen.add((file[len(root):], at.get('region', {}).get('startLine', 0), r['ruleId'], r['message'].get('text', '')))
# House rule: no source file over 500 lines.
for src in glob.glob(root + '**/*.cs', recursive=True):
    n = sum(1 for _ in open(src, encoding='utf-8'))
    if n > 500 and '/build/' not in src: seen.add((src[len(root):], 1, 'FILE500', f'{n} lines: split the file (500 at most)'))
with open('reports/findings.txt', 'w') as out:
    for file, line, rule, text in sorted(seen): out.write(f'{file}:{line}: {rule} {text}\n')
rules = collections.Counter(rule for _, _, rule, _ in seen)
print(f'{len(seen)} findings ({len(rules)} rules). Full list: godot/analysis/reports/findings.txt')
for rule, n in rules.most_common(40): print(f'  {n:5}  {rule}')
sys.exit(1 if seen else 0)
P
