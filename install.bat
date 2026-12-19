@echo off
echo OPERATOR VR MOD v1.4.0 - Installer
echo.
set /p GAME=Enter your OPERATOR game path (or press Enter for default):
if "%GAME%"=="" set GAME=M:\SteamLibrary\steamapps\common\OPERATOR

echo.
echo Installing to: %GAME%
echo.

echo [1/2] Copying plugin files...
if not exist "%GAME%\BepInEx\plugins\OperatorVR" mkdir "%GAME%\BepInEx\plugins\OperatorVR"
copy /Y "%~dp0plugins\*" "%GAME%\BepInEx\plugins\OperatorVR\" >nul
echo   Done.

echo [2/2] Copying native plugins...
if not exist "%GAME%\OPERATOR_Data\Plugins\x86_64" mkdir "%GAME%\OPERATOR_Data\Plugins\x86_64"
copy /Y "%~dp0plugins_x86_64\*" "%GAME%\OPERATOR_Data\Plugins\x86_64\" >nul
echo   Done.

echo.
echo Install complete.
echo Launch OPERATOR with --vr for VR, or normally for flat screen.
echo.
pause