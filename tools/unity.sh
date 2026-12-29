#!/bin/bash
# Run an editor method without a window:   tools/unity.sh Kit.Setup.Run [more editor arguments]
#   PROJ=<folder>  another project folder (default: unity/ next to tools/, or the folder above tools/ if that is the project)
#   LOG=<file>     another log file      NOQUIT=1  leave -quit out (for methods that quit by themselves)
#   GFX=0          -nographics (compile, import, tests; not for captures)      MAX=60  how many lines to show
#   XVFB_NUM=141   the first private display number to try on a machine without a screen (never xvfb-run -a: parallel runs clash)
#   tools/unity.sh -            only compile and import
set -uo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"
if [ -z "${PROJ:-}" ]; then for d in "$R/unity" "$R/game" "$R"; do [ -f "$d/ProjectSettings/ProjectVersion.txt" ] && { PROJ="$d"; break; }; done; fi
[ -n "${PROJ:-}" ] && [ -f "$PROJ/ProjectSettings/ProjectVersion.txt" ] || { echo "no Unity project: set PROJ=<folder>"; exit 2; }
PROJ="$(cd "$PROJ" && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$PROJ/ProjectSettings/ProjectVersion.txt")
U="${UNITY:-$HOME/Unity/Hub/Editor/$V/Editor/Unity}"; [ -x "$U" ] || { echo "no editor at $U"; exit 2; }
M="${1:--}"; [ $# -gt 0 ] && shift; NAME="${M//[^A-Za-z0-9._]/}"; NAME="${NAME:-compile}"; [ "$M" = - ] && NAME=compile
L="${LOG:-$R/build/logs/$NAME.log}"; mkdir -p "$(dirname "$L")"
X="$HOME/.local/share/ptt-unity-libs"; [ -d "$X" ] && export LD_LIBRARY_PATH="$X${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
A=(-batchmode -projectPath "$PROJ" -logFile "$L"); [ "${NOQUIT:-0}" = 1 ] || A+=(-quit); [ "${GFX:-1}" = 0 ] && A+=(-nographics); [ "$M" = - ] || A+=(-executeMethod "$M")
RUN=(); if [ "${GFX:-1}" != 0 ] && [ -z "${DISPLAY:-}" ]; then command -v xvfb-run >/dev/null && { N="${XVFB_NUM:-171}"; while [ -e "/tmp/.X11-unix/X$N" ] || [ -e "/tmp/.X$N-lock" ]; do N=$((N + 1)); done; RUN=(xvfb-run -n "$N" -s "-screen 0 1920x1080x24"); A+=(-force-vulkan); } || { [ -S /tmp/.X11-unix/X0 ] && export DISPLAY=:0; }; fi
[ -f "$PROJ/Temp/UnityLockfile" ] && command -v fuser >/dev/null && fuser -s "$PROJ/Temp/UnityLockfile" 2>/dev/null && { echo "another editor has $PROJ open: use a copy (cp -a --reflink=auto) and PROJ="; exit 3; }
S=$(date +%s)
for TRY in 1 2 3; do
  "${RUN[@]}" "$U" "${A[@]}" "$@"; C=$?
  # 7000.0.0b2 forgets to restore the projects it generates when an assembly turns up after the first start (new package, module installed later) and calls that a compiler error.
  # Its build folder is only a cache: without it the next start restores everything (about 15 s more).
  if [ $C != 0 ] && [ $TRY -lt 3 ] && grep -aq "NETSDK1004" "$L" && ! grep -aq "error CS" "$L"; then echo "unity: beta restore bug (NETSDK1004), clearing Library/MSBuild and starting again"; rm -rf "$PROJ/Library/MSBuild"; continue; fi; break
done
grep -aE "error [A-Z]+[0-9]+:|^(KIT|BUILD|SETUP|SHOT|TEST|PLAY|BOT|PERF)\b|Shader error|Exception(:|$)|Aborting batchmode|Build Failed|error: |licens.*(fail|error|denied)|executeMethod .*(could not|not found)" "$L" | grep -avE "Licensing::|^\s+at " | sed "s#$PROJ/##g" | awk '!s[$0]++' | head -n "${MAX:-60}"
echo "exit $C after $(($(date +%s) - S)) s, log $L"; exit $C
