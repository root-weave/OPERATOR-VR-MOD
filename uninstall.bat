@echo off
echo OPERATOR VR MOD v1.6.0 - Uninstaller
echo.
set /p GAME=Enter your OPERATOR game path (or press Enter for the default Steam location):
if "%GAME%"=="" set GAME=%ProgramFiles(x86)%\Steam\steamapps\common\OPERATOR

if not exist "%GAME%\OPERATOR_Data" (
  echo That does not look like an OPERATOR install: %GAME%
  pause
  exit /b 1
)

echo Removing the VR mod from: %GAME%
if exist "%GAME%\BepInEx\plugins\OperatorVR" rmdir /S /Q "%GAME%\BepInEx\plugins\OperatorVR"
if exist "%GAME%\OPERATOR_Data\Plugins\x86_64\UnityOpenXR.dll" del /Q "%GAME%\OPERATOR_Data\Plugins\x86_64\UnityOpenXR.dll"
if exist "%GAME%\OPERATOR_Data\Plugins\x86_64\openxr_loader.dll" del /Q "%GAME%\OPERATOR_Data\Plugins\x86_64\openxr_loader.dll"
echo.
echo Uninstall complete. (BepInEx itself is left in place; delete its folder to remove it too.)
pause
