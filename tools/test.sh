#!/bin/zsh
# Runs Rupture's tests without a window. The project must not be open in Unity.
#   tools/test.sh              all of them (about 20 minutes)
#   tools/test.sh BendTests    those whose name matches
source "${0:A:h}/unity.sh"
OUT="$PROJECT/Logs"; mkdir -p "$OUT"
[ -d "$PROJECT/Assets/Samples/Demo" ] || zsh "${0:A:h}/samples.sh"
[ -f "$OUT/test.xml" ] && mv -f "$OUT/test.xml" "$OUT/test.last.xml"
# (For the Mac: a web build leaves the project set to WebGL, where fewer parts may move.)
"$UNITY" -batchmode -projectPath "$PROJECT" -buildTarget StandaloneOSX -runTests -testPlatform EditMode ${1:+-testFilter} ${1:+"$1"} -testResults "$OUT/test.xml" -logFile "$OUT/test.log" </dev/null >/dev/null 2>&1
grep "error CS" "$OUT/test.log" | sort -u | head
python3 - "$OUT/test.xml" <<'PY'
import os, sys, xml.etree.ElementTree as E
if not os.path.exists(sys.argv[1]): sys.exit("no result: see unity-project/Logs/test.log (is the project open in Unity?)")
r = E.parse(sys.argv[1]).getroot()
print({k: r.get(k) for k in ("total", "passed", "failed", "skipped")}, "seconds", r.get("duration"))
for c in r.iter("test-case"):
    if c.get("result") != "Passed": print(c.get("result"), c.get("fullname"), (c.findtext(".//message") or "")[:600])
sys.exit(int(r.get("failed", "0")) > 0)
PY
