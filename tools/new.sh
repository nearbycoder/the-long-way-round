#!/bin/bash
# A ready project from the kit:   tools/new.sh <folder> <slug> "<Product Name>"
# Copies the Unity project, tools, models and docs into <folder>, writes kit.json, and makes it a git repository with the right (public) commit identity. The Library is copied too when there is one, so the first start is quick.
#   tools/new.sh --update <folder>     brings Assets/Kit, the web page's code and tools/ up to date in a project made earlier. Your own changes to those files are overwritten: commit first.
set -euo pipefail
K="$(cd "$(dirname "$0")/.." && pwd)"
if [ "${1:-}" = --update ]; then
  D="$(cd "${2:?folder}" && pwd)"; [ -f "$D/unity/kit.json" ] || { echo "no unity/kit.json in $D"; exit 1; }
  rsync -a "$K/tools/" "$D/tools/"; rsync -a "$K/unity/Assets/Kit/" "$D/unity/Assets/Kit/"; rsync -a --ignore-existing "$K/unity/Assets/WebGLTemplates/" "$D/unity/Assets/WebGLTemplates/"; mkdir -p "$D/docs/kit"; rsync -a "$K/docs/" "$D/docs/kit/"; echo "updated $D (the web page index.html was left alone)"; exit
fi
D="${1:?usage: tools/new.sh <folder> <slug> \"<Product Name>\"}"; S="${2:?slug}"; N="${3:?product name}"; [[ "$S" =~ ^[a-z0-9][a-z0-9-]*$ ]] || { echo "the slug may hold a-z, 0-9 and -"; exit 1; }; [ ! -e "$D/unity" ] || { echo "$D/unity exists already: use --update"; exit 1; }
mkdir -p "$D"; D="$(cd "$D" && pwd)"; rsync -a --exclude Temp --exclude Logs --exclude UserSettings "$K/unity" "$D/"; for f in tools models; do [ -d "$K/$f" ] && rsync -a "$K/$f" "$D/"; done; mkdir -p "$D/docs/kit"; [ -d "$K/docs" ] && rsync -a "$K/docs/" "$D/docs/kit/"
[ -f "$D/.gitignore" ] || cp "$K/.gitignore" "$D/.gitignore"
python3 - "$D" "$S" "$N" <<'P'
import json,sys,re,uuid
d,s,n=sys.argv[1:]; p=d+'/unity/kit.json'; c=json.load(open(p)); c.update(product=n,slug=s,id='com.nearbycoder.'+re.sub('[^a-z0-9]','',s),version='1.0.0',description='',scenes=[]); json.dump(c,open(p,'w'),indent=2,ensure_ascii=False)
q=d+'/unity/ProjectSettings/ProjectSettings.asset'; t=open(q).read(); t=re.sub(r'productGUID: \w+','productGUID: '+uuid.uuid4().hex,t); open(q,'w').write(t)
P
[ -d "$D/.git" ] || git -C "$D" init -q -b main; git -C "$D" config user.name "Josh Hamilton"; git -C "$D" config user.email "10525357+nearbycoder@users.noreply.github.com"
# Seed the Library from any warm copy of the template on this machine: saves about a minute of importing.
if [ ! -d "$D/unity/Library" ]; then for L in "${KIT_LIBRARY:-}" "$HOME/idle8/kit-work/pipeline/unity/Library"; do [ -n "$L" ] && [ -d "$L" ] && [ ! -e "$(dirname "$L")/Temp/UnityLockfile" ] && { cp -a --reflink=auto "$L" "$D/unity/Library"; rm -rf "$D/unity/Library/MSBuild" "$D/unity/Library/Bee"; break; }; done; fi
echo "made $D ($N, $S). Next:"; echo "  cd $D && tools/unity.sh Kit.EditorTools.Setup.Run && tools/build.sh dev"
