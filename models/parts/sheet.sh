#!/bin/bash
# A contact sheet on green felt: every icon large, and again at 64 px.   models/parts/sheet.sh out.png [names...]
R="$(cd "$(dirname "$0")/../.." && pwd)"; O="$1"; shift; A="$R/unity/Assets/Resources/art"; [ $# -gt 0 ] || set -- $(sed -n 's/^pub const ALL.*= \[//p' "$R/models/parts/main.blood" | tr -d '",]')
T=$(mktemp -d); i=100; for n in "$@"; do f="$A/${PREFIX:-part_}$n.png"; [ -f "$f" ] || continue; i=$((i+1)); magick -size 264x208 xc:'#24402f' \( "$f" -resize 200x200 \) -geometry +0+4 -composite \( "$f" -resize 64x64 \) -geometry +198+130 -composite -fill '#e8dcc0' -font /usr/share/fonts/noto/NotoSans-Regular.ttf -pointsize 15 -gravity northeast -annotate +6+4 "$n" "$T/$i.png"; done
magick montage "$T"/*.png -tile "${COLS:-7}x" -geometry +2+2 -background '#16281d' "$O"; rm -r "$T"
