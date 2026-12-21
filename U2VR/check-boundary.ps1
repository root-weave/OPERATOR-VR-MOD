# Fails if U2VR.Core has picked up game-specific knowledge.
# Usage: powershell -File U2VR\check-boundary.ps1
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$core = Join-Path $here 'src\U2VR.Core'
$fail = $false

$csproj = Get-ChildItem $core -Filter *.csproj
foreach ($p in $csproj) {
    # Only real references count: a comment may name the forbidden assembly.
    $bad = Select-String -Path $p.FullName -Pattern '<Reference Include="(Assembly-CSharp|OperatorVR|Unity\.XR\.Management)'
    if ($bad) {
        $fail = $true
        $bad | ForEach-Object { "FAIL $($p.Name):$($_.LineNumber): $($_.Line.Trim())" }
    }
}

# Game-specific identifiers seen in this project. Extend as adapters are added.
$markers = 'PlayerNetworking|IRLaserLight|AttachmentSystem|Michsky|BRGInstancedRenderer|MetaVoiceChat|CMF\.|OperatorVR\.'
$src = Get-ChildItem $core -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
$hits = $src | Select-String -Pattern $markers
if ($hits) {
    $fail = $true
    $hits | ForEach-Object { "FAIL $($_.Filename):$($_.LineNumber): $($_.Line.Trim())" }
}

if ($fail) { exit 1 }
"OK: U2VR.Core is game-agnostic ($($src.Count) source files checked)"
exit 0
