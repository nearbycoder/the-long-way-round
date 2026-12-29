#!/bin/bash
# Runs the Linux player without a screen and lets the Tester play it:  tools/play.sh "new; wait 3; shot a; quit" [out folder] [player]     SIZE=1920x1080  LIMIT=120 (seconds)  HOMEDIR=<folder for the save>
R="$(cd "$(dirname "$0")/.." && pwd)"; O="${2:-/dev/shm/tlwr-shots}"; mkdir -p "$O"; P="${3:-$(ls "$(readlink -f /dev/shm/tlwr-main/play/current)"/*.x86_64 | head -1)}"; S="${SIZE:-1920x1080}"; N=171; while [ -e "/tmp/.X11-unix/X$N" ] || [ -e "/tmp/.X$N-lock" ]; do N=$((N + 1)); done
export XDG_CONFIG_HOME="${HOMEDIR:-/dev/shm/tlwr-main/home-$N}"; mkdir -p "$XDG_CONFIG_HOME"
timeout "${LIMIT:-120}" xvfb-run -n $N -s "-screen 0 ${S}x24" "$P" -force-vulkan -screen-width "${S%x*}" -screen-height "${S#*x}" -screen-fullscreen 0 -logFile "$O/player.log" -test "$1" -out "$O" 2>/dev/null | grep "^TEST"; C=${PIPESTATUS[0]}
grep -aE "Exception|error|ERROR|ART missing|BOOT" "$O/player.log" | grep -av "^TEST" | sort | uniq -c | sort -rn | head -${MAX:-15}; echo "exit $C"; exit $C
