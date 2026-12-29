#!/bin/bash
# Run an editor method without a window:   tools/unity.sh Kit.Setup.Run [more editor arguments]
#   PROJ=<folder>  another project folder (default: unity/ next to tools/, or the folder above tools/ if that is the project)
#   LOG=<file>     another log file      NOQUIT=1  leave -quit out (for methods that quit by themselves)
#   GFX=0          -nographics (compile, import, tests; not for captures)      MAX=60  how many lines to show
#   XD=<171..179>  X display number (default: the first free one; this game owns 171 to 179 on this machine)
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
A=(-batchmode -force-vulkan -projectPath "$PROJ" -logFile "$L"); [ "${NOQUIT:-0}" = 1 ] || A+=(-quit); [ "${GFX:-1}" = 0 ] && A+=(-nographics); [ "$M" = - ] || A+=(-executeMethod "$M")
RUN=(); if [ "${GFX:-1}" != 0 ] && [ -z "${DISPLAY:-}" ]; then command -v xvfb-run >/dev/null && { N=${XD:-}; if [ -z "$N" ]; then for n in 171 172 173 174 175 176 177 178 179; do [ -e /tmp/.X$n-lock ] || { N=$n; break; }; done; fi; RUN=(xvfb-run -n "${N:-179}" -s "-screen 0 1920x1080x24"); } || { [ -S /tmp/.X11-unix/X0 ] && export DISPLAY=:0; }; fi
[ -f "$PROJ/Temp/UnityLockfile" ] && command -v fuser >/dev/null && fuser -s "$PROJ/Temp/UnityLockfile" 2>/dev/null && { echo "another editor has $PROJ open: use a copy (cp -a --reflink=auto) and PROJ="; exit 3; }
S=$(date +%s); "${RUN[@]}" "$U" "${A[@]}" "$@"; C=$?
grep -aE "error CS|^(KIT|BUILD|SETUP|SHOT|TEST|PLAY|BOT|PERF)\b|Shader error|Exception(:|$)|Aborting batchmode|Build Failed|error: |licens.*(fail|error|denied)|executeMethod .*(could not|not found)" "$L" | grep -avE "Licensing::|^\s+at " | sed "s#$PROJ/##g" | awk '!s[$0]++' | head -n "${MAX:-60}"
echo "exit $C after $(($(date +%s) - S)) s, log $L"; exit $C
