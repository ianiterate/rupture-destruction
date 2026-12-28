#!/bin/zsh
# Bakes the buildings of demo scenes after their generators (godot/demo/*.py) have written them. godot-bake.sh house carpark
# "showcase" bakes those of the showcase (godot/showcase/chapters/kit/Frames.cs).
source ${0:A:h}/godot.sh
cd $GODOT_PROJECT
dotnet build 2>&1 | grep -E "error" && exit 1
if [[ $1 == showcase ]]; then
  "$GODOT" --headless --path . res://showcase/chapters/baked/bake.tscn </dev/null 2>&1 | grep -vE "^Godot Engine|^$"
  exit
fi
"$GODOT" --headless --path . res://demo/bake_demos.tscn -- "$@" </dev/null 2>&1 | grep -vE "^Godot Engine|^$"
