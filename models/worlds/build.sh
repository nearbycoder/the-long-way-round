#!/bin/bash
# Paints every world map, the room, noise, caustics, dirty glass and stars in Blood, and puts them in the game as png.
#   BLOODSHOT=<checkout> models/worlds/build.sh [names]        only some
#   OUT=<dir> SMALL=small models/worlds/build.sh               quarter size, for looking at
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:-$R/build/bloodshot}"; O="${OUT:-$R/unity/Assets/Resources/art}"; T="$R/build/worlds/pam"
[ -d "$B" ] || git clone --depth 1 https://github.com/anomalyco/bloodshot "$B"; [ -d "$B/.toolchain" ] || (cd "$B" && ./scripts/bloodshot setup)
D="$B/src/examples/studies/worlds"; mkdir -p "$D" "$O" "$T"; rsync -a --delete --include '*.blood' --exclude '*' "$R/models/worlds/" "$D/"
if [ -z "$SKIP" ]; then (cd "$B" && ./scripts/bloodshot build worlds) || exit 1; fi
rm -f "$T"/*.pam; (cd "$B" && ./target/worlds bake "$T" "$@" $SMALL) || exit 1
ls "$T"/*.pam | xargs -P 6 -I{} sh -c 'magick "$1" -define png:exclude-chunks=all -define png:compression-level=9 "$2/$(basename "$1" .pam).png"' _ {} "$O"; rm -f "$T"/*.pam
