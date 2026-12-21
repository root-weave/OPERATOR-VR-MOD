# redist.ps1 - build, deploy and pack the one-step release zip into dist\
#
#   .\redist.ps1
#   .\redist.ps1 -GameDir "D:\SteamLibrary\steamapps\common\OPERATOR"
#
# The zip is a game-folder overlay: extract it into the OPERATOR folder (or run
# install.bat) and BepInEx, the mod and the native OpenXR libraries are all in place.

param(
    [string]$GameDir
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

# Release version (also used for the zip name)
$Version = "1.6.0"

function Find-OperatorGame {
    if ($GameDir) { return $GameDir }
    if ($env:OPERATOR_DIR) { return $env:OPERATOR_DIR }
    $candidates = @()
    $steam = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $lib = $m.Groups[1].Value -replace '\\\\', '\'
                $candidates += Join-Path $lib "steamapps\common\OPERATOR"
            }
        }
        $candidates += Join-Path $steam "steamapps\common\OPERATOR"
    }
    $candidates += "C:\Program Files (x86)\Steam\steamapps\common\OPERATOR"
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "OPERATOR_Data")) { return $c }
    }
    return $null
}

$GameDir = Find-OperatorGame
if (-not $GameDir -or -not (Test-Path (Join-Path $GameDir "OPERATOR_Data"))) {
    Write-Host "Could not find OPERATOR. Pass -GameDir '<path to OPERATOR>' or set OPERATOR_DIR." -ForegroundColor Red
    exit 1
}
$GameDir = (Resolve-Path $GameDir).Path
$Native  = Join-Path $GameDir "OPERATOR_Data\Plugins\x86_64"

# 1. Build and deploy (build.ps1 also refreshes .\redist)
& (Join-Path $PSScriptRoot "build.ps1") -GameDir $GameDir
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed" -ForegroundColor Red
    exit 1
}

# 2. Pack the one-step zip: a game-folder overlay with BepInEx, the .NET runtime, the mod
#    and the native OpenXR libraries
Write-Host "Packing redist (one-step install)..." -ForegroundColor Cyan
$Dist   = Join-Path $PSScriptRoot "dist"
$ZipDir = Join-Path $Dist "OPERATOR-VR-MOD-v$Version"
$Zip    = "$ZipDir.zip"
if (Test-Path $ZipDir) { Remove-Item $ZipDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $ZipDir | Out-Null

# BepInEx itself (core is regenerated interop-free; interop is generated at first launch)
New-Item -ItemType Directory -Force -Path "$ZipDir\BepInEx\plugins\OperatorVR" | Out-Null
Copy-Item "$GameDir\BepInEx\core" "$ZipDir\BepInEx\core" -Recurse -Force
Copy-Item "$PSScriptRoot\redist\*" "$ZipDir\BepInEx\plugins\OperatorVR\" -Force
foreach ($name in @("winhttp.dll", "doorstop_config.ini", ".doorstop_version")) {
    $src = Join-Path $GameDir $name
    if (Test-Path $src) { Copy-Item $src $ZipDir -Force }
}
if (Test-Path "$GameDir\dotnet") { Copy-Item "$GameDir\dotnet" "$ZipDir\dotnet" -Recurse -Force }

# Native OpenXR libraries
New-Item -ItemType Directory -Force -Path "$ZipDir\OPERATOR_Data\Plugins\x86_64" | Out-Null
foreach ($name in @("UnityOpenXR.dll", "openxr_loader.dll")) {
    $src = Join-Path $Native $name
    if (Test-Path $src) { Copy-Item $src "$ZipDir\OPERATOR_Data\Plugins\x86_64\" -Force }
    else { Write-Host "Warning: missing $src" -ForegroundColor Yellow }
}

# Scripts, docs, licenses
foreach ($name in @("install.bat", "uninstall.bat", "README.md", "SETTINGS.md", "LICENSE", "BepInEx-LICENSE.txt")) {
    $src = Join-Path $PSScriptRoot $name
    if (Test-Path $src) { Copy-Item $src $ZipDir -Force }
}

Compress-Archive "$ZipDir\*" $Zip -Force

$size = [math]::Round((Get-Item $Zip).Length / 1MB, 1)
Write-Host "Done." -ForegroundColor Green
Write-Host "  Game: $GameDir"
Write-Host "  Zip:  $Zip ($size MB)"


