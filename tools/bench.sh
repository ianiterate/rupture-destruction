#!/bin/zsh
# Did Rupture get slower? Builds its benchmark as a release program, runs it several times, and compares the quickest run with the
# reference that is kept beside the manual. Ends with 1 if something is slower or draws more, with 3 if the Mac was too busy to measure. Leave the Mac alone while it runs: it waits
# while other programs are at work. What looks slower is run again, in turns with the program the reference was measured with, if this Mac has it.
#   tools/bench.sh unity|godot                    build, run, compare
#   tools/bench.sh unity --against OLD.app        with an earlier program (tools/bench-build.sh) in place of the reference, in turns
#   tools/bench.sh unity --keep                   this is the new reference (say in the changelog why)
#   ONLY="towers struck" tools/bench.sh ...        just these cases; with --keep the others are kept as they are
#   tools/bench.sh unity --against OLD.app --record    for a release: every case, in turns with the published version, and with each setting that is on by
#                                                 default switched off (tools/speed-switches.txt); every number is kept for tools/gate.py, which judges
#   --app NEW.app  what is built already        --runs 5  how often
HERE=${0:A:h} ROOT=${0:A:h:h} ENGINE=$1; shift
RUNS=5 APP= OLD= KEEP= RECORD=
while (( $# )); do
  case $1 in
    --keep) KEEP=--keep;; --record) RECORD=1;; --app) APP=${2:A}; shift;; --against) OLD=${2:A}; shift;; --runs) RUNS=$2; shift;;
    *) echo "what is $1?"; exit 2;;
  esac
  shift
done
case $ENGINE in
  unity) KEPT=$ROOT/unity/Documentation~/benchmarks;;
  godot) KEPT=$ROOT/godot/docs/benchmarks;;
  *) sed -n 2,8p $0; exit 2;;
esac
OUT=$ROOT/.bench/$ENGINE
mkdir -p $OUT
rm -rf $OUT/new $OUT/old $OUT/off
if [ -z "$APP" ]; then
  APP=$OUT/Benchmark.app
  echo "building"
  zsh $HERE/bench-build.sh $ENGINE "$APP" || exit 2
fi

# What is measured, each in a fresh start of the program.
typeset -A CASES
if [[ $ENGINE == unity ]]; then
  CASES=(
    objects "-objects 10,100,200"
    towers "-buildings 1,4"
    street "-buildings 1 -standby 24"
    marked "-buildings 1 -marks 500"
    loaded "-buildings 1,4 -with strain=True,bending=True,largeToSmall=True,safety=1.5"
    struck "-buildings 1,4 -strikes 15 -with rubbleBreaks=True"
    house "-template house -buildings 1,4"
    bricks "-template bricks -buildings 1,4"
    mills "-template mill -buildings 1,4"
    foot "-template mill -walls 1,4"
    wall "-template wall -walls 1,4"
    balls "-template wall -walls 1,4 -balls 15"
    layers "-template layers -walls 1,4"
    first "-template wall -walls 1,4 -stood 3"
    firstlayers "-template layers -walls 1,4 -stood 3"
  )
else
  CASES=(
    objects "--objects 10,100,200"
    towers "--buildings 1,4"
    street "--buildings 1 --stand-by 24"
    marked "--buildings 1 --marks 500"
    loaded "--buildings 1,4 --with strain=true,bending=true,large_to_small=true,safety=1.5"
    struck "--buildings 1,4 --strikes 15 --with rubble_breaks=true"
    house "--buildings 1,4 --template res://demo/kit/sample_house.tscn --with loose_bricks_fall=true"
    wall "--objects 1,4 --template res://demo/kit/bench_wall.tscn"
    first "--objects 1,4 --template res://demo/kit/bench_wall.tscn --stood 3"
  )
fi

ALL="objects towers street marked loaded struck"
# (The brick scenes only for a release: the kept reference has none.)
[ -z "$RECORD" ] || { [[ $ENGINE == unity ]] && ALL+=" house bricks mills foot wall balls layers first firstlayers" || ALL+=" house wall first"; }

