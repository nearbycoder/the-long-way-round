#!/bin/bash
# Every picture and film of the page, the README and press/, taken from the real Linux player. One command, safe to repeat:
#   tools/capture.sh [all | stills | gfx | film | trailer | use]      default all. Needs a player: tools/ram.sh dev first (or PLAYER=<file>.x86_64)
#   stills   act1..act5 (without the interface), shot-1..shot-4 (with it), keyart        gfx      NN_on, NN_off for the twelve techniques
#   film     hero.mp4 and loop.mp4 (12 s, no sound)                                      trailer  the scenes, cut to audio/trailer.ogg
#   use      hands what is there to tools/site/build.sh: site/, press/, docs/graphics/, docs/cover.jpg
# Everything goes to $CAP in memory. Frames are deleted as soon as each scene is encoded.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; cd "$ROOT"; CAP="${CAP:-/dev/shm/tlwr-capture}"; W="$CAP/work"; mkdir -p "$CAP/gfx" "$W"; export HOMEDIR="$CAP/home"
play() { LIMIT="${LIMIT:-400}" tools/play.sh "$1" "$W" ${PLAYER:-} | grep -v '^TEST \(shot\|state\|film\)' | cut -c1-400 || true; }
enc() { local n=$1; shift; [ -s "$W/$n/00000.jpg" ] || { echo "no frames for $n"; return 1; }; ffmpeg -v error -y -framerate 30 -i "$W/$n/%05d.jpg" -c:v libx264 -preset veryfast -crf 15 -pix_fmt yuv420p "$@" "$W/$n.mp4" </dev/null; rm -rf "${W:?}/$n"; echo "  $n $(du -h "$W/$n.mp4" | cut -f1)"; }
Q="quality 3; opt textSize 1; opt shake 0"

stills() {      # act1..act5 without the interface, keyart with room on the left for the title, shot-1..shot-4 as the player sees them
  local h="speed 0; wait 1.8" g="speed 1"      # standing still for a moment: no numbers in the air
  (SIZE=1920x1080 play "new; $Q; hideui 1; act 1 6; wait 5; $h; shot act1; $g; act 2 12; wait 5; $h; shot act2; $g; act 3 16; wait 6; $h; shot act3; cam -2 -4 13; wait .6; shot card; cam off; cover -.34 0; wait 5; shot keyart; cover 0 0; $g; act 4 24; wait 5; $h; shot act4; $g; act 5 16; found 3; wait 5; $h; shot act5; quit") & local p1=$!
  W2="$W"; (W="$CAP/work2"; mkdir -p "$W"; HOMEDIR="$CAP/home2" SIZE=1920x1080 play "new; $Q; act 2 9; wait 4; aim 52 .62; wait 1.2; shot shot-1; aim off; act 3 20; wait 4; ui drawer 3; wait 2.5; shot shot-2; ui close; act 4 26; wait 5; shot shot-3; act 5 14; found 3; wait 3; aim 118 .72; wait 2; shot shot-4; quit"; mv "$W"/shot-?.png "$W2/") & wait $p1 $!
  for f in act1 act2 act3 act4 act5 card keyart shot-1 shot-2 shot-3 shot-4; do [ ! -s "$W/$f.png" ] || mv "$W/$f.png" "$CAP/"; done
}
gfx() {      # every technique from the place where it matters, with the machine standing still
  local s="new; $Q; hideui 1; ${GFXVIEW:-act 3 14; wait 5}; opt reducedMotion 1; speed 0; wait .6" i=0 n v
  for v in "0 0 17" "-4.6 4.4 2.6" "-4.6 4.4 3.4" "0 -10 3" "0 0 15" "0 -10 1.8" "0 -9 5" "-6 -14 5" "0 -10 1.6" "0 -4 15" "0 0 5" "0 0 11"; do
    i=$((i + 1)); n=$(printf %02d $i); s="$s; cam $v; tech $i 1; wait .45; shot g_${n}_on; tech $i 0; wait .45; shot g_${n}_off; tech $i 1"; done
  SIZE=1920x1080 play "$s; quit"; for f in "$W"/g_*.png; do mv "$f" "$CAP/gfx/$(basename "$f" | sed 's/^g_//')"; done; }
