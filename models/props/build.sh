#!/bin/bash
# Builds the props film in a Bloodshot checkout and exports the game's art.
#   BLOODSHOT=<checkout> models/props/build.sh [keys|guests|ui|maps|posters ...]      SPP=96 for final quality
R="$(cd "$(dirname "$0")/../.." && pwd)"; B="${BLOODSHOT:-$R/build/bloodshot}"; A="${ART:-$R/unity/Assets/Resources/art}"; T="${WORK:-$R/build/props}"; H="$R/models/props"; mkdir -p "$A" "$T"
D="$B/src/examples/studies/props"; mkdir -p "$D"; rsync -a --delete --include '*.blood' --exclude '*' "$H/" "$D/"; cd "$B" || exit 1
[ -n "$NOBUILD" ] || ./scripts/bloodshot build props || exit 1
P="${PROPS:-$B/target/props}"; export BLOODSHOT_SPP="${SPP:-64}"
shoot() { # set WxH frames...
  local set=$1 s=$2; shift 2; local f; f=$(printf ',f%s' "$@"); f=${f:1}
  "$P" --set set=$set --size $s --scale 1 --stills "$T/s$set" --at $f >/dev/null 2>>"$T/log" || tail -3 "$T/log"
  BLOODSHOT_SPP=24 "$P" --set set=$set --set matte=true --size $s --scale 1 --stills "$T/m$set" --at $f >/dev/null 2>>"$T/log"; }
cut() { node "$H/cut.mjs" "$T/s$1/f$2.png" "$T/m$1/f$2.png" "$A/$3.png" $4 $5 $6; }
KEYS=(again again2 again3 wire1 wire2 hands swap memory open stories night tempo)
GUESTS=(whale postbox kite teapot satellite umbrella piano swan train415 ring balloon bath)
for w in "${@:-all}"; do
  if [[ $w == all || $w == maps ]]; then "$P" maps "$A" all; fi
  if [[ $w == all || $w == keys ]]; then shoot 0 640x640 $(seq 0 11); for i in ${!KEYS[@]}; do cut 0 $i keypart_${KEYS[$i]} 256 256 trim & done; wait; fi
  if [[ $w == all || $w == guests ]]; then shoot 1 640x640 $(seq 0 11); for i in ${!GUESTS[@]}; do cut 1 $i guest_${GUESTS[$i]} 256 256 trim & done; wait; fi
  if [[ $w == all || $w == ui ]]; then
    shoot 2 1024x512 0 4; shoot 2 1024x384 1 2 9; shoot 2 1024x1024 3 8; shoot 2 512x512 5 6 7; shoot 2 1152x768 10
    cut 2 0 ui_label 512 256; cut 2 1 ui_button 512 192; cut 2 2 ui_button_on 512 192; cut 2 3 ui_plate 512 512; cut 2 4 ui_tab 512 256; cut 2 5 ui_knob 256 256; cut 2 6 ui_screw 128 128; cut 2 7 ui_hook 256 256; cut 2 8 ui_key 512 512; cut 2 9 ui_cylinder 1024 384; cut 2 10 ui_postcard 768 512; fi
done
