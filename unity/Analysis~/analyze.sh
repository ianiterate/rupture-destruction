#!/bin/bash
# Static analysis of Rupture: compiles Runtime, Editor, Tests and the Demo sample outside Unity with the
# Unity, Sonar, Roslynator, StyleCop and .NET analyzers, writes SARIF reports to reports/, and prints
# the findings by rule.
#   ./analyze.sh                     all projects, newest Unity 6 in the Hub
#   ./analyze.sh --strict            fail (exit 1) on any warning
#   UNITY_EDITOR_PATH=... UNITY_PROJECT_PATH=... ./analyze.sh
set -euo pipefail
cd "$(dirname "$0")"
STRICT=0; [ "${1:-}" = "--strict" ] && STRICT=1
if [ -z "${UNITY_EDITOR_PATH:-}" ]; then
  UNITY_EDITOR_PATH=$(ls -d /Applications/Unity/Hub/Editor/6000.* 2>/dev/null | sort -V | tail -1)
fi
ARGS=(-p:UnityEditorPath="$UNITY_EDITOR_PATH" -nologo -v:q -clp:NoSummary)
[ -n "${UNITY_PROJECT_PATH:-}" ] && ARGS+=(-p:UnityProjectPath="${UNITY_PROJECT_PATH%/}/")
rm -rf reports; mkdir -p reports
status=0
PROJECTS="Rupture Rupture.Editor Rupture.Tests Rupture.Samples"
# The testing hall and its tests need URP and the Input System, from a project that has been opened once.
[ -n "${SHOWCASE_PROJECT_PATH:-}" ] && PROJECTS="$PROJECTS Rupture.Showcase Rupture.Tests.Showcase" && ARGS+=(-p:ShowcaseProjectPath="${SHOWCASE_PROJECT_PATH%/}/")
for p in $PROJECTS; do
  dotnet build "$p.csproj" --no-incremental "${ARGS[@]}" > "reports/$p.log" 2>&1 || status=$?
  if grep -q " error " "reports/$p.log"; then echo "$p: build errors"; grep " error " "reports/$p.log" | sort -u | head -20; fi
done
python3 - "$STRICT" <<'PY'
import json, glob, collections, os, sys
strict = sys.argv[1] == "1"
seen, rules, files = set(), collections.Counter(), collections.Counter()
for path in glob.glob("reports/*.sarif"):
    for run in json.load(open(path)).get("runs", []):
        for r in run.get("results", []):
            if r.get("level", "warning") not in ("warning", "error"): continue
            if r.get("suppressions"): continue   # suppressed in the code, with its reason
            loc = r["locations"][0]["physicalLocation"] if r.get("locations") else {}
            uri = loc.get("artifactLocation", {}).get("uri", "?")
            line = loc.get("region", {}).get("startLine", 0)
            key = (r["ruleId"], uri, line, r["message"].get("text", ""))
            if key in seen: continue
            seen.add(key)
            rules[r["ruleId"]] += 1
            files[os.path.basename(uri)] += 1
# House rule: no source file over 500 lines.
for src in sorted(glob.glob("../**/*.cs", recursive=True)):
    if "/Analysis~/" in src: continue
    n = sum(1 for _ in open(src, encoding="utf-8"))
    if n > 500:
        key = ("FILE500", os.path.abspath(src), 1, f"{n} lines: split the file (500 at most)")
        seen.add(key); rules["FILE500"] += 1
with open("reports/findings.txt", "w") as out:
    for (rule, uri, line, text) in sorted(seen, key=lambda k: (k[1], k[2])):
        out.write(f"{uri.replace('file://', '')}:{line}: {rule} {text}\n")
print(f"{len(seen)} findings ({len(rules)} rules). Full list: reports/findings.txt")
for rule, n in rules.most_common(25): print(f"  {n:5}  {rule}")
sys.exit(1 if strict and seen else 0)
PY
exit $status
