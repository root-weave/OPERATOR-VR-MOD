# Steam Frame controls: complete map, evidence and decisions

Status: **mapping only - no build**. Everything below is either observed in a captured run or
derived from `OpenXRInputSetup` / `TouchKeys`. A section marked *Decision* needs the owner's
choice before any code is changed.

Sections: 1-3 what exists, 4 problems, 5 proposed map, 6 decisions, 7 verification matrix,
8 controller delta (Touch vs Frame) with sanity checks.

## 1. What the runtime actually gives us (observed)

Devices: `Steam Frame Controller OpenXR` (Valve), Left and Right, after the
`XR_VALVE_frame_controller_interaction` extension is requested.
Evidence: `journal/run-20261222-221410`, `journal/run-20261222-221904`, `BepInEx/LogOutput.log`.

| Hand | Usages observed (`[Probe] ...= value`) |
|---|---|
| Left | `DpadUp/Down/Left/Right`, `Trigger`, `TriggerButton`, `Grip`, `GripButton`, `Primary2DAxis`, `Primary2DAxisClick`, `LeftBumper`, `IsTracked`, poses (`DevicePosition/Rotation/Velocity/AngularVelocity`) |
| Right | `PrimaryButton` (A), `SecondaryButton` (B), `XButton` (X), `YButton` (Y), `Trigger`, `TriggerButton`, `Grip`, `GripButton`, `Primary2DAxis`, `Primary2DAxisClick`, `RightBumper`, `IsTracked`, poses |

Bound but not yet exercised in a capture: `ViewButton` (left), `MenuButton` (right).
No thumbrest exists on Frame: `ThumbrestTouch` is now deliberately unbound.

## 2. OpenXR bindings the mod suggests (`UnframeVR/src/UnframeVR.Core/OpenXRInputSetup.cs`)

| Action | Usage | Left path | Right path |
|---|---|---|---|
| devicepose | Device | grip/pose | grip/pose |
| pointer | Pointer | aim/pose | aim/pose |
| trigger | Trigger | trigger/value | trigger/value |
| triggerpressed | TriggerButton | trigger/click | trigger/click |
| grip | Grip | squeeze/value | squeeze/value |
| grippressed | GripButton | squeeze/click | squeeze/click |
| thumbstick | Primary2DAxis | thumbstick | thumbstick |
| thumbstickclicked | Primary2DAxisClick | thumbstick/click | thumbstick/click |
| thumbresttouched | ThumbrestTouch | (none on Frame) | (none on Frame) |
| primarybutton | PrimaryButton | (none) | a/click |
| secondarybutton | SecondaryButton | (none) | b/click |
| xbutton | XButton | (none) | x/click |
| ybutton | YButton | (none) | y/click |
| menu | MenuButton | (none) | menu/click |
| view | ViewButton | view/click | (none) |
| leftbumper | LeftBumper | bumper/click | (none) |
| rightbumper | RightBumper | (none) | bumper/click |
| dpadup/down/left/right | Dpad* | dpad_*/click | (none) |
| haptic | Haptic | output/haptic | output/haptic |

## 3. Current logical map (`ControlProfile`, Legacy default)

| Logical | Source on Frame | Legacy action | Refined action |
|---|---|---|---|
| DpadUp | left D-pad up | SwitchBetweenSights | same |
| DpadDown | left D-pad down | **Recenter (F10)** | ToggleNVGs |
| DpadLeft | left D-pad left | IRLaserLightsToggle (Mouse4) | same |
| DpadRight | left D-pad right | SwitchGrenades (G) | same |
| LeftDpadUp | LeftBumper + D-pad up | ToggleNVGs | - |
| LeftDpadLeft | LeftBumper + D-pad left | NextWeapon (L) | NextWeapon |
| LeftDpadDown | LeftBumper + D-pad down | OpenATAK (P) | OpenATAK |
| LeftDpadRight | LeftBumper + D-pad right | SwitchGrenades (G) | HealthMenu (Tab) |
| A / B / X / Y | right a/b/x/y | Run / Crouch / Reload / Firemode | same |
| Menu | right menu | Escape | same |
| View | left view | (unused) | (unused) |
| LeftBumper | left bumper | second D-pad layer | same |
| RightBumper | right bumper | (unused) | (unused) |
| LeftTrigger | left trigger | Aim | same |
| RightTrigger | right trigger | Shoot | same |
| LeftGrip | left grip | mag grab (manual reload), virtual stock | same |
| RightGrip | right grip | recenter hold / weapon reach | same |
| LeftStick | left thumbstick | walk | same |
| RightStick | right thumbstick | turn | same |
| LeftStickClick | left stick click | Prone | same |
| RightStickClick | right stick click | Interact | same |