[[ $ENGINE == godot ]] && DASH=- || DASH=

# Waits until the rest of the Mac leaves its processor to us, ten minutes at most.
quiet() {
  local i free
  for i in {1..120}; do
    free=$(top -l 2 -n 0 -s 1 | awk '/CPU usage/ { f = $7 } END { print int(f) }')
    (( free >= 93 )) && return
    (( i == 1 )) && echo "  other programs are at work ($(( 100 - free )) % of the processor): waiting"
    sleep 4
  done
  echo "  still busy after ten minutes: nothing can be measured now, try again later"
  exit 3
}

# one PROGRAM FOLDER NUMBER : a fresh start for each case
one() {
  local program=("$1"/Contents/MacOS/*(.)) to=$2/$3 name
  mkdir -p $to
  for name in ${=ONLY:-$ALL}; do
    [ -n "$CASES[$name]" ] || { echo "$ENGINE has no case $name"; exit 2; }
    quiet
    if [[ $ENGINE == unity ]]; then
      "$program[1]" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile $to/$name.log ${=CASES[$name]} ${=SWITCH} -report $to/$name.txt >/dev/null 2>&1 &
    else
      "$program[1]" --audio-driver Dummy --disable-vsync --resolution 1920x1080 -- ${=CASES[$name]} ${=SWITCH} --rubble 1:1 --report $to/$name.txt --quit > $to/$name.log 2>&1 &
    fi
    local running=$!
    ( sleep 300; kill $running 2>/dev/null ) >/dev/null 2>&1 & local guard=$!
    wait $running
    kill $guard 2>/dev/null
    [[ ! -s $to/$name.csv && "$1" == "$OLD" ]] && grep -q "no scene" $to/$name.log && { echo "  the old version has no $name"; continue; }
    [ -s $to/$name.csv ] || { echo "$name of run $3 gave no table: see $to/$name.log"; exit 2; }
  done
}

# off FOLDER NUMBER : each setting that is on by default switched off, in its own cases
off() {
  local engine setting cases
  while read -r engine setting cases; do
    [[ $engine == $ENGINE ]] || continue
    ONLY=$cases SWITCH="$DASH-with $setting" one "$APP" $1/$setting $2
  done < $HERE/speed-switches.txt
}

round() {
  for (( i = $1; i <= $2; i++ )); do
    echo "run $i"
    one "$APP" $OUT/new $i
    [ -z "$OLD" ] || one "$OLD" $OUT/old $i
    [ -z "$RECORD" ] || off $OUT/off $i
  done
}

if [ -n "$RECORD" ]; then
  [ -n "$OLD" ] || { echo "--record needs --against, the published version"; exit 2; }
  [ -z "$ONLY" ] || { echo "--record takes every case"; exit 2; }
  round 1 $RUNS
  exit 0
fi
round 1 $RUNS
REFERENCE=$KEPT; [ -z "$OLD" ] || REFERENCE=$OUT/old
python3 $HERE/bench-check.py $OUT/new $REFERENCE $KEEP; result=$?
[[ -z $KEEP || $result != 0 ]] || python3 $HERE/bench-page.py
if [[ -n $KEEP && $result == 0 && "$APP" != "$OUT/Reference.app" ]]; then
  rm -rf $OUT/Reference.app
  cp -cR "$APP" $OUT/Reference.app
fi
if [[ $result == 1 ]]; then
  # (Another program may have been at work, or the Mac may be another one today: only what is still slower in turns with the old program counts.)
  echo "\nOnce more, to be sure."
  if [ -z "$OLD" ] && [ -d $OUT/Reference.app ]; then
    OLD=$OUT/Reference.app REFERENCE=$OUT/old
    rm -rf $OUT/new
    round 1 $RUNS
  else
    round $(( RUNS + 1 )) $(( 2 * RUNS ))
  fi
  python3 $HERE/bench-check.py $OUT/new $REFERENCE; result=$?
fi
exit $result
