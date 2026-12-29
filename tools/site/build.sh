#!/bin/bash
# Turns captures into web media, writes the manifests, draws the share card, and assembles build/pages (site at the root, web build in play/).
#   tools/site/build.sh [--force]        safe to run again and again: only what changed is converted
# Put captures in build/captures/ (every one is optional; png, jpg or webp for pictures):
#   hero.mp4      6 to 30 s of play for the first screen (sound is dropped)     keyart.png   16:9, 2560 wide or more, room on the left for the title
#   trailer.mp4   with sound      trailer.png  its poster                       listen.wav   30 to 90 s of the game's music (wav, mp3 or ogg)
#   gfx/NN_on.png gfx/NN_off.png  technique NN with and without (also looked for in docs/graphics/)
#   act1.png .. act5.png          one picture an act, subject in the middle     shot-1.png .. shot-4.png   for press/
#   loop.mp4      press loop; cut from hero.mp4 when missing
# Part pictures come from unity/Assets/Resources/art/part_<id>.png, notes from unity/Assets/Resources/audio/ins_celesta_* and ins_musicbox_*, sizes from dist/ (tools/release.sh).
# WEB=folder of the web build, default build/out/web.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; cd "$ROOT"; C="${CAPTURES:-build/captures}"; S=site; ART=unity/Assets/Resources/art; AUD=unity/Assets/Resources/audio; WEB="${WEB:-build/out/web}"; FORCE="${1:-}"
mkdir -p "$S"/{media/ins,img/gfx,img/parts,img/acts,data} press docs build/pages
newer() { [ "$FORCE" = --force ] || [ ! -s "$2" ] || [ "$1" -nt "$2" ]; }
find1() { local b="$1" e; shift; for e in "$@"; do [ -s "$b.$e" ] && { echo "$b.$e"; return; }; done; true; }
pic() { local i; i=$(find1 "$1" png jpg jpeg webp); [ -n "$i" ] || return 0; if newer "$i" "$2"; then magick "$i" -auto-orient -resize "$3" -strip -quality "${4:-84}" "$2"; echo "  $2 $(du -h "$2" | cut -f1)"; fi; }
ff() { ffmpeg -v error -y "$@" </dev/null; }

ready() { [ "${READY:-}" = 1 ] && [ "${1##*.}" = mp4 ] && [ "$(basename "$1")" = "$(basename "$2")" ] && cp "$1" "$2"; }      # tools/capture.sh has encoded its films for the page already

echo "pictures"; pic "$C/keyart" $S/img/keyart.webp '2560x>' 82
for n in 01 02 03 04 05 06 07 08 09 10 11 12; do for s in on off; do pic "$C/gfx/${n}_$s" $S/img/gfx/${n}_$s.webp '1600x>' 86; [ -s $S/img/gfx/${n}_$s.webp ] || pic "docs/graphics/${n}_$s" $S/img/gfx/${n}_$s.webp '1600x>' 86; done; done
for n in 1 2 3 4 5; do pic "$C/act$n" $S/img/acts/act$n.webp '1600x1000^>' 80; done; for n in 1 2 3 4; do pic "$C/shot-$n" press/shot-$n.jpg '1920x1080^' 90; done
for id in felt $(sed -nE "s/^ *\{ id: '([a-z0-9]+)'.*/\1/p" $S/js/parts.js); do pic "$ART/part_$id" $S/img/parts/$id.webp '360x360>' 88; done

