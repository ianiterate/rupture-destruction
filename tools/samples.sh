#!/bin/zsh
# Puts the demo scenes of unity/Samples~ into the project, over the copy that is there.
source "${0:A:h}/unity.sh"
mkdir -p "$PROJECT/Assets/Samples/Demo"
rsync -a "$RUPTURE/unity/Samples~/Demo/" "$PROJECT/Assets/Samples/Demo/"
