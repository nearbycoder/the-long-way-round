#!/bin/bash
# Machine-wide semaphore for heavy builds: tools/lock.sh <command...>   waits for one of SLOTS (2) places, runs the command, gives the place back.
#   KIT_LOCK_NAME=heavy  KIT_SLOTS=2  KIT_LOCK_WAIT=3600 (seconds, then gives up)      tools/lock.sh --status shows who has a place
. "$(dirname "$0")/os.sh"
D="$HOME/idle8/locks"; mkdir -p "$D"; N="${KIT_LOCK_NAME:-heavy}"; S="${KIT_SLOTS:-2}"
if [ "${1:-}" = --status ]; then for i in $(seq 1 "$S"); do f="$D/$N.$i"; if flock -n "$f" true 2>/dev/null; then echo "$N.$i free"; else echo "$N.$i $(cat "$f.who" 2>/dev/null)"; fi; done; exit; fi
[ $# -gt 0 ] || { echo "usage: tools/lock.sh <command...>"; exit 2; }
[ "${KIT_LOCK_HELD:-}" = "$N" ] && exec "$@"          # a script inside a locked script does not queue behind itself
T0=$(date +%s); SAID=0
while :; do
  for i in $(seq 1 "$S"); do
    exec 9>>"$D/$N.$i"
    if flock -n 9; then
      W=$(($(date +%s) - T0)); [ "$W" -gt 1 ] && echo "lock: got $N.$i after $W s"; echo "since $(date +%T) by ${KIT_LOCK_WHO:-$PWD}: $*" | cut -c1-200 > "$D/$N.$i.who"
      # The child must not inherit the descriptor: a daemon it leaves behind (Gradle, the licensing client) would keep the place for hours.
      KIT_LOCK_HELD="$N" "$@" 9>&-; C=$?; rm -f "$D/$N.$i.who"; exit $C
    fi
    exec 9>&-
  done
  [ $SAID = 1 ] || { echo "lock: both $N places are taken, waiting"; "$0" --status; SAID=1; }
  [ $(($(date +%s) - T0)) -lt "${KIT_LOCK_WAIT:-3600}" ] || { echo "lock: gave up"; exit 75; }; sleep 3
done
