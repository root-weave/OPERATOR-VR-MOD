# run-harness.ps1 - live run harness for OperatorVR
# Builds/deploys (optional), launches OPERATOR, captures logs, monitors health, force-kills on hang.
#
#   .\run-harness.ps1 -Seconds 90                       # build, launch via Steam+VR, monitor 90s
#   .\run-harness.ps1 -SkipBuild -Seconds 120           # no build
#   .\run-harness.ps1 -SkipBuild -SkipLaunch -Seconds 60 # attach/monitor already-running game
#   .\run-harness.ps1 -SkipBuild -LaunchMode Exe -NoVr   # launch exe directly (flat)

param(
    [switch]$SkipBuild,
    [switch]$SkipLaunch,
    [ValidateSet("Steam","Exe")][string]$LaunchMode = "Steam",
    [switch]$NoVr,
    [int]$Seconds = 120,
    [int]$PollMs = 2000,
    [int]$HangSeconds = 20,          # force-kill after this long Not Responding
    [int]$NoLogSeconds = 45,         # warn/kill if no log growth this long while running (0=off)
    [int]$MaxMemoryMb = 0,           # 0=off
    [switch]$KillOnHang,             # default true behavior; kept for clarity
    [ValidateSet("On","Off","Leave")][string]$HarnessDebug = "Leave",
    [string]$LogFilter = "OperatorVR|OpenXR|\[VR\]|\[Touch\]|\[Pad\]|\[LeftHand\]|\[Profile\]|\[Harness\]|Error|Exception|Warn|Fallback|Ready|Starting VR|Failed"
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot
$KillOnHang = $true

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

function Now { (Get-Date).ToString("yyyy-MM-dd HH:mm:ss") }
function LogLine($msg) { $line = "[$(Now)] $msg"; $line | Tee-Object -FilePath $script:sessionLog -Append }

$game = Find-OperatorGame
if (-not $game) { Write-Host "FAIL: could not find OPERATOR install" -ForegroundColor Red; exit 1 }
$game = (Resolve-Path $game).Path
$exe = Join-Path $game "OPERATOR.exe"
$bepLog = Join-Path $game "BepInEx\LogOutput.log"
$sessionDir = Join-Path $PSScriptRoot ("journal\run-" + (Get-Date).ToString("yyyyMMdd-HHmmss"))
New-Item -ItemType Directory -Force -Path $sessionDir | Out-Null
$script:sessionLog = Join-Path $sessionDir "harness.log"
$capturedLog = Join-Path $sessionDir "bepinex-captured.log"
$filteredLog = Join-Path $sessionDir "filtered.log"
$summaryPath = Join-Path $sessionDir "summary.txt"

$cfg = Join-Path $game "BepInEx\config\com.operatorvr.mod.cfg"
if ($HarnessDebug -ne "Leave") {
    if (Test-Path $cfg) {
        $want = if ($HarnessDebug -eq "On") { "true" } else { "false" }
        $raw = Get-Content $cfg -Raw
        if ($raw -match "(?m)^HarnessDebug\s*=") {
            $raw2 = [regex]::Replace($raw, "(?m)^HarnessDebug\s*=.*$", "HarnessDebug = $want")
            Set-Content -Path $cfg -Value $raw2 -Encoding UTF8
            LogLine "CONFIG: HarnessDebug=$want ($cfg)"
        } else {
            if ($raw -match "(?m)^\[Diagnostics\]") {
                $raw2 = [regex]::Replace($raw, "(?m)(^\[Diagnostics\]\s*$)", "`$1`r`nHarnessDebug = $want", 1)
            } else {
                $raw2 = $raw.TrimEnd() + "`r`n`r`n[Diagnostics]`r`nHarnessDebug = $want`r`n"
            }
            Set-Content -Path $cfg -Value $raw2 -Encoding UTF8
            LogLine "CONFIG: HarnessDebug=$want added ($cfg)"
        }
    } else {
        LogLine "WARN: config not found, cannot set HarnessDebug ($cfg)"
    }
}

if (-not $SkipBuild) {
    LogLine "BUILD: running build.ps1"
    & powershell -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "build.ps1") -GameDir $game 2>&1 | Tee-Object -FilePath (Join-Path $sessionDir "build.log")
    if ($LASTEXITCODE -ne 0) { LogLine "FAIL: build failed"; exit 1 }
    LogLine "BUILD: ok"
} else {
    LogLine "BUILD: skipped"
}

