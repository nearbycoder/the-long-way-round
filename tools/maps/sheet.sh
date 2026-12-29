#!/bin/bash
# Contact sheet of sprite maps: albedo, normal, masks, emission, and the three relit views.   tools/maps/sheet.sh out.png name...
R="$(cd "$(dirname "$0")/../.." && pwd)"; A="${ART:-$R/unity/Assets/Resources/art}"; L="${LIT:-$R/build/machine/lit}"; O="$1"; shift; T="$(mktemp -d)"; S="${CELL:-300}"
for n in "$@"; do magick \( "$A/${n}_a.png" -background '#2a3644' -flatten -resize ${S}x${S} \) \( "$A/${n}_n.png" -resize ${S}x${S} \) \( "$A/${n}_m.png" -alpha off -resize ${S}x${S} \) \( "$A/${n}_m.png" -alpha extract -resize ${S}x${S} \) \( "$L/$n.png" -resize $((S*3))x${S} \) +append "$T/$n.png" & done; wait
F=(); for n in "$@"; do F+=("$T/$n.png"); done; magick "${F[@]}" -append "$O"; rm -r "$T"
