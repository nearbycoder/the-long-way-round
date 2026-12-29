#!/bin/bash
# Publish a folder to GitHub Pages without an Actions workflow of your own:   tools/pages.sh <folder> [owner/repo]
# Pushes the folder as the only commit of the branch gh-pages, turns Pages on through the API if it is off, and waits until the live files are the ones in the folder.
#   default folder: dist/pages (made by tools/release.sh), default repo: the origin of this repository.   WAIT=600 seconds before it gives up.   DRY=1 only checks and commits, does not push.
. "$(dirname "$0")/os.sh"
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; F="$(cd "${1:-$ROOT/dist/pages}" && pwd)"; REPO="${2:-$(git -C "$ROOT" remote get-url origin 2>/dev/null | sed -E 's#^(https://[^/]*github.com/|git@github.com:)##; s#\.git$##' || true)}"; [ -n "$REPO" ] || { echo "which repository? tools/pages.sh <folder> owner/repo"; exit 1; }
[ -f "$F/index.html" ] || { echo "no index.html in $F"; exit 1; }
BIG=$(find "$F" -type f -size +99M); [ -z "$BIG" ] || { echo "GitHub refuses files over 100 MB:"; echo "$BIG"; exit 1; }
if grep -rIlF "$HOME/" "$F" | head -3 | grep .; then echo "folder names of this computer are in these files"; exit 1; fi
W=$(mktemp -d "${TMPDIR:-/tmp}/pages.XXXX"); trap 'rm -rf "$W"' EXIT; clone "$F/." "$W/"; rm -rf "$W/.git"; touch "$W/.nojekyll"
G=(git -C "$W" -c core.autocrlf=false); "${G[@]}" init -q -b gh-pages; "${G[@]}" config user.name "Josh Hamilton"; "${G[@]}" config user.email "10525357+nearbycoder@users.noreply.github.com"; "${G[@]}" config http.postBuffer 524288000
"${G[@]}" add -A; "${G[@]}" commit -qm "Site $(date +%F' '%H:%M)

Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>"; echo "$(find "$F" -type f | wc -l) files, $(du -sh --apparent-size "$F" | cut -f1)"; [ "${DRY:-0}" = 1 ] && exit
"${G[@]}" push -qf "$(git -C "$ROOT" remote get-url origin 2>/dev/null | grep -F "$REPO" || echo "https://github.com/$REPO.git")" gh-pages
gh api "repos/$REPO/pages" >/dev/null 2>&1 || gh api -X POST "repos/$REPO/pages" -f 'source[branch]=gh-pages' -f 'source[path]=/' >/dev/null && gh api -X PUT "repos/$REPO/pages" -f 'source[branch]=gh-pages' -f 'source[path]=/' -F https_enforced=true >/dev/null 2>&1 || true
URL=$(gh api "repos/$REPO/pages" --jq .html_url); URL="${URL%/}"; echo "waiting for $URL/"
# Every page plus the newest pieces of the game: when they match, the whole commit is live.
mapfile -t CHECK < <(cd "$F" && { find . -name '*.html' | head -20; find . -name '*.gzp' | head -40; } | sed 's#^\./##'); END=$(($(date +%s) + ${WAIT:-600}))
for f in "${CHECK[@]}"; do
  h=$(sha256sum "$F/$f" | cut -d' ' -f1); q="${f// /%20}"
  until [ "$(curl -fsSL -H 'Cache-Control: no-cache' "$URL/$q?t=$RANDOM$RANDOM" 2>/dev/null | sha256sum | cut -d' ' -f1)" = "$h" ]; do [ "$(date +%s)" -lt $END ] || { echo "not live yet after ${WAIT:-600} s: $f. State: $(gh api "repos/$REPO/pages/builds/latest" --jq '.status + " " + (.error.message // "")' 2>/dev/null)"; exit 1; }; sleep 5; done
done
echo "live: $URL/ (${#CHECK[@]} files compared)"
