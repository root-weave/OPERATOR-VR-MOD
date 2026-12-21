@echo off
echo OPERATOR VR MOD v1.6.0 - Installer
echo.
set /p GAME=Enter your OPERATOR game path (or press Enter for the default Steam location):
if "%GAME%"=="" set GAME=%ProgramFiles(x86)%\Steam\steamapps\common\OPERATOR

if not exist "%GAME%\OPERATOR_Data" (
  echo That does not look like an OPERATOR install: %GAME%
  pause
  exit /b 1
)

echo Installing to: %GAME%
echo [1/4] BepInEx...
xcopy "%~dp0BepInEx" "%GAME%\BepInEx\" /E /I /Y /Q >nul
if exist "%GAME%\BepInEx\plugins\OperatorVR\U2VR.Core.dll" del /Q "%GAME%\BepInEx\plugins\OperatorVR\U2VR.Core.dll"
echo [2/4] .NET runtime...
if exist "%~dp0dotnet" xcopy "%~dp0dotnet" "%GAME%\dotnet\" /E /I /Y /Q >nul
echo [3/4] Native OpenXR libraries...
if exist "%~dp0OPERATOR_Data" xcopy "%~dp0OPERATOR_Data" "%GAME%\OPERATOR_Data\" /E /I /Y /Q >nul
echo [4/4] Doorstop...
copy /Y "%~dp0winhttp.dll" "%GAME%\" >nul
copy /Y "%~dp0doorstop_config.ini" "%GAME%\" >nul
copy /Y "%~dp0.doorstop_version" "%GAME%\" >nul

echo.
echo Install complete.
echo Launch OPERATOR with --vr for VR, or normally for flat screen.
pause

