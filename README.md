OPERATOR VR MOD v1.4.0
======================

Example gameplay : https://www.twitch.tv/videos/2962777236

Install:
  1. Unzip this folder anywhere
  2. Double-click install.bat
  3. Press Enter (or paste your game path if not on C:)
  4. Launch OPERATOR with --vr (VR) or normally (flat)

Usage (Note Janky) :
  Let the game load to the main menu
  Press F9 at the main menu. 
  Make any changes you want in FLAT mode, 
  including loading into the armory and modifying guns or STARTING YOUR MISSION.
  Once at your desired level/mission/mode then press F4 to start VR.  
  Press F9 to stop VR when you need to Restart Operation 

Controls:
  F4 - Start/Stop VR
  F9 - Stop VR

Config:
  BepInEx\config\com.operatorvr.mod.cfg

Uninstall:
  Delete BepInEx\plugins\OperatorVR\
  Delete UnityOpenXR.dll and openxr_loader.dll from OPERATOR_Data\Plugins\x86_64\
  (To remove BepInEx entirely, delete the BepInEx folder)

Known limitations:
  - NVG in VR: IR scene visible but no lens image
  - Weapon bench: UI visible but not clickable
  - HTrace Motion Vectors console warning (cosmetic)

Changelog (v1.4.0):
  - Converted to native OpenXR loader (openxr_loader.dll)
  - SSGI + ScreenSpaceAmbientOcclusion disabled in VR (fixed dark sphere)
  - Shadow distance raised to 200m, shadows enabled in VR
  - AllowDLSS kept true (preserves MotionVectors for NVG)
  - ModPlacementCanvas no longer repositioned by FlattenMenus
  - NVG in VR: overlay disabled. The game's NVG IR image is rendered by
    custom HDRP passes (NvgLensStencilCustomPass, IR OBJECTS) that don't
    support stereo rendering. Fix requires a custom stereo-aware IR
    render pass fed to the lens shader. See NightVision.cs for context.  

Info : Hey guys, I just finished getting this working and decided to release this for anyone interested.. it's best right to play daytime missions, with already customized loadouts. NVG is badly working and the VR controls are mostly untested and unused still, but this is mostly a POC to support the VR rendering pipeline for V10 which changed the game engine to Unity 6.6 and rendering to HDRP
