#!/bin/bash
# Ad-hoc signature for the Apple silicon app, from Linux:   tools/macsign.sh <Game.app>
# Without a valid seal macOS calls the app damaged and will not open it at all. Uses rcodesign (apple-codesign), fetched once into ~/idle8/tools with its published checksum. On a Mac it uses codesign.
. "$(dirname "$0")/os.sh"
set -euo pipefail
A="${1:?usage: tools/macsign.sh <Game.app>}"; [ -d "$A/Contents/MacOS" ] || { echo "not an app: $A"; exit 1; }
find "$A" -name '*.DS_Store' -delete; find "$A/Contents/MacOS" -type f -exec chmod +x {} +
if [ "$(uname)" = Darwin ]; then xattr -cr "$A"; codesign --force --deep --sign - "$A"; codesign --verify --deep --strict "$A"; echo "mac: sealed, ad hoc"; exit; fi
V=0.29.0; D="$HOME/idle8/tools"; N="apple-codesign-$V-x86_64-unknown-linux-musl"; R="$D/$N/rcodesign"
if [ ! -x "$R" ]; then
  mkdir -p "$D"; T=$(mktemp -d "$D/.get.XXXX"); U="https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F$V/$N.tar.gz"
  curl -fsSL -o "$T/$N.tar.gz" "$U"; curl -fsSL -o "$T/$N.tar.gz.sha256" "$U.sha256"; W=$(tr -d ' \n' < "$T/$N.tar.gz.sha256" | cut -c1-64); [ "$(sha256sum "$T/$N.tar.gz" | cut -c1-64)" = "$W" ] || { echo "rcodesign: wrong checksum"; exit 1; }
  tar -xzf "$T/$N.tar.gz" -C "$T"; [ -x "$R" ] || mv "$T/$N" "$D/"; rm -rf "$T"
fi
# Unity's own player file is signed for the hardened runtime, and rcodesign keeps that flag. Without a certificate it is deadly: macOS then refuses to load the game's own libraries and to run CoreCLR's compiled code.
# Apple's codesign drops the flag when it signs again, so the flag is cleared here first.
soften() { python3 - "$@" <<'P'
import struct,sys,os
for root,_,fs in os.walk(sys.argv[1]):
    for n in fs:
        f=os.path.join(root,n)
        if os.path.islink(f): continue
        with open(f,'rb') as h:
            if h.read(4)!=b'\xcf\xfa\xed\xfe': continue
        b=bytearray(open(f,'rb').read()); nc,=struct.unpack_from('<I',b,16); o=32; hit=0
        for _ in range(nc):
            c,l=struct.unpack_from('<II',b,o)
            if c==0x1d:
                at,_z=struct.unpack_from('<II',b,o+8); k,=struct.unpack_from('>I',b,at+8)
                for i in range(k):
                    q=at+struct.unpack_from('>I',b,at+16+8*i)[0]
                    if struct.unpack_from('>I',b,q)[0]==0xfade0c02:
                        fl,=struct.unpack_from('>I',b,q+12)
                        if fl&0x10000: struct.pack_into('>I',b,q+12,fl&~0x10000); hit=1
            o+=l
        if hit: open(f,'r+b').write(b)
P
}
soften "$A"; rm -rf "$A/Contents/_CodeSignature"; "$R" sign "$A" 2>&1 | tail -1
M="$A/Contents/MacOS/$(ls "$A/Contents/MacOS" | head -1)"; I=$("$R" print-signature-info "$M" | grep -m1 " flags:"); [ -f "$A/Contents/_CodeSignature/CodeResources" ] && [[ "$I" == *ADHOC* && "$I" != *RUNTIME* ]] && echo "mac: sealed, ad hoc" || { echo "mac: the seal is wrong: $I"; exit 1; }
