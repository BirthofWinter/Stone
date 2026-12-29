@echo off
setlocal
cd /d "%~dp0"
set "OUT=%CD%\..\outputs\V0.8.5"
if not exist "%OUT%" mkdir "%OUT%"
set "RUN=%RANDOM%-%RANDOM%"
set "CHECK=%OUT%\Check-%RUN%.txt"
set "BUILDLOG=%OUT%\UnityBuild-%RUN%.log"
set "PLAYLOG=%OUT%\UnityPlay-%RUN%.log"
set "PLAYER=%OUT%\UnityBuild\FateInHand.exe"
set "UNITY=%FIH_UNITY_EDITOR%"
if not defined UNITY set "UNITY=E:\2022.3.52f1c1\Editor\Unity.exe"
if not exist "%UNITY%" set "UNITY=%ProgramFiles%\Unity\Hub\Editor\2022.3.52f1c1\Editor\Unity.exe"
echo Fate in Hand 0.8.5    %date% %time% > "%CHECK%"
echo Editor: %UNITY% >> "%CHECK%"
echo Project: %CD% >> "%CHECK%"
echo Build log: %BUILDLOG% >> "%CHECK%"
echo Player log: %PLAYLOG% >> "%CHECK%"
set "REASON=Editor not found. Set FIH_UNITY_EDITOR to the full Unity.exe path."
if not exist "%UNITY%" goto failed
set "REASON=Close this project in Unity before running the batch build."
if exist "Temp\UnityLockfile" goto failed
echo Building with Unity 2022.3.52f1c1. First import can take several minutes.
start "" /wait "%UNITY%" -batchmode -nographics -quit -buildTarget Win64 -projectPath "%CD%" -executeMethod BuildFate.Build -logFile "%BUILDLOG%"
set "RC=%ERRORLEVEL%"
echo Editor exit: %RC% >> "%CHECK%"
set "REASON=Editor stopped before creating the build log. Try opening the project in Unity Hub."
if not exist "%BUILDLOG%" goto failed
set "REASON=Import or project validation failed. See the build log."
findstr /c:"FIH_IMPORT_OK" "%BUILDLOG%" >nul || goto failed
echo Import OK >> "%CHECK%"
set "REASON=Windows build failed. See the build log."
if not "%RC%"=="0" goto failed
findstr /c:"FIH_BUILD_OK" "%BUILDLOG%" >nul || goto failed
if not exist "%PLAYER%" goto failed
if not exist "%OUT%\UnityBuild\UnityPlayer.dll" goto failed
echo Windows build OK >> "%CHECK%"
echo Testing both modes in the Windows player...
start "" /wait "%PLAYER%" -fateSmoke -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "%PLAYLOG%"
set "RC=%ERRORLEVEL%"
echo Player exit: %RC% >> "%CHECK%"
set "REASON=Player test failed. See the player log."
if not "%RC%"=="0" goto failed
if not exist "%PLAYLOG%" goto failed
for %%M in (FIH_RESOURCES_OK FIH_DUEL_OK FIH_TEAM_OK FIH_SMOKE_OK) do (
 findstr /c:"%%M" "%PLAYLOG%" >nul || goto failed
 echo %%M >> "%CHECK%"
)
findstr /c:"Exception:" /c:"Shader error" /c:"FIH_SMOKE_FAILED" "%PLAYLOG%" >nul && goto failed
echo PASS: %PLAYER% >> "%CHECK%"
type "%CHECK%"
if /i not "%~1"=="--auto" pause
exit /b 0
:failed
echo FAILED: %REASON% >> "%CHECK%"
type "%CHECK%"
if /i not "%~1"=="--auto" pause
exit /b 1
