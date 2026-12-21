# System: Controls parity

Method: `il2cpp-reverse-engineering` skill. Evidence: upstream release notes, git history, runtime logs, code.

## Purpose

Keep the Touch control scheme honest against the upstream spec. The mod has two control
profiles (`Controls.ControlProfile`):

- **Legacy** - the upstream 1.3.0 layout and behaviour, adapted where the game or engine
  changed. This is the parity reference.
- **Refined** - the newer style, developed after Legacy is signed off.

A profile changes mapping defaults and semantics only. The input path and the surgical fixes
are shared by both (see [Surgical changes](#surgical-changes-shared-by-both-profiles)).

## Source material

Captured 2026-12-21. Upstream is read-only reference; our tree is the fork.

| Source | Location |
|---|---|
| Upstream release notes | https://github.com/imhotg-dev/OPERATOR-VR-MOD/releases (`v1.0.0` .. `v1.3.0`) |
| Upstream repository | https://github.com/imhotg-dev/OPERATOR-VR-MOD |
| Local release commits | `84a6e57` 1.0.0, `413e7fe` 1.1.0, `1739c70` 1.2.0, `200f6d5` 1.2.1, `0415bb5` 1.2.2, `7322cdf` 1.2.3, `6ba3d08` 1.3.0 |
| Current control spec | `README.md` (Motion controllers), `SETTINGS.md` `[Controls]`, `systems/Controls.md` |
| Current code | `src/TouchKeys.cs`, `VRControllers.cs`, `PadMacros.cs`, `TouchGamepad.cs`, `ControlSwitch.cs`, `LeftHand.cs`, `ManualReload.cs`, `Haptics.cs`, `ControlProfile.cs` |

The latest upstream release is **1.3.0**. Versions 1.4.0, 1.5.0 and 1.6.0 are our fork's own
and have no upstream notes to compare against.

## How to read the matrix

- **Parity** - current behaviour matches the original intent.
- **Profile** - the two profiles differ; the Legacy column is the parity answer.
- **Surgical** - a deliberate fix kept in both profiles (see the list below).
- **Adapted** - the intent is kept, the game or engine API underneath changed.
- **Verify** - believed right, needs a real-play pass before it can be marked Parity.

## Matrix

| Control feature | Original note | Legacy profile | Refined today | Class |
|---|---|---|---|---|
| Touch controls master switch | 1.1.0: full Touch motion controls, `TouchControls = true` | same | same | Parity |
| Hand aim | 1.1.0: gun points where the right controller points | same, plus optional yaw | same | Parity |
| Virtual stock | 1.1.0: right grip press to toggle; 1.3.0: moved off the right grip by default (`VirtualStockButton`) | `VirtualStockButton = None`, toggle on | same | Parity |
| Lean | 1.1.0: head tilt (`HeadLeanAngle`), faster weapon lean (`LeanSpeed`) | same | same | Parity |
| Haptics | 1.1.0: shot kick, buzzes for stock, double-tap, Interact | same vocabulary | same vocabulary | Parity |
| Tap / double-tap / hold | 1.1.0: B crouch/vault/kick, X reload/check/unjam, Y firemode/health | same defaults | same defaults | Parity |
| Two stick D-pads | 1.1.0: thumb on one thumbrest turns the other stick into a D-pad | on Touch: same; on a physical left D-pad: that D-pad drives `Dpad*` directly | same as Legacy's Touch scheme | Profile / Verify |
| D-pad actions | 1.1.0/1.3.0: sights, lasers, grenades, recenter, NVG, next weapon, tablet | upstream map (below) | newer map (below) | Profile |
| Menus / laptops | 1.1.0: right trigger clicks, right stick scrolls, dragging works | same | same | Parity |
| Weapon bench | 1.1.0: point, hold trigger, swing to turn | trigger held | `Menus.BenchRotateButton = RightGrip` | Profile |
| Prone / Interact | 1.1.0: prone on left-stick click, Interact on right-stick click | same | same | Parity |
| Aim dot at wall/bench | 1.1.0 fix | needs a real-play check | needs a real-play check | Verify |
| Auto switch controllers | 1.2.0: anything on the pad steps Touch aside; A/B/X/Y/trigger on Touch takes back | same | same | Parity |
| Auto hold breath | 1.2.2: hold breath automatically when aiming | same | same | Parity |
| Hand reloading | 1.3.0: X drops, left hip + left grip, push in; check; floor pickup | same | same | Parity |
| Front grip grab | 1.3.0: left hand to the front + left trigger once | same | same | Parity |
| Front grip release | 1.3.0: move the hand away and it lets go | distance releases | stays until the trigger (`FrontGripToggle = true`) | Profile |
| Run / torch | 1.3.0: tap A while pushing forward to run; hold A for the torch | same | same | Parity |
| Scope zoom | 1.3.0: hold Y zooms; tap Y is fire mode | same | same | Parity |
| Recenter | 1.3.0: hold right grip 1 s, or right stick in + left stick click | both, plus `DpadDown` | grip/stick combo only | Profile |
| Weapon switch by reach | 1.3.0: shoulder/hip + right grip | same | same | Parity |
| PS5 pad layout | 1.0-1.2: `steam-input/OPERATOR-PS5-layout.vdf` | unchanged | unchanged | Parity |

## TouchMap: upstream vs profiles

Upstream 1.3.0 (the original string, with the old action name):

```
RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone,
RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=LasersToggle,
DpadRight=SwitchGrenades, DpadDown=Recenter, LeftDpadUp=ToggleNVGs, LeftDpadLeft=NextWeapon,
LeftDpadDown=OpenATAK, LeftDpadRight=SwitchGrenades, Menu=Escape
```

Legacy profile (the same intent, adapted):

```
RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone,
RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=IRLaserLightsToggle,
DpadRight=SwitchGrenades, DpadDown=Recenter, LeftDpadUp=ToggleNVGs, LeftDpadLeft=NextWeapon,
LeftDpadDown=OpenATAK, LeftDpadRight=SwitchGrenades, Menu=Escape
```

Refined profile:

```
RightTrigger=Shoot, LeftTrigger=Aim, A=Run, B=Crouch, X=Reload, Y=Firemode, LeftStickClick=Prone,
RightStickClick=Interact, DpadUp=SwitchBetweenSights, DpadLeft=IRLaserLightsToggle,
DpadRight=SwitchGrenades, DpadDown=ToggleNVGs, LeftDpadLeft=NextWeapon,
LeftDpadDown=OpenATAK, LeftDpadRight=HealthMenu, Menu=Escape
```

Precedence: an edited `TouchMap` always wins. A value still equal to one of the built-in
defaults (upstream 1.3.0, Legacy, Refined) follows the active profile. The startup log says
which one was used.

## Adaptations for game / engine changes

These keep the upstream intent but cannot use the upstream code verbatim:

| Upstream | Now | Why |
|---|---|---|
| `Laser` / `LasersToggle` | `IRLaserLight` / `IRLaserLightsToggle` | the game renamed the type and action |
| `WeaponV3` | `Weapon` | the game's weapon type changed |
| OpenVR/SteamVR loading | native OpenXR loader | 1.4.0 platform change |
| Left menu button reaching the game | `Menu=Escape`, Y double-tap = Tab | the button is not delivered under SteamVR / Virtual Desktop |
| Recenter key F10 | `Head.RecenterKey = U` | the keyboard binding moved; the TouchMap `Recenter` action still sends F10 internally, which `HeadTracking` always reads |

## Surgical changes shared by both profiles

Kept in Legacy and Refined; not part of the profile decision:

- Grip hysteresis (press 0.6, release 0.35) and 50 ms edge debounce.
- `Controls.ForceKeyboardMouse` (F8) for hybrid setups.
- `Controls.AimPitchLockWithNvg` while goggles are worn.
- Hand-aim smoothing and the yaw runaway guard.
- Recenter by right-grip hold or right stick + left stick click.
- The IRLaserLight menu pointer and trigger click.

## Real-play checklist

Fill this in while testing Legacy. "Expected" is the upstream intent.

| Control | Expected | Result | Notes |
|---|---|---|---|
| DpadUp | switch sight / flip magnifier | | |
| DpadDown | recenter | | |
| DpadLeft | IR laser light toggle | | |
| DpadRight | switch grenades | | |
| LeftDpadUp | night vision toggle | | |
| LeftDpadDown | tablet | | |
| LeftDpadLeft | next weapon | | |
| LeftDpadRight | switch grenades | | |
| Front grip | trigger grabs; moving away lets go | | |
| Recenter | right grip hold; right stick + left click; DpadDown | | |
| Virtual stock | engage / disengage | | |
| B / X / Y | tap, double-tap, hold each | | |
| Hand reload | drop, hip grab, insert, check, floor pickup | | |
| Menus / laptop | click, scroll, drag | | |
| Bench | trigger held + swing turns the weapon | | |
| Touch <-> pad | auto switch both ways | | |
| Haptics | shot, seat, double-tap, Interact | | |
| Aim dot | shows at the weapon wall and bench | | |

## Controller hardware: Steam Frame (2026-12-21)

The user's hardware is not Oculus Touch. The authoritative layout is Valve's Steamworks page
(https://partner.steamgames.com/doc/steamhardware/steamframe/input): profile
`/interaction_profiles/valve/frame_controller_valve`, extension
`XR_VALVE_frame_controller_interaction`.

- **Left:** `dpad_up/down/left/right` (click + touch), `view`, `system`, `bumper`, `squeeze`,
  `trigger`, `thumbstick` (click + touch), poses, haptic.
- **Right:** `a/b/x/y` (click + touch), `menu`, `system`, `bumper`, `squeeze`, `trigger`,
  `thumbstick` (click + touch), poses, haptic.
- There is no separate `thumbrest/touch` path. The only resting-thumb signal offered is
  `thumbstick/touch`, which is what the mod binds to `ThumbrestTouch` for this profile. Whether
  that is a true rest sensor or "thumb on stick" is the thing the probe must settle.
- Valve's Touch-to-Frame fallback maps Touch B/Y to all three top Frame buttons
  (`dpad_left`, `dpad_up`, `dpad_right` / `x`, `y`, `b`). That is why the D-pad presses were
  doing firemode/reload-style actions before the Frame profile was bound.

Adaptation:

- `OpenXRInputSetup` now offers both interaction profiles: Oculus Touch and Valve Frame. The
  runtime activates the one its hardware supports.
- Frame bindings include the left D-pad (`DpadUp/Down/Left/Right`), right-hand `XButton` /
  `YButton`, right-hand `MenuButton`, left `ViewButton`, and left/right `Bumper`.
- `TouchKeys` reads the real D-pad as the primary layer; `LeftDpad*` use the same D-pad while
  their layer button (or the left bumper) is held. X/Y/Menu fall back to the right hand when the
  Touch-side source is absent.
- The `/input/bumper/click` vs `/input/shoulder/click` naming conflict (both Valve docs) is
  handled by retrying the Frame binding suggestion with the shoulder paths.
- `VRInputProbe` (General.Diagnostics) logs every known usage on both controllers, every
  non-default value change, and the Input System gamepad state.

Open: whether `thumbstick/touch` is a usable thumbrest signal, and which layer button is
comfortable on the one D-pad.

## Open decisions

- Haptics: the 1.3.0 vs current diff is essentially the `Laser` -> `IRLaserLight` rename, so
  one vocabulary is kept unless real play contradicts it.
- Interact: Legacy uses the plain click; Refined keeps hold-to-interact. The range-booth
  handle fix stays in both because it adapts to the game, not to a control style.
- Recenter: Legacy restores `DpadDown` and keeps the grip/stick shortcuts; Refined keeps only
  the shortcuts.
