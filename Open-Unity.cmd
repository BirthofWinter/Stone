@echo off
setlocal
cd /d "%~dp0"
set "UNITY=E:\2022.3.52f1c1\Editor\Unity.exe"
if not exist "%UNITY%" set "UNITY=%ProgramFiles%\Unity\Hub\Editor\2022.3.52f1c1\Editor\Unity.exe"
if not exist "%UNITY%" (
 echo Open this project in Unity Hub. Open Assets/FateInHand/Skyborne.unity and press Play.
 pause
 exit /b 1
)
start "" "%UNITY%" -projectPath "%CD%" -executeMethod BuildFate.Play