## 4. Problems found in evidence

1. **D-pad Down recenters the view** (Legacy). Owner report: "down still does what I said"
   and it feels bad. Recenter also exists on right-grip hold and right stick + left stick click.
2. **No obvious weapon change.** `NextWeapon` is only on the second layer (`LeftBumper + D-pad left`).
   The native gamepad D-pad used to switch weapons before VR injected (flat mode), so the
   physical D-pad now feels like it lost that.
3. **Foregrip releases on distance** in Legacy (`FrontGripToggle` profile-gated off), e.g.
   `[LeftHand] Let go of the gun (0.37 m from the grip ...)`. Earlier the toggle itself was not
   the ADS breaker (the ADS break came from the LeftGrip-as-D-pad fallback, since reverted), so
   the toggle can be reconsidered.
4. **Unused controls:** right bumper, view button; system buttons are reserved.
5. **No thumbrest on Frame** (fixed): binding thumbstick touch as thumbrest made the stick a D-pad
   modifier while merely held, which blocked walking. Walking is confirmed working again
   (`Edge LeftStick ... -> WalkForward (W)` in `run-20261222-221904`).

## 5. Proposed final map (for approval, not implemented)

Principle: one owner per control, no resting state, combat actions (Aim/Shoot/Interact/move/turn)
never gated by modifiers, D-pad is a D-pad.

Primary layer (no modifier):

| Input | Action | Why |
|---|---|---|
| D-pad Up | SwitchBetweenSights | magnifier flip / sight switch |
| D-pad Down | **NextWeapon (cycle)** | restores the lost weapon change; recenter still on right-grip hold |
| D-pad Left | IRLaserLightsToggle | unchanged |
| D-pad Right | SwitchGrenades | unchanged |
| A / B / X / Y | Run / Crouch / Reload / Firemode | unchanged |
| Menu | Escape | unchanged |
| View | **ToggleNVGs** | gives the unused button a single, useful owner |
| Right bumper | **Interact (alt)** or **OpenATAK** | *Decision* |
| Left trigger / right trigger | Aim / Shoot | sacred |
| Left grip / right grip | mag grab / recenter hold | unchanged |
| Sticks + clicks | walk / turn / Prone / Interact | unchanged |

Second layer (`LeftBumper` held + D-pad): Up = ToggleNVGs, Left = NextWeapon,
Down = OpenATAK, Right = HealthMenu or SwitchGrenades.

Recenter stays on: hold right grip, or right stick + left stick click (documented parity).
Foregrip: *Decision* - enable `FrontGripToggle` by default (release only with the left trigger)
or keep distance release with the larger 0.34 m hysteresis.

## 6. Decisions needed before a build

- D-pad Down: cycle weapons (recommended) vs keep recenter vs NVG?
- Right bumper: Interact alt, OpenATAK, or leave unused?
- View: ToggleNVGs or leave unused?
- Foregrip: toggle by default, or distance release?

## 7. Verification matrix (must pass in one harness run before "done")

Press each control once; the capture must show the matching edge line:

| Control | Expected log |
|---|---|
| D-pad Up | `Edge DpadUp down -> SwitchBetweenSights (CapsLock)` |
| D-pad Down | `Edge DpadDown down -> <chosen action>` |
| D-pad Left | `Edge DpadLeft down -> IRLaserLightsToggle (Mouse4)` |
| D-pad Right | `Edge DpadRight down -> SwitchGrenades (G)` |
| LeftBumper + D-pad Left | `Edge LeftDpadLeft down -> NextWeapon (L)` |
| A / B / X / Y | `Edge A/B/X/Y down -> ...` |
| Menu / View | `Edge Menu/View down -> ...` |
| Left/Right bumper | `[Probe] Left LeftBumper = true` / mapped action |
| Left/Right trigger | `Edge LeftTrigger/RightTrigger down -> Aim/Shoot` |
| Left/Right grip | `[Input] Left/Right grip down` |
| Sticks | `Edge LeftStick ... -> Walk*` / right stick turn |
| Stick clicks | `Edge LeftStickClick/RightStickClick down -> Prone/Interact` |

