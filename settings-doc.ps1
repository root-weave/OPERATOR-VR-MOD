# settings-doc.ps1 - generates SETTINGS.md from the Config.Bind calls in src\Plugin.cs
#
#   .\settings-doc.ps1
#
# The source is the single source of truth: a setting's key, default and description
# are read from the code, so the reference cannot drift from it.

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

$src = Get-Content "src\Plugin.cs" -Raw
$pattern = '(?s)(\w+)\s*=\s*Config\.Bind\(\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,\s*(.*?)\s*,\s*("(?:[^"\\]|\\.)*"(?:\s*\+\s*"(?:[^"\\]|\\.)*")*)\s*\);'
$matches = [regex]::Matches($src, $pattern)

$bySection = [ordered]@{}
foreach ($m in $matches)
{
    $section = $m.Groups[2].Value
    $key = $m.Groups[3].Value
    $default = $m.Groups[4].Value.Trim().TrimEnd('f')
    # Cosmetic: show only the enum member name in the public settings doc
    $default = $default -replace '^.*\.(StereoRenderMode|DepthSubmissionMode)\.', '$1.'
    $descRaw = $m.Groups[5].Value
    $desc = (($descRaw -split '\s*\+\s*') | ForEach-Object { $_.Trim().Trim('"') }) -join ''
    $desc = ($desc -replace '\s+', ' ').Trim()
    if (-not $bySection.Contains($section)) { $bySection[$section] = New-Object System.Collections.ArrayList }
    [void]$bySection[$section].Add([pscustomobject]@{ Key = $key; Default = $default; Desc = $desc })
}

$order = @("VR", "Rendering", "Controls", "Hud", "Menus", "Head", "General")
$keys = @($bySection.Keys)
$sorted = @()
foreach ($o in $order) { if ($keys -contains $o) { $sorted += $o } }
foreach ($k in $keys) { if ($sorted -notcontains $k) { $sorted += $k } }

$out = New-Object System.Collections.Generic.List[string]
$out.Add("# Settings reference")
$out.Add("")
$out.Add("Every setting is in `BepInEx\config\com.operatorvr.mod.cfg`, created on the first start.")
$out.Add("Generated from the `Config.Bind` calls in `src/Plugin.cs` by `settings-doc.ps1` - do not edit by hand.")
$out.Add("")
foreach ($section in $sorted)
{
    $out.Add("## [$section]")
    $out.Add("")
    $out.Add("| Setting | Default | What it does |")
    $out.Add("|---|---|---|")
    foreach ($s in $bySection[$section])
    {
        $d = $s.Desc -replace '\|', '\|'
        $out.Add("| ``$($s.Key)`` | ``$($s.Default)`` | $d |")
    }
    $out.Add("")
}

Set-Content "SETTINGS.md" ($out -join "`r`n") -Encoding UTF8
Write-Host "SETTINGS.md: $($matches.Count) settings in $($sorted.Count) sections" -ForegroundColor Green
