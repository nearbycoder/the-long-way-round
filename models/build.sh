#!/bin/bash
# Machine sprites: compiles the .blood sources in models/<group>/ inside a Bloodshot checkout, writes meshes, and turns them into sprite maps.
#   models/build.sh machine [names...]        BLOODSHOT=<checkout> (default build/bloodshot, cloned if it is missing)  OUT=<folder for the maps>
set -e
R="$(cd "$(dirname "$0")/.." && pwd)"; G="${1:-machine}"; shift || true; B="${BLOODSHOT:-$R/build/bloodshot}"; W="$R/build/$G"; O="${OUT:-$R/unity/Assets/Resources/art}"; mkdir -p "$W/lwm" "$W/lit" "$O"
[ -d "$B" ] || git clone --depth 1 https://github.com/anomalyco/bloodshot "$B"; [ -d "$B/.toolchain" ] || [ -d "$B/target" ] || (cd "$B" && ./scripts/bloodshot setup)
[ "$R/tools/maps/maps.c" -ot "$W/maps" ] || gcc -O3 -march=native -fopenmp -o "$W/maps" "$R/tools/maps/maps.c" -lm -lz
D="$B/src/examples/studies/tlwr_$G"; mkdir -p "$D"
if ! diff -rq --exclude="*.sh" "$R/models/$G" "$D" >/dev/null 2>&1 || [ ! -x "$B/target/tlwr_$G" ]; then rsync -a --delete --include "*.blood" --exclude "*" "$R/models/$G/" "$D/"; rm -f "$B/target/tlwr_$G"; (cd "$B" && ./scripts/bloodshot build "tlwr_$G" 2>&1 | grep -vE "^ok" | head -${ERR:-40}); fi
rm -f "$W/lwm/"*.lwm; "$B/target/tlwr_$G" "$W/lwm" "$@"
for f in "$W/lwm/"*.lwm; do n="$(basename "$f" .lwm)"; "$W/maps" "$f" "$O" --lit "$W/lit/$n.png"; done