Run: `.\run-harness.ps1 -SkipBuild -LaunchMode Steam -Seconds 150 -HarnessDebug On`, then read
`journal/run-*/bepinex-captured.log`.

## 8. Controller delta: Oculus Touch vs Steam Frame (mapping only)

### 8.1 Hardware delta

| Physical input | Oculus Touch | Steam Frame | Notes |
|---|---|---|---|
| A / B | right A / B | right a / b | unchanged |
| X / Y | left X / Y | right x / y | logical X/Y kept via the right-hand fallback (`Fallbacks`) |
| Menu | left menu | right menu | fallback swaps hand |
| View | - | left view | **new input, currently unmapped** |
| Bumper | - | left + right | **new input**; left is the second D-pad layer button |
| D-pad | - | left, 4 buttons | **new input**, read directly |
| Thumbrest | left + right | - | **removed**; must never be a modifier on Frame |
| Thumbstick (+click) | both | both | unchanged |
| Grip / Trigger | both | both | unchanged |
| System | both | both | reserved, never bound |

### 8.2 Logical map delta (what changes for the player)

| Logical | Touch source | Frame source | Same action? |
|---|---|---|---|
| DpadUp/Down/Left/Right | right stick + left thumbrest held | physical left D-pad | action same, **gesture simpler** |
| LeftDpad* | left stick + right thumbrest held | left bumper + D-pad | action same |
| X / Y | left X / Y | right x / y | same |
| Menu | left menu | right menu | same |
| LeftThumbrest / RightThumbrest | real | none | **must not resolve** |
| View | none | left view | new |
| RightBumper | none | right bumper | new |

### 8.3 Sanity checks

- **Lasers are not on a face button.** `LasersToggle` (Mouse4) is on `DpadLeft`; the flashlight
  (`FlashlightsToggle`, Mouse3) is the one on a face button: it is the `A held` gesture
  ("Double taps / holds: ... A held = Mouse3"). Two different light controls on unrelated
  inputs is the confusing part. *Decision*: keep, or move both lights to the D-pad
  (Left = lasers, hold Left = flashlight cycle) and free `A held`.
- `A` is both `Run (O)` and `A held = Mouse3`: pressing A holds both. Existing, but a conflict
  worth removing if A-held is repurposed.
- `DpadRight = SwitchGrenades` duplicates `LeftDpadRight = SwitchGrenades` (Legacy). Harmless
  but redundant.
- `DpadDown = Recenter (F10)` fires repeatedly when held (observed dozens of edges), which
  recenters the view continuously. It is the only D-pad action with a continuous, disruptive
  effect.
- `LeftBumper` is only the second-layer modifier; the game binds no action to it (probe showed
  the raw button only).
- `RightBumper` and `View` have no owner: safe to assign, but each needs exactly one.

### 8.4 Proposed delta (open for approval)

| Change | From | To |
|---|---|---|
| D-pad Down | Recenter (F10) | NextWeapon (cycle) - recenter stays on right-grip hold |
| View | unused | ToggleNVGs |
| Right bumper | unused | Interact alt (or OpenATAK) - *Decision* |
| A-held flashlight | A held = Mouse3 | leave, or move to D-pad - *Decision* |

No code was changed in this section.

## 9. Coverage audit and the missing alt layer

### 9.1 What already has a VR home

| Input | Action |
|---|---|
| Left trigger / right trigger | Aim / Shoot |
| Right stick, left stick, clicks | turn, walk, Prone, Interact |
| A / B / X / Y | Run / Crouch / Reload / Firemode |
| D-pad up/left/right/down | sight switch / lasers / grenades / (Down: to be chamber+mag check) |
| LeftBumper + D-pad | NVG, next weapon, ATAK, grenades or health |
| Menu | Escape (pause) |
| Left grip | magazine grab (manual reload), virtual stock |
| Right grip | recenter hold, weapon reach |
| A held | flashlight (Mouse3) |
| B held / B x2 | kick / vault (Space) |
| X x2 | chamber a round (LeftShift+T) |
| Y x2 | hold health menu (Tab) |

### 9.2 Gameplay actions with no VR home (need the alt layer)

