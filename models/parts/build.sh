#!/bin/bash
# Builds the drawer film against a Bloodshot checkout and renders icons.   BLOODSHOT=<checkout> models/parts/build.sh [names...]   (SPP=64 SIZE=512)
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:?a Bloodshot checkout}"; D="$B/src/examples/studies/tlwrparts"; O="$R/build/parts"; mkdir -p "$D" "$O"
rsync -a --delete --include '*.blood' --exclude '*' "$R/models/parts/" "$D/"; cd "$B" && ./scripts/bloodshot build tlwrparts || exit 1
ALL=($(sed -n 's/^pub const ALL.*= \[//p' "$D/main.blood" | tr -d '",]')); [ $# -gt 0 ] && WANT=" $* " || WANT=" ${ALL[*]} "
AT=""; for i in "${!ALL[@]}"; do [[ "$WANT" == *" ${ALL[$i]} "* ]] && AT="$AT,f$((i*4)),f$((i*4+1)),f$((i*4+2)),f$((i*4+3))"; done
A="$R/unity/Assets/Resources/art"; export PAM="$O/pam" SPP="${SPP:-64}"; mkdir -p "$PAM"
for n in moon cinder verdigris marl bellows hush ember child_a child_b; do for k in a n; do magick "$A/${n}_$k.png" -alpha off -resize '1024x512!' -type TrueColor -depth 8 "$PAM/${n}_$k.pam"; done; magick "$A/${n}_m.png" -resize '1024x512!' -channel G -evaluate max 8% +channel -type TrueColorAlpha -depth 8 "$PAM/${n}_m.pam"; done
rm -rf "$O/raw"; ./target/tlwrparts --size "${SIZE:-512}x${SIZE:-512}" --scale 1 --stills "$O/raw" --at "${AT:1}" --negative || exit 1
[ -n "$RAW" ] || node "$R/models/parts/icons.mjs" "$O/raw" "$R/unity/Assets/Resources/art" "${ALL[@]}"
