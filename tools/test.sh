#!/bin/zsh
# Runs Rupture's tests without a window. The project must not be open in Unity.
#   tools/test.sh              all of them (about 15 minutes)
#   tools/test.sh BendTests    those whose name matches
#   SPLIT=4 tools/test.sh      all of them, shared out over four Unitys at once, three of them on copies of the project (.tests/): under 5 minutes
source "${0:A:h}/unity.sh"
OUT="$PROJECT/Logs"; mkdir -p "$OUT"
[ -d "$PROJECT/Assets/Samples/Demo" ] || zsh "${0:A:h}/samples.sh"

# tests PROJECT RESULT [FILTER] : one Unity
tests() {
  local xml=$2.xml log=$2.log
  [ -f "$xml" ] && mv -f "$xml" "$2.last.xml"
  # (For the Mac: a web build leaves the project set to WebGL, where fewer parts may move.)
  "$UNITY" -batchmode -projectPath "$1" -buildTarget StandaloneOSX -runTests -testPlatform EditMode ${3:+-testFilter} ${3:+"$3"} -testResults "$xml" -logFile "$log" </dev/null >/dev/null 2>&1
  grep "error CS" "$log" | sort -u | head
}

if [[ -z $1 && ${SPLIT:-1} -gt 1 ]]; then
  COPIES=$RUPTURE/.tests SHARES=("${(@f)$(python3 "${0:A:h}/test-shares.py" $SPLIT "$RUPTURE/unity/Tests/Editor" "$OUT/times.txt")}")
  (( $#SHARES == SPLIT )) || { echo "the tests could not be shared out"; exit 1; }
  for i in {2..$SPLIT}; do
    # (Each with a package of its own: what a test writes there is not seen by the others. What Unity brought in is cloned once, which takes no room.)
    mkdir -p $COPIES/$i/unity-project
    [ -d $COPIES/$i/unity-project/Library ] || cp -cR "$PROJECT/Library" $COPIES/$i/unity-project/Library
    rsync -a --delete --exclude .git "$RUPTURE/unity/" $COPIES/$i/unity/
    rsync -a --delete --exclude /Library --exclude /Logs --exclude /Temp "$PROJECT/" $COPIES/$i/unity-project/
  done
  rm -f "$OUT"/test-<->.xml(N)
  for i in {1..$SPLIT}; do
    (( i == 1 )) && project=$PROJECT || project=$COPIES/$i/unity-project
    tests "$project" "$OUT/test-$i" "$SHARES[$i]" &
  done
  wait
  RESULTS=("$OUT"/test-{1..$SPLIT}.xml)
  # What fails beside other Unitys is tried again alone: it may have waited for the processor. It is said, and counts only if it fails again.
  again=$(python3 "${0:A:h}/test-report.py" --failed $RESULTS)
  if [ -n "$again" ]; then
    echo "failed beside the others, and tried again alone: $again"
    tests "$PROJECT" "$OUT/test-again" "$again"
    RESULTS+=(--again "$OUT/test-again.xml")
  fi
  python3 "${0:A:h}/test-report.py" --times "$OUT/times.txt" $RESULTS
else
  tests "$PROJECT" "$OUT/test" "$1"
  python3 "${0:A:h}/test-report.py" "$OUT/test.xml"
fi