Inspect, HoldBreath (auto only), ScopeZeroUp/Down, ReticleBrightness +/-,
Voicechat, RadioChat, DropWeapon, Mount, ToggleBipod, weapon slots
(SwitchPrimary/Secondary/SecondPrimary/SpecialPurpose), QuickSidearm,
HighReady/LowReady, HelmetLights, NVGGain +/-, ATAK zoom (in/out/move/FLIR/drop bomb),
Console, UIConfirm/UICancel outside menus.
(Vehicle, bench, laptop and free-camera actions stay on the flat screen/mouse.)

### 9.3 Proposed alt layer: `RightBumper` held (mirror of LeftBumper)

| Combo | Action |
|---|---|
| RB + D-pad Up / Down | ScopeZeroUp / ScopeZeroDown |
| RB + D-pad Left / Right | ReticleBrightness- / ReticleBrightness+ |
| RB + X | Inspect |
| RB + Y | **flashlight toggle** (face button, as requested) |
| RB + A | **IR laser toggle** (face button, as requested) |
| RB + B | Voicechat (hold) |
| RB + Left stick click | RadioChat (hold) |
| RB + Right stick click | DropWeapon |
| RB + Left bumper | Mount / ToggleBipod |
| RB + Menu | Console |

Rule: RB layer never takes Aim/Shoot/move/turn. Face lights stay on the alt layer, so
plain X/Y/A/B keep reload/firemode/run/crouch.

### 9.4 Decisions still open

- NVG: agreed to add `View = ToggleNVGs`; keep the Legacy second-layer `LeftDpadUp` too? (user: "legacy or view")
- Alt layer contents: confirm the table above, especially RB+A/RB+Y for lights and IR.
- Right bumper as the alt modifier: yes/no.

## 10. The whole map (proposal F, for approval)

Rule: every action that matters in single-player VR has exactly one home. Multiplayer/voice
chat, vehicles, bench/camera and ATAK panning stay on the flat screen or tablet panel.

### 10.1 Base layer (no modifier)

| Input | Action |
|---|---|
| Left trigger | Aim |
| Right trigger | Shoot |
| Left stick / click | Walk / Prone |
| Right stick / click | Turn / Interact |
| A | Run (toggle) |
| B | Crouch; **B x2 or B held** = Jump/Vault |
| X | Reload; **X x2** = Chamber a round |
| Y | Firemode; **Y x2** = Health menu (hold) |
| Menu | Escape / pause |
| View | **NVG toggle** |
| D-pad Up | Sight switch (magnifier flip) |
| D-pad Down | **Chamber (tap) / Mag check (hold)** |
| D-pad Left | **Next weapon**; **x2** = Quick sidearm |
| D-pad Right | Grenades |
| Left grip | Magazine grab / virtual stock |
| Right grip | Recenter hold / weapon reach |

### 10.1a Unmodified gestures (no bumper) - the main actions

| Gesture | Action |
|---|---|
| X x2 | Chamber a round |
| Y x2 | Health menu (hold) |
| B x2 / held | Jump-Vault / Kick |
| D-pad Up x2 | Switch primary (2) |
| D-pad Left x2 | Switch sidearm (1) |
| D-pad Right x2 | Switch second primary (3) |
| D-pad Down x2 | Switch special (4) |
| Left stick click x2 | Flashlight toggle |
| Right stick click x2 | IR laser toggle |
| View x2 | Open ATAK |

The bumper layers stay for the rarer actions (weapon slots repeat, inspect, cant,
scope zero, reticle brightness, bipod, drop, photo, helmet lights).

### 10.2 Left-bumper layer (held): weapon slots

| Combo | Action |
|---|---|
| LB + D-pad Up | Switch primary (2) |
| LB + D-pad Down | Switch secondary / sidearm (1) |
| LB + D-pad Left | Switch second primary (3) |
| LB + D-pad Right | Switch special purpose (4) |

### 10.3 Right-bumper ALT layer (held)

| Combo | Action |
|---|---|
| RB + A | Flashlight toggle (**x2** = cycle) |
| RB + Y | IR laser toggle (**x2** = cycle) |
| RB + X | Inspect |
| RB + B | Cant weapon |
| RB + D-pad Up / Down | Scope zero up / down |
| RB + D-pad Left / Right | Reticle brightness - / + |
| RB + Left stick click | Toggle bipod / Mount |
| RB + Right stick click | Drop weapon |
| RB + Menu | Open ATAK |
| RB + View | Photo mode |
| RB + Left bumper | Helmet lights |

