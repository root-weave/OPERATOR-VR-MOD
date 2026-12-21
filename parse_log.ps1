#!/usr/bin/env pwsh
#
# parse_log.ps1
# Extracts meaningful data/flow and trace lines from BepInEx/Unity VR logs.
# Usage: .\parse_log.ps1 -Path 'journal\logs\20261219-222950-latest-vr-session.log' -Output 'filtered'
# The script preserves original line format and adds a DATA: or TRACE: prefix.
#

[CmdletBinding()]
param (
    [Parameter(Mandatory=$true)]
    [string]$Path,
    
    [Parameter(Mandatory=$false)]
    [string]$Output = 'filtered'
)

# Ensure path exists
if (-not (Test-Path $Path)) {
    Write-Error "Log file not found: $Path"
    exit 1
}

# Define "data" patterns — lines carrying structured state we want to preserve.
$dataPatterns = @(
    # Mod diagnostic prefixes
    '[Scope]', '[Magnifier]', '[NVG]', '[NearEye]', '[XRPass]',
    '[Head]', '[Rig]', '[GpuSpike]', '[Foveation]', '[Eyes]', '[Cameras]', '[Touch]',
    # Config/data lines from OperatorVR
    'Main camera:', 'HDRP cameras:', 'depth=', 'stereoEye=', 'mask=',
    # Perf stats
    '[Perf]',
    # Effect lines
    '[Effects]',
    # Eye image save lines
    'Saved.*eye images',
    # Stereo/eye config
    'stereo=', 'eye=Both', 'eyeTexture=', 'renderPasses='
)

# Define "trace" patterns — state changes, warnings, errors, lifecycle events.
$tracePatterns = @(
    '[Warning:OperatorVR]',
    '[Warning:Il2CppInterop]',
    '[Unity Error]', '[Unity Warning]', '[Unity Exception]',
    'NullReferenceException', 'MissingReferenceException', 'ArgumentException',
    'has no', 'not assigned', 'assigned to', 'not found'
)

# Build combined matching logic
$importantPatterns = @()
$importantPatterns += $dataPatterns | ForEach-Object { $_ -replace '\*', '.*' } | ForEach-Object { $_ -replace '\?', '.' }
$importantPatterns += $tracePatterns | ForEach-Object { $_ -replace '\*', '.*' } | ForEach-Object { $_ -replace '\?', '.' }

# Quick check: are any patterns regex-ready?
$regexPatterns = $importantPatterns | ForEach-Object { [regex]::Escape($_) }

$outputBase = [IO.Path]::ChangeExtension($Path, '') + '-' + $Output + '.log'
$outputPath = $outputBase

$lineCount = 0
$keptCount = 0

Write-Host "Parsing: $Path" -ForegroundColor Cyan
Write-Host "Output:  $outputPath" -ForegroundColor Cyan
Write-Host ""

# Read file and filter
$lines = Get-Content $Path
foreach ($line in $lines) {
    $lineCount++
    
    # Skip blank lines
    if ($line.Length -eq 0) { continue }
    
    $matched = $false
    
    # Check data patterns first
    foreach ($pat in $dataPatterns) {
        if ($line -match [regex]::Escape($pat)) {
            $matched = $true
            break
        }
    }
    
    # If not data, check trace patterns
    if (-not $matched) {
        foreach ($pat in $tracePatterns) {
            if ($line -match [regex]::Escape($pat)) {
                $matched = $true
                break
            }
        }
    }
    
    # If matched, keep the line with a prefix; otherwise drop it
    if ($matched) {
        # Determine prefix
        $prefix = ''
        foreach ($pat in $dataPatterns) {
            if ($line -match [regex]::Escape($pat) -and $line -notmatch '\[Warning\]' -and $line -notmatch '\[Error\]') {
                $prefix = 'DATA:'
                break
            }
        }
        if ($prefix -eq '') {
            foreach ($pat in $tracePatterns) {
                if ($line -match [regex]::Escape($pat)) {
                    $prefix = 'TRACE:'
                    break
                }
            }
        }
        # Fallback: just keep it
        if ($prefix -eq '') { $prefix = '' }
        
        # Write the line with prefix (preserving original format)
        Add-Content $outputPath "$prefix $line"
        $keptCount++
    }
}

Write-Host ""
Write-Host "Done: $keptCount of $lineCount lines kept." -ForegroundColor Green
Write-Host "Output written to: $outputPath" -ForegroundColor Green