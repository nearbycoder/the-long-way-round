#!/bin/bash
# Works on a copy of the Unity project in memory, because the disk of this machine can stall for minutes:
#   tools/ram.sh sync             copy scripts and art into the copy, bring new .meta files back
#   tools/ram.sh dev              sync, then a Linux development player in $RAM/out/dev
#   tools/ram.sh run <method>     sync, then any editor method
#   tools/ram.sh build <target>   tools/build.sh with everything in memory, results in $RAM/out
R="$(cd "$(dirname "$0")/.." && pwd)"; RAM="${RAM:-/dev/shm/tlwr-main}"; P="$RAM/unity"; mkdir -p "$P" "$RAM/out" "$RAM/logs"
into() { rsync -a --delete --exclude='*.meta' "$R/unity/Assets/" "$P/Assets/"; rsync -a --include='*/' --include='*.meta' --exclude='*' --ignore-existing "$R/unity/Assets/" "$P/Assets/"; rsync -a "$R/unity/Packages" "$R/unity/ProjectSettings" "$R/unity/kit.json" "$P/"; }
back() { rsync -a --include='*/' --include='*.meta' --exclude='*' --ignore-existing "$P/Assets/" "$R/unity/Assets/"; rsync -a --ignore-existing "$P/Assets/Settings" "$P/Assets/Scenes" "$R/unity/Assets/" 2>/dev/null; rsync -a "$P/ProjectSettings" "$R/unity/"; }
into || { sleep 2; into; }
case "${1:-dev}" in
  sync) back;;
  dev) KIT_OUT="$RAM/out" KIT_BUILD=Dev PROJ="$P" LOG="$RAM/logs/dev.log" "$R/tools/unity.sh" Kit.EditorTools.Build.With -buildTarget Linux64; C=$?; back; exit $C;;
  run) shift; M="$1"; shift; KIT_OUT="$RAM/out" PROJ="$P" LOG="$RAM/logs/$M.log" "$R/tools/unity.sh" "$M" "$@"; C=$?; back; exit $C;;
  build) shift; KIT_OUT="$RAM/out" PROJ="$P" "$R/tools/build.sh" "$@"; exit $?;;
esac