# plays one script and encodes every scene while the next one is being filmed
reel() { local size=$1 script=$2 n p; shift 2; (SIZE=$size play "$script") & p=$!; for n in "$@"; do while kill -0 $p 2>/dev/null && ! [ -s "$W/$n/notes.txt" ]; do sleep 1; done; [ -d "$W/$n" ] || { sleep 1; continue; }; sleep .5; enc "$n"; done; wait $p; }
film() {
  reel 1600x900 "new; $Q; hideui 1; act 3 20; cover -.34 0; wait 6; film hero 12 30; cover 0 0; act 2 12; wait 5; film loop 9 30; quit" hero loop; ffmpeg -v error -y -i "$W/hero.mp4" -an -c:v libx264 -preset medium -crf 24 -maxrate 5M -bufsize 10M -pix_fmt yuv420p -movflags +faststart "$CAP/hero.mp4" </dev/null
  # the last second fades into the second before the first frame, so the loop has no jump to see
  ffmpeg -v error -y -i "$W/loop.mp4" -filter_complex "[0]split[a][b];[a]trim=1:9,setpts=PTS-STARTPTS[m];[b]trim=0:1,setpts=PTS-STARTPTS[h];[m][h]xfade=transition=fade:duration=1:offset=7,scale=1280:720,format=yuv420p" -an -c:v libx264 -preset slow -crf 23 -maxrate 3400k -bufsize 7M -movflags +faststart "$CAP/loop.mp4" </dev/null; echo "  loop $(du -h "$CAP/loop.mp4" | cut -f1)"
}
trailer() {      # 45 s, cut on the music: throw at 2 s, the wire at 5.4 s, a new layer every four seconds from 8 s, everyone at 24 s, the last throw at 40 s
  local pull="" i; for i in $(seq 1 44); do pull+="aim $(python3 -c "k=$i/44; print(f'{58+14*(1-k)**2:.2f} {.62*(1-(1-k)**2):.3f}')"); film a$(printf %02d "$i") .034 30; "; done
  reel 1600x900 "new; $Q; wait 3; film a00 .5 30; ${pull}aim off; throw 58 .62; film a99 6 30; act 1 7; wait 3; film s2 4.4 30; act 2 13; wait 4; film s3 4.4 30; act 3 20; wait 4; ui drawer 3; wait .2; film s4 4.4 30; ui close; wait 2; film s5 4.4 30; act 4 26; wait 4; film s6 8.4 30; act 5 14; found 4; wait 4; aim 112 .7; film s7 8.4 30; aim off; hideui 1; act 4 30; cover -.34 0; wait 6; film s8 5.4 30; quit" s2 s3 s4 s5 s6 s7 s8
  mkdir -p "$W/s1"; i=0; for f in "$W"/a[0-9][0-9]/*.jpg; do mv "$f" "$W/s1/$(printf %05d $i).jpg"; i=$((i + 1)); done; rm -rf "$W"/a[0-9][0-9]; enc s1; splice
}
splice() {
  local a=() f="" i n=0 at=(0 8 12 16 20 24 32 40) len=(8 4 4 4 4 8 8 5); for i in 1 2 3 4 5 6 7 8; do [ -s "$W/s$i.mp4" ] || { echo "scene $i is missing"; return 1; }; a+=(-i "$W/s$i.mp4"); f+="[$n:v]trim=0:${len[$n]},setpts=PTS-STARTPTS,fps=30,tpad=stop_mode=clone:stop_duration=1,trim=0:${len[$n]},scale=1600:900,setsar=1[v$n];"; n=$((n + 1)); done
  for i in 0 1 2 3 4 5 6 7; do f+="[v$i]"; done
  ffmpeg -v error -y "${a[@]}" -loop 1 -framerate 30 -t 5 -i tools/site/title.png -i audio/trailer.ogg -filter_complex "${f}concat=n=8:v=1[c];[8]scale=1600:900,format=rgba,fade=in:st=0:d=0.8:alpha=1,setpts=PTS+40/TB[t];[c][t]overlay=eof_action=pass,fade=in:st=0:d=0.5,fade=out:st=44.2:d=0.8,format=yuv420p[v]" -map "[v]" -map 9:a -t 45 -c:v libx264 -preset medium -crf 21 -maxrate 7M -bufsize 14M -movflags +faststart -c:a aac -b:a 192k "$CAP/trailer.mp4" </dev/null; echo "  trailer $(du -h "$CAP/trailer.mp4" | cut -f1)"
}
use() {
  mkdir -p docs/graphics; local f; for f in "$CAP"/gfx/*.png; do [ -s "$f" ] || continue; magick "$f" -resize '1280x>' -strip -quality 84 "docs/graphics/$(basename "${f%.png}").webp"; done
  READY=1 CAPTURES="$CAP" tools/site/build.sh "${1:-}"
}
case "${1:-all}" in all) stills; gfx; film; trailer; use --force;; stills|gfx|film|trailer|splice) "$1";; use) use "${2:-}";; *) sed -n 2,8p "$0"; exit 1;; esac
