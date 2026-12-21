#!/bin/bash
set -euo pipefail
project="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
unity="${UNITY_EDITOR_PATH:-/Applications/Unity/Hub/Editor/6000.3.0f1/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$unity" ]]; then
  printf '%s\n' 'Unity 6000.3.0f1 was not found. Install it through Unity Hub or set UNITY_EDITOR_PATH.'
  exit 1
fi
exec "$unity" -projectPath "$project" -executeMethod EggRun.UnityPrototype.EditorTools.OpenGreenhouse
