OPERATOR VR MOD v1.5.0
======================

Example gameplay : https://www.twitch.tv/videos/2962777236

Install:
  1. Unzip this folder anywhere
  2. Easiest: extract the zip's contents into your OPERATOR folder
     (Steam -> OPERATOR -> Manage -> Browse local files), overwriting when asked
     Or double-click install.bat and give it your OPERATOR path
  3. Launch OPERATOR with --vr (VR) or normally (flat)

Usage (Note Janky) :
  Let the game load to the main menu
  Press F9 at the main menu.
  Make any changes you want in FLAT mode,
  including loading into the armory and modifying guns or STARTING YOUR MISSION.
  Once at your desired level/mission/mode then press F4 to start VR.
  Press F9 to stop VR when you need to Restart Operation

Building from source:
  .\build.ps1                 (finds OPERATOR through Steam automatically)
  .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\OPERATOR"
  .\redist.ps1                (same, and packs dist\OPERATOR-VR-MOD-v<version>.zip)
  The game can also be given with the OPERATOR_DIR environment variable.

Requirements:
  - BepInEx 6 (IL2CPP) be.794 or newer.
  - For the Unity 6.7 game patch: a LibCpp2IL that reads IL2CPP metadata v112
    (built from Cpp2IL PR #636 - BepInEx releases before it reject the patch).

Controls:
  F4 - Start/Stop VR
  F9 - Stop VR

Config:
  BepInEx\config\com.operatorvr.mod.cfg

Uninstall:
  Double-click uninstall.bat and give it the same path (or do it by hand):
  Delete BepInEx\plugins\OperatorVR\
  Delete UnityOpenXR.dll and openxr_loader.dll from OPERATOR_Data\Plugins\x86_64\
  (To remove BepInEx entirely, delete the BepInEx folder)

Known limitations:
  - NVG in VR: IR scene visible but no lens image
  - HTrace Motion Vectors console warning (cosmetic)
  - Modding bench: bubbles and boxes sit on their mount points, but some
    UI elements are still being tuned

Credits:
  - OPERATOR VR MOD: the original mod (v1.3.0) by @imhotg-dev
    (https://github.com/imhotg-dev) - this project is a fork of it
  - MoonSweepers BepInEx Patcher: boverson777 on Nexus Mods
    (https://next.nexusmods.com/profile/boverson777) - dumps the Unity 6.6 / 6.7
    engine interop, which was crucial for this version
  - The BepInEx team: thank you for the pioneering IL2CPP modding
    framework (and Cpp2IL / Il2CppInterop) everything here builds on

Changelog (v1.5.0):
  - Works with the Unity 6.7 game patch: BepInEx be.794 plus LibCpp2IL built
    from Cpp2IL PR #636 (IL2CPP metadata v112)
  - VRPointer class injection fixed (compiler-generated local functions are
    hidden from Il2Cpp): every mod component loads again
  - Weapon bench: the mod placement UI is aimed through the placement rig's
    own camera (WeaponAttachmentPlacementRig.SetCamera), so the held mod,
    attach bubbles and move/cycle/remove boxes land on their mount points
  - The weapon no longer turns just because the pointer moves
    (Menus.BenchRotateButton, default: right grip)
  - Menus.BenchProjection: Eye (default, locked to the game camera) or Panel
    projection for the mod screen
  - Mission laptop: the game's own laptop session is kept and the standing
    mission screen steps aside while it runs
    (Menus.MissionScreenNativeLaptop); the window screen still takes the pad
  - Full body options: Rendering.FullBody (show legs and gear) and
    Rendering.FullBodyIK (tracker-driven when trackers are available)
  - Pause / ESC menu is bigger in VR
  - Wrist watches and cosmetics are kept visible in VR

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
