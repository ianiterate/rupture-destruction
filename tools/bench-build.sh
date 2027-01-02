#!/bin/zsh
# Builds the program that tools/bench.sh runs: Rupture's own benchmark, a release build for the Mac.
#   tools/bench-build.sh unity|godot PROGRAM.app        (the Unity project must not be open)
#   tools/bench-build.sh web|webgpu FOLDER              Unity's walls as a web page, for tools/web-bench.mjs
HERE=${0:A:h} OUT=${2:A}
mkdir -p "${OUT:h}"
rm -rf "$OUT"
if [[ $1 == godot ]]; then
  PRESET="Benchmark, macOS" zsh $HERE/godot-build.sh "$OUT"
  exit
fi
source $HERE/unity.sh
LOG="$PROJECT/Logs/bench-build.log"
mkdir -p "${LOG:h}"
case $1 in web) FOR=Web TARGET=WebGL;; webgpu) FOR=WebGpu TARGET=WebGL;; *) FOR=Mac TARGET=StandaloneOSX;; esac
"$UNITY" -batchmode -projectPath "$PROJECT" -buildTarget $TARGET -logFile "$LOG" -executeMethod BuildBench.$FOR -to "$OUT" </dev/null >/dev/null 2>&1
made=$?
grep -E "error CS|Benchmark: build|^[A-Za-z]*Exception" "$LOG" | sort -u | head
# (What the build asked of the project goes back.)
git -C "$RUPTURE" checkout -q -- unity-project/ProjectSettings unity-project/Assets/UniversalRenderPipelineGlobalSettings.asset unity-project/Assets/DefaultVolumeProfile.asset
git -C "$RUPTURE/unity" checkout -q -- Materials
rm -rf "${OUT%.app}_BackUpThisFolder_ButDontShipItWithYourGame"
[[ $made == 0 && -e "$OUT" ]] || { echo "not built, see $LOG"; exit 1; }
