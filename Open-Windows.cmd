@echo off
setlocal
for %%P in ("%~dp0.") do set "PROJECT=%%~fP"

if not "%~1"=="" set "UNITY_EDITOR_PATH=%~1"
if defined UNITY_EDITOR_PATH goto check_editor

set "EDITOR_ROOT=%ProgramFiles%\Unity\Hub\Editor"
set "EXACT_EDITOR=%EDITOR_ROOT%\6000.3.0f1\Editor\Unity.exe"
if exist "%EXACT_EDITOR%" set "UNITY_EDITOR_PATH=%EXACT_EDITOR%"
if defined UNITY_EDITOR_PATH goto check_editor

for /f "delims=" %%V in ('dir /b /ad /o-d "%EDITOR_ROOT%\6000.3.*f*" 2^>nul') do (
  if not defined UNITY_EDITOR_PATH if exist "%EDITOR_ROOT%\%%V\Editor\Unity.exe" set "UNITY_EDITOR_PATH=%EDITOR_ROOT%\%%V\Editor\Unity.exe"
)
if defined UNITY_EDITOR_PATH goto check_editor

set "WINDOWS_EDITOR=%EDITOR_ROOT%\6000.7.1f1\Editor\Unity.exe"
if exist "%WINDOWS_EDITOR%" set "UNITY_EDITOR_PATH=%WINDOWS_EDITOR%"
if defined UNITY_EDITOR_PATH goto check_editor

echo No Unity 6.3 LTS or 6000.7.1f1 Editor was found in the default Unity Hub folder.
echo Open Unity Hub ^> Installs ^> Install Editor and install Unity 6.3 LTS.
echo If Unity is installed elsewhere, open the project in Unity Hub ^> Projects ^> Add.
echo Or pass the full path to Unity.exe as the first argument.
pause
exit /b 1

:check_editor
if not exist "%UNITY_EDITOR_PATH%" (
  echo The specified Unity.exe was not found: "%UNITY_EDITOR_PATH%"
  pause
  exit /b 1
)
echo Opening the project with "%UNITY_EDITOR_PATH%"
start "" "%UNITY_EDITOR_PATH%" -projectPath "%PROJECT%" -executeMethod EggRun.UnityPrototype.EditorTools.OpenGreenhouse