echo "film and sound"; H=$(find1 "$C/hero" mp4 webm mkv mov)
if [ -n "$H" ]; then newer "$H" $S/media/hero.mp4 && { ready "$H" $S/media/hero.mp4 || ff -i "$H" -an -t 30 -vf "scale='min(1920,iw)':-2,format=yuv420p" -c:v libx264 -preset slow -crf 25 -maxrate 6M -bufsize 12M -movflags +faststart $S/media/hero.mp4; ff -i $S/media/hero.mp4 -frames:v 1 build/pages/.p.png; magick build/pages/.p.png -quality 82 $S/img/hero.webp; rm -f build/pages/.p.png; echo "  hero $(du -h $S/media/hero.mp4 | cut -f1)"; }
  L=$(find1 "$C/loop" mp4 webm mkv mov); L="${L:-$H}"; newer "$L" press/loop.mp4 && { ready "$L" press/loop.mp4 || ff -i "$L" -an -t 8 -vf "scale=1280:720:force_original_aspect_ratio=increase,crop=1280:720,format=yuv420p" -c:v libx264 -preset slow -crf 25 -maxrate 3500k -bufsize 7M -movflags +faststart press/loop.mp4; }; fi
T=$(find1 "$C/trailer" mp4 webm mkv mov); if [ -n "$T" ]; then newer "$T" $S/media/trailer.mp4 && { ready "$T" $S/media/trailer.mp4 || ff -i "$T" -vf "scale='min(1920,iw)':-2,format=yuv420p" -c:v libx264 -preset slow -crf 21 -maxrate 10M -bufsize 20M -c:a aac -b:a 192k -movflags +faststart $S/media/trailer.mp4; ff -ss 4 -i $S/media/trailer.mp4 -frames:v 1 build/pages/.p.png; magick build/pages/.p.png -quality 84 $S/img/trailer.webp; rm -f build/pages/.p.png; echo "  trailer $(du -h $S/media/trailer.mp4 | cut -f1)"; }; pic "$C/trailer" $S/img/trailer.webp '1920x>' 84; fi
M=$(find1 "$C/listen" wav flac ogg mp3 m4a); [ -z "$M" ] || { newer "$M" $S/media/listen.mp3 && ff -i "$M" -vn -t 120 -c:a libmp3lame -b:a 160k $S/media/listen.mp3; }
for v in celesta musicbox; do for f in "$AUD"/ins_${v}_*.ogg "$AUD"/ins_${v}_*.wav; do [ -s "$f" ] || continue; n=$(basename "${f%.*}" | sed "s/ins_${v}_//"); o=$S/media/ins/${v}_$n.mp3; [ "$n" -ge 48 ] && [ "$n" -le 96 ] || continue; newer "$f" "$o" && ff -i "$f" -ac 1 -t 3 -af "afade=t=out:st=2.4:d=0.6" -c:a libmp3lame -b:a 80k "$o"; done; done; true

echo "manifests"; node tools/site/manifest.mjs
if [ "$FORCE" = --force ] || [ ! -s $S/img/share.jpg ] || [ ! -s docs/cover.jpg ] || [ $S/img/keyart.webp -nt $S/img/share.jpg ] || [ tools/site/card.html -nt $S/img/share.jpg ]; then echo "share card, cover and icons"; node tools/site/card.mjs || { [ -s $S/img/share.jpg ] && echo "  NOTE: Chrome did not start, the old card stays: run this again"; }; fi

# The shared page of all games sets the title itself, so press/card.jpg is the plain game: no lettering.
I=$(find1 "$C/card" png); I="${I:-$(find1 "$C/act3" png)}"; [ -z "$I" ] || { magick "$I" -resize '1600x900^' -gravity center -extent 1600x900 -strip -quality 90 press/card.jpg; echo "  press/card.jpg"; }

echo "pages"; rsync -a --delete --exclude play --exclude '.gitkeep' $S/ build/pages/; touch build/pages/.nojekyll
if [ -f "$WEB/index.html" ]; then rsync -a --delete "$WEB/" build/pages/play/; else echo "  NOTE: no web build in $WEB, so play/ is missing"; fi
if grep -rIlF "$HOME/" build/pages --include='*.html' --include='*.js' --include='*.json' --include='*.css' | grep .; then echo "a folder name of this computer is in these files"; exit 1; fi
du -sh --apparent-size build/pages | awk '{print $1 "  build/pages"}'
