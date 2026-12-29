#!/bin/bash
# Release key and checks for the Android app. tools/build.sh android uses both.
#   tools/android.sh key <slug>        makes ~/idle8/keys/<slug>/ once and prints KIT_KEYSTORE and KIT_KEYPASS for the shell (used with eval)
#   tools/android.sh check <file.apk>  signature, 16 KB alignment, ABI, version, permissions, private folder names
# KEEP ~/idle8/keys: a phone takes an update only when it is signed with the same key.
. "$(dirname "$0")/os.sh"
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; VER=$(cat "$R"/unity/ProjectSettings/ProjectVersion.txt "$R"/game/ProjectSettings/ProjectVersion.txt "$R"/ProjectSettings/ProjectVersion.txt 2>/dev/null | awk '/m_EditorVersion:/{print $2; exit}' || true)
D="${ANDROID_PLAYER:-$(unity_players "$VER")/AndroidPlayer}"; export JAVA_HOME="$D/OpenJDK" PATH="$D/OpenJDK/bin:$PATH"; B=$(ls -d "$D"/SDK/build-tools/* | sort -V | tail -1)
case "${1:-}" in
  key)
    S="${2:?slug}"; K="$HOME/idle8/keys/$S"; umask 077; mkdir -p "$K"
    if [ ! -f "$K/release.keystore" ]; then
      [ -s "$K/release.pass" ] || python3 -c 'import secrets,string;print("".join(secrets.choice(string.ascii_letters+string.digits) for _ in range(40)),end="")' > "$K/release.pass"
      "$JAVA_HOME/bin/keytool" -genkeypair -keystore "$K/release.keystore" -storetype PKCS12 -alias release -keyalg RSA -keysize 4096 -sigalg SHA256withRSA -validity 10958 -dname "CN=$S" -storepass:file "$K/release.pass" -keypass:file "$K/release.pass" >&2
      echo "new release key in ~/idle8/keys/$S: keep a copy of that folder" >&2
    fi
    printf 'export KIT_KEYSTORE=%q KIT_KEYPASS=%q\n' "$K/release.keystore" "$(cat "$K/release.pass")";;
  scrub)       # Unity's IL2CPP leaves two source paths with the name of the home folder in libil2cpp.so. Same length, so nothing moves; then aligned and signed again
    A="${2:?apk}"; S="${3:?slug}"; K="$HOME/idle8/keys/$S"; python3 - "$A" "$A.raw" "$HOME" <<'P'
import sys,zipfile
z=zipfile.ZipFile(sys.argv[1]); h=sys.argv[3].encode(); r=(b'/'+b'x'*len(h))[:len(h)]
with zipfile.ZipFile(sys.argv[2],'w') as o:
    for i in z.infolist():
        if i.filename.startswith('META-INF/') and i.filename.rsplit('.',1)[-1] in ('RSA','SF','MF','EC','DSA'): continue
        b=z.read(i); n=b.count(h+b'/'); b=b.replace(h+b'/',r+b'/')
        if n: print('scrubbed',n,'folder names in',i.filename)
        j=zipfile.ZipInfo(i.filename,i.date_time); j.compress_type=i.compress_type; j.external_attr=i.external_attr; o.writestr(j,b)
P
    "$B/zipalign" -f -P 16 4 "$A.raw" "$A.new"; "$B/apksigner" sign --ks "$K/release.keystore" --ks-key-alias release --ks-pass "file:$K/release.pass" --v4-signing-enabled false "$A.new"; mv "$A.new" "$A"; rm -f "$A.raw";;
  check)
    A="${2:?apk}"; [ -f "$A" ] || { echo "no such file: $A"; exit 1; }; bad=0; I=$("$B/aapt2" dump badging "$A" 2>/dev/null)
    echo "$I" | sed -nE "s/^package: name='([^']*)' versionCode='([^']*)' versionName='([^']*)'.*/package      \1\nversion      \3 (code \2)/p"; echo "$I" | sed -nE "s/^(minSdkVersion|targetSdkVersion|sdkVersion):'([^']*)'.*/\1 \2/p"; echo "ABIs        $(echo "$I" | sed -nE 's/^native-code://p')"
    echo "permissions $(echo "$I" | sed -nE "s/^uses-permission: name='([^']*)'.*/\1/p" | tr '\n' ' ')"; echo "size         $(($(stat -c %s "$A") / 1048576)) MB"
    "$B/aapt2" dump xmltree --file AndroidManifest.xml "$A" | grep -q "debuggable.*=true" && { echo "PROBLEM: debuggable"; bad=1; }
    S=$("$B/apksigner" verify --verbose --print-certs "$A" 2>&1) || { echo "$S" | tail -5; echo "PROBLEM: the signature does not verify"; exit 1; }
    echo "$S" | grep -E "^Verified using v[234] |certificate DN" || true; echo "$S" | grep -q "v2 scheme (APK Signature Scheme v2): true" || { echo "PROBLEM: no v2 signature"; bad=1; }; echo "$S" | grep -q "CN=Android Debug" && { echo "PROBLEM: signed with the debug key"; bad=1; }
    # Phones that work in 16 KB pages (Android 15 and later) start nothing whose libraries are laid out for 4 KB: both the zip and the ELF segments count.
    "$B/zipalign" -c -P 16 4 "$A" >/dev/null && echo "zip align    fine for 16 KB pages" || { echo "PROBLEM: not aligned for 16 KB pages"; bad=1; }
    python3 - "$A" "$HOME/" <<'P' || bad=1
import sys,zipfile,struct
z=zipfile.ZipFile(sys.argv[1]); bad=0; n=0; home=sys.argv[2].encode()
for i in z.infolist():
    b=z.read(i)
    if home in b: print("PROBLEM: folder names of this computer in",i.filename); bad=1
    if i.filename.startswith('lib/') and b[:4]==b'\x7fELF' and b[4]==2:
        off,=struct.unpack_from('<Q',b,32); es,en=struct.unpack_from('<HH',b,54); n+=1
        for k in range(en):
            if struct.unpack_from('<I',b,off+k*es)[0]==1 and struct.unpack_from('<Q',b,off+k*es+48)[0]<16384: print("PROBLEM: 4 KB segments in",i.filename); bad=1; break
if not bad: print("elf align    fine for 16 KB pages (%d libraries)"%n)
sys.exit(bad)
P
    [ $bad = 0 ] && echo "apk ok"; exit $bad;;
  *) sed -n 2,6p "$0"; exit 2;;
esac
