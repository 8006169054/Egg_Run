# Sets ROOT (the project) and UNITY (the editor of the project's version). Works on a Mac and in Git Bash on Windows.
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
VERSION="$(sed -n 's/^m_EditorVersion: *//p' "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
UNITY="/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity"
[ -x "$UNITY" ] || UNITY="/c/Program Files/Unity/Hub/Editor/$VERSION/Editor/Unity.exe"
[ -x "$UNITY" ] || { echo "Unity $VERSION not found: install this version in Unity Hub"; exit 1; }

# Copies the project to $1, an ASCII path, because the Android tools fail on Korean folder names.
copy_project() {
  mkdir -p "$1" && rm -rf "$1/Assets" "$1/Packages" && cp -R "$ROOT/Assets" "$ROOT/Packages" "$1/"
  mkdir -p "$1/ProjectSettings" && cp "$ROOT/ProjectSettings/"* "$1/ProjectSettings/"
}
