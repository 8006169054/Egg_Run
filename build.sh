#!/usr/bin/env bash
# Mac: builds Builds/egg.apk. (Windows: build.ps1)
. "$(dirname "$0")/tools/unity.sh"
WORK="$HOME/EggRescueBuild"
copy_project "$WORK"
"$UNITY" -batchmode -quit -projectPath "$WORK" -buildTarget Android -executeMethod Builder.Apk -logFile "$WORK/build.log" || { tail -40 "$WORK/build.log"; exit 1; }
mkdir -p "$ROOT/Builds" && cp "$WORK/Builds/egg.apk" "$ROOT/Builds/egg.apk" && echo "OK: $ROOT/Builds/egg.apk"