### 10.3a Deliberately flat-only (not required in VR)

Voice/radio chat, multiplayer menus, vehicles, weapon bench, free camera, ATAK zoom/pan
(the tablet is a floating panel with the mouse), console, high/low ready, hold breath
(automatic via `AutoHoldBreath`).

### 10.4 What must be implemented for this map

1. `TouchHold`: support `Hold:<keys>` so D-pad Down can hold `R` (mag check).
2. A generic ALT layer: `Controls.TouchAltButton` (default `RightBumper`) plus
   `Controls.TouchAltMap` (`A=FlashlightsToggle, Y=LasersToggle, ...`), resolved like
   `TouchMap` and taking over the mapped buttons while held (base action suppressed).
3. Remap the LB layer (`LeftDpad*`) to the weapon-slot actions above.
4. `View = ToggleNVGs` in both profiles; D-pad Left = NextWeapon on the base layer.

No code has been changed for this section yet.

## 10.5 Cross-check against larp-vr PR #36 (Steam Frame fix)

Reference: https://github.com/egaliTechnology/larp-vr/pull/36 (merged 2026-12-22, engine in Rust).

What it does:
- negotiates `XR_VALVE_frame_controller_interaction` gracefully (with eye-gaze), falling back cleanly;
- adds OpenXR actions for `view`, `left_bumper`, `right_bumper`, `dpad_up/down/left/right`;
- suggests `/interaction_profiles/valve/frame_controller` bindings, with `squeeze/value` and
  `grip/value` fallbacks, and deliberately omits `right_thumbrest` so brushing it never hijacks
  the left stick;
- guards the virtual thumbrest modifier so it does not fire while the right stick is deflected
  (`|x| > 0.12 || |y| > 0.12`) or a physical D-pad direction is pressed;
- adds a `dpad_mod = 3` "Off (Physical D-Pad)" option;
- maps bumpers OR'd with grips as shoulders.

Where we already agree:
- request the extension before instance creation (done, was the real D-pad fix);
- omit the thumbrest on Frame (done, stronger: we removed it entirely);
- physical D-pad mode Auto/On/Off (`PhysicalDpadMode`);
- bind view, bumpers, D-pad directions.

