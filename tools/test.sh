#!/usr/bin/env bash
# Builds the game for this computer and plays it by itself: tools/test.sh [-sky|-steal|-train|...], no mode = everything (about 5 minutes).
# Lines starting with AT are the results; screenshots are in $HOME/EggRunTest/shots.
. "$(dirname "$0")/unity.sh"
WORK="$HOME/EggRunTest"; SHOTS="$WORK/shots"
copy_project "$WORK"
cp "$ROOT/tools/AutoTest.cs" "$WORK/Assets/"; mkdir -p "$WORK/Assets/Editor"; cp "$ROOT/tools/TestBuild.cs" "$WORK/Assets/Editor/"
sed 's/"dependencies": {/"dependencies": { "com.unity.modules.screencapture": "1.0.0",/' "$ROOT/Packages/manifest.json" > "$WORK/Packages/manifest.json" # only the test takes screenshots
"$UNITY" -batchmode -projectPath "$WORK" -executeMethod TestBuild.Go -logFile "$WORK/build.log" || { grep -E "error CS|Shader error|Exception" "$WORK/build.log" | sort -u | head -20; echo "build failed: $WORK/build.log"; exit 1; }
rm -rf "$SHOTS"; mkdir -p "$SHOTS"
GAME="$WORK/Play/EggRun.exe"; [ -d "$WORK/Play/EggRun.app" ] && GAME="$(ls "$WORK/Play/EggRun.app/Contents/MacOS/"* | head -1)"
"$GAME" -autotest "$@" -out "$SHOTS" -logFile "$SHOTS/run.log" > "$SHOTS/console.log" 2>&1
grep -aE "^AT|Exception" "$SHOTS/run.log"
grep -aq "^AT DONE" "$SHOTS/run.log" && ! grep -aq "Exception" "$SHOTS/run.log"
