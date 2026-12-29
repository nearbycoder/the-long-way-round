#!/bin/bash
# Runs a command on a private screen that nobody sees:   tools/nested.sh <command> [arguments]      W=1920 H=1080 set its size
# With a desktop session it uses its own KWin with a virtual output, own D-Bus and own config folders (the real desktop is never touched). Without one it uses xvfb-run.
# A Mac has no such thing: there the command simply runs, and play.sh keeps the game invisible with -batchmode.
. "$(dirname "$0")/os.sh"
set -uo pipefail; [ $# -gt 0 ] || { sed -n '2,4p' "$0"; exit 2; }; [ -z "$MAC" ] || exec "$@"; W="${W:-1920}"; H="${H:-1080}"
if [ "${NEST:-auto}" = xvfb ] || ! command -v kwin_wayland >/dev/null; then command -v xvfb-run >/dev/null || { echo "needs kwin_wayland or xvfb-run"; exit 2; }; D="${XVFB_NUM:-$((200 + $$ % 700))}"; while [ -e "/tmp/.X11-unix/X$D" ]; do D=$((D + 1)); done   # never xvfb-run -a: parallel runs clash
  exec env -u WAYLAND_DISPLAY xvfb-run -n "$D" -s "-screen 0 ${W}x${H}x24 +extension GLX +render" "$@"; fi
N="$(mktemp -d "${TMPDIR:-/tmp}/kit-nested.XXXXXX")"; mkdir -p "$N"/{config,data,cache,state}; S="kit-nested-$$"; export XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/run/user/$(id -u)}"
# The game keeps the real config folders (saves, shader caches); only KWin gets private ones.
{ echo '#!/bin/bash'; printf 'export WAYLAND_DISPLAY=%q\n' "$S"; echo 'unset DISPLAY'; for v in XDG_CONFIG_HOME XDG_DATA_HOME XDG_CACHE_HOME XDG_STATE_HOME; do [ -n "${!v:-}" ] && printf 'export %s=%q\n' $v "${!v}" || echo "unset $v"; done; printf 'cd %q\n' "$PWD"; printf '%q ' "$@"; echo "> $N/out 2>&1; echo \$? > $N/status"; } > "$N/go.sh"; chmod +x "$N/go.sh"
XDG_CONFIG_HOME="$N/config" XDG_DATA_HOME="$N/data" XDG_CACHE_HOME="$N/cache" XDG_STATE_HOME="$N/state" dbus-run-session -- kwin_wayland --virtual --no-lockscreen --socket "$S" --width "$W" --height "$H" --exit-with-session "$N/go.sh" > "$N/kwin.log" 2>&1
# Helpers started through that D-Bus can outlive it. They carry this run's config folder in their environment, so exactly those are stopped.
for sig in TERM KILL; do P=""; for p in $(pgrep -u "$(id -u)" .); do [ "$p" != $$ ] && { tr '\0' '\n' < "/proc/$p/environ"; } 2>/dev/null | grep -qxF "XDG_CONFIG_HOME=$N/config" && P="$P $p"; done; [ -n "$P" ] || break; kill -$sig $P 2>/dev/null; sleep 1; done
C="$(cat "$N/status" 2>/dev/null || echo 9)"; cat "$N/out" 2>/dev/null; [ "$C" = 9 ] && { echo "the private screen did not start:"; tail -5 "$N/kwin.log"; }; rm -rf "$N"; exit "$C"
