#!/bin/bash
# Builds the drawer film against a Bloodshot checkout and renders icons.   BLOODSHOT=<checkout> models/parts/build.sh [names...]   (SPP=64 SIZE=512)
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:?a Bloodshot checkout}"; D="$B/src/examples/studies/tlwrparts"; O="$R/build/parts"; mkdir -p "$D" "$O"
rsync -a --delete --include '*.blood' --exclude '*' "$R/models/parts/" "$D/"; cd "$B" && ./scripts/bloodshot build tlwrparts || exit 1
ALL=($(sed -n 's/^pub const ALL.*= \[//p' "$D/main.blood" | tr -d '",]')); [ $# -gt 0 ] && WANT=" $* " || WANT=" ${ALL[*]} "
AT=""; for i in "${!ALL[@]}"; do [[ "$WANT" == *" ${ALL[$i]} "* ]] && AT="$AT,f$((i*4)),f$((i*4+1)),f$((i*4+2)),f$((i*4+3))"; done
rm -rf "$O/raw"; ./target/tlwrparts --size "${SIZE:-512}x${SIZE:-512}" --scale 1 --set spp="${SPP:-32}" --stills "$O/raw" --at "${AT:1}" --negative || exit 1
[ -n "$RAW" ] || node "$R/models/parts/icons.mjs" "$O/raw" "$R/unity/Assets/Resources/art" "${ALL[@]}"
