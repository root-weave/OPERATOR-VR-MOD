OPERATOR VR MOD v1.6.0
======================

An adapter of UnframeVR, the reusable VR framework for Unity IL2CPP HDRP games
(the framework lives in its own repository, ../UnframeVR). This mod keeps its own
name, history, version line and BepInEx plugin identity.

Play OPERATOR (Steam) in PC VR. Built and tested with a Meta Quest 3 through
Virtual Desktop, played with Touch motion controllers or a PS5 DualSense pad.

This is an unofficial fan mod. It isn't made by or connected with the
developers of OPERATOR. It is a fork of the original OPERATOR VR MOD (v1.3.0)
by @imhotg-dev.

  Single-player and private co-op only. Please don't use mods in public
  multiplayer. OPERATOR has online play, and modded clients may be flagged
  there. You use this at your own risk.

Example gameplay (from mod v1.4.0) : https://www.twitch.tv/videos/2962777236

Install:
  1. Unzip this folder anywhere
  2. Easiest: extract the zip's contents into your OPERATOR folder
     (Steam -> OPERATOR -> Manage -> Browse local files), overwriting when asked
     Or double-click install.bat and give it your OPERATOR path
  3. Launch OPERATOR with --vr (VR) or normally (flat)

Features :
 1. You can use KBM mode for daytime missions
 2. Use the missions laptop for daytime missions
 3. Heal yourself mid-raid with drag and drop
 4. Weapon modding is jank still but technically can work (same with loadout, even more untested)

 What it does:
  - Full head tracking. The game is rendered for both eyes on your headset.
  - Steady VR view. The view doesn't bob when you aim with the pad, and you can
    recenter (Head.RecenterKey, U by default).
  - VR-friendly graphics: effects that look wrong or cost too much in VR are
    switched off (motion blur, depth of field, screen-space reflections,
    volumetric clouds, tree/grass shadows). HDRP's soft ambient occlusion is
    kept, the game's haze is made lighter, and a render-scale setting trades
    sharpness for speed.
  - Menus float in front of you, with a pointer you move with the right stick
    (or the right controller's laser).
  - Mission screen. Missions are chosen on a large screen over the window
    blinds in the operations room: big mission titles, step tabs, numbered
    mission cards, an intel panel with the briefing, and the mission's recon
    map behind the plan. Button hints match your controller (Touch or pad).
  - Weapon bench in VR. The gun turns like a turntable, the parts list is on
    the wall behind it, and the mod placement screen's bubbles and boxes are
    placed on their mount points.
  - Scopes: magnified scopes stay sharp, a scope shows its picture when you
    lift it to your eye and a black lens when lowered, flip-up magnifiers go
    dark while flipped aside, and sight brightness can be set from the pad.
  - Character customisation in 3D: your character stands on the left of the
    page as a model you can turn, with the clothing panels on the right.
  - Pad extras (with the included Steam Input layout): lean with a held stick
    click while aiming, push-to-talk, next weapon, manual and emergency
    reload, and a run toggle.
  - On-screen extras: a status display with your weapon picture, fire mode and
    grenades, plus screenshots (F3) and recording (Shift+F4).
  - Switch controllers mid-game: press anything on the PS5 pad and the Touch
    controllers step aside; press A, B, X, Y or a trigger on Touch to take over.

Usage :

  Not recommended to play online
  Game automatically injects VR when you start after 30 seconds
  Press F9 stop VR
  Press F4 to start VR manually

Requirements:
  - OPERATOR on Steam.
  - BepInEx 6 (IL2CPP build). The release zip already includes a working
    BepInEx setup; for a manual setup use be.794 or newer (x64 build).
  - A PC VR headset with an OpenXR runtime (tested: Quest 3 + Virtual Desktop
    and its VDXR runtime; SteamVR and Quest Link should also work).
  - Touch controllers or a gamepad (PS5 DualSense with the included layout).
  - A reasonably strong PC. The original docs: a steady 45 fps at 90 Hz with
    Virtual Desktop SSW at full render scale on an RTX 5060 Ti / Ryzen 7 5700X,
    or about 50 fps at 120 Hz with RenderScale = 0.9.
  - For the Unity 6.7 game patch: a LibCpp2IL that reads IL2CPP metadata v112
    (built from Cpp2IL PR #636 - BepInEx releases before it reject the patch).

Using Virtual Desktop's runtime (recommended for Quest)

  Open BepInEx\config\com.operatorvr.mod.cfg and set Runtime = VirtualDesktop
  under [VR]. This bypasses SteamVR and is usually faster. Recommended Virtual
  Desktop settings: 90 Hz refresh rate (the game then runs at a steady 45 fps),
  or 120 Hz with RenderScale = 0.9; Synchronous Spacewarp (SSW) always on.

Keys:
  F4  - Start/Stop VR
  F9  - Stop VR
  F7  - Change how far away the menus float
  F6  - Tree/grass LOD crossfade toggle
  F3  - Screenshot of both eyes (saved in BepInEx\OperatorVR_eyes)
  F8  - Force keyboard/mouse even with the Touch controllers detected
  U   - Recenter the view (Head.RecenterKey)

Pad layout:

  The file steam-input/OPERATOR-PS5-layout.vdf is a Steam Input layout for the
  PS5 DualSense. The mod's pad features rely on the keys it sends.

Button          Action
Left stick      Move
Right stick     Look and aim; also moves the menu pointer
R2 / L2         Shoot / aim down the sights. R2 also selects on the mission screen
Cross           Kick. Hold to vault. Tap while pushing forward to toggle running
Circle          Crouch (hold: prone). On the mission screen: back
Square          Reload
Triangle        Next weapon (hold: sidearm)
R1              Grenade
D-pad up/down   Switch sights or flip the magnifier / fire mode
D-pad left/right  Laser / flashlight
Left touchpad   Top: inspect weapon. Other sides: manual reload
L1 (hold)       Second layer for the buttons below
L1 + Square     Manual reload
L1 + D-pad up   Night vision
L1 + D-pad right/left  Sight brighter / dimmer
L3 (left-stick click)   Not aiming: push-to-talk. Aiming: hold to lean left
R3 (right-stick click)  Not aiming: use/interact. Aiming: hold to lean right
Share           Health and map screen
Options         Menu

  To use the layout:
  1. Close Steam completely.
  2. Copy the file to Steam\steamapps\common\Steam Controller Configs\<your
     Steam account number>\config\1913370\.
  3. Start Steam, open OPERATOR's controller settings, and pick the layout from
     Your Layouts.

  If you use another pad, map its buttons to the same keyboard keys (listed in
  the .vdf).

Motion controllers (Oculus Touch):

  Set TouchControls = true under [Controls] in
  BepInEx\config\com.operatorvr.mod.cfg. The file OPERATOR-VR-Touch-Controls.png
  in the zip shows every button. ControlProfile in the same section picks the
  control style: Legacy (default: the original 1.3.0 layout) or Refined.

  - Aim with your hand. The gun points where the right controller points.
  - Front of the gun: bring your left hand to the front of the rifle (or SMG)
    and click the left trigger once to grip it. Move the hand away and it lets
    go. (The pistol is gripped by itself.) Away from the front, the left
    trigger aims down the sights.
  - Run: tap A while pushing the left stick forward; let the stick come back
    to stop. Hold A for the gun's torch.
  - Recenter: hold the right grip for a second, or hold the right stick in and
    click the left stick.
  - Switch weapon by reaching: right hand over your right shoulder + right
    grip = main / second weapon; right hand down at your right hip + right
    grip = pistol.
  - Lean by holding a stick click while aiming (HeadLean = true leans by
    tilting your head instead).
  - Vibration. Both controllers kick when you fire, with short buzzes for
    magazines, double-taps and Interact.
  - Tap, double-tap and hold actions:
      B: tap to crouch, double-tap to vault, hold to kick.
      X: tap to drop the magazine (with hand reloading), hold to check the
         magazine, double-tap to chamber a round or unjam.
      Y: tap to change fire mode, hold to zoom a scope that has a zoom (e.g.
         the Elcan 1x/4x), double-tap for the health and map screen.
  - Two stick D-pads. With a thumb resting on one controller's thumbrest, the
    other controller's stick becomes a D-pad: sights and magnifier, lasers,
    grenades, recenter, night vision, next weapon and the tablet.
  - Menus and laptops: point the laser and pull the right trigger to click.
    The right stick scrolls lists. Dragging works too (e.g. medication on the
    health screen).
  - Weapon bench: point at the gun, hold the trigger and swing the controller
    to turn it (Menus.BenchRotateButton).
  - Interact: click the right stick when the prompt shows (TAKE, OPEN, MODIFY
    WEAPON).

  Every button can be remapped (TouchMap, TouchDoubleTap, TouchHold), and each
  setting is explained in the settings file.

Reloading by hand:

  - Drop the old magazine: tap X.
  - Take a new one: your spare magazines hang at your left hip. Reach down to
    them and squeeze the left grip. The magazine is in your hand.
  - Load it: bring it under the gun, top end first. When it catches on the
    magazine well (a buzz), push it up a few centimetres. It clicks in and the
    gun reloads.

  Check a magazine: with the left hand at the gun's magazine, squeeze the left
  grip: it comes out into your hand. Hold it up to see how many rounds are
  left. Push it back up into the gun to put it back. Let go while it's still at
  the gun and it slides back in; let go away from the gun and it drops.

  Picked up again: a magazine you dropped can be picked up off the floor
  (reach down to it and squeeze the left grip), as long as you haven't loaded
  another one since.

  The pistol, rifles and SMGs all work this way. If a magazine won't go in, tap
  X again while it's out and the game reloads for you. With the PS5 pad
  nothing changes. ManualReload = false switches hand reloading off.

Settings:

  Every setting is listed in SETTINGS.md, with its default and what it does (generated
  from the code). The most useful ones:

  All settings are in BepInEx\config\com.operatorvr.mod.cfg. The file is
  created on the first start, and each setting is explained there. The most
  useful ones:

  - [Rendering] RenderScale: sharpness against speed. 1.0 is full resolution;
    try 0.8-0.9 on slower PCs.
  - [Rendering] FoveatedRendering: NVIDIA cards only. 0.5 is a good start;
    0 switches it off.
  - [Rendering] AmbientOcclusion, TreeShadows: switch shading and tree shadows
    on or off.
  - [Rendering] NightVisionInVR: Off, Dummy (green NVG overlay) or Full.
  - [Menus] BenchGunSize, HealthArrowSize: the bench gun's size and the
    health-screen pointer's size.
  - [Menus] BenchPageSize: how big the bench screens are (0.5 to 3).
  - [Controls] LeanHoldTime: how long a stick click must be held to lean.
  - [Rendering] HazeThinning: how much lighter the haze is in VR (4 by
    default; 1 = the game's haze). NoHaze switches it off completely.
  - [Menus] BenchTheme: the weapon bench restyle (on by default).
  - [Controls] GunShiftForward: move the gun further from your face (metres).
  - [Controls] ForceKeyboardMouse: use keyboard/mouse even with Touch
    controllers (F8 toggles it while playing).

Known limitations:
  - NVG in VR: IR scene visible but no lens image (the game's NVG passes don't
    support stereo; the Dummy overlay is an approximation)
  - HTrace Motion Vectors console warning (cosmetic)
  - Modding bench: bubbles and boxes sit on their mount points, but some
    UI elements are still being tuned
  - Rendering is multi-pass (each eye drawn separately), so VR needs a strong
    PC. The game wasn't built with single-pass stereo.
  - Built for the current game version. A game update may break parts of it
    until the mod is updated.

Engineering principles:
  Every change follows PRINCIPLES.md: surgical changes, nothing unused, evidence
  first, one source of truth, singular identity, restore contracts, fail safe and
  degrade visibly, configuration over rebuilds, minimal surface at the game
  boundary, prove it with the same instrument, performance budget, documented
  contracts. The charter is living: new discoveries add, refine or retire rules,
  recorded in the journal and mirrored to the global surgical-engineering skill.
Building from source:
  .\build.ps1                 (finds OPERATOR through Steam automatically)
  .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\OPERATOR"
  .\redist.ps1                (same, and packs dist\OPERATOR-VR-MOD-v<version>.zip)
  The game can also be given with the OPERATOR_DIR environment variable.
  Requires the .NET 6 SDK (or newer) and BepInEx set up once so that
  BepInEx\interop has been generated.

Credits:
  - OPERATOR VR MOD: the original mod (v1.3.0) by @imhotg-dev
    (https://github.com/imhotg-dev) - this project is a fork of it
  - MoonSweepers BepInEx Patcher: boverson777 on Nexus Mods
    (https://next.nexusmods.com/profile/boverson777) - dumps the Unity 6.6 / 6.7
    engine interop, which was crucial for this version
  - The BepInEx team: thank you for the pioneering IL2CPP modding
    framework (and Cpp2IL / Il2CppInterop) everything here builds on

Licence:
  MIT for this mod's own code. See LICENSE.
  BepInEx is LGPL-2.1 (see BepInEx-LICENSE.txt).

Changelog (v1.6.0):
  - Controls.ControlProfile: Legacy (the original 1.3.0 Touch layout and
    behaviour, adapted to the current game) or Refined; parity matrix and
    real-play checklist in systems\Controls-Parity.md
  - In progress: immersive NVG polish (3-tube panels, ECOTI seam, IR device visibility)
  - NVG reticles: holosight / collimator reticles are visible again in NVG
    (only the reticle renderers move layers - the IR layer stays hidden from
    the naked eye)
  - Magnifier: no longer draws its lens while flipped down
  - stopVR: the camera's culling mask is restored exactly (it used to keep the
    VR menu bits)
  - ATAK handed back to the game - it works natively, the mod no longer manages
    its canvases or housing
  - Engineering: PRINCIPLES.md (the charter), UI-CONTRACT.md, system dossiers
    (systems\), and docs-check running in every build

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
  - Dummy NVG overlay in VR (Rendering.NightVisionInVR: Off, Dummy or Full)
  - Pause / ESC menu is bigger in VR
  - Wrist watches and cosmetics are kept visible in VR
  - Support-hand sweet-spot indicator with a haptic seat pulse
  - Grip input uses hysteresis (no more chatter at the threshold)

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




