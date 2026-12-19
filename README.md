OPERATOR VR MOD v1.4.0
======================

Install:
  1. Unzip this folder anywhere
  2. Double-click install.bat
  3. Press Enter (or paste your game path if not on M:)
  4. Launch OPERATOR with --vr (VR) or normally (flat)

Controls:
  F4 - Start/Stop VR
  F9 - Stop VR

Config:
  BepInEx\config\com.operatorvr.mod.cfg

Uninstall:
  Delete BepInEx\plugins\OperatorVR\
  Delete UnityOpenXR.dll and openxr_loader.dll from OPERATOR_Data\Plugins\x86_64\

Known limitations:
  - NVG in VR: IR scene visible but no lens image
  - Weapon bench: UI visible but not clickable
  - HTrace Motion Vectors console warning (cosmetic)

Requires:
  - BepInEx 5 installed
  - SteamVR (or other OpenXR runtime)

Changelog (v1.4.0):
  - Converted to native OpenXR loader (openxr_loader.dll)
  - SSGI + ScreenSpaceAmbientOcclusion disabled in VR (fixed dark sphere)
  - Shadow distance raised to 200m, shadows enabled in VR
  - AllowDLSS kept true (preserves MotionVectors for NVG)
  - ModPlacementCanvas no longer repositioned by FlattenMenus
  - NVG overlay disabled (game handles natively in VR)   