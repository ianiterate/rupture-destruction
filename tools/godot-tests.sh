#!/bin/zsh
# Rupture's own tests in Godot, without a window. Each argument is part of a test's name: only those run.
source ${0:A:h}/godot.sh
cd $GODOT_PROJECT
dotnet build -v q --nologo 2>&1 | grep -E "error|warn" | sort -u
[[ ${pipestatus[1]} == 0 ]] || exit 1
# (A fresh clone has not brought in its models and pictures yet.)
[ -d .godot/imported ] || "$GODOT" --headless --path . --import </dev/null >/dev/null 2>&1
log=$GODOT_PROJECT/.godot/tests.log
"$GODOT" --headless --path . --fixed-fps 50 --quit-after 5000000 res://tests/tests.tscn -- "$@" </dev/null 2>&1 | grep --line-buffered -vE "^ +(at:|\[)|^$|C# backtrace" | tee "$log"
failed=${pipestatus[1]}
# (Cut off, it says nothing of how many passed: that is a failure too.)
grep -q "tests pass" "$log" || { echo "The run was cut off before its end."; exit 1; }
exit $failed
