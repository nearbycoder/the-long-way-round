# What differs between Linux and macOS, in one place. Every script here loads it first:   . "$(dirname "$0")/os.sh"
# On a Mac it starts the script again in Homebrew's bash (Apple's is from 2007) and puts the GNU tools first, so that the scripts themselves read the same on both.
#   needs once:  brew install bash coreutils gnu-sed flock imagemagick ffmpeg
MAC=; if [ "$(uname)" = Darwin ]; then
  MAC=1; BREW="${HOMEBREW_PREFIX:-/opt/homebrew}"; GNU="$BREW/opt/coreutils/libexec/gnubin:$BREW/opt/gnu-sed/libexec/gnubin"
  [ "${BASH_VERSINFO[0]}" -ge 5 ] || { [ -x "$BREW/bin/bash" ] && exec "$BREW/bin/bash" "$0" "$@"; echo "needs: brew install bash coreutils gnu-sed flock imagemagick ffmpeg"; exit 2; }
  # KIT_PATH is for what we start (Unity, the game): Homebrew yes, but Apple's own cp and sed, which other people's build steps expect.
  if [ -z "${KIT_PATH:-}" ]; then export KIT_PATH="$BREW/bin:$PATH"; fi; case "$PATH" in "$GNU":*) ;; *) export PATH="$GNU:$BREW/bin:$PATH";; esac
  for t in gstat gsed flock; do command -v $t >/dev/null || { echo "$t is missing: brew install bash coreutils gnu-sed flock imagemagick ffmpeg"; exit 2; }; done
  editor_root() { local d; for d in "/Applications/Unity/Hub/Editor/$1" "$HOME/Unity/Hub/Editor/$1"; do [ -d "$d/Unity.app" ] && { echo "$d"; return; }; done; echo "/Applications/Unity/Hub/Editor/$1"; }
  unity_bin() { echo "$(editor_root "$1")/Unity.app/Contents/MacOS/Unity"; }
  unity_data() { echo "$(editor_root "$1")/Unity.app/Contents/Resources/Scripting"; }     # DotNetSdk and Managed
  unity_players() { echo "$(editor_root "$1")/PlaybackEngines"; }
  clone() { /bin/cp -Rcp "$1" "$2"; }                                                      # APFS: shares the blocks, so no copying and no space
  in_use() { [ -n "$(lsof -t -- "$1" 2>/dev/null)" ]; }
  apple() { env PATH="$KIT_PATH" "$@"; }
else
  unity_bin() { echo "$HOME/Unity/Hub/Editor/$1/Editor/Unity"; }
  unity_data() { echo "$HOME/Unity/Hub/Editor/$1/Editor/Data"; }
  unity_players() { echo "$HOME/Unity/Hub/Editor/$1/Editor/Data/PlaybackEngines"; }
  clone() { cp -a --reflink=auto "$1" "$2"; }
  in_use() { command -v fuser >/dev/null && fuser -s "$1" 2>/dev/null; }
  apple() { "$@"; }
fi
