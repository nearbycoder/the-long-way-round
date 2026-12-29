#!/bin/bash
# Build players from Linux or a Mac.   tools/build.sh <web|windows|mac|linux|android|dev|desktop|all> [--quick] [--here] [--no-setup]
#   web       IL2CPP, takes a heavy slot. Twice: DXT for computers and ASTC for phones, one page that picks. --quick: DXT only, little optimising
#   android   IL2CPP, takes a heavy slot. Signed with the release key of this game (tools/android.sh)
#   windows, mac, linux   CoreCLR, no slot needed.  desktop = these three in one editor start.  dev = unpacked development player for this computer, for tests, fastest
#   all       web in one editor, desktop and then android in another
# Results: build/out/<target>. Every group builds in its own copy of the project (build/twin/<web|desktop|android>, cheap with btrfs and APFS), so your editor can stay open. --here builds in the project itself.
. "$(dirname "$0")/os.sh"
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; T="$ROOT/tools"; if [ -z "${PROJ:-}" ]; then for d in "$ROOT/unity" "$ROOT/game" "$ROOT"; do [ -f "$d/ProjectSettings/ProjectVersion.txt" ] && { PROJ="$d"; break; }; done; fi; export KIT_OUT="${KIT_OUT:-$ROOT/build/out}"
Q=(); HERE=0; SET=1; W=""; ARGS=("$@"); for a in "$@"; do case "$a" in --quick|-quick) Q=(-quick);; --here) HERE=1;; --no-setup) SET=0;; -*) echo "unknown option $a"; exit 2;; *) W="$a";; esac; done
[ -n "$W" ] || { sed -n 2,8p "$0"; exit 2; }; mkdir -p "$KIT_OUT" "$ROOT/build/logs" "$ROOT/build/twin"
twin() {        # a copy of the project for one group of targets, brought up to date
  [ $HERE = 1 ] && { echo "$PROJ"; return; }; local d="$ROOT/build/twin/$1"
  if [ ! -d "$d/Library" ]; then mkdir -p "$d"; [ -d "$PROJ/Library" ] && { rm -rf "$d/Library.new"; { [ -z "$MAC" ] && [ "$(stat -c %i "$PROJ/Library")" = 256 ] && btrfs subvolume snapshot "$PROJ/Library" "$d/Library.new" >/dev/null 2>&1; } || clone "$PROJ/Library" "$d/Library.new" 2>/dev/null; rm -rf "$d"/Library.new/{MSBuild,Bee,ArtifactDB-lock,SourceAssetDB-lock}; mv "$d/Library.new" "$d/Library"; }; fi
  rsync -a --delete --exclude /Library --exclude /Temp --exclude /Logs --exclude /UserSettings --exclude /obj --exclude /build --exclude /.git --exclude '*.csproj' --exclude '*.slnx' --exclude /NuGet.config --exclude /global.json "$PROJ/" "$d/" >&2; echo "$d"
}
go() {          # group, method, build target, more arguments
  local p c; exec 8>"$ROOT/build/twin/.$1.lock"; flock 8; p="$(twin "$1")"
  # The order matters: Setup first makes sure that pipelines, quality levels and included shaders exist, in the same editor start.
  local m="Kit.EditorTools.Build.$2"; [ $SET = 1 ] && m="Kit.EditorTools.Build.With"
  # Stop as soon as a shader comes out empty: the player would be black, and linking it takes ten minutes more
  local L="$ROOT/build/logs/$2.log" w; rm -f "$L"; ( while sleep 3; do grep -aqE "All SubShaders were stripped|^Shader error in" "$L" 2>/dev/null || continue; echo "STOPPED: shaders are empty or do not compile, see $L"; for q in $(pgrep -f -- "-projectPath $p "); do kill "$q" 2>/dev/null; done; break; done ) 8>&- & w=$!
  KIT_BUILD="$2" PROJ="$p" LOG="$ROOT/build/logs/$2.log" "$T/unity.sh" "$m" -buildTarget "$3" "${Q[@]}" 8>&-; c=$?; kill $w 2>/dev/null; exec 8>&-
  # A player whose URP shaders came out empty starts, runs and shows black: that is a failed build
  [ $c != 0 ] || ! grep -aq "^Shader error in" "$L" || { echo "FAILED: $(grep -a "^Shader error in" "$L" | sort -u | head -3)"; c=9; }
  if [ $c = 0 ] && grep -aq "All SubShaders were stripped" "$ROOT/build/logs/$2.log"; then echo "FAILED: $(grep -ac "All SubShaders were stripped" "$ROOT/build/logs/$2.log") shaders came out empty, this player would be black. Remove $p/Library/tlwr-shaders-read-again and build again"; c=9; fi; return $c
}
heavy() { [ "${KIT_LOCK_HELD:-}" = heavy ] && return 1; "$T/lock.sh" "$0" "$1" "${Q[@]}" $([ $HERE = 1 ] && echo --here) $([ $SET = 0 ] && echo --no-setup); exit $?; }
size() { du -sh --apparent-size "$1" 2>/dev/null | awk '{print "size " $1 "  " $2}'; }
case "$W" in
  dev) if [ -n "$MAC" ]; then go desktop Dev OSXUniversal && "$T/macsign.sh" "$KIT_OUT"/dev/*.app && size "$KIT_OUT/dev"; else go desktop Dev Linux64 && size "$KIT_OUT/dev"; fi;;
  linux) go desktop Linux Linux64 && size "$KIT_OUT/linux";;
  windows) go desktop Windows Win64 && size "$KIT_OUT/windows";;
  mac) go desktop Mac OSXUniversal && { "$T/macsign.sh" "$KIT_OUT"/mac/*.app || echo "mac: not signed, run tools/macsign.sh"; size "$KIT_OUT/mac"; };;
  desktop) "$0" linux "${ARGS[@]:1}" && "$0" windows "${ARGS[@]:1}" && "$0" mac "${ARGS[@]:1}";;
  web) heavy web; go web Web WebGL && python3 "$T/webscrub.py" "$KIT_OUT/web" && size "$KIT_OUT/web";;
  android) heavy android; SLUG=$(python3 -c 'import json,sys;print(json.load(open(sys.argv[1]))["slug"])' "$PROJ/kit.json"); eval "$("$T/android.sh" key "$SLUG")" || exit 1; go android Android Android && "$T/android.sh" scrub "$KIT_OUT/android/$SLUG.apk" "$SLUG" && "$T/android.sh" check "$KIT_OUT/android/$SLUG.apk";;
  all) R=("${ARGS[@]}"); for i in "${!R[@]}"; do [ "${R[$i]}" = all ] && unset "R[$i]"; done
       "$0" web "${R[@]}" > "$ROOT/build/logs/all-web.txt" 2>&1 & A=$!; X=0; "$0" linux "${R[@]}" || X=1; "$0" windows "${R[@]}" || X=1; "$0" mac "${R[@]}" || X=1; "$0" android "${R[@]}" || X=1; wait $A || X=1; cat "$ROOT/build/logs/all-web.txt"; exit $X;;
  *) echo "unknown target $W"; exit 2;;
esac
