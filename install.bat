@echo off
echo OPERATOR VR MOD v1.4.0 - Installer
echo.
set /p GAME=Enter your OPERATOR game path (or press Enter for default):
if "%GAME%"=="" set GAME=C:\SteamLibrary\steamapps\common\OPERATOR

if not exist "%GAME%\OPERATOR_Data" (
    echo ERROR: "%GAME%" doesn't look like a valid OPERATOR install.
    echo Make sure the path points to the folder containing OPERATOR_Data.
    pause
    exit /b 1
)

echo.
echo Installing to: %GAME%
echo.

if not exist "%GAME%\BepInEx\bootstrap.dll" (
    echo [1/3] Installing BepInEx...
    if not exist "%GAME%\BepInEx" mkdir "%GAME%\BepInEx"
    xcopy /E /I /Y /Q "%~dp0bepinex" "%GAME%\BepInEx" >nul
    echo   Done.
) else (
    echo [1/3] BepInEx already installed. Skipping.
)

echo [2/3] Copying plugin files...
if not exist "%GAME%\BepInEx\plugins\OperatorVR" mkdir "%GAME%\BepInEx\plugins\OperatorVR"
copy /Y /Q "%~dp0plugins\*" "%GAME%\BepInEx\plugins\OperatorVR\" >nul
echo   Done.

echo [3/3] Copying native plugins...
if not exist "%GAME%\OPERATOR_Data\Plugins\x86_64" mkdir "%GAME%\OPERATOR_Data\Plugins\x86_64"
copy /Y /Q "%~dp0plugins_x86_64\*" "%GAME%\OPERATOR_Data\Plugins\x86_64\" >nul
echo   Done.

echo.
echo ============================================
echo  Install complete!
echo  Launch OPERATOR with --vr for VR, or
echo  normally for flat screen.
echo ============================================
echo.
pause
