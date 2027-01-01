#!/bin/zsh
# The addon as a game gets it: addons/rupture with a copy of the shared code in it, in a folder of its own.
# godot-release.sh [folder]   (default: godot/build, which git leaves out)
source ${0:A:h}/godot.sh
OUT=${1:-$GODOT_PROJECT/build}; OUT=${OUT:A}
python3 ${0:A:h}/godot-addon.py "$OUT"
