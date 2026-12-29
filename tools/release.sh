#!/bin/bash
# Pack the downloads:   tools/release.sh <version> [--build] [--publish]
#   --build     makes all five players first (tools/build.sh all); without it, packs what is in build/out
#   --publish   creates the GitHub release v<version> with the files (gh), or replaces the files of an existing one
# Writes dist/<slug>-<version>-{windows,mac,linux}.zip, dist/<slug>-<version>-android.apk, dist/SHA256SUMS.txt, and dist/pages (site/ with the web game in play/) for tools/pages.sh.
# Controls for the READMEs come from README-PLAYER.txt at the root of the repository when it exists.
. "$(dirname "$0")/os.sh"
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; T="$ROOT/tools"; V="${1:?usage: tools/release.sh <version> [--build] [--publish]}"; shift; for d in "${PROJ:-}" "$ROOT/unity" "$ROOT/game" "$ROOT"; do [ -n "$d" ] && [ -f "$d/kit.json" ] && { P="$d"; break; }; done
val() { python3 -c 'import json,sys;print(json.load(open(sys.argv[1])).get(sys.argv[2],""))' "$P/kit.json" "$1"; }
N=$(val slug); TT=$(val product); SAFE=$(printf '%s' "$TT" | tr -d '\\/:*?"<>|'); [ "$(val version)" = "$V" ] || { echo "kit.json says version $(val version): set it to $V and build again"; exit 1; }
B="${KIT_OUT:-$ROOT/build/out}"; D="$ROOT/dist"; mkdir -p "$D"; [[ " $* " == *" --build "* ]] && "$T/build.sh" all
REPO=$(git -C "$ROOT" remote get-url origin 2>/dev/null | sed -E 's#^(https://[^/]*github.com/|git@github.com:)##; s#\.git$##' || true); [ -n "$REPO" ] || REPO="nearbycoder/$N"
readme() {
  printf '%s %s for %s\n\n%s\n\n' "$(printf '%s' "$TT" | tr a-z A-Z)" "$V" "$1" "$2"; if [ -f "$ROOT/README-PLAYER.txt" ]; then cat "$ROOT/README-PLAYER.txt"; echo; fi
  printf 'It saves by itself, on this computer.\n\nFree and open source (MIT). Play in the browser: https://nearbycoder.github.io/%s/\nSource code: https://github.com/%s\n' "$N" "$REPO"
}
stage() {       # platform, title, how to start: the game, README, licence. Debug symbols are for us, not for players
  S="$D/stage/$1/$SAFE"; rm -rf "$D/stage/$1"; mkdir -p "$S"; rsync -a --exclude '*DoNotShip*' --exclude '*DontShipIt*' --exclude '*.pdb' --exclude '*.debug' "$B/$1/" "$S/"; readme "$2" "$3" > "$S/README.txt"; for f in LICENSE CREDITS.md; do [ -f "$ROOT/$f" ] && cp "$ROOT/$f" "$S/$f.txt"; done
  local bad; mapfile -t bad < <(grep -rlF "$HOME/" "$S" || true); [ ${#bad[@]} = 0 ] || scrub "${bad[@]}"; [ "$1" != windows ] || sed -i 's/$/\r/' "$S"/*.txt
}
scrub() { python3 - "$HOME" "$@" <<'P'
import sys                                   # same length, so nothing in a binary file moves
h=sys.argv[1].encode(); r=(b'/'+b'x'*len(h))[:len(h)]
for f in sys.argv[2:]: b=open(f,'rb').read(); open(f,'wb').write(b.replace(h,r)); print('scrubbed a folder name in',f.split('/stage/')[-1])
P
}
pack() { local z="$D/$N-$V-$1.zip"; rm -f "$z" "$z.new"; python3 "$T/zipdir.py" "$z.new" "$D/stage/$1/$SAFE"; mv "$z.new" "$z"; rm -rf "$D/stage/$1"; }

if [ -d "$B/windows" ]; then E=$(basename "$(ls "$B"/windows/*.exe | grep -v -i crashhandler | head -1)"); stage windows "Windows 10 or 11 (64-bit)" "Unpack the whole zip first (right-click, Extract All), then start $E in the folder.

Windows may show a blue box, 'Windows protected your PC', because this free game has no paid
certificate. Click More info, then Run anyway. You only have to do this once."; pack windows; fi
if [ -d "$B/linux" ]; then E=$(basename "$(ls "$B"/linux/*.x86_64 | head -1)"); stage linux "Linux (64-bit x86)" "Unpack the zip and start $E, or from a terminal in this folder:
  ./$E
If your unpacker dropped the permission to run it:  chmod +x $E"; chmod +x "$S/$E"; pack linux; fi
if [ -d "$B/mac" ]; then stage mac "Mac (Apple silicon, M1 or newer)" "Drag $SAFE into your Applications folder and open it.

The first time, macOS says that Apple could not verify the app, because this free game has no paid
Apple certificate. To open it all the same, on macOS 15 or newer:
  1. Open $SAFE once and click Done.
  2. Open System Settings, Privacy & Security, and scroll down to Security.
  3. Next to the line about $SAFE, click Open Anyway, then confirm with your password.
On macOS 14 or older: hold Control, click the app, choose Open, then Open again.
You only have to do this once. In Terminal, this one line does the same:
  xattr -dr com.apple.quarantine \"/Applications/$SAFE.app\""; "$T/macsign.sh" "$S/$SAFE.app"; pack mac; fi
[ ! -f "$B/android/$N.apk" ] || { "$T/android.sh" check "$B/android/$N.apk"; cp "$B/android/$N.apk" "$D/$N-$V-android.apk"; }
rmdir "$D/stage" 2>/dev/null || true
(cd "$D" && ls "$N-$V"-* | grep -E '\.(zip|apk)$' | xargs sha256sum > SHA256SUMS.txt && for z in "$N-$V"-*.zip; do unzip -tqq "$z" || { echo "broken zip $z"; exit 1; }; done; ls -l "$N-$V"-* | awk '{printf "%7.1f MB  %s\n", $5/1e6, $9}')
C=$(cd "$D" && ls "$N-$V"-* | grep -cE '\.(zip|apk)$'); [ "$C" = 4 ] || echo "NOTE: $C of 4 downloads: something is not built"

if [ -d "$B/web" ]; then
  G="$D/pages"; rm -rf "$G"; mkdir -p "$G/play"; [ -d "$ROOT/site" ] && rsync -a --exclude play "$ROOT/site/" "$G/"; rsync -a "$B/web/" "$G/play/"; touch "$G/.nojekyll"
  [ -f "$G/index.html" ] || printf '<!DOCTYPE html><meta charset="utf-8"><meta http-equiv="refresh" content="0;url=play/"><title>%s</title><a href="play/">Play</a>\n' "$TT" > "$G/index.html"
  grep -q '"phone":' "$G/play/index.html" || echo "NOTE: the browser game has no textures for phones: build web without --quick before the real release"
  du -sh --apparent-size "$G" | awk '{print $1 "  site and browser game in dist/pages"}'
fi
if [[ " $* " == *" --publish "* ]]; then
  [ "$C" = 4 ] || [[ " $* " == *" --partial "* ]] || { echo "not publishing an incomplete release (--partial: publish what is there)"; exit 1; }; F=(); for x in windows.zip mac.zip linux.zip android.apk; do [ ! -f "$D/$N-$V-$x" ] || F+=("$D/$N-$V-$x"); done; F+=("$D/SHA256SUMS.txt")
  if gh release view "v$V" -R "$REPO" >/dev/null 2>&1; then gh release upload "v$V" "${F[@]}" -R "$REPO" --clobber; else NOTES="$ROOT/docs/RELEASE_NOTES.md"; [ -f "$NOTES" ] && gh release create "v$V" "${F[@]}" -R "$REPO" -t "$TT $V" -F "$NOTES" || gh release create "v$V" "${F[@]}" -R "$REPO" -t "$TT $V" -n "Play in the browser: https://nearbycoder.github.io/$N/"; fi
  gh release view "v$V" -R "$REPO" --json url,assets --jq '.url, (.assets[] | "  \(.name) \(.size)")'
fi
