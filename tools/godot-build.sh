#!/bin/zsh
# Builds the testing hall of the Godot version as a program for a Mac with an Apple chip, or for Windows when its name ends in .exe.
# godot-build.sh [program]   (default: godot/build/Rupture Testing Hall.app, which git leaves out)
# For Windows it needs microsoft.netcore.app.runtime.win-x64 from nuget.org, of the same version as this Mac's .NET, in tools/.godot-app/packs.
# With PRESET="Benchmark, macOS" before it: the program of tools/bench.sh.
# Needs Godot's export templates in ~/Library/Application Support/Godot/export_templates/4.8.stable.mono.
source ${0:A:h}/godot.sh
OUT=${1:-$GODOT_PROJECT/build/Rupture Testing Hall.app}; OUT=${OUT:a}
PACKS=$RUPTURE/tools/.godot-app/packs
PRESET=${PRESET:-Testing hall, macOS}; [[ "$OUT" == *.exe ]] && PRESET="Testing hall, Windows"
LOG=$(mktemp -t godot-build)
mkdir -p "$OUT:h"
python3 $RUPTURE/tools/godot-runtime-pack.py $DOTNET_ROOT $PACKS || exit 1
# (No package is fetched: the .NET runtime is the one of this Mac, and what only a web server needs is not asked for.)
export RestoreAdditionalProjectSources=$PACKS DisableTransitiveFrameworkReferenceDownloads=true
"$GODOT" --headless --audio-driver Dummy --path $GODOT_PROJECT --export-release "$PRESET" "$OUT" > $LOG 2>&1
# (Godot calls it a success when the C# code did not build.)
if grep -E "Failed to build|export for preset .* failed|Cannot export" $LOG || [ ! -e "$OUT" ]; then echo "not built, see $LOG"; exit 1; fi
grep "WARNING: Rupture" $LOG
echo "built $OUT, $(du -sh "$OUT" | cut -f1 | tr -d ' ')"
rm -f $LOG
