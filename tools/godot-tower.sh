#!/bin/zsh
# The tower that is measured in Godot (demo/tower_bench): builds the project, then runs it. Arguments go to the scene, for example: --steps 600 --out times.csv
source ${0:A:h}/godot.sh
cd $GODOT_PROJECT
dotnet build 2>&1 | grep -E "error|Build succ" | sort -u | head -40
# (No sound: this Mac's sound service can hang a program at its start.)
# (What Godot says at its end about things not freed is left out: meshes it shares are kept until the end.)
"$GODOT" --audio-driver Dummy --path . --resolution 1280x720 --fixed-fps 50 --disable-vsync res://demo/tower_bench.tscn -- "$@" </dev/null 2>&1 | grep -vE "^(ERROR|WARNING): .*(exit|[Ll]eaked)|^ +at:"
