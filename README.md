# OPERATOR VR MOD v1.6.0

> Fan-made mod. Not made by or connected with the developers of OPERATOR. Single-player and private co-op only.

<div align="center">

## Download OPERATOR VR MOD

[![Download OPERATOR VR MOD v1.6.0](https://img.shields.io/badge/%E2%AC%87%20Download-OPERATOR%20VR%20MOD%20v1.6.0-blue?style=for-the-badge)](https://github.com/root-weave/OPERATOR-VR-MOD/releases/download/v1.6.0/OPERATOR-VR-MOD-v1.6.0.zip)

Unzip it into your OPERATOR folder (or run `install.bat`) and launch the game.

[Gameplay footage](https://www.twitch.tv/videos/2964688588)

</div>

## Starter controls (Touch controllers)

The short version - the full map is in **Controls** below.

| What you want | Do this |
|---|---|
| Move / turn | left stick / right stick |
| Aim / shoot | left trigger / right trigger |
| Pick a weapon | D-pad Up = primary, Down = second primary, Left = sidearm, Right = special |
| Sight switch / chamber / next weapon / grenades | LeftBumper + D-pad Up / Down / Left / Right |
| Reload / chamber / check magazine | X tap / X double-tap / X hold |
| Toggle foregrip | left grip (hand near the front of the gun) |
| Recenter the view | right grip + Y |
| Zoom a scope (Elcan etc.) | RightBumper + right stick up/down |

Hold semantics: tap = press, hold = keep pressed, double-tap = two quick presses.

## What this is

OPERATOR VR MOD is an OpenXR-based VR mod for OPERATOR, built for Unity IL2CPP HDRP games. This project keeps its own name, history, version line and BepInEx plugin identity. It is a fork of the original OPERATOR VR MOD (v1.3.0) by @imhotg-dev.

Play OPERATOR (Steam) in PC VR. The mod injects VR through the OpenXR runtime (SteamVR by default) and adapts the game's controls to VR controllers.

## Requirements

- OPERATOR on Steam (the current game version).
- A PC VR headset with an OpenXR runtime.
- Touch controllers or a gamepad (optional - the PS5 layout is included).
- A reasonably strong PC.

That's it. BepInEx, the runtime and the native libraries are all included in the release zip - unzip it into your OPERATOR folder and play.

<sub>For tinkerers setting up BepInEx by hand: use be.794 or newer (x64). On the Unity 6.7 patch, use a LibCpp2IL that reads IL2CPP metadata v112 (built from Cpp2IL PR #636) - the zip already ships a working one.</sub>


## Install

1. Extract the zip anywhere, or use `install.bat`.
2. Put the contents into your OPERATOR folder (Steam -> OPERATOR -> Manage -> Browse local files), overwriting when asked.
3. Launch OPERATOR normally. VR starts automatically about 30 seconds after launch.
4. Controls: `F4` start/stop VR, `F9` stop VR, `F8` force keyboard/mouse even with Touch controllers, `F3` screenshot, recenter with `U` (keyboard) or **right grip + Y** (Touch controllers).

## Patchnotes (v1.6.0)

Status legend: **Restored** = it worked before and works again; **Working** = confirmed in a live run; **Fixed** = it was broken and is fixed; **Added** = new capability.

| # | Item | Status | Detail |
|---|---|---|---|
| 1 | VR injection via SteamVR/OpenXR | Fixed | The OpenXR instance is created after requesting the Steam Frame interaction profile; controllers report e.g. `Steam Frame Controller OpenXR` and the physical D-pad works. |
| 2 | Bare D-pad slot holds | Working | Up = primary (slot 2), Down = second primary (slot 3), Left = sidearm (slot 1), Right = special (slot 4). |
| 3 | Left-bumper + D-pad layer | Working | Up = sight switch, Down = chamber, Left = next weapon, Right = grenades. |
| 4 | X gestures | Restored | tap = reload, double-tap = chamber, hold = mag check. |
| 5 | Foregrip toggle | Fixed | Left grip (edge) toggles the foregrip; it no longer consumes stick/trigger paths. |
| 6 | Recenter | Restored | Single chord: right grip held + Y press. |
| 7 | Variable zoom (Elcan, RazorHD, ...) | Added | Hold RightBumper + push right stick up/down: sends the game's zoom key (LeftAlt) and mouse-wheel notches; stick turning is suppressed in that layer. |
| 8 | Always-live optics | Fixed | Scopes and magnifiers are always live (ScopesAlwaysLive=true, DarkMagnifierAside=false, KeepMagnifierLive=true); the lens stays on whether flipped up/down or while not aiming. |
| 9 | Scope camera black clear | Fixed | Scope cameras are cleared to black each frame (no stale pixel-sort at the housing edge). |
| 10 | Scope camera re-enable | Fixed | A scope camera is re-enabled if the game turns it off while an optic is equipped. |
| 11 | Dead code removed | Removed | `MagnifierLive.NearClip` had no caller; the artificial 30 cm near plane is gone (real-life rule: things in the way are in the way). |
| 12 | No double-binding cleanups | Restored | One action = one input; one input = one action. Removed duplicates: X double-tap chamber re-added as single owner, D-pad slot holds, View double-tap ATAK. |
| 13 | Build and deploy | Restored | `build.ps1` 0 warnings / 0 errors; every required DLL deployed. |
| 14 | Log parser | Working | `parse_log.ps1` extracts DATA/TRACE lines from BepInEx/Unity logs. |
| 15 | Stereo model tools | Working | `stereo_model.py` builds the stereo pair + depth model, with eye-image alignment mode. |
| 16 | Harness iteration tooling | Working | `harness.ps1`, `run-harness.ps1`, `iterate.ps1`, `dummy-vr-run.ps1`. |

## What it does

### VR

- VR injects via SteamVR/OpenXR. Controllers report e.g. `Steam Frame Controller OpenXR`; the Steam Frame D-pad works (the Frame interaction profile is requested before the OpenXR instance is created).
- Rendering adapts the game for VR: effects that look wrong or cost too much in VR are switched off (motion blur, depth of view, screen-space effects), while the essentials are kept.
- Optic rendering follows real-life physics: scopes and magnifiers are always live (a lens does not stop being a lens, whether flipped up or down, and whether or not you aim through it). The scope cameras are cleared to black each frame (no stale pixels at the housing edge), and a scope camera is re-enabled if the game turns it off while an optic is equipped.
- Variable zoom (Elcan, Vortex RazorHD and similar wheel-zoom optics) is driven by the game's own zoom path: hold **RightBumper** and push the **right stick up/down**. The mod presses the game's zoom key (LeftAlt) and emits mouse-wheel notches at a fixed cadence; the stick does not turn while this layer is active.
- No artificial near plane on scope cameras: if the gun or housing is in the way, it is in the way.

### Controls

How to use the Touch controllers: set `TouchControls = true` under [Controls] in the BepInEx config `BepInEx/config/com.operatorvr.mod.cfg`. The control style is `ControlProfile` (Legacy or Refined).

With a gamepad (PS5 DualSense), use the included Steam Input layout (steam-input/OPERATOR-PS5-layout.vdf); the base bindings below apply to it as well.

Base bindings (from the config `com.operatorvr.mod.cfg`, TouchMap/TouchHold/TouchDoubleTap):

| Input | Action |
|---|---|
| LT | Aim (ADS) |
| RT | Shoot |
| A | Run (tap) / torch (hold) |
| B | Crouch (tap) / kick (hold) / vault (double-tap) |
| X | Reload (tap) / chamber (double-tap) / mag check (hold) |
| Y | Firemode (tap) / health & map (hold) |
| LeftStick click | Prone (when not aiming) |
| RightStick click | Interact |
| Menu | Escape |
| View | Toggle NVGs |
| D-pad Up / Down / Left / Right | slot holds: primary (slot 2), second primary (slot 3), sidearm (slot 1), special (slot 4) |
| LeftBumper + D-pad Up / Down / Left / Right | sight switch / chamber / next weapon / grenades |
| LeftGrip (edge) | foregrip toggle |
| RightGrip + Y | recenter (single chord) |
| RightBumper + right stick up/down | variable zoom in/out |

Hold semantics: tap = press; hold = while held; double-tap = two quick presses; edge = only while the hand is near the grip.

Layers:

| Layer | Up | Down | Left | Right |
|---|---|---|---|---|
| Bare D-pad | primary (slot 2) | second primary (slot 3) | sidearm (slot 1) | special (slot 4) |
| LeftBumper + D-pad | sight switch | chamber | next weapon | grenades |

Special gestures:

- **Foregrip:** left grip, edge (only when the hand is near the grip or already gripping; not while grabbing a magazine).
- **Recenter:** right grip held + Y press (exactly one chord).
- **X:** tap = reload, double-tap = chamber, hold = mag check.

Full map, tap/double/hold semantics and all layers: `systems/Frame-Controls-Map.md`, `systems/Input-Contracts.md`. Runtime config: `BepInEx/config/com.operatorvr.mod.cfg`.

### Tools

- `harness.ps1`, `run-harness.ps1`, `iterate.ps1`, `dummy-vr-run.ps1` - iteration with real VR runs.
- `parse_log.ps1` - log parser (DATA/TRACE extraction).
- `stereo_model.py` - stereo model / eye alignment tools.
- Scope dumps (harness-only) - scope camera PNGs.

## Known limitations

- NVG in VR: still being polished (lens image, alignment); the LensFill mode is an approximation.
- The collimator reticle is not reliably visible inside the magnifier image (a red blob was observed in some scope dumps only).
- Weapon modding on the bench is still jank (technically can work).
- Rendering is multi-pass (each eye drawn separately), so VR needs a strong PC.

## Build from source

`.\build.ps1` (finds OPERATOR through Steam automatically); `.\redist.ps1` packs `dist/OPERATOR-VR-MOD-v<version>.zip`. Needs .NET 6 SDK and BepInEx set up once so that `BepInEx/interop` is generated.

## Docs

- `SETTINGS.md`, `CHANGELOG.md`, `PRINCIPLES.md`, `systems/` (system dossiers).

## AI disclosure

This project has a nuanced AI usage history. I manually rebased the code implementing every change by hand until I got the game injecting VR (Post V10 Unity 6.6 and Unity 6.7 engine updates) via Brave Search AI (stateless search assistant - each query independent)  then, after that labor, I started to use OpenCode with (Free) large context models. I aim to refine this environment to create a better development cycle that supports this mod and other projects I am starting more work on. I try my best to guide the AI towards my UX-vision and to not let it decide things without proper evidence and facts.

## Credits

- OPERATOR VR MOD: the original mod (v1.3.0) by @imhotg-dev.
- MoonSweepers BepInEx Patcher: boverson777 on Nexus Mods.
- The BepInEx team.

## License

MIT for this mod's own code. BepInEx is LGPL-2.1.

