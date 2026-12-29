#!/bin/bash
# Plays the rules without Unity, in about two seconds, with the .NET SDK that ships inside the editor.
#   tools/balance.sh [folders or .cs files with your rules] [--all] [--seeds 5] [--player careful] [--game MyBot]
#   tools/balance.sh --tests          checks of the kit itself
#   tools/balance.sh --example        the example game in tools/balance/Example.cs
# With no path it takes <project>/Assets/Game/Rules. Those files must not use UnityEngine: that is the point.
set -e
H="$(cd "$(dirname "$0")" && pwd)"; R="$(dirname "$H")"; P="$R"; [ -d "$R/unity/Assets" ] && P="$R/unity"; [ -d "$R/game/Assets" ] && P="$R/game"; P="${PROJ:-$P}"
V=$(awk '/m_EditorVersion:/{print $2}' "$P/ProjectSettings/ProjectVersion.txt" 2>/dev/null || true); D="${DOTNET_DIR:-$HOME/Unity/Hub/Editor/${V:-7000.0.0b2}/Editor/Data/DotNetSdk}"
[ -x "$D/dotnet" ] || { echo "no .NET SDK at $D (set DOTNET_DIR)"; exit 2; }
SRC=(); ARGS=(); EX=; TEST=; while [ $# -gt 0 ]; do case "$1" in --example) EX=1;; --tests) TEST=1; ARGS+=("$1");; --seeds|--player|--game) ARGS+=("$1" "$2"); shift;; --*) ARGS+=("$1");; *) SRC+=("$1");; esac; shift; done
if [ -n "$TEST" ]; then SRC=(); elif [ -n "$EX" ]; then SRC=("$H/balance/Example.cs"); elif [ ${#SRC[@]} -eq 0 ] && [ -d "$P/Assets/Game/Rules" ]; then SRC=("$P/Assets/Game/Rules"); fi
FILES=(); while IFS= read -r f; do FILES+=("$f"); done < <(find "$H/balance/Main.cs" "$P/Assets/Kit/Runtime/Core/Rules" "${SRC[@]}" -name '*.cs' | sort -u)
KEY=$(cat "${FILES[@]}" | sha1sum | cut -c1-16); O="${XDG_CACHE_HOME:-$HOME/.cache}/idle8-balance/$KEY"; export DOTNET_ROOT="$D" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
if [ ! -f "$O/ok" ]; then
  mkdir -p "$O"; CSC=$(ls -d "$D"/sdk/*/Roslyn/bincore/csc.dll | tail -1); FW=$(ls -d "$D"/shared/Microsoft.NETCore.App/* | tail -1); VER=$(basename "$FW")
  { printf '%s\n' -nologo -optimize+ -debug:embedded -langversion:latest -nullable:disable -nowarn:1701,1702,8632 "-out:\"$O/b.dll\""; for r in "$FW"/System*.dll "$FW"/netstandard.dll "$FW"/mscorlib.dll; do case "$r" in *Native*) ;; *) echo "-r:\"$r\"";; esac; done; printf '"%s"\n' "${FILES[@]}"; } > "$O/b.rsp"
  "$D/dotnet" exec "$CSC" -noconfig "@$O/b.rsp" || { rm -rf "$O"; exit 2; }
  echo "{\"runtimeOptions\":{\"tfm\":\"net${VER%%.*}.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$VER\"},\"configProperties\":{\"System.Globalization.Invariant\":true}}}" > "$O/b.runtimeconfig.json"; touch "$O/ok"
fi
exec "$D/dotnet" exec "$O/b.dll" "${ARGS[@]}"
