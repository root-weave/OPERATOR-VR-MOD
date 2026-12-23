# iterate.ps1 - automated dev/test/debug iteration loop for OperatorVR
# One command: build+deploy+validate, then (optionally) run/attach a live session,
# capture logs, analyze conditions, and report PASS/FAIL with actionable signals.
#
#   .\iterate.ps1                          # static cycle: build + deploy + validate
#   .\iterate.ps1 -Mode Live -Seconds 90   # attach to running game, capture/analyze
#   .\iterate.ps1 -Mode Run -Seconds 90    # launch via Steam VR, capture/analyze
#   .\iterate.ps1 -Mode Live -Seconds 120 -Require DpadUp,SightSwitch,NoGripDetach
#   .\iterate.ps1 -Mode Static -SkipBuild  # validate only

param(
    [ValidateSet("Static","Live","Run")][string]$Mode = "Static",
    [switch]$SkipBuild,
    [int]$Seconds = 120,
    [int]$HangSeconds = 20,
    [ValidateSet("On","Off","Leave")][string]$HarnessDebug = "On",
    [string[]]$Require = @(),
    [string]$LogFilter = "OperatorVR|OpenXR|\[VR\]|\[Touch\]|\[Pad\]|\[LeftHand\]|\[Profile\]|\[Harness\]|Error|Exception|Warn|Fallback|Ready|Starting VR|Failed"
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

function Pass($m){ Write-Host "PASS: $m" -ForegroundColor Green }
function Fail($m){ Write-Host "FAIL: $m" -ForegroundColor Red; $script:failed = $true }
function Warn($m){ Write-Host "WARN: $m" -ForegroundColor Yellow; $script:warned = $true }
function Info($m){ Write-Host "INFO: $m" -ForegroundColor Cyan }

$script:failed = $false
$script:warned = $false
$results = @{}

function Mark($name, $ok, $detail="") {
    $results[$name] = @{ ok=$ok; detail=$detail }
    if ($ok) { Pass "$name $detail" } else { Fail "$name $detail" }
}
function MarkWarn($name, $ok, $detail="") {
    $results[$name] = @{ ok=$ok; detail=$detail; warn=$true }
    if ($ok) { Pass "$name $detail" } else { Warn "$name $detail" }
}

Info "== iterate mode=$Mode =="

# --- static/build/validate ---
$harnessArgs = @("-ExecutionPolicy","Bypass","-File",(Join-Path $PSScriptRoot "harness.ps1"))
if ($SkipBuild) { $harnessArgs += "-SkipBuild" }
& powershell @harnessArgs
if ($LASTEXITCODE -ne 0) { Fail "harness.ps1 failed" } else { Pass "harness.ps1 ok" }

# find game/log
$game = $null
if ($env:OPERATOR_DIR) { $game = $env:OPERATOR_DIR }
if (-not $game) {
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
    foreach ($c in $candidates) { if ($c -and (Test-Path (Join-Path $c "OPERATOR_Data"))) { $game = $c; break } }
}
$log = if ($game) { Join-Path $game "BepInEx\LogOutput.log" } else { $null }

$sessionDir = $null
if ($Mode -ne "Static") {
    if (-not $game) { Fail "cannot find game dir for live run"; exit 1 }
    $runArgs = @("-ExecutionPolicy","Bypass","-File",(Join-Path $PSScriptRoot "run-harness.ps1"),
        "-SkipBuild","-Seconds",$Seconds,"-HangSeconds",$HangSeconds,"-HarnessDebug",$HarnessDebug,"-LogFilter",$LogFilter)
    if ($Mode -eq "Live") { $runArgs += "-SkipLaunch" }
    Info "running live harness ($Mode)..."
    & powershell @runArgs
    $runExit = $LASTEXITCODE
    # find newest session
    $journal = Join-Path $PSScriptRoot "journal"
    if (Test-Path $journal) {
        $sessionDir = Get-ChildItem $journal -Directory -Filter "run-*" | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
    if ($runExit -ne 0) { Warn "run-harness exited with code $runExit (see session artifacts)" } else { Pass "run-harness exited 0" }
}

# --- analyze logs ---
$analysisLog = $null
if ($sessionDir -and (Test-Path (Join-Path $sessionDir "bepinex-captured.log"))) {
    $analysisLog = Join-Path $sessionDir "bepinex-captured.log"
    Info "analyzing captured session log: $analysisLog"
} elseif ($log -and (Test-Path $log)) {
    $analysisLog = $log
    Info "analyzing BepInEx log: $analysisLog"
}

if ($analysisLog) {
    $raw = Get-Content $analysisLog -Raw -ErrorAction SilentlyContinue
    $lines = Get-Content $analysisLog -ErrorAction SilentlyContinue

    $has = {
        param($pat)
        return [bool]($raw -match $pat)
    }

    Mark "mod_loaded" (&$has "Loading \[OperatorVR|OperatorVR .* loading") " (OperatorVR load marker)"
    Mark "no_load_error" (-not (&$has "Error loading \[OperatorVR|Could not load file or assembly 'UnframeVR|FileNotFoundException.*UnframeVR")) " (no UnframeVR load/dependency errors)"
    Mark "chainloader_complete" (&$has "Chainloader startup complete") ""
    MarkWarn "openxr_ready" (&$has "Ready\. Press F4 to start VR") " (OpenXR bootstrap reached ready state)"
    MarkWarn "touch_binds" (&$has "\[Touch\] Game key binds:|\[Touch\] Controls:") " (Touch binding log)"
    MarkWarn "profile_loaded" (&$has "\[Profile\] Controls:") " (control profile log)"

    $phys = (&$has "\[Touch\] Physical D-pad found")
    $noPhys = (&$has "\[Touch\] No physical D-pad found")
    if ($phys) { Pass "dpad_mode physical D-pad detected" }
    elseif ($noPhys) { Pass "dpad_mode virtual D-pad mode (no physical D-pad found)" }
    else { Warn "dpad_mode unknown (no d-pad detection line)" }

    $dpadUp = (&$has "Edge DpadUp down -> SwitchBetweenSights|Edge DpadUp up -> SwitchBetweenSights")
    MarkWarn "dpadup_seen" $dpadUp " (SwitchBetweenSights input)"
    $sight = (&$has "\[Pad\] Sight switch pressed|\[Pad\] Magnifier")
    MarkWarn "sight_switch_seen" $sight " (magnifier/sight-switch event)"
    $gripDetach = (&$has "\[LeftHand\] Let go of the gun")
    if ($gripDetach) { Warn "grip_detach_seen (left hand released by distance/game state)" } else { Pass "no_grip_detach (no auto-detach logged)" }
    $gripGrab = (&$has "\[LeftHand\] Gripped the gun|\[LeftHand\] Left trigger: hand put on the front grip")
    MarkWarn "grip_grab_seen" $gripGrab " (foregrip grab event)"

    $hb = (&$has "\[Harness\] hb ")
    MarkWarn "harness_heartbeat" $hb " (enable with -HarnessDebug On / config Diagnostics.HarnessDebug=true)"

    $fatal = @()
    foreach ($ln in $lines) {
        if ($ln -match "Error loading \[OperatorVR|FileNotFoundException|MissingMethodException|TypeLoadException" -and $ln -notmatch "docs-check") {
            $fatal += $ln
        }
    }
    if ($fatal.Count -gt 0) {
        Fail "fatal_exceptions ($($fatal.Count))"
        $fatal | Select-Object -Last 10 | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    } else {
        Pass "no_fatal_exceptions"
    }

    # selected evidence
    Info "evidence (key lines):"
    $patterns = @(
        "\[Profile\] Controls:",
        "\[Profile\] Front grip:",
        "Physical D-pad found|No physical D-pad found",
        "Edge DpadUp",
        "Sight switch pressed",
        "Magnifier '",
        "Let go of the gun",
        "hand put on the front grip",
        "\[Harness\] hb",
        "Error loading \[OperatorVR",
        "Ready\. Press F4"
    )
    foreach ($p in $patterns) {
        $m = $lines | Where-Object { $_ -match $p } | Select-Object -Last 2
        foreach ($x in $m) { Write-Host "  $x" -ForegroundColor DarkGray }
    }
} else {
    Warn "no log found to analyze"
}

# --- required conditions ---
if ($Require.Count -gt 0) {
    Info "checking required conditions: $($Require -join ',')"
    foreach ($r in $Require) {
        $key = $r.Trim()
        if (-not $results.ContainsKey($key)) {
            # map friendly names
            $map = @{
                "DpadUp"="dpadup_seen"; "SightSwitch"="sight_switch_seen"; "NoGripDetach"="no_grip_detach";
                "GripGrab"="grip_grab_seen"; "HarnessHeartbeat"="harness_heartbeat"; "ModLoaded"="mod_loaded";
                "NoLoadError"="no_load_error"; "OpenXRReady"="openxr_ready"; "TouchBinds"="touch_binds"
            }
            if ($map.ContainsKey($key)) { $key = $map[$key] }
        }
        if ($results.ContainsKey($key)) {
            if ($results[$key].ok) { Pass "required:$key satisfied" }
            else { Fail "required:$key NOT satisfied" }
        } else {
            Warn "required:$key unknown condition (see report keys)"
        }
    }
}

# --- report ---
$report = Join-Path $PSScriptRoot "journal\iterate-last.txt"
$reportDir = Split-Path $report -Parent
if (-not (Test-Path $reportDir)) { New-Item -ItemType Directory -Force -Path $reportDir | Out-Null }
$stamp = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
$outLines = @("time=$stamp","mode=$Mode","session=$sessionDir","log=$analysisLog","failed=$($script:failed)","warned=$($script:warned)")
foreach ($k in $results.Keys | Sort-Object) {
    $v = $results[$k]
    $outLines += ("{0}={1} {2}" -f $k, ($(if($v.ok){"ok"}else{"fail"})), $v.detail)
}
$outLines | Set-Content -Path $report -Encoding UTF8

Info "report: $report"
if ($sessionDir) { Info "session artifacts: $sessionDir" }

Write-Host ""
if ($script:failed) { Write-Host "ITERATE: FAIL" -ForegroundColor Red; exit 1 }
if ($script:warned) { Write-Host "ITERATE: PASS (with warnings)" -ForegroundColor Yellow; exit 0 }
Write-Host "ITERATE: PASS" -ForegroundColor Green
exit 0
