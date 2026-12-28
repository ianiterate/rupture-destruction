#!/bin/zsh
# Where Godot is, for the other scripts: source it, then start "$GODOT".
# Godot 4.8 needs .NET 10. The one that comes inside Unity 6.7 is used, so nothing more has to be installed.
RUPTURE=${0:A:h:h}
GODOT="$RUPTURE/tools/.godot-app/app/Godot_mono.app/Contents/MacOS/Godot"
export DOTNET_ROOT=${GODOT_DOTNET:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/Resources/Scripting/DotNetSdk}
export PATH="$DOTNET_ROOT:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
GODOT_PROJECT="$RUPTURE/godot"
# (Started without a terminal, the editor reads its environment again from the login shell, which can name another .NET. With this it does not.)
export __GODOT_SHELL_ENV_SET=1
