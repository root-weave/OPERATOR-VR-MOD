# harness.ps1 - build, deploy, and validate the mod (catches load/deploy regressions)
#
#   .\harness.ps1                 # build + deploy + validate
#   .\harness.ps1 -SkipBuild      # validate current deployed state only
#   .\harness.ps1 -Tail 80        # also show last N log lines
#   .\harness.ps1 -LogFilter VR    # filter shown log lines (regex)

param(
    [switch]$SkipBuild,
    [int]$Tail = 0,
    [string]$LogFilter = "OperatorVR|OpenXR|\[VR\]|\[Touch\]|\[Pad\]|\[LeftHand\]|\[Harness\]|Error.*OperatorVR|FileNotFoundException|Exception"
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot
$failed = $false
$warned = $false

function Find-OperatorGame {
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
    $candidates += "M:\SteamLibrary\steamapps\common\OPERATOR"
    foreach ($c in $candidates) {
        if ($c -and (Test-Path (Join-Path $c "OPERATOR_Data"))) { return $c }
    }
    return $null
}

function Pass($msg) { Write-Host "PASS: $msg" -ForegroundColor Green }
function Fail($msg) { Write-Host "FAIL: $msg" -ForegroundColor Red; $script:failed = $true }
function Warn($msg) { Write-Host "WARN: $msg" -ForegroundColor Yellow; $script:warned = $true }

$game = Find-OperatorGame
if (-not $game) { Fail "Could not find OPERATOR install (set OPERATOR_DIR)"; exit 1 }
$game = (Resolve-Path $game).Path
$plugins = Join-Path $game "BepInEx\plugins\OperatorVR"
$log = Join-Path $game "BepInEx\LogOutput.log"
$out = Join-Path $PSScriptRoot "bin\Release\net6.0"

Write-Host "== OperatorVR harness ==" -ForegroundColor Cyan
Write-Host "Game:    $game"
Write-Host "Plugins: $plugins"

if (-not $SkipBuild) {
    Write-Host "`n-- Build + deploy --" -ForegroundColor Cyan
    & powershell -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "build.ps1") -GameDir $game
    if ($LASTEXITCODE -ne 0) { Fail "build.ps1 failed"; exit 1 }
    Pass "build.ps1 exited 0"
} else {
    Write-Host "`n-- Build --" -ForegroundColor Cyan
    Warn "skipped build (-SkipBuild); validating deployed state only"
}

Write-Host "`n-- Deploy artifact checks --" -ForegroundColor Cyan
$required = @(
    "OperatorVR.dll",
    "UnframeVR.Core.dll",
    "UnframeVR.Sdk.dll",
    "openxr_loader.dll",
    "UnityOpenXR.dll",
    "Unity.XR.Management.dll",
    "Unity.XR.OpenXR.dll",
    "Unity.XR.CoreUtils.dll"
)
foreach ($name in $required) {
    $p = Join-Path $plugins $name
    if (Test-Path $p) {
        $item = Get-Item $p
        Pass "$name present ($($item.Length) bytes, $($item.LastWriteTime))"
    } else {
        Fail "$name MISSING from $plugins"
    }
}

# Ensure every UnframeVR.*.dll built is deployed (catches missing transitive framework DLLs)
if (Test-Path $out) {
    $builtUnframe = Get-ChildItem (Join-Path $out "UnframeVR.*.dll") -ErrorAction SilentlyContinue
    foreach ($b in $builtUnframe) {
        $deployed = Join-Path $plugins $b.Name
        if (-not (Test-Path $deployed)) { Fail "built $($b.Name) not deployed to game plugins" }
        else {
            $d = Get-Item $deployed
            if ($d.Length -ne $b.Length) { Warn "$($b.Name) size differs (built $($b.Length) vs deployed $($d.Length))" }
            else { Pass "$($b.Name) deployed matches build" }
        }
    }
}

# Stale duplicate framework check
$stale = Join-Path $plugins "U2VR.Core.dll"
if (Test-Path $stale) { Fail "stale U2VR.Core.dll still present (duplicate framework injection risk)" }
else { Pass "no stale U2VR.Core.dll" }

Write-Host "`n-- Log checks --" -ForegroundColor Cyan
if (-not (Test-Path $log)) {
    Warn "no BepInEx log found at $log (launch the game once to generate it)"
} else {
    $logItem = Get-Item $log
    Write-Host "Log: $log ($($logItem.LastWriteTime))"
    $content = Get-Content $log -Raw -ErrorAction SilentlyContinue

    $loadErr = Select-String -Path $log -Pattern "Error loading \[OperatorVR|FileNotFoundException.*UnframeVR|Could not load file or assembly 'UnframeVR" -AllMatches
    if ($loadErr) {
        Fail "mod load/dependency error found in log:"
        $loadErr | Select-Object -Last 5 | ForEach-Object { Write-Host "  $($_.Line)" -ForegroundColor Red }
    } else {
        Pass "no OperatorVR load/dependency errors in log"
    }

    $loaded = Select-String -Path $log -Pattern "Loading \[OperatorVR|Plugin .*OperatorVR.* is loaded|OperatorVR .* loading" -AllMatches
    if ($loaded) { Pass "OperatorVR load marker present" } else { Warn "OperatorVR load marker not found (log may be from before this build)" }

    $ready = Select-String -Path $log -Pattern "\[OpenXR\] Ready\. Press F4|Ready\. Press F4 to start VR" -AllMatches
    if ($ready) { Pass "OpenXR bootstrap ready marker present (mod reached VR init)" }
    else { Warn "OpenXR ready marker not found (game may not have been launched since deploy)" }

    $vrErr = Select-String -Path $log -Pattern "\[OpenXR\].*failed|\[OpenXR\].*error|Could not create OpenXR|Failed to load openxr_loader" -AllMatches
    if ($vrErr) {
        Warn "OpenXR errors present in log (may be environmental/runtime, not mod code):"
        $vrErr | Select-Object -Last 5 | ForEach-Object { Write-Host "  $($_.Line)" -ForegroundColor Yellow }
    } else {
        Pass "no OpenXR init errors in log"
    }

    $touchBinds = Select-String -Path $log -Pattern "\[Touch\] Game key binds:|\[Touch\] Waiting for the game's key bindings" -AllMatches
    if ($touchBinds) { Pass "Touch bind diagnostic present" } else { Warn "no Touch bind diagnostic (launch game with Diagnostics=true to capture)" }

    if ($Tail -gt 0) {
        Write-Host "`n-- Log tail (last $Tail, filter: $LogFilter) --" -ForegroundColor Cyan
        Get-Content $log -Tail $Tail | Where-Object { $_ -match $LogFilter } | ForEach-Object { Write-Host $_ }
    }
}

Write-Host "`n-- Docs check --" -ForegroundColor Cyan
$docs = Join-Path $PSScriptRoot "docs-check.ps1"
if (Test-Path $docs) {
    & powershell -ExecutionPolicy Bypass -File $docs
    if ($LASTEXITCODE -ne 0) { Fail "docs-check.ps1 reported failures" } else { Pass "docs-check.ps1 passed" }
} else {
    Warn "docs-check.ps1 not found"
}

Write-Host "`n== Summary ==" -ForegroundColor Cyan
if ($failed) {
    Write-Host "HARNESS: FAIL" -ForegroundColor Red
    exit 1
}
if ($warned) {
    Write-Host "HARNESS: PASS (with warnings)" -ForegroundColor Yellow
    exit 0
}
Write-Host "HARNESS: PASS" -ForegroundColor Green
exit 0
