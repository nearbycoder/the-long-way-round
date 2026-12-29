#!/bin/bash
# Every icon from one square picture (1024 or larger, no transparency needed):   tools/icons.sh <picture.png> [accent colour for the frame round the Android icon, default: taken from the picture's edge]
# Writes Assets/Icon/{icon,icon-adaptive,icon-mono}.png and the web page's favicon, touch icon and app icon. Then run Kit.EditorTools.Setup.Run (tools/build.sh does).
. "$(dirname "$0")/os.sh"
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; for d in "${PROJ:-}" "$R/unity" "$R/game" "$R"; do [ -n "$d" ] && [ -f "$d/ProjectSettings/ProjectVersion.txt" ] && { P="$d"; break; }; done
S="${1:?usage: tools/icons.sh <picture> [colour]}"; I="$P/Assets/Icon"; W="$P/Assets/WebGLTemplates/Kit/TemplateData"; mkdir -p "$I" "$W"
magick "$S" -resize 1024x1024^ -gravity center -extent 1024x1024 -strip PNG32:"$I/icon.png.tmp"; mv "$I/icon.png.tmp" "$I/icon.png"
C="${2:-$(magick "$I/icon.png" -alpha remove -resize 3x3! -format '%[pixel:p{0,0}]' info:)}"
# Android cuts the adaptive icon to a circle or a squircle of about two thirds: the picture sits in the middle of a blurred copy of itself.
magick \( "$I/icon.png" -background "$C" -alpha remove -blur 0x60 \) \( "$I/icon.png" -resize 700x700 \) -gravity center -composite -strip PNG24:"$I/icon-adaptive.png"
magick "$I/icon.png" -alpha remove -colorspace Gray -auto-level -resize 620x620 \( +clone \) -alpha off -compose CopyOpacity -composite -fill white -colorize 100 -background none -gravity center -extent 1024x1024 -strip PNG32:"$I/icon-mono.png"
magick "$I/icon.png" -resize 64x64 "$W/favicon.png"; magick "$I/icon.png" -background "$C" -alpha remove -resize 180x180 "$W/touch-icon.png"; magick "$I/icon.png" -resize 512x512 "$W/app-icon.png"; ls -la "$I"/*.png "$W"/*.png | awk '{print $5, $9}'
