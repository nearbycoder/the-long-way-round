#!/bin/bash
# Works on a copy of the Unity project in memory, because the disk of this machine can stall for minutes:
#   tools/ram.sh sync             copy scripts and art into the copy, bring new .meta files back
#   tools/ram.sh dev              sync, then a Linux development player; tools/play.sh always plays the newest finished one
#   tools/ram.sh run <method>     sync, then any editor method
#   tools/ram.sh build <target>   tools/build.sh with everything in memory, results in $RAM/out
# One at a time: a second caller waits, and if a build that started after its call is already done, it does not build again.
R="$(cd "$(dirname "$0")/.." && pwd)"; RAM="${RAM:-/dev/shm/tlwr-main}"; P="$RAM/unity"; mkdir -p "$P" "$RAM/out" "$RAM/logs" "$RAM/play" "$RAM/twin"
into() { rsync -a --delete --exclude='*.meta' "$R/unity/Assets/" "$P/Assets/"; rsync -a --include='*/' --include='*.meta' --exclude='*' --ignore-existing "$R/unity/Assets/" "$P/Assets/"; rsync -a "$R/unity/Packages" "$R/unity/ProjectSettings" "$R/unity/kit.json" "$P/"; }
back() { rsync -a --include='*/' --include='*.meta' --exclude='*' --ignore-existing "$P/Assets/" "$R/unity/Assets/"; rsync -a --ignore-existing "$P/Assets/Settings" "$P/Assets/Scenes" "$R/unity/Assets/" 2>/dev/null; rsync -a "$P/ProjectSettings" "$R/unity/"; }
lock() { exec 7>"$RAM/.lock"; flock 7; }
case "${1:-dev}" in
  sync) lock; into; back;;
  dev) T0=$(date +%s); lock; if [ "$(cat "$RAM/play/started" 2>/dev/null || echo 0)" -ge "$T0" ]; then echo "a newer build is already there: $(readlink "$RAM/play/current")"; exit 0; fi
       T1=$(date +%s); into; KIT_OUT="$RAM/out" KIT_BUILD=Dev PROJ="$P" LOG="$RAM/logs/dev.log" "$R/tools/unity.sh" Kit.EditorTools.Build.With -buildTarget Linux64 7>&-; C=$?; back; grep -aq "Shader error in" "$RAM/logs/dev.log" && { grep -a "Shader error in" "$RAM/logs/dev.log" | sort -u | cut -c1-300; C=9; }
       if [ $C = 0 ]; then D="$RAM/play/$(date +%H%M%S)"; cp -r "$RAM/out/dev" "$D"; ln -sfn "$D" "$RAM/play/current"; echo $T1 > "$RAM/play/started"; ls -dt "$RAM"/play/[0-9]* | tail -n +4 | xargs -r rm -rf; echo "player: $D"; fi; exit $C;;
  run) shift; lock; into; M="$1"; shift; KIT_OUT="$RAM/out" PROJ="$P" LOG="$RAM/logs/$M.log" "$R/tools/unity.sh" "$M" "$@" 7>&-; C=$?; back; exit $C;;
  build) shift; KIT_OUT="$RAM/out" PROJ="$P" "$R/tools/build.sh" "$@"; exit $?;;
esac