Differences worth noting:
- Profile path: PR uses `/interaction_profiles/valve/frame_controller`; we use
  `/interaction_profiles/valve/frame_controller_valve` (Valve's Steamworks page). Ours activates
  on this runtime (devices show `Steam Frame Controller OpenXR`), so do not change it without a
  test run.
- We have no stick-deflection guard on the thumbrest modifier because Frame no longer uses a
  thumbrest modifier at all. If a virtual D-pad ever returns for Touch, add that guard.
- Their "Off (Physical D-Pad)" is our `PhysicalDpadMode = Off/On/Auto`.

Lesson: their bug list (touch-based modifier hijacking the stick, Oculus fallback collapsing
A/B/X/Y into D-pad directions) is exactly what we hit. The fix direction is the same: request
the profile, prefer the physical D-pad, never use a resting touch as a modifier.

## 10.6 D-pad tap vs hold: designing the 8 slots

The D-pad has 8 slots: 4 directions x (short press, long press). Short comes from
`TouchMap` (`DpadX=<action>`), long from `TouchHold` (`DpadX=Hold:<keys>` or
`DpadX=<keys>`). One direction can have one hold entry.

Cost to respect: once a direction has a hold entry, its short action fires on
release after the hold window (~0.35 s). Fine for a chamber check, not fine for a
combat reflex like the magnifier flip. So: **give hold actions only to directions
whose short action can tolerate the delay.**

### Scheme A (recommended): keep combat instant

| Direction | Short | Long |
|---|---|---|
| Up | Sight switch (magnifier) - **no hold**, instant | - |
| Down | Chamber a round | Mag check (`Hold:R`) |
| Left | Primary weapon (`Alpha2`) | Second primary (`Alpha3`) |
| Right | Grenades | Special purpose (`Alpha4`) |

Sidearm stays on the left-bumper layer (`LB + Down`), recenter on right-grip hold,
NVG on View. Four carried weapons reachable without a bumper except the sidearm.

### Scheme B (your example, slots on the D-pad)

| Direction | Short | Long |
|---|---|---|
| Up | Sidearm (`Alpha1`) | Recenter (`F10`) |
| Down | Chamber a round | Mag check (`Hold:R`) |
| Left | Primary (`Alpha2`) | Second primary (`Alpha3`) |
| Right | Special purpose (`Alpha4`) | Grenades |

Trade-off: the magnifier flip has no D-pad slot in B; it would need a face button
or the right-bumper layer, and Up's short action now waits for the hold window.

### Rules for either scheme

- Remove the D-pad double-tap entries (`DpadUp/Down/Left/Right=...`) from
  `TouchDoubleTap`: tap, hold and double on the same control is unpredictable.
- Keep double-taps on face buttons and stick clicks only.
- Never put Aim/Shoot/move on a D-pad slot.
- One direction, one meaning per layer: the left-bumper layer keeps its own
  `LeftDpad*` table, the vehicle layer disables both.
- Verify each slot in one run: `Edge DpadX down -> <short>` and
  `Hold on DpadX` + the long keys.

### Open choices

1. Scheme A or B (or a variant)?
2. If B: where does the sight switch go?
3. Keep the left-bumper layer (currently weapon slots) after the D-pad takes slots?

No code changed for this section.

## 10.7 Final map after the no-double-bind review (2026-12-23, owner-approved)

Layers are allowed; the same ACTION in two places is not. `B` gestures stay exactly as
the game has them (jump is hard-tied to kick).

### Base
| Input | Action |
|---|---|
| LT / RT | Aim / Shoot |
| LStick (+click) | Walk (Prone) |
| RStick (+click) | Turn (Interact) |
| A / B / X / Y | Run / Crouch / Reload / Firemode |
| Menu / View | Escape / NVG |
| D-pad Up | Sight switch |
| D-pad Down | Chamber (tap) / Mag check (hold `R`) |
| D-pad Left | Next weapon (cycle carried) |
| D-pad Right | Grenades |
| LGrip | Foregrip toggle |
| RGrip + Y | Recenter (single owner) |

### Left-bumper layer (only slot paths)
| Input | Action |
|---|---|
| LB + Up / Down / Left / Right | slot 2 / slot 1 / slot 3 / slot 4 |

### Right-bumper alt layer (only paths for these)
| Input | Action |
|---|---|
| RB + A / Y | Flashlight / IR laser |
| RB + X / B | Inspect / Cant weapon |
| RB + D-pad Up/Down | Scope zero up/down |
| RB + D-pad Left/Right | Reticle brightness -/+ |
| RB + LStickClick / RStickClick | Bipod / Drop weapon |
| RB + Menu / View | ATAK / Photo mode |

### Removed duplicates
- Chamber on X double-tap (kept on D-pad Down).
- Slot holds on base D-pad (kept on the LB layer).
- ATAK on View double-tap (kept on RB + Menu).
- Recenter on right-grip hold alone and on the stick combo (kept on RGrip + Y).

### Code needed for the last one
`UpdateHoldRecenter` currently recenters after 1 s of right grip; change it to recenter on a
Y press while the right grip is held, suppress base `Y` and alt `Y` while the grip is held,
and delete `UpdateStickRecenter`. Config-only for everything else.

## 11. Vehicle layer (needed for solo missions)

Detection: the game exposes `PlayerNetworking.InVehicle` / `InVehicleSeat` / `IsInSeatedVehicle`
(found in `Assembly-CSharp` interop). The vehicle layer turns on while seated and off on exit.

Design: the left stick already presses `W/S/A/D` (walk mapping), and the game drives vehicles
with the same keys, so steering/throttle work unchanged. Only the extras need homes, and
combat triggers stay untouched so gunner seats keep working.

| Input | Vehicle action |
|---|---|
| Left stick | Throttle / brake / steer (`W/S/A/D`, existing mapping) |
| Right stick | Free look |
| Left / right trigger | Aim / Shoot (unchanged - gunner seats, mounted weapons) |
| A | Shift up (`E`) |
| B | Shift down (`Q`) |
| X | Handbrake (`Space`) |
| Y | Boost (`LeftAlt`) |
| View | Cycle camera (`C`) |
| Left bumper | Interact / board / exit (the game's `F`) |
| Menu | Escape / pause |
| D-pad, grips, RB alt layer | Inactive while driving (weapon/gear layers off) |

Seat-specific actions (enter/exit seat) stay on the game's own prompts and the flat mouse.

No code has been changed for this section yet.
