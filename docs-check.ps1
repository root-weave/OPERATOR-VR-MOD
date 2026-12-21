# docs-check.ps1 - catches documentation drift against the code
#
#   .\docs-check.ps1
#
# Hard failures:
#   - a ConfigEntry field declared in Plugin.cs but never bound (dead or typo)
#   - DEVLOG.md has no row for the current Plugin.Version
# Warnings:
#   - stale entries in the game's config file (BepInEx keeps removed keys)
#   - bound settings not mentioned in README.md (count)
#   - a source file changed since the newest archived journal log

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot
$failed = $false

# --- read the code -------------------------------------------------------------
$pluginSource = Get-Content "src\Plugin.cs" -Raw
$declared = Select-String -Path src/Plugin.cs -Pattern 'internal static ConfigEntry<[^>]+> ([A-Za-z0-9_, ]+);' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value -split ',\s*' } |
    ForEach-Object { $_.Trim() } | Where-Object { $_ } | Sort-Object -Unique
$boundMatches = Select-String -Path src/Plugin.cs -Pattern '([A-Za-z0-9_]+)\s*=\s*Config\.Bind\("([^"]+)",\s*"([^"]+)"' -AllMatches |
    ForEach-Object { $_.Matches }
$bound = $boundMatches | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
$boundKeys = $boundMatches | ForEach-Object { $_.Groups[3].Value } | Sort-Object -Unique

$version = (Select-String -Path src/Plugin.cs -Pattern 'Version = "([0-9.]+)"' | Select-Object -First 1).Matches[0].Groups[1].Value

# 1. declared but not bound
foreach ($n in $declared) {
    if ($bound -notcontains $n) {
        Write-Host "FAIL: config field '$n' is declared but never bound" -ForegroundColor Red
        $failed = $true
    }
}

# 2. DEVLOG row for the current version
$devlog = Get-Content "DEVLOG.md" -Raw -ErrorAction SilentlyContinue
if ($devlog -and $devlog -notmatch [regex]::Escape($version)) {
    Write-Host "FAIL: DEVLOG.md has no entry for version $version" -ForegroundColor Red
    $failed = $true
}

# --- warnings -------------------------------------------------------------------
# 3. stale keys in the game's config file
$game = $null
if ($env:OPERATOR_DIR) { $game = $env:OPERATOR_DIR }
else {
    $steam = (Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $c = Join-Path ($m.Groups[1].Value -replace '\\\\', '\') "steamapps\common\OPERATOR"
                if (Test-Path (Join-Path $c "OPERATOR_Data")) { $game = $c; break }
            }
        }
        if (-not $game -and (Test-Path (Join-Path $steam "steamapps\common\OPERATOR\OPERATOR_Data"))) { $game = Join-Path $steam "steamapps\common\OPERATOR" }
    }
}
if ($game) {
    $cfg = Join-Path $game "BepInEx\config\com.operatorvr.mod.cfg"
    if (Test-Path $cfg) {
        $cfgKeys = Select-String -Path $cfg -Pattern '^([A-Za-z0-9_]+)\s*=' | ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique
        $stale = $cfgKeys | Where-Object { $boundKeys -notcontains $_ }
        if ($stale) {
            Write-Host "WARN: stale config entries in the game cfg (safe to delete): $($stale -join ', ')" -ForegroundColor Yellow
        }
    }
}

# 4. README coverage
$readme = (Get-Content "README.md" -Raw) + "`n" + (Get-Content "SETTINGS.md" -Raw -ErrorAction SilentlyContinue)
$undocumented = $boundKeys | Where-Object { $readme -notmatch "\b$_\b" }
if ($undocumented) {
    Write-Host "WARN: $($undocumented.Count)/$($boundKeys.Count) settings are not mentioned in README.md or SETTINGS.md" -ForegroundColor Yellow
}

# 5. journal freshness (compared with the newest of the archived logs and the digest itself)
$docTimes = @()
Get-ChildItem "journal\logs" -Filter *.log -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1 | ForEach-Object { $docTimes += $_.LastWriteTime }
$digest = Get-Item "journal\journal.md" -ErrorAction SilentlyContinue
if ($digest) { $docTimes += $digest.LastWriteTime }
$newestSrc = Get-ChildItem src -Filter *.cs | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($docTimes.Count -gt 0 -and $newestSrc -and $newestSrc.LastWriteTime -gt (($docTimes | Measure-Object -Maximum).Maximum)) {
    Write-Host "WARN: '$($newestSrc.Name)' changed after the newest journal entry - add a digest entry (rule: docs are part of done)" -ForegroundColor Yellow
}

if ($failed) { exit 1 }
Write-Host "docs-check: OK" -ForegroundColor Green




