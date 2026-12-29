#!/bin/bash
# Keep one Unity editor, everything it starts and the shared C# compiler servers at normal priority.   tools/wake.sh <project folder> [pid to live as long as]
# CachyOS runs ananicy, which puts every process named Unity (and so its compilers) at niceness 9. On a full machine such a build stands still.
# Linux only; needs no rights beyond `ulimit -e` of 20 or more. unity.sh starts it by itself. By hand for a build that is already running: tools/wake.sh "$PWD/build/twin/web"
[ "$(uname)" = Linux ] && [ "$(ulimit -e)" != unlimited ] && [ "$(ulimit -e)" -lt 20 ] && exit 0; [ "$(uname)" = Linux ] || exit 0
P="${1:?project folder}"; LIFE="${2:-}"
while :; do
  L=$(ps -eo pid=,ppid=,uid=,args= | awk -v me="$(id -u)" -v p="$P" '$3==me { pp[$1]=$2; a=$0; if (index(a, "-projectPath " p " ") && a !~ /awk|wake\.sh/) top[$1]=1; if (a ~ /VBCSCompiler/ && a !~ /awk/) top[$1]=1 }
    END { for (i in pp) { j=i; n=0; while (j in pp && n++ < 40) { if (j in top) { print i; break } j=pp[j] } } }')
  for i in $L; do T=$(ps -L -o tid=,ni= -p "$i" 2>/dev/null | awk '$2>0{print $1}'); [ -n "$T" ] && renice -n 0 -p $T >/dev/null 2>&1; done
  [ -n "$LIFE" ] || exit 0; for s in 1 2 3 4 5; do kill -0 "$LIFE" 2>/dev/null || exit 0; sleep 2; done
done
