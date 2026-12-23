# dummy-vr-run.ps1 - temporary no-HMD "dummy VR" harness run (limited data)
# Purpose: collect mod/bootstrap/control diagnostics without real HMD data.
#
# What it CAN capture: mod load, dependency errors, profile/bind resolution, OpenXR init
# attempt/result, HarnessDebug heartbeats, control/dpad detection logs, exceptions.
# What it CANNOT capture: real HMD pose, real controller input, real rendering output.
#
# It safely backs up and restores com.operatorvr.mod.cfg.
#
#   .\dummy-vr-run.ps1                 # build+deploy, dummy run 60s, restore config
#   .\dummy-vr-run.ps1 -SkipBuild -Seconds 45
#   .\dummy-vr-run.ps1 -SkipBuild -Runtime MockMissing  # force clean OpenXR init failure path

param(
    [switch]$SkipBuild,
    [int]$Seconds = 60,
    [int]$HangSeconds = 20,
    [ValidateSet("Steam","Exe")][string]$LaunchMode = "Steam",
    [string]$Runtime = "",   # empty = leave as-is; "MockMissing" = set to nonexistent json for fast init-fail test
    [string]$LogFilter = "OperatorVR|OpenXR|\[VR\]|\[Touch\]|\[Pad\]|\[LeftHand\]|\[Profile\]|\[Harness\]|Error|Exception|Warn|Fallback|Ready|Starting VR|Failed"
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

function Find-OperatorGame {
    if ($env:OPERATOR_DIR) { return $env:OPERATOR_DIR }
    $candidates = @("M:\SteamLibrary\steamapps\common\OPERATOR")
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
    foreach ($c in $candidates) { if ($c -and (Test-Path (Join-Path $c "OPERATOR_Data"))) { return $c } }
    return $null
}

function Set-CfgValue([string]$raw, [string]$key, [string]$value) {
    if ($raw -match "(?m)^$([regex]::Escape($key))\s*=") {
        return [regex]::Replace($raw, "(?m)^$([regex]::Escape($key))\s*=.*$", "$key = $value")
    }
    return $raw.TrimEnd() + "`r`n$key = $value`r`n"
}

$game = Find-OperatorGame
if (-not $game) { Write-Host "FAIL: could not find OPERATOR install" -ForegroundColor Red; exit 1 }
$cfg = Join-Path $game "BepInEx\config\com.operatorvr.mod.cfg"
if (-not (Test-Path $cfg)) { Write-Host "FAIL: config not found: $cfg" -ForegroundColor Red; exit 1 }

$backup = Join-Path $PSScriptRoot ("journal\config-backup-" + (Get-Date).ToString("yyyyMMdd-HHmmss") + ".cfg")
$backupDir = Split-Path $backup -Parent
if (-not (Test-Path $backupDir)) { New-Item -ItemType Directory -Force -Path $backupDir | Out-Null }
Copy-Item $cfg $backup -Force
Write-Host "Config backup: $backup" -ForegroundColor Cyan

$restored = $false
try {
    $raw = Get-Content $cfg -Raw
    $raw = Set-CfgValue $raw "HarnessDebug" "true"
    $raw = Set-CfgValue $raw "AutoStart" "true"
    $raw = Set-CfgValue $raw "AutoStartDelay" "5"
    $raw = Set-CfgValue $raw "Diagnostics" "true"
    if ($Runtime -eq "MockMissing") {
        $raw = Set-CfgValue $raw "Runtime" "C:\__no_such_openxr_runtime__.json"
    } elseif ($Runtime -ne "") {
        $raw = Set-CfgValue $raw "Runtime" $Runtime
    }
    Set-Content -Path $cfg -Value $raw -Encoding UTF8
    $runtimeLabel = if ($Runtime -ne '') { $Runtime } else { '(unchanged)' }
    Write-Host "Temporary config applied (HarnessDebug=On AutoStart=On AutoStartDelay=5 Diagnostics=On Runtime=$runtimeLabel)" -ForegroundColor Cyan
    Write-Host "NOTE: No real HMD data is collected. This captures mod/bootstrap/control diagnostics only." -ForegroundColor Yellow

    $args = @("-ExecutionPolicy","Bypass","-File",(Join-Path $PSScriptRoot "run-harness.ps1"),
        "-Seconds",$Seconds,"-HangSeconds",$HangSeconds,"-HarnessDebug","Leave","-LogFilter",$LogFilter,"-LaunchMode",$LaunchMode)
    if ($LaunchMode -eq "Exe") { $args += "-NoVr" }
    if ($SkipBuild) { $args += "-SkipBuild" }
    & powershell @args
    $code = $LASTEXITCODE

    # restore
    Copy-Item $backup $cfg -Force
    $restored = $true
    Write-Host "Config restored from backup." -ForegroundColor Green

    # analyze
    & powershell -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "iterate.ps1") -Mode Static -SkipBuild
    exit $code
}
finally {
    if (-not $restored -and (Test-Path $backup)) {
        Copy-Item $backup $cfg -Force
        Write-Host "Config restored from backup (finally)." -ForegroundColor Yellow
    }
}