# Capture baseline
$logStartLen = 0
if (Test-Path $bepLog) { $logStartLen = (Get-Item $bepLog).Length }
LogLine "SESSION: dir=$sessionDir"
LogLine "SESSION: game=$game"
LogLine "SESSION: bepLog=$bepLog baselineBytes=$logStartLen"

$proc = $null
if (-not $SkipLaunch) {
    $already = Get-Process -Name "OPERATOR" -ErrorAction SilentlyContinue
    if ($already) {
        LogLine "LAUNCH: OPERATOR already running (pid=$($already.Id -join ',')); attaching"
        $proc = $already | Select-Object -First 1
    } else {
        if ($LaunchMode -eq "Steam") {
            $steamExe = $null
            $reg = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -Name SteamExe -ErrorAction SilentlyContinue).SteamExe
            if ($reg) { $steamExe = $reg -replace '/', '\' }
            if (-not $steamExe -or -not (Test-Path $steamExe)) {
                $sp = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
                if ($sp) { $steamExe = Join-Path ($sp -replace '/','\') "steam.exe" }
            }
            $steamArgs = @("-applaunch", "1913370")
            if (-not $NoVr) { $steamArgs += "--vr" }
            if ($steamExe -and (Test-Path $steamExe)) {
                LogLine "LAUNCH: Steam exe $steamExe $($steamArgs -join ' ')"
                Start-Process -FilePath $steamExe -ArgumentList $steamArgs | Out-Null
            } else {
                $uri = "steam://rungameid/1913370"
                LogLine "LAUNCH: Steam URI $uri (steam.exe not found; --vr arg may not be passed)"
                Start-Process $uri | Out-Null
            }
        } else {
            $args = @()
            if (-not $NoVr) { $args += "--vr" }
            LogLine "LAUNCH: Exe $exe $($args -join ' ')"
            if ($args.Count -gt 0) {
                Start-Process -FilePath $exe -ArgumentList $args -WorkingDirectory $game | Out-Null
            } else {
                Start-Process -FilePath $exe -WorkingDirectory $game | Out-Null
            }
        }
        # wait for process
        $deadline = (Get-Date).AddSeconds(90)
        while (-not $proc -and (Get-Date) -lt $deadline) {
            Start-Sleep -Milliseconds 1000
            $proc = Get-Process -Name "OPERATOR" -ErrorAction SilentlyContinue | Select-Object -First 1
        }
        if (-not $proc) { LogLine "FAIL: OPERATOR process did not appear within 90s"; exit 1 }
        LogLine "LAUNCH: pid=$($proc.Id)"
    }
} else {
    $proc = Get-Process -Name "OPERATOR" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $proc) { LogLine "WARN: -SkipLaunch but OPERATOR is not running" }
    else { LogLine "ATTACH: pid=$($proc.Id)" }
}

$start = Get-Date
$deadlineEnd = $start.AddSeconds($Seconds)
$notRespondingSince = $null
$lastLogLen = $logStartLen
$lastLogGrowth = Get-Date
$hangKilled = $false
$exitReason = "timeout"
$lastCpu = 0.0

while ((Get-Date) -lt $deadlineEnd) {
    Start-Sleep -Milliseconds $PollMs
    $p = $null
    if ($proc) { $p = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue }
    if (-not $p) { $p = Get-Process -Name "OPERATOR" -ErrorAction SilentlyContinue | Select-Object -First 1 }
    if (-not $p) {
        LogLine "EXIT: OPERATOR process not running"
        $exitReason = "process-exited"
        break
    }
    $proc = $p
    $responding = $false
    try { $responding = $proc.Responding } catch { $responding = $false }
    $wsMb = [math]::Round($proc.WorkingSet64 / 1MB, 1)
    $cpu = [math]::Round($proc.CPU, 1)
    $cpuDelta = [math]::Round($cpu - $lastCpu, 1)
    $lastCpu = $cpu

    $logLen = 0
    if (Test-Path $bepLog) { $logLen = (Get-Item $bepLog).Length }
    $grew = $logLen - $lastLogLen
    if ($logLen -lt $lastLogLen) { $grew = $logLen; $lastLogGrowth = Get-Date } # truncated/rotated
    if ($grew -gt 0) { $lastLogGrowth = Get-Date }
    $lastLogLen = $logLen
    $noLogFor = [int]((Get-Date) - $lastLogGrowth).TotalSeconds

    LogLine ("STATUS pid={0} responding={1} ws={2}MB cpu={3}s(+{4}) logBytes={5} (+{6}) noLog={7}s" -f $proc.Id,$responding,$wsMb,$cpu,$cpuDelta,$logLen,$grew,$noLogFor)

    if (-not $responding) {
        if (-not $notRespondingSince) { $notRespondingSince = Get-Date; LogLine "WARN: process not responding" }
        $nrFor = [int]((Get-Date) - $notRespondingSince).TotalSeconds
        if ($nrFor -ge $HangSeconds -and $KillOnHang) {
            LogLine "KILL: not responding for ${nrFor}s (limit ${HangSeconds}s) - force killing"
            try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch {}
            Start-Sleep -Milliseconds 500
            Get-Process -Name "UnityCrashHandler64" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
            $hangKilled = $true
            $exitReason = "killed-hung"
            break
        }
    } else {
        $notRespondingSince = $null
    }

    if ($MaxMemoryMb -gt 0 -and $wsMb -gt $MaxMemoryMb) {
        LogLine "KILL: working set ${wsMb}MB exceeds ${MaxMemoryMb}MB"
        try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch {}
        $hangKilled = $true
        $exitReason = "killed-memory"
        break
    }

    if ($NoLogSeconds -gt 0 -and $noLogFor -ge $NoLogSeconds -and $Seconds -ge $NoLogSeconds) {
        LogLine "WARN: no BepInEx log growth for ${noLogFor}s (process may be hung hard or log not flushing)"
        # don't auto-kill on this alone unless also not responding; just warn
    }
}

# Capture log delta
if (Test-Path $bepLog) {
    $fs = [System.IO.File]::Open($bepLog, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
    try { $len = [int]$fs.Length; $bytes = New-Object byte[] $len; [void]$fs.Read($bytes, 0, $len) } finally { $fs.Dispose() }
    $start = $logStartLen
    if ($bytes.Length -lt $start) { $start = 0 } # log was truncated/rotated (new session)
    if ($bytes.Length -gt $start) {
        $delta = New-Object byte[] ($bytes.Length - $start)
        [Array]::Copy($bytes, $start, $delta, 0, $delta.Length)
        [System.IO.File]::WriteAllBytes($capturedLog, $delta)
        $lines = [System.Text.Encoding]::UTF8.GetString($delta) -split "`n"
        $lines | Where-Object { $_ -match $LogFilter } | Set-Content -Path $filteredLog -Encoding UTF8
        LogLine "CAPTURE: captured $($delta.Length) bytes of BepInEx log (start=$start total=$($bytes.Length))"
        $errCount = ($lines | Where-Object { $_ -match 'Error|Exception|FileNotFoundException' }).Count
        $touchCount = ($lines | Where-Object { $_ -match '\[Touch\]' }).Count
        $padCount = ($lines | Where-Object { $_ -match '\[Pad\]' }).Count
        $openxrCount = ($lines | Where-Object { $_ -match '\[OpenXR\]' }).Count
        LogLine "CAPTURE: lines=$($lines.Count) errors=$errCount touch=$touchCount pad=$padCount openxr=$openxrCount"
    } else {
        LogLine "CAPTURE: no new BepInEx log bytes"
    }
}

$summary = @(
    "session=$sessionDir"
    "exitReason=$exitReason"
    "hangKilled=$hangKilled"
    "seconds=$Seconds"
    "launchMode=$LaunchMode"
    "vr=$(-not $NoVr)"
    "log=$bepLog"
)
$summary | Set-Content -Path $summaryPath -Encoding UTF8
LogLine "DONE: exitReason=$exitReason hangKilled=$hangKilled"
LogLine "Artifacts: $sessionDir"
Write-Host "`nArtifacts saved to: $sessionDir" -ForegroundColor Cyan
Write-Host "  harness.log         - monitor timeline"
Write-Host "  bepinex-captured.log - new BepInEx log bytes from this run"
Write-Host "  filtered.log        - filtered interesting lines"
Write-Host "  summary.txt         - result"

