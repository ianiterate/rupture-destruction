#!/bin/zsh
# Where Unity is, for the other scripts: source it, then start "$UNITY".
# Unity can hang for ever at start on this Mac while it waits for Spotlight. Started through a folder of links that
# holds only what is needed, it does not. The project's sound is off for the same reason (the Mac's sound service).
RUPTURE=${0:A:h:h}
EDITOR=${UNITY_EDITOR_PATH:-/Applications/Unity/Hub/Editor/6000.7.0f1}
LINKS=${TMPDIR:-/tmp}/rupture-unity
mkdir -p "$LINKS/PlaybackEngines"
[ -e "$LINKS/Unity.app" ] || ln -s "$EDITOR/Unity.app" "$LINKS/Unity.app"
for e in MacStandaloneSupport WindowsStandaloneSupport WebGLSupport; do
  [ -e "$LINKS/PlaybackEngines/$e" ] || [ ! -d "$EDITOR/PlaybackEngines/$e" ] || ln -s "$EDITOR/PlaybackEngines/$e" "$LINKS/PlaybackEngines/$e"
done
UNITY="$LINKS/Unity.app/Contents/MacOS/Unity"
PROJECT="$RUPTURE/unity-project"
