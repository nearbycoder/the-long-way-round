#!/bin/bash
# Traces the icon and makes every icon file from it.   models/props/icon.sh [work folder]      SPP=72 for final quality; KEEP=1 uses the pictures already in the work folder
set -euo pipefail
H="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$H/../.." && pwd)"; T="${1:-$R/build/icon}"; A="$R/unity/Assets/Art"; I="$R/unity/Assets/Icon"; mkdir -p "$T" "$A" "$I"
if [ -z "${KEEP:-}" ]; then g++ -Ofast -march=native -w "$H/icon.cpp" -o "$T/icon" -lpthread; "$T/icon" "$T/full" 1024 "${SPP:-72}" 0; "$T/icon" "$T/fg" 1024 "${SPP:-72}" 1 2.76; fi
magick "$T/full.ppm" -strip PNG24:"$A/icon.png"
magick "$T/fg.ppm" "$T/fg.pgm" -alpha off -compose CopyOpacity -composite -strip PNG32:"$A/icon-fg.png"
magick -size 1024x1024 xc:white "$T/fg.pgm" -alpha off -compose CopyOpacity -composite -strip PNG32:"$A/icon-mono.png"
"$R/tools/icons.sh" "$A/icon.png" '#03080a'
# Android shows a circle or squircle from the middle two thirds: the whole dish sits just inside it, on the same dark ground. The one-colour icon is the real outline, not a grey copy.
magick -size 1024x1024 xc:'#03080a' \( "$A/icon.png" -resize 656x656 \( -size 656x656 xc:black -fill white -draw 'circle 328,328 328,4' -blur 0x1 \) -alpha off -compose CopyOpacity -composite \) -compose over -gravity center -composite -strip PNG24:"$I/icon-adaptive.png"
cp "$A/icon-mono.png" "$I/icon-mono.png"
magick "$A/icon.png" -filter Lanczos -resize 180x180 -strip "$R/site/img/icon-180.png"; magick "$A/icon.png" -filter Lanczos -resize 32x32 -unsharp 0x0.6+0.5+0 -strip "$R/site/img/icon-32.png"
