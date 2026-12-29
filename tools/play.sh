#!/bin/bash
# Runs the Linux player on a private, invisible screen and lets the Tester play it:  tools/play.sh "new; wait 3; shot a; quit" [out folder] [player]     SIZE=1920x1080  LIMIT=120 (seconds)  HOMEDIR=<folder for the save>
# Nothing reaches the speakers: the game gets a sound card that throws everything away.
R="$(cd "$(dirname "$0")/.." && pwd)"; O="${2:-/dev/shm/tlwr-shots}"; mkdir -p "$O"; P="${3:-$(ls "$(readlink -f /dev/shm/tlwr-main/play/current)"/*.x86_64 | head -1)}"; S="${SIZE:-1920x1080}"
[ -x "$P" ] || { echo "no player: tools/ram.sh dev"; exit 2; }; export W="${S%x*}" H="${S#*x}" XDG_CONFIG_HOME="${HOMEDIR:-$O/home}"; mkdir -p "$XDG_CONFIG_HOME"
printf 'pcm.!default { type null }\nctl.!default { type null }\n' > "$O/.silent.conf"
PULSE_SERVER=unix:/nonexistent PIPEWIRE_REMOTE=nonexistent ALSA_CONFIG_PATH="$O/.silent.conf" "$R/tools/nested.sh" timeout -k 5 "${LIMIT:-120}" "$P" -force-vulkan -screen-width "$W" -screen-height "$H" -screen-fullscreen 0 -logFile "$O/player.log" -test "$1" -out "$O" >/dev/null 2>&1; C=$?
grep -a "^TEST" "$O/player.log"; grep -aE "Exception|error|ERROR|ART missing|BOOT" "$O/player.log" | grep -av "^TEST" | sort | uniq -c | sort -rn | head -${MAX:-15}; echo "exit $C"; exit $C
