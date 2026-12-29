#!/bin/bash
# Run an editor method without a window:   tools/unity.sh Kit.Setup.Run [more editor arguments]
#   PROJ=<folder>  another project folder (default: unity/ next to tools/, or the folder above tools/ if that is the project)
#   LOG=<file>     another log file      NOQUIT=1  leave -quit out (for methods that quit by themselves)
#   GFX=0          -nographics (compile, import, tests; not for captures)      MAX=60  how many lines to show
#   XVFB_NUM=141   the first private display number to try on a machine without a screen (never xvfb-run -a: parallel runs clash)
#   tools/unity.sh -            only compile and import
. "$(dirname "$0")/os.sh"
set -uo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"
if [ -z "${PROJ:-}" ]; then for d in "$R/unity" "$R/game" "$R"; do [ -f "$d/ProjectSettings/ProjectVersion.txt" ] && { PROJ="$d"; break; }; done; fi
[ -n "${PROJ:-}" ] && [ -f "$PROJ/ProjectSettings/ProjectVersion.txt" ] || { echo "no Unity project: set PROJ=<folder>"; exit 2; }
PROJ="$(cd "$PROJ" && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$PROJ/ProjectSettings/ProjectVersion.txt")
U="${UNITY:-$(unity_bin "$V")}"; [ -x "$U" ] || { echo "no editor at $U"; exit 2; }
M="${1:--}"; [ $# -gt 0 ] && shift; NAME="${M//[^A-Za-z0-9._]/}"; NAME="${NAME:-compile}"; [ "$M" = - ] && NAME=compile
L="${LOG:-$R/build/logs/$NAME.log}"; mkdir -p "$(dirname "$L")"
# Unity lists its temporary folder at every start. The one agents inherit is shared by everybody and huge, and editors then hang for minutes right after the "Date:" line of the log. So: a small one per game (short path, .NET puts sockets in it).
export TMPDIR="${UNITY_TMP:-/dev/shm/tlwr-main/tmp}"; mkdir -p "$TMPDIR"
# Library as its own btrfs subvolume: copies for builds are then one instant snapshot instead of ten thousands of files.
[ -e "$PROJ/Library" ] || [ -n "$MAC" ] || btrfs subvolume create "$PROJ/Library" >/dev/null 2>&1 || true
X="$HOME/.local/share/ptt-unity-libs"; [ -d "$X" ] && export LD_LIBRARY_PATH="$X${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
A=(-batchmode -projectPath "$PROJ" -logFile "$L" -desiredWorkerCount "${IMPORT_WORKERS:-6}"); [ "${NOQUIT:-0}" = 1 ] || A+=(-quit); [ "${GFX:-1}" = 0 ] && A+=(-nographics); [ "$M" = - ] || A+=(-executeMethod "$M")
RUN=(); if [ -z "$MAC" ] && [ "${GFX:-1}" != 0 ] && [ -z "${DISPLAY:-}" ]; then command -v xvfb-run >/dev/null && { N="${XVFB_NUM:-171}"; while [ -e "/tmp/.X11-unix/X$N" ]; do N=$((N + 1)); done; RUN=(xvfb-run -n "$N" -s "-screen 0 1920x1080x24"); A+=(-force-vulkan); } || { [ -S /tmp/.X11-unix/X0 ] && export DISPLAY=:0; }; fi
[ -f "$PROJ/Temp/UnityLockfile" ] && in_use "$PROJ/Temp/UnityLockfile" && { echo "another editor has $PROJ open: use a copy (cp -a --reflink=auto, on a Mac cp -Rc) and PROJ="; exit 3; }
# Editors of all games share this machine: more than a few at once push it into swap and everybody waits ten times as long. EDITORS=4 places (3 on a Mac), waited for at most 15 minutes; EDITORS=0 does not wait.
E="${EDITORS:-$([ -n "$MAC" ] && echo 3 || echo 4)}"; LK="$HOME/idle8/locks"; T0=$(date +%s); GOT=0; mkdir -p "$LK"
while [ "$E" -gt 0 ] && [ $GOT = 0 ]; do
  for i in $(seq 1 "$E"); do exec 7>>"$LK/editor.$i"; flock -n 7 && { GOT=1; break; }; exec 7>&-; done
  [ $GOT = 1 ] && break; W=$(($(date +%s) - T0)); [ $W -ge 900 ] && { echo "unity: no free editor place for 15 minutes, starting anyway"; break; }; [ $W -lt 3 ] && echo "unity: $E editors are running on this machine, waiting for a place"; sleep 3
done
S=$(date +%s)
for TRY in 1 2 3; do
  # Never start an editor with nice: all editors of a user share one C# compiler server, and it keeps the priority of the editor that came first. At niceness 10 on a full machine every project then stands still at "Compiling Scripts".
  apple "${RUN[@]}" "$U" "${A[@]}" "$@" 7>&-; C=$?      # helpers that Unity leaves running must not keep the place
  # 7000.0.0b2 forgets to restore the projects it generates when an assembly turns up after the first start (new package, module installed later) and calls that a compiler error.
  # Its build folder is only a cache: without it the next start restores everything (about 15 s more).
  if [ $C != 0 ] && [ $TRY -lt 3 ] && grep -aq "NETSDK1004" "$L" && ! grep -aq "error CS" "$L"; then echo "unity: beta restore bug (NETSDK1004), clearing Library/MSBuild and starting again"; rm -rf "$PROJ/Library/MSBuild"; continue; fi
  # The same folder remembers that the projects of the packages were written, even when they are gone: clearing it writes them again.
  if [ $C != 0 ] && [ $TRY -lt 3 ] && grep -aqE "Could not find file .*\.gen\.csproj" "$L" && ! grep -aq "error CS" "$L"; then echo "unity: package projects are missing, clearing Library/MSBuild and starting again"; rm -rf "$PROJ/Library/MSBuild"; continue; fi; break
done
grep -aE "error [A-Z]+[0-9]+:|^(KIT|BUILD|SETUP|SHOT|TEST|PLAY|BOT|PERF)\b|Shader error|Exception(:|$)|Aborting batchmode|Build Failed|error: |licens.*(fail|error|denied)|executeMethod .*(could not|not found)" "$L" | grep -avE "Licensing::|^\s+at " | sed "s#$PROJ/##g" | awk '!s[$0]++' | head -n "${MAX:-60}"
echo "exit $C after $(($(date +%s) - S)) s, log $L"; exit $C
