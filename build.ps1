# build.ps1 - compile, deploy to the game, and refresh the redist folder
#
#   .\build.ps1
#   .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\OPERATOR"
#
# The game is found from -GameDir, the OPERATOR_DIR environment variable, or the
# Steam library folders, so no machine-specific path is needed.

param(
    [string]$GameDir
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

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
$GameDir     = (Resolve-Path $GameDir).Path
$GamePlugins = Join-Path $GameDir "BepInEx\plugins\OperatorVR"
# The framework used to ship as U2VR.Core next to this plugin. Two copies would inject twice.
$StaleCore   = Join-Path $GamePlugins "U2VR.Core.dll"
$Managed     = Join-Path $GameDir "OPERATOR_Data\Managed"
$OutDir      = "bin\Release\net6.0"
$Redist      = Join-Path $PSScriptRoot "redist"

$op = Get-Process -Name "OPERATOR" -ErrorAction SilentlyContinue
if ($op) {
    Write-Host "OPERATOR.exe is running. Close the game first so OperatorVR.dll can be copied." -ForegroundColor Red
    exit 1
}

# 1. Build (Release)
Write-Host "Building (Release) for '$GameDir'..." -ForegroundColor Cyan
dotnet build OperatorVR.csproj -c Release -p:GameDir="$GameDir" -v minimal
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed" -ForegroundColor Red; exit 1 }

$dll = Join-Path $OutDir "OperatorVR.dll"
if (!(Test-Path $dll)) { Write-Host "Build output missing: $dll" -ForegroundColor Red; exit 1 }

# 2. Deploy to the game
Write-Host "Deploying to the game..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $GamePlugins | Out-Null
if (Test-Path $StaleCore) { Remove-Item $StaleCore -Force; Write-Host "Removed stale U2VR.Core.dll" -ForegroundColor Yellow }
Copy-Item $dll $GamePlugins -Force
Get-ChildItem (Join-Path $OutDir "UnframeVR.*.dll") -ErrorAction SilentlyContinue | ForEach-Object {
    Copy-Item $_.FullName $GamePlugins -Force
}
foreach ($name in @("Unity.XR.Management.dll", "Unity.XR.OpenXR.dll", "Unity.XR.CoreUtils.dll")) {
    $src = Join-Path $Managed $name
    if (Test-Path $src) { Copy-Item $src $GamePlugins -Force }
    else { Write-Host "Warning: missing $src" -ForegroundColor Yellow }
}

# 3. Refresh the redist folder
Write-Host "Refreshing the redist folder..." -ForegroundColor Cyan
if (Test-Path $Redist) { Remove-Item $Redist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Redist | Out-Null
Copy-Item $dll $Redist -Force
# The framework DLLs ship next to the plugin; without them the release zip can't run
$unframeDlls = Get-ChildItem (Join-Path $OutDir "UnframeVR.*.dll") -ErrorAction SilentlyContinue
if ($unframeDlls) {
    $unframeDlls | ForEach-Object { Copy-Item $_.FullName $Redist -Force }
} else {
    Write-Host "Warning: missing UnframeVR.*.dll (framework assemblies)" -ForegroundColor Yellow
}
foreach ($name in @("Unity.XR.Management.dll", "Unity.XR.OpenXR.dll", "Unity.XR.CoreUtils.dll")) {
    $src = Join-Path $Managed $name
    if (Test-Path $src) { Copy-Item $src $Redist -Force }
}

# Regenerate the settings reference from the code, then check the docs
$settingsDoc = Join-Path $PSScriptRoot "settings-doc.ps1"
if (Test-Path $settingsDoc) { & powershell -ExecutionPolicy Bypass -File $settingsDoc }

# Docs drift check (warns only)
$docs = Join-Path $PSScriptRoot "docs-check.ps1"
if (Test-Path $docs) {
    Write-Host "Checking docs..." -ForegroundColor Cyan
    & powershell -ExecutionPolicy Bypass -File $docs
    if ($LASTEXITCODE -ne 0) { Write-Host "docs-check reported problems (see above)" -ForegroundColor Yellow }
}

Write-Host "Done." -ForegroundColor Green
Write-Host "  DLL:    $dll"
Write-Host "  Game:   $GamePlugins"
Write-Host "  Redist: $Redist"


