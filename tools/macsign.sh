#!/bin/bash
# Ad-hoc signature for the Apple silicon app, from Linux:   tools/macsign.sh <Game.app>
# Without a valid seal macOS calls the app damaged and will not open it at all. Uses rcodesign (apple-codesign), fetched once into ~/idle8/tools with its published checksum. On a Mac it uses codesign.
set -euo pipefail
A="${1:?usage: tools/macsign.sh <Game.app>}"; [ -d "$A/Contents/MacOS" ] || { echo "not an app: $A"; exit 1; }
find "$A" -name '*.DS_Store' -delete; find "$A/Contents/MacOS" -type f -exec chmod +x {} +
if [ "$(uname)" = Darwin ]; then xattr -cr "$A"; codesign --force --deep --sign - "$A"; codesign --verify --deep --strict "$A"; exit; fi
V=0.29.0; D="$HOME/idle8/tools"; N="apple-codesign-$V-x86_64-unknown-linux-musl"; R="$D/$N/rcodesign"
if [ ! -x "$R" ]; then
  mkdir -p "$D"; T=$(mktemp -d "$D/.get.XXXX"); U="https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F$V/$N.tar.gz"
  curl -fsSL -o "$T/$N.tar.gz" "$U"; curl -fsSL -o "$T/$N.tar.gz.sha256" "$U.sha256"; W=$(tr -d ' \n' < "$T/$N.tar.gz.sha256" | cut -c1-64); [ "$(sha256sum "$T/$N.tar.gz" | cut -c1-64)" = "$W" ] || { echo "rcodesign: wrong checksum"; exit 1; }
  tar -xzf "$T/$N.tar.gz" -C "$T"; [ -x "$R" ] || mv "$T/$N" "$D/"; rm -rf "$T"
fi
rm -rf "$A/Contents/_CodeSignature"; "$R" sign "$A" 2>&1 | tail -2
