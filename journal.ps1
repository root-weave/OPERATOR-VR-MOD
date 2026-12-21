# journal.ps1 - archive the current BepInEx log into the engineering journal and prune old ones
#
#   .\journal.ps1
#   .\journal.ps1 -Label "ads-alignment"
#   .\journal.ps1 -GameDir "D:\SteamLibrary\steamapps\common\OPERATOR"
#
# Keeps journal\logs to the newest 10 files. Add a digest entry to journal\journal.md by hand
# (or ask the agent to) after reading an archived log.

param(
    [string]$Label = "session",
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
if (-not $GameDir) {
    Write-Host "Could not find OPERATOR. Pass -GameDir '<path to OPERATOR>' or set OPERATOR_DIR." -ForegroundColor Red
    exit 1
}

$logsDir = Join-Path $PSScriptRoot "journal\logs"
New-Item -ItemType Directory -Force -Path $logsDir | Out-Null

$log = Join-Path $GameDir "BepInEx\LogOutput.log"
$dest = $null
if (Test-Path $log) {
    $dest = Join-Path $logsDir ("{0}-{1}.log" -f (Get-Date -Format "yyyyMMdd-HHmmss"), $Label)
    Move-Item $log $dest -Force
    Write-Host "Archived: $dest" -ForegroundColor Green
} else {
    Write-Host "No LogOutput.log to archive." -ForegroundColor Yellow
}

# Pull the bench-bubble lines out of the archived log into a running snippet file, and note it in
# the digest: the data then accumulates by itself across sessions.
if ($dest) {
    $pattern = "SlotMarker state|Mod screen objects|Mount markers|AttachmentControls at rail|Box '"
    $hits = @(Select-String -Path $dest -Pattern $pattern | ForEach-Object { $_.Line })
    if ($hits.Count -gt 0) {
        $snippetsDir = Join-Path $PSScriptRoot "journal\snippets"
        New-Item -ItemType Directory -Force -Path $snippetsDir | Out-Null
        $snippetFile = Join-Path $snippetsDir "bench-bubbles.log"
        Add-Content $snippetFile "# $(Split-Path $dest -Leaf)"
        $hits | Select-Object -Last 40 | Add-Content $snippetFile
        $digest = "`n- $(Get-Date -Format 'yyyy-MM-dd HH:mm') archived $(Split-Path $dest -Leaf): $($hits.Count) bench-bubble line(s)"
        Add-Content (Join-Path $PSScriptRoot "journal\journal.md") $digest
        Write-Host "  $($hits.Count) bench-bubble line(s) saved to journal\snippets\bench-bubbles.log" -ForegroundColor Green
    }
}

# Keep the newest 10
$all = Get-ChildItem $logsDir -Filter *.log | Sort-Object LastWriteTime -Descending
$all | Select-Object -Skip 10 | ForEach-Object {
    Remove-Item $_.FullName -Force
    Write-Host "Pruned: $($_.Name)"
}
