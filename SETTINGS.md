# Settings reference

Every setting is in BepInEx\config\com.operatorvr.mod.cfg, created on the first start.
Generated from the Config.Bind calls in src/Plugin.cs by settings-doc.ps1 - do not edit by hand.

## [VR]

| Setting | Default | What it does |
|---|---|---|
| `Runtime` | `"SteamVR"` | Which VR runtime OPERATOR uses: SteamVR (the PC's default), VirtualDesktop (Virtual Desktop's own, VDXR: no SteamVR in between, often faster on a Quest), or the full path of a runtime's .json file. Only affects this game. |
| `PauseInMainMenu` | `true` | When you leave a match for the main menu (which can't be clicked in VR), pause VR there so the menu is used on the desktop, and start VR again by itself once you're back in the game. |
| `AutoStart` | `false` | Start VR by itself (as if F4 was pressed) AutoStartDelay seconds after the game starts. The Steam launch option --vr does the same without changing this (--vr=45 also sets the delay). |
| `AutoStartDelay` | `30` | Seconds after the game starts before VR starts by itself (with AutoStart or the --vr launch option). |

## [Rendering]

| Setting | Default | What it does |
|---|---|---|
| `StereoRenderMode` | `UnframeVR.Sdk.StereoRenderMode.MultiPass` | MultiPass renders each eye separately and works with the game's shaders. SinglePassInstanced is faster but only draws the left eye in this game. Takes effect the next time VR starts (F4). |
| `RenderScale` | `0.8` | Size of each eye's image compared with what the headset asks for (0.3 to 1.5). Lower = faster but blurrier. Takes effect the next time VR starts (F4). |
| `AntiAliasing` | `true` | If the game's anti-aliasing is off, use SMAA while VR runs (edges shimmer much more in VR). |
| `AaMode` | `"Game"` | Anti-aliasing mode on the main camera while VR runs: Game (the game's own), None (sharpest, aliased), FXAA (soft), TAA (smooth but ghosts when you move - worst in VR), SMAA (sharp and cheap). Restored when VR stops. |
| `VRPerformance` | `true` | While VR runs, turn off effects that are drawn once per eye and cost a lot: volumetric clouds, screen-space reflections, contact shadows, screen-space GI and the volumetric part of fog (distance fog stays). |
| `ViewDistance` | `500` | While VR runs, nothing further than this (metres) is drawn. The game uses 20000; every object is prepared once per eye, so a dense forest out to 20 km held the woodland at ~38 fps. 0 = leave the game's. |
| `LodScale` | `0.85` | While VR runs, the game's level-of-detail bias is multiplied by this: below 1, distant objects switch to simpler models sooner. 1 = leave it. |
| `ShadowDistance` | `60` | While VR runs, shadows are drawn only this far (metres); shadows are drawn once per eye. 0 = leave the game's. |
| `SunShadowCascades` | `2` | While VR runs, the sun's shadows are drawn in this many layers (1-4; the game uses up to 4). Fewer is faster; shadows past a few metres get a little softer. 0 = leave the game's. |
| `PlainLensEffects` | `true` | While VR runs, the camera-lens effects are off: chromatic aberration, film grain, vignette, lens distortion, panini projection. Each is a full-screen pass per eye, and they look wrong in a headset anyway. |
| `ReflectionProbesOnce` | `true` | While VR runs, reflection probes the game re-captures every frame (6 extra views each) are captured once when they switch on instead. |
| `Shadows` | `false` | Draw shadows in VR. Off by default: shadows are drawn once per eye and looked unsteady in the headset. When on, Rendering.ShadowDistance still limits how far they reach. |
| `HideBody` | `true` | In VR, hide your own body and gear (helmet, vest, backpack, legs) and keep only the arms, hands, the weapon in your hands, the wrist GPS and the tablet. |
| `HideLeftArm` | `false` | In VR, hide the left upper arm too and keep only the left forearm, wrist GPS and glove/hand. |
| `HideChest` | `true` | In VR, hide the shirt's chest and back but keep its sleeves (your upper arms): the body is shrunk away just for drawing. Turn off if the shoulders look stretched or odd. |
| `FullBody` | `false` | In VR, show your whole lower body and gear (legs, feet, boots, pants, vest, backpack) instead of hiding everything but the arms and hands. The head stays hidden (the camera is inside it). A few skinned meshes more - no real cost. Off = the arms-only view. |
| `FullBodyIK` | `false` | In VR, let the body follow waist / feet trackers for full body IK when the OpenXR runtime provides them. Without tracker support it falls back to the game's own body animation (logged once). Works together with Rendering.FullBody. |
| `SunGlare` | `false` | Keep bloom, lens flares and the sun's halo in the sky in VR. Off by default: looking towards the sun was dazzling in the headset. The sunlight itself stays. |
| `TerrainGrass` | `false` | Experimental, leave off: outdoors in VR, keep the game's grass and small ground details (only the ground surface is replaced by the stand-in). Tried 2026-11-01: the right eye stayed on the loading screen outdoors. |
| `GroundLod` | `true` | Outdoors in VR, draw the far parts of the stand-in ground with less detail (8 m instead of 2 m between points). |
| `SunShadows` | `true` | With Rendering.Shadows off, still let the sun cast shadows. Without them it lights the inside of houses through roofs and walls, and day maps look overexposed indoors. Rendering.ShadowDistance limits their reach. |
| `TreeShadows` | `false` | In VR, let trees and grass cast shadows. Off: they cast none, while buildings and everything else still do (the sun keeps its shadows, so nothing goes dark). |
| `SunShadowsOutdoors` | `true` | With Rendering.SunShadows: keep the sun's shadows in the open too. Off = the sun casts shadows only while you're under a roof (so houses aren't lit through it), and in the open there are no tree shadows. On by default: with it off, Georgia looked too dark in the open (2026-11-03). |
| `AmbientOcclusion` | `true` | In VR, soft shading in corners, under things and where walls meet the floor (HDRP's ambient occlusion, drawn for both eyes). Makes rooms look more solid; costs a little GPU time. |
| `AmbientOcclusionStrength` | `0.8` | How dark that shading is (0 to 4; 1 is HDRP's usual). |
| `GroundShadows` | `false` | Let the stand-in ground cast shadows (it always receives them). Off saves drawing it again for shadows. |
| `GroundTessellation` | `false` | Keep the terrain material's tessellation (extra small bumps made on the graphics card) on the stand-in ground. |
| `GroundUsesTerrainMaterial` | `true` | Draw the stand-in ground (used instead of Unity Terrain in VR) with the terrain's own material, which blends paths and grass smoothly. Turn off if the ground shows pink, black or invisible: it then uses one plain texture per patch instead. |
| `FoliageOcclusionCulling` | `false` | Leave the tree/grass renderer's GPU occlusion culling on in VR. Off by default: it hides objects using the previous frame, which in VR is the other eye, so trees and grass popped in and out. |
| `DepthSubmission` | `UnframeVR.Sdk.DepthSubmissionMode.None` | Whether each eye's depth image is sent to the VR runtime as well. None by default: in some levels the right eye stopped updating. Takes effect the next time VR starts (F4). |
| `SkipExtraCameras` | `true` | While VR runs, stop other cameras (ones that render into textures, e.g. in-game screens) from rendering. In some levels one of them left the right eye frozen and the left eye flickering. |
| `OnlineViewDistance` | `150` | Draw distance (metres) while other human players are in the game, where the processor is the limit. 0 keeps Rendering.ViewDistance. |
| `OnlineLodScale` | `0.6` | While other human players are in the game, multiply the level-of-detail bias by this too (lower = far objects switch to simpler versions sooner). 1 = same as offline. |
| `SunShadowFrames` | `0` | Experimental, leave at 0: the sun's shadows drawn once and shared by both eyes, redrawn every this many frames. Tried at 2 (2026-11-05): the gun, hands and nearby ground flickered and the GPU saved nothing. 0 = the game's way. |
| `IdleSuppressionOff` | `true` | In VR, skip the game's 'under fire' screen effect while nobody is shooting at you (it was drawn every frame anyway, ~1 ms of graphics time). When you're shot at it shows as before. |
| `GpuSpikeWatch` | `true` | If the graphics card suddenly gets much slower and stays slow (e.g. 45 -> 5 fps), log what's in view and briefly switch likely features off to find the cause ('[GpuSpike]' lines). Once per game. |
| `NoHaze` | `false` | In VR, switch off the game's fog / atmosphere haze completely: distant things look sharp and colours clear, but far trees can shimmer and the draw-distance edge shows. Rendering.HazeThinning is the gentler option. |
| `HazeThinning` | `4` | In VR, make the game's haze this many times thinner: near and mid-range look clear and colourful, the far distance stays gently softened (hides shimmering trees and the draw-distance edge). 1 = the game's haze. |
| `BetterVolumetricFogOff` | `true` | In VR, force the game's volumetric fog system (BetterVolumetricFog) to skip its passes. In the current game build its FogInject compute kernels fail to load, which can smear fog over the whole view; with this off the game's fog runs as it does flat. Restored when VR stops. |
| `LookPreview` | `false` | Once per game, 40 s into the first mission in VR, show four looks for 8 s each (twice), labelled in the headset: 1 normal, 2 no haze (fog off), 3 raw colours (post-processing off), 4 both. Then back to normal. |
| `GpuAudit` | `false` | Speed test: once per game, a minute into the first mission in VR, switch each graphics feature off for about two seconds and log what it costs the GPU ('[GpuAudit]' lines). Takes about two minutes; stand still. The controllers buzz briefly at the start and longer at the end. |
| `CheapScopes` | `true` | In VR a scope's picture skips the effects you can't see in a small lens (the same ones the eyes skip, plus ambient occlusion and decals), so aiming costs less. |
| `ScopeGuard` | `true` | In VR, while you aim, keep the sight working: if the game aims through a hidden sight it switches sights, and if the scope you're looking through has its camera off it switches it on (a black scope picture). |
| `SharpScopes` | `true` | In VR, keep magnified scopes and magnifiers drawing at full resolution with their blur overlay off (they were blurry). |
| `AllowDLSS` | `false` | Experimental: let NVIDIA DLSS run in VR (draws at DlssPercent of the resolution and upscales). Off = DLSS and dynamic resolution are switched off in VR, as they were suspected of stale pictures early on. |
| `DlssPercent` | `67` | With AllowDLSS: the resolution DLSS draws at before upscaling, in percent (33 to 100). |
| `FoveatedRendering` | `0.5` | Fixed foveated rendering in VR (NVIDIA cards, through the driver's variable rate shading): full detail in the middle of each lens, coarser towards the edges, to save graphics card time. 0 = off, 0.5 = medium, 1 = strongest (smallest sharp area). Takes effect on the next F8. |
| `NightVisionInVR` | `"Immersive"` | Night vision in VR. Immersive (default, main mode) = wear the goggles as they are: the housing stays at its natural size on your head, the world stays visible around it, and the IR image comes through the tubes; the mod only inventories the device layers. Off = leave the game's own NVG alone. LensFill = the old experiment: hide the goggles and keep only the game's night-vision image. |
| `ScopesAlwaysLive` | `true` | In VR, keep every scope and flip-up magnifier drawing its live picture even when you're not aiming down the sights. On costs performance (each live scope is a full extra render) but optics always render. Off = the game's own behaviour, with ScopeAsideFrames deciding. |
| `NvgStencilPass` | `true` | In VR with night vision on: keep the game's NVG lens stencil pass. Off disables it (diagnostic: does the IR layer - laser, reticles, ECOTI - appear when the aperture mask is gone?). |
| `NvgShaderOverrides` | `""` | Fine tuning of the night-vision tube shader while the goggles are on, as name=value pairs separated by ';'. Example: _GainMultiplier=1.5;_VignetteStrength=0.8;_ChromaticAberration=0.2. Property names are the ones the [NVG] Lens log lists; empty = the game's own values. |
| `NvgEyeRelief` | `0.03` | How far in front of your eyes the night-vision goggles are mounted (metres). Real NODs sit a few centimetres out. |
| `NvgScale` | `1` | Overall size of the mounted goggles (1 = the game's own size). |
| `NvgTilt` | `0` | Extra pitch of the mounted goggles in degrees (positive tips them up). |
| `NvgFlipDown` | `true` | Flip the goggles down from above when you turn them on (a short deployment animation), instead of snapping into place. |
| `EyeCaptureFlip` | `"Auto"` | Orientation of the F3 eye captures: Auto flips them when the graphics API stores textures top-down (D3D), None leaves them raw, Vertical always flips. The captures are saved upside down on some runs otherwise. |
| `Saturation` | `25` | In VR, added to the game's colour saturation (HDRP Color Adjustments scale; the game's own is -15). Higher = more vivid; 0 = the game's own. |
| `Contrast` | `0` | In VR, added to the game's contrast (the game's own is 50). 0 = the game's own (and pain effects untouched). |
| `DarkMagnifierAside` | `true` | In VR, a flip-up magnifier flipped aside doesn't draw its lens, so its magnified picture doesn't catch your eye; it shows again when flipped up. |
| `KeepMagnifierLive` | `true` | In VR, a flip-up magnifier that is up keeps a live picture even when you're not aiming down the sights (the game stops drawing it then, and the lens showed a frozen picture). Also keeps a fixed scope (ACOG...) on the gun in hand live while you're not aimed in. |
| `ScopeAsideFrames` | `0` | While you're not aimed in: 0 = the scope's lens is dark and nothing extra is drawn (fastest; you see through it once you lift it to your eye); 1 or more = its picture is redrawn every this many frames (1 = every frame, costs the most; 3 = a third of that). Aimed in, the game draws it every frame as usual. |

## [Controls]

| Setting | Default | What it does |
|---|---|---|
| `InteractReach` | `1.8` | Shortest reach (metres) for using things (doors, laptops). The game's own is 1.2 m, which in VR fell short of the outdoor laptop on its table. 0 keeps the game's. |
| `InteractPastGun` | `true` | The aim for using things passes through your own held gun, which in VR is often held out across it. |
| `TouchAsGamepad` | `false` | Experimental, off: feed the Oculus Touch controllers to the game as a virtual gamepad. OPERATOR doesn't read gamepads through Unity's Input System (a PS5 pad reaches it via Steam Input as keyboard/mouse), so this does nothing useful and it stopped the menus working. |
| `TouchControls` | `false` | Play with the Oculus Touch controllers: they press the keys you have bound in the game. Left stick walks, right stick turns, buttons as in TouchMap. Off = play with a gamepad (e.g. a PS5 pad through Steam Input); the hand aim, the menu IRLaserLight and the free left hand are then off too. |
| `ForceKeyboardMouse` | `false` | Use keyboard and mouse even when VR controllers are detected: the Touch mappings, the IRLaserLight and the touch hand aim are all off, whatever TouchControls says. F8 toggles it while playing. |
| `ControlProfile` | `ControlProfile.LegacyName` | Which control style the Touch controllers use. Legacy = the upstream 1.3.0 layout and behaviour (the parity reference in systems/Controls-Parity.md), adapted to the current game. Refined = the newer style. TouchMap follows the profile unless you have edited TouchMap yourself. Takes effect at once. |
| `TouchMap` | `ControlProfile.DefaultTouchMap` | Touch button = game action. Buttons: A, B, X, Y, RightTrigger, LeftTrigger, RightGrip, LeftGrip, RightStickClick, LeftStickClick, LeftThumbrest, RightThumbrest, Menu, the virtual D-pad DpadUp, DpadDown, DpadLeft, DpadRight (right stick while TouchDpadButton is held; DpadUp = sight switch: flips a magnifier up, the next push flips it down) and the left one LeftDpadUp/Down/Left/Right (left stick while TouchLeftDpadButton is held). Actions: any of the game's (WalkForward, Sprint, Crouch, Prone, Kick, HealthMenu, Interact, Aim, Shoot, Reload, Firemode, Vault, LeanLeft, LeanRight, FreeLean, SwitchPrimary, SwitchSecondary, SwitchGrenades, ToggleNVGs, OpenATAK, CheckMag, Inspect, ...), Escape, Recenter (the view, like F10), NextWeapon (the next weapon you carry, as NextWeaponKey) or Run (click to start running, click again to walk; also stops when you stop moving forward, as RunKey) or ChamberRound (unjam / chamber a round, Left ShiftT in order, as ManualReloadKey). |
| `TouchDoubleTap` | `"X=LeftShift+T, Y=Hold:Tab, B=Hold:Space, DpadUp=Alpha2, DpadLeft=Alpha1, DpadRight=Alpha3, " +
            "DpadDown=Alpha4, LeftStickClick=Mouse3, RightStickClick=Mouse4, View=P"` | Touch button = keys pressed together when you double-tap it (instead of its normal action on the second tap). Keys use Unity names joined with, e.g. LeftShiftT, LeftControlR, Mouse2. Hold: in front (B=Hold:Space, vault) keeps them down while the button stays held (at least 0.6 s). Separate entries with commas. |
| `TouchHold` | `"B=Space, DpadDown=Hold:R"` | Touch button = keys tapped when you hold it down (instead of holding its own action), e.g. B=Space: tap B crouches, hold B kicks. Keys as in TouchDoubleTap. Separate entries with commas. |
| `TouchDpadButton` | `"LeftThumbrest"` | Hold this Touch button to make the right stick a virtual D-pad (DpadUp/Down/Left/Right in TouchMap); the right stick doesn't turn you while it's held. LeftThumbrest = left thumb resting on its thumbrest; LeftGrip also works. Don't also map it in TouchMap. Empty = no virtual D-pad. When a physical D-pad is detected (Steam Frame, PhysicalDpadMode=Auto), the real D-pad is used directly instead. |
| `TouchLeftDpadButton` | `"RightThumbrest"` | Hold this Touch button to make the left stick a second virtual D-pad (LeftDpadUp/Down/Left/Right in TouchMap); you don't walk while it's held. RightThumbrest = right thumb resting on its thumbrest. Empty = no left virtual D-pad. |
| `TouchLeftDpadFallbackButton` | `"LeftBumper"` | The second D-pad layer button used when TouchLeftDpadButton is not on this controller (Steam Frame has a left D-pad and a left bumper, not a right thumbrest). Empty = no fallback layer. |
| `TouchAltButton` | `"RightBumper"` | Hold this button for the alt layer: the buttons in TouchAltMap do their alt action instead of their normal one while it is held (Steam Frame's right bumper). Empty = no alt layer. |
| `TouchAltMap` | `"A=FlashlightsToggle, Y=LasersToggle, X=Inspect, B=CantWeapon, DpadUp=ScopeZeroUp, " +
            "DpadDown=ScopeZeroDown, DpadLeft=ReticleBrightnessDecrease, DpadRight=ReticleBrightnessIncrease, " +
            "LeftStickClick=ToggleBipod, RightStickClick=DropWeapon, Menu=OpenATAK, View=TogglePhotoUI, " +
            "LeftBumper=HelmetLights"` | Button = game action while TouchAltButton is held (same button names as TouchMap, same action names as the game's). The normal action is suppressed while the alt one is held. Separate entries with commas. |
| `PhysicalDpadMode` | `"Auto"` | Whether DpadUp/Down/Left/Right read the left controller's real D-pad: Auto (use it when the controller offers one), On (always try) or Off (always use the stick-based virtual D-pads). |
| `TouchTurnSpeed` | `900` | How fast the right stick turns you (mouse pixels per second at full tilt). |
| `TouchLookUpDown` | `0` | How much the right stick's up/down moves the view up/down (0 = not at all; in VR you look up and down with your head). |
| `HandAimPitch` | `true` | Aim up and down by pointing the right controller: the game's aim (which the gun follows) is steered to where your hand points. The view still follows your head. Left/right stays on the right stick. |
| `AimPitchLockWithNvg` | `true` | While the night-vision goggles are worn, keep the view (and so the IR picture) locked to your head: the hand-aim up/down correction to the camera is skipped. The gun still aims where you point it. |
| `HandAimYaw` | `true` | Aim left and right by pointing the right controller too. The view then turns only with the right stick (TouchTurnDegrees) and your head, not with the gun; walking follows the gun's direction. |
| `InteractWithHead` | `false` | Old way, off: swap the camera to your head only inside the game's interaction checks. It made the shoot house switch's prompt flash and not take the press; HoldToInteract replaces it. |
| `HoldToInteract` | `true` | Hold the Interact button (A): the gun's aim swings to where you look, Interact is pressed once it's there, and while you keep holding, the right stick drags things like the range target handle. Let go to aim with your hand again. |
| `TouchTurnDegrees` | `90` | With HandAimYaw on: how fast the right stick turns you, in degrees per second at full tilt. |
| `RightStickMode` | `"Smooth"` | How the right stick turns the view: Smooth = continuous (TouchTurnSpeed, or TouchTurnDegrees per second with HandAimYaw); Snap = one fixed step of TouchTurnDegrees per stick push, which is easier on the stomach. The stick must return near the centre before the next step. |
| `HandAimGain` | `4` | How hard the up/down hand aim pulls (mouse pixels per degree of difference each frame). Too high = the aim wobbles, too low = it lags. Negative if the aim moves the wrong way. |
| `HandAimPitchOffset` | `0` | Degrees added to the hand's up/down angle, if the gun ends up aiming a bit higher or lower than you point. |
| `VirtualStock` | `true` | With the Touch controllers: while VirtualStockButton is held, the right controller is a stock locked in place against your head, and moving the left controller left/right/up/down aims the gun (along the line from the stock through the left hand). Let go to aim with the right controller again. |
| `VirtualStockButton` | `"None"` | The Touch button held for the virtual stock (A, B, X, Y, RightGrip, LeftGrip, ...). Don't also map it in TouchMap. |
| `LeftHandMovement` | `1` | How much the character's free left hand moves compared with your real left controller (0.1 to 1; 1 = the same). Lower = calmer, smaller movements around the gun's grip. |
| `LeftHandSmoothing` | `1000` | How quickly the character's free left hand catches up with your controller (per second; 0.5 to 20). Lower = slower and smoother, higher = snappier. |
| `AutoSwitchControls` | `true` | Switch between the Touch controllers and a gamepad by themselves: pressing anything on the PS5 pad makes the Touch controllers step aside; pressing A, B, X, Y or a trigger on a Touch controller hands control back. (Both thumbsticks held in for 2 s, or F8, switch by hand either way.) |
| `AutoAds` | `false` | With the Touch controllers: raise the gun to your face (right controller near your eyes, pointing where you look) and the game aims down the sights, as if the Aim button were held; lower it and it stops. The Aim button still works too. |
| `AutoAdsDistance` | `0.4` | Auto-ADS: how close the right controller has to come to your eyes, in metres. Bigger = aims sooner. |
| `AutoAdsAngle` | `35` | Auto-ADS: how far (degrees) the controller may point away from where you look and still aim. |
| `HandAimNoSway` | `false` | With the Touch controllers: switch off the game's weapon sway (the gun swinging on springs as the view moves, and bobbing as you walk) while you aim with your hand. Off by default: the same script also brings the gun in towards the eye, so turning it off left the gun sitting too far away. |
| `HandAimSmoothing` | `true` | With the Touch controllers: smooth the hand aim, so the small shake of a hand held out doesn't make the gun float about, while a deliberate swing still follows straight away. |
| `HandAimMinCutoff` | `1.2` | How hard the hand aim is smoothed when your hand is nearly still: lower = steadier but a touch slower to settle (0.5 to 3; 1.2 by default). |
| `HandAimBeta` | `0.05` | How quickly the smoothing lets go as your hand moves faster: higher = less lag on quick swings, but a bit more shake comes through (0 to 0.3; 0.05 by default). |
| `Haptics` | `true` | With the Touch controllers: the controllers vibrate when you fire, and give short buzzes as feedback (the virtual stock on or off, a double tap recognised, Interact sent). |
| `HapticsShot` | `0.7` | How strong the kick in the right controller is for each shot (0 = none, 1 = strongest). |
| `HapticsBothHands` | `true` | The left controller feels each shot too (a little lighter than the right). |
| `HeadLean` | `false` | With the Touch controllers: tilt your head to the side past HeadLeanAngle to lean that way (the game's Lean Left / Lean Right); straighten your head to stand up straight again. |
| `MagLabelHeight` | `0.04` | When checking a magazine, how far above the magazine (metres) the round count and turning magazine show. |
| `HeadLeanAngle` | `8` | How far (degrees) you tilt your head sideways to lean. You straighten up below about half of this. |
| `LeanSpeed` | `2.5` | How fast you lean with a weapon in hand, times the game's own speed (1 = the game's; 0.25 to 5). |
| `VirtualStockToggle` | `true` | On: press VirtualStockButton once to turn the virtual stock on, press it again to turn it off. Off: the stock is on only while the button is held. |
| `FrontGripByTrigger` | `true` | With the Touch controllers, on every gun but the pistol: the left hand takes the front of the gun only when you bring it there and press the left trigger once (not by itself when it comes near). Move the hand away and it lets go. Off = it takes the front by itself as it comes near. The pistol always takes it by itself. |
| `FrontGripToggle` | `true` | Once the left hand is on the front of the gun it stays there however you move (the arm can rest), until you press the left trigger again to let go. Off = it lets go when you move the hand away. |
| `FreeLeftHand` | `true` | In VR the character's left hand follows the left controller when you take it off the gun, and grips the gun again when you bring it back to the front of the gun. F3 switches it off/on while playing. |
| `HeadAimPitch` | `false` | With a gamepad (TouchControls off): while aiming down the sights, the gun's up/down aim follows your head, so the reticle is where you look. Off = the right stick aims up/down all the time. |
| `EmergencyReloadKey` | `""` | Pressing this key (a letter or digit) does the game's emergency reload (R twice quickly). Bind a gamepad button to it in Steam Input. Empty = off. |
| `RunKey` | `"O"` | Pressing this key (a letter or digit) starts running (Left Shift held), console style: it stops by itself when you stop moving forward, or on another press. O is unused by the game; the PS5 layout sends it on a left-stick click. Empty = off. |
| `RunSpeed` | `1` | Jogging and sprinting speed times this (1 = the game's own speed; 0.5 to 3). Walking isn't changed. |
| `VoiceMic` | `"Virtual Desktop"` | The game's voice chat uses the microphone whose name contains this (the Quest's microphone through Virtual Desktop by default). Empty leaves the game's own choice. |
| `GrenadeCount` | `true` | While you hold a grenade, show small copies of it above your hand, one per grenade of that kind you have left, with the number. |
| `StickClickLean` | `true` | While aiming down the sights, the left-stick click leans left and the right-stick click leans right (again to straighten up; stopping aiming straightens up too). Not aiming, the right-stick click is Use. Needs the pad layout's left-stick click to send 9 and the right-stick click 7. |
| `LeanHoldTime` | `0.3` | Seconds a stick click must be held while aiming before you lean, so a stick pushed in by accident doesn't lean you (0 = lean on the click at once). Straightening up is still a plain click. |
| `MagModel` | `true` | When checking a magazine, show a turning copy of the magazine itself beside the count (off: the drawing with a line per round). |
| `ExactMagCount` | `true` | When you check a magazine, show the exact number of rounds left (and whether one is chambered) under the game's own message. |
| `NextWeaponKey` | `"L"` | Pressing this key (a letter or digit) switches to the next weapon you carry (primary, second primary, sidearm, special purpose; empty slots skipped). L is unused by the game; the PS5 layout sends it on a Triangle tap. Empty = off. |
| `TabletKey` | `"J"` | While this key (a letter or digit) is held, the tablet is out (the game's OpenATAK, M). J is unused by the game; the PS5 layout sends it on L1D-pad down. Empty = off. |
| `ManualReloadKey` | `"V"` | Pressing this key (a letter or digit) does the game's manual reload / chamber a round (Left ShiftT, pressed in order). Bind a gamepad button to it in Steam Input. Empty = off. |
| `GunShiftRight` | `0` | In VR, move the gun (with your hands on it) this far to the right of where the game holds it, in metres (negative = left). CtrlLeft/Right changes it by 1 cm while playing. |
| `GunShiftUp` | `0` | In VR, move the gun this far up (negative = down), in metres. CtrlUp/Down changes it by 1 cm while playing. |
| `AimEye` | `"Centre"` | When aiming down the sights in VR, line them up with this eye (Right, Left, or Centre = between the eyes, as the game does). Use your dominant eye. |
| `GunShiftForward` | `0` | In VR, move the gun this far forward, away from your face (negative = back towards you), in metres. CtrlShiftUp/Down changes it by 1 cm while playing. Fades out while aiming down the sights. |
| `AdsGunForward` | `0.08` | While aiming down the sights in VR, push the gun this far forward along the line of the sights, in metres (the sights stay lined up). In VR the game's sight came right up to the eye: looking through the scope, you were inside its tube. |
| `SteadyGun` | `false` | In VR, keep the gun steady in your view: the game's bob, sway and quick jumps are taken out, and slow changes (crouching, a weapon change) come through over about a second. Not while aiming down the sights. |
| `GunFollowsHand` | `false` | Experimental, off: in VR move the gun to where your right hand really is. The game's hand rig hangs off the camera, so only the gun moved and the hands and aim went wrong. F2 switches it on/off while playing. |
| `ManualReload` | `true` | Touch controllers: reload by hand. X drops the magazine; your spares hang at your left hip: reach there and squeeze the left grip to take one, bring it under the gun and push it up to load. Squeeze the left grip with the hand at the gun's magazine to pull it out, hold it up to see what's left, push it back up to put it in. A dropped magazine can be picked up again (left grip, reaching down to it). Off = X reloads as the game does. |
| `WaistMagDrop` | `0.55` | How far below your eyes the belt magazines hang (metres). Bigger = lower. |
| `WaistMagSide` | `0.02` | How far to the left of your middle the belt magazines start (metres). Negative = to the right. |
| `WaistMagForward` | `0.30` | How far in front of your eyes the belt magazines hang (metres). Bigger = further forward. |
| `ManualReloadSpeed` | `30` | After a magazine clicks in by hand, the game's own reload (which does the ammo) plays this many times faster, so it's over in a blink (1 = normal, up to 30). |
| `AutoHoldBreath` | `true` | In VR, hold your breath automatically while you're aimed down the sights (the game's Hold Breath key, Left Alt), and let go when you stop aiming. Works with the Touch controllers and the PS5 pad. |
| `AutoHoldBreathSeconds` | `0` | With AutoHoldBreath: let go after this many seconds of one aim (0 = as long as you aim; the game still decides how long a breath can last). |
| `FlipWithSightSwitch` | `true` | The switch-sights key (Caps Lock, D-pad up on the PS5 layout) also flips a flip-up magnifier, which has its own key in the game. |
| `PadRangeSwitch` | `true` | With a gamepad, at the shoot house switch: hold Interact (F, R3 on the PS5 layout) with the aim level to send the target away, or aimed at the floor to bring it back. |

## [Hud]

| Setting | Default | What it does |
|---|---|---|
| `TextMode` | `"Gameplay"` | What the in-game HUD text shows: Gameplay = immersive info only (HudGameplayFields), Diagnostic = the fields in HudDiagnosticFields for relaying data, Off = empty. |
| `GameplayFields` | `"gun,firemode,grenades"` | Fields for TextMode = Gameplay, comma separated: gun, firemode, grenades, target, grip, fps, eye. |
| `DiagnosticFields` | `"target,grip,fps,eye"` | Fields for TextMode = Diagnostic, comma separated: gun, firemode, grenades, target, grip, fps, eye. |

## [Menus]

| Setting | Default | What it does |
|---|---|---|
| `StatusHud` | `true` | While playing, show a small display at the lower left of the view: weapon and fire mode, health, and warnings for bleeding and broken limbs. |
| `Compass` | `true` | While playing, show a compass strip along the top of the view. |
| `HudDistance` | `0.8` | How far from the eye (metres) the status display and compass sit; they keep their place in view. |
| `HudSize` | `0.8` | How big the status display and compass look (1 = the first version's size). |
| `WeaponPicture` | `true` | In the status display, show a small copy of the weapon in your hand, side on, to the left of its name. |
| `WeaponPictureBrightness` | `1.3` | How much brighter the weapon picture's colours are than the real gun's (1 = the same, 1.3 = 30% brighter; 0.5 to 3). Gun finishes are dark, so the small copy was hard to make out. |
| `TalkIndicator` | `true` | Show a red 'TALKING' in the status display while push-to-talk is held. |
| `Distance` | `1.5` | How far in front of you (metres) the floating menus appear. |
| `Width` | `1.8` | How wide (metres) the floating menus are. |
| `TabScreenScale` | `1.4` | The in-game Tab menu (health page and map) is this many times wider than other menus while it's open (1 = same size; 0.5 to 3). |
| `OnTop` | `true` | Draw the floating menus, HUD, prompts, pointer and IRLaserLight on top of everything in VR, like in flat mode, so your own arms and gun can't hide them. |
| `CustomisationScreen` | `true` | On the character customisation page in VR, show the game's flat view of your character behind the panels, so the floating page looks like the flat screen. |
| `Character3D` | `true` | On the customisation page in VR, show your character on the left as a 3D model (a copy in his current clothes and pose, turned as the game shows him) instead of a flat picture. The right side stays flat. |
| `Character3DCloser` | `-0.1` | How far (metres) the 3D character is brought towards you from the page. Bigger = closer (and so bigger); below 0 = further back behind the page's front. |
| `GazeDot` | `true` | In VR, show a small dot where the game aims (the right stick with a gamepad, your right hand with the Touch controllers) near things you can use: white normally, green when there's something to use there (press Interact). |
| `BenchSpinSpeed` | `150` | With the Touch controllers, on the weapon bench the right stick's left/right turns the weapon round, this many degrees per second at full tilt (negative turns it the other way). |
| `BenchDragGain` | `3` | With the Touch controllers, on the weapon bench: hold the click with the IRLaserLight on the weapon (not the page) and swing the controller left/right to turn the weapon, this many degrees per degree of swing (negative turns it the other way). |
| `IRLaserLightDragSpeed` | `2.5` | With the Touch controllers, how fast things you drag with the IRLaserLight move (e.g. medication on the health screen), compared with the IRLaserLight itself. 1 = the mouse movement the IRLaserLight makes; higher = faster. |
| `MenuClickButton` | `"RightTrigger"` | With the Touch controllers, the button that clicks in menus, on laptops and on the weapon bench (where the IRLaserLight points). RightTrigger, A, ... |
| `BenchWeaponForward` | `0.3` | In VR, while the weapon bench page is open, the weapon is moved this many metres out from the wall towards you so it can be turned without going through the wall (0 = where the game puts it; up to 0.6). |
| `BenchAutoOpen` | `true` | In VR the armoury's weapon bench opens by itself when you walk up to it and face it (no Interact press). After you leave it, step away and come back to open it again. |
| `BenchAutoOpenDistance` | `1.5` | How close (metres) you need to be to the weapon bench for it to open by itself. |
| `BenchAutoOpenName` | `""` | Which weapon table opens by itself (the end of its name as the log lists it, e.g. 'AttachmentBenchTable (8)'). Empty = the table nearest BenchAutoOpenAt; the others open with Interact. |
| `BenchAutoOpenAt` | `"-17.5, -15.0"` | With BenchAutoOpenName empty: the weapon table nearest this spot in the room (x, z in metres) opens by itself. The default is the main bench in the Operation Room. Empty = the table nearest the mission laptop. |
| `BenchTheme` | `true` | In VR, restyle the weapon bench page in the mission screen's look (dark cards, gold highlight, gold corner brackets). Only colours and letter spacing change; every button works as before. |
| `BenchPageSize` | `1.6` | How big the weapon bench page is in VR, compared with other menus (1 = the same). Bigger makes its writing easier to read; 0.5 to 2.5. |
| `BenchRigCamera` | `true` | Point the weapon modding UI's own projection camera at the VR panel camera while you use it (the game's V10 placement rig has a SetCamera API for this). Then its attach bubbles, held mod and hover tests all line up with the panel you see, instead of being computed for the flat screen. |
| `BenchRotateButton` | `"RightGrip"` | At the weapon bench in VR, the weapon only turns on the pointer while this button is held (flat behaviour: it turns only while dragging). RightGrip, LeftGrip, LeftMouse, None (only the right stick turns it). |
| `BenchProjection` | `"Eye"` | Where the mod screen's cursor and hit tests are projected from in VR. Eye = the panel camera is locked onto the game camera, so the attach bubbles sit on the weapon and the cursor is 1:1 (the panel covers the centre of the view). Panel = the whole canvas mapped onto the panel (readable, but the bubbles are only a flat guide). |
| `BenchPanelAnchor` | `"Head"` | Where the mod placement screen sits in VR: Head = in front of your view, following your head (moving around doesn't shift the cursor alignment); Bench = pinned over the weapon bench table. |
| `InfilAsPanel` | `true` | Show the infil map (the point-picking screen at mission start) as its own floating panel, like the laptop screen, instead of as a page of the mission screen. Off = a page of the mission screen. |
| `WeaponBenchOnTop` | `true` | At the armoury bench in VR, draw the weapon modding list on top of everything, so the table can't hide the bottom of it. |
| `PlainBackdrops` | `true` | In VR, swap the blurred picture-of-the-scene backing of menus (the health and map screen) for a plain dark one. The blurred picture is a flat copy of the view, which looks wrong and can feel sickening in 3D. |
| `HealthArrowSize` | `0.5` | Size of the yellow arrow (mouse pointer) on the health screen, compared with other menus. Smaller so it doesn't cover the writing on an injured body part. |
| `BenchGunSize` | `0.75` | At the armoury bench in VR, show the weapon at this size (1 = life size), shrunk about its middle, so it doesn't cover the modding page behind it. |
| `BenchStepBack` | `0` | At the armoury bench in VR, your view steps back this many metres while the modding page is open, so the weapon isn't right in your face. The page stays on the wall. 0 = off (0.3 made the list too small to read, 2026-11-03). |
| `MissionScreen` | `true` | In VR, a big mission screen stands over each mission laptop as you walk up (operation, mission, plan, deploy). Standing only: Interact at the laptop hands the pad to the screen instead of sitting you down (stick, Cross, Circle; Circle on the first page hands it back). Off = sit at the laptop as the game does. |
| `MissionScreenNativeLaptop` | `true` | With MissionScreen on: Interact at the laptop itself still opens the game's own laptop session (its DreamOS screen, floated in front of you by Menus.LaptopPanel), so the native laptop UI keeps working; the standing screen stays for the overview and takes the pad at the big window screen. Off = standing only: the laptop never sits you down. |
| `MissionScreenMap` | `true` | Show the mission's overhead recon map behind everything on the VR mission screen's Plan and Deploy pages (darkened, under a tactical grid). Off = the grid only. |
| `MissionScreenOnWindow` | `true` | Put the mission screen over the big white window on the wall near the laptop, filling it, when one is found. Off (or none found) = it stands in the air just beyond the laptop. |
| `MissionScreenMaxWidth` | `0` | On the window: the mission screen covers the whole white blind; a number here (metres) caps its width. 0 = no cap. |
| `LaptopPanel` | `true` | While you sit at a mission laptop in VR, its screen floats in front of you, bigger, instead of staying on the laptop. |
| `LaptopPanelDistance` | `0.4` | How far in front of you (metres) the laptop screen floats. Keep it closer than the laptop, or the laptop hides it. |
| `LaptopPanelDegrees` | `75` | How much of your view (degrees across) the floating laptop screen takes up. |

## [Head]

| Setting | Default | What it does |
|---|---|---|
| `PositionalTracking` | `true` | Move the view when you lean or move your head, not just when you turn it. |
| `FixUpsideDown` | `true` | If the VR runtime reports the headset upside down when VR starts or you recenter (F10), turn tracking the right way up. Some runs SteamVR/Virtual Desktop did this (head below the floor, world upside down). |
| `RecenterKey` | `"U"` | Pressing this key (a letter or digit) recentres the view like F10: where your head is now becomes the standing spot, facing forward. U is unused by the game; the PS5 layout sends it on L1Create. Empty = F10 only. |
| `SteadyEyeHeight` | `true` | Keep your eye height steady while the game's aim (right stick / mouse) looks up or down: the game bends the character to look down, which dropped the VR view to about 3/4 height. Crouching and going prone still lower it. |
| `LockEyeWhenAiming` | `false` | While aiming down the sights, keep your eye exactly where the game lines the sights up (your head's sideways/forward/up movement is faded out until you lower the gun; turning your head still works). |
| `MaxAimUpDown` | `0` | In VR, the right stick can aim at most this many degrees up or down (the game's own limit is wider). Further down, the character bends so far forward that the view ends up inside your own body. 0 = the game's. |
| `HideTorsoPitch` | `30` | In VR, with the right stick aiming more than this many degrees up or down (not down the sights), hide your character's shirt/torso: the game bends the body over while the view stays at standing height, so you saw it twisted. The arms, hands and gun stay. 0 = never hide it. |
| `UseGamePitch` | `false` | If true, moving the mouse up/down also tilts the view. Off by default because it tilts the whole world in VR. |
| `RecenterOnLoad` | `true` | Recenter the view by itself a few seconds after each level loads. |

## [General]

| Setting | Default | What it does |
|---|---|---|
| `Diagnostics` | `false` | Extra test tools used while building the mod (menu/laptop/interaction logging, the unused virtual gamepad). Off for speed. Takes effect at the next game start. |

## [Diagnostics]

| Setting | Default | What it does |
|---|---|---|
| `HarnessDebug` | `false` | Harness debug mode for live run capture: emits periodic [Harness] heartbeat lines (VR/profile/dpad/foregrip/fps) and enables the VR input probe. Low overhead (one line every 5s) and designed for .\\run-harness.ps1 -SkipBuild -SkipLaunch. |

