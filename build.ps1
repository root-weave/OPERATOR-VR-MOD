# build.ps1 — compile, deploy to game, and pack redist

$GamePlugins = "M:\SteamLibrary\steamapps\common\OPERATOR\BepInEx\plugins\OperatorVR"
$Redist      = "C:\Users\aqua\Desktop\OPERATOR VR MOD\redist"
$OutDir      = "bin\Release\net6.0"
$Managed = "M:\SteamLibrary\steamapps\common\OPERATOR\OPERATOR_Data\Managed"

# 1. Clean + build
Write-Host "Building..." -ForegroundColor Cyan
dotnet build OperatorVR.csproj -c Release
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed" -ForegroundColor Red; exit 1 }

# 2. Deploy to game
Write-Host "Deploying to game..." -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $GamePlugins | Out-Null
Copy-Item "$OutDir\OperatorVR.dll" $GamePlugins -Force
# Copy any other files the mod needs (manifest, config, etc.)
# Copy-Item "operator.vrmanifest" $GamePlugins -Force

Copy-Item "$Managed\Unity.XR.Management.dll" $GamePlugins -Force
Copy-Item "$Managed\Unity.XR.OpenXR.dll" $GamePlugins -Force
Copy-Item "$Managed\Unity.XR.CoreUtils.dll" $GamePlugins -Force   

# 3. Pack redist (clean folder, overwrite everything)
Write-Host "Packing redist..." -ForegroundColor Cyan
if (Test-Path $Redist) { Remove-Item $Redist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $Redist | Out-Null
Copy-Item "$OutDir\OperatorVR.dll" $Redist -Force
# Copy-Item "operator.vrmanifest" $Redist -Force
# Copy-Item "README.md" $Redist -Force

Write-Host "Done." -ForegroundColor Green
Write-Host "  Game:   $GamePlugins"
Write-Host "  Redist: $Redist"   