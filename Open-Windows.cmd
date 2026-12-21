@echo off
setlocal
for %%P in ("%~dp0.") do set "PROJECT=%%~fP"
if not defined UNITY_EDITOR_PATH set "UNITY_EDITOR_PATH=%ProgramFiles%\Unity\Hub\Editor\6000.3.0f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR_PATH%" (
  echo Unity 6000.3.0f1 was not found.
  echo Install it through Unity Hub or set UNITY_EDITOR_PATH to Unity.exe.
  pause
  exit /b 1
)
start "" "%UNITY_EDITOR_PATH%" -projectPath "%PROJECT%" -executeMethod EggRun.UnityPrototype.EditorTools.OpenGreenhouse
