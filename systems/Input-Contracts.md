# Input and Control Contracts

Purpose: prevent simple input regressions (D-pad, ADS, front grip). These are contracts, not suggestions.

## Core contracts

- **No resting-state inputs.** Resting/hover/touch-rest (thumbrest touch, stick resting) is never an action or modifier. Only deliberate inputs: button press/click, trigger pull, physical D-pad direction, or explicit stick deflection when that stick is not already owned by locomotion/turn/aim.
- **One owner per control.** A physical control has one owner per context. A modifier may gate a secondary action only if it does not suppress a primary combat action.
- **Primary combat actions are sacred.** `Aim/ADS` (LeftTrigger), `Shoot` (RightTrigger), `Interact`, locomotion, and turn must not be captured by grip/dpad/mode logic.
- **D-pad means D-pad.** D-pad actions (`DpadUp/Down/Left/Right`, `LeftDpad*`) bind to a real physical D-pad direction. No cross-hand chords, no stick-as-dpad fallback that depends on resting-state modifiers.
- **No hidden fallbacks.** Auto-detection may select a mode; it must not silently repurpose unrelated buttons. If a control is unavailable, log it clearly and leave it unavailable (or require explicit config).
- **Explicit over implicit.** Configured bindings/modes win. Profile defaults must be conflict-free.

## Current decisions

- Physical D-pad: read directly when detected (`PhysicalDpadMode=Auto/On`). No thumbrest/virtual-stick modifier fallback.
- Second D-pad layer (`LeftDpad*` on one physical D-pad): requires an explicit held button (`TouchLeftDpadFallbackButton`, default `LeftBumper`) - a deliberate hold, not a resting touch.
- Front grip: grab by left trigger only when not gripped and near grip. Release is distance+hysteresis in Legacy (no ADS hijack). Toggle mode must never consume the Aim trigger.
- Front grip hysteresis: grab 0.16m, release 0.34m (distance release), to avoid twitch detach.

## Regression checks (must pass before claiming fixed)

- `Aim/ADS` still fires: `Edge LeftTrigger ... -> Aim` appears when trigger is pulled.
- D-pad physical press produces mapped action (e.g. `DpadUp -> SwitchBetweenSights`) with no modifier held.
- No front-grip logic logs on normal ADS.
- No auto-detach during normal hold (only on real distance/release gesture).
- Harness evidence required: `iterate.ps1 -Mode Live -SkipBuild -HarnessDebug On` log shows the relevant edges/heartbeats.

## Debug rule

When an input "does nothing": check harness heartbeat + edge logs first (`physDpad`, `dpadMode`, button edges, modifier-not-held). Do not add speculative fallback bindings that overload controls.

## No double binding (hard rule, 2026-12-23, the owner)

One action has exactly one input, and one input does exactly one thing. No action may be
reachable from two controls, and no control may trigger two actions. Layers are NOT an
excuse to duplicate an action. Audit before every build.

## Terminology (fixed, the owner's words)

- **Primary / long arm**: a long gun; the game lets you carry **two** (slots `2` and `3`).
- **Sidearm**: the pistol in slot `1`.
- **Special**: slot `4`.
- If a term is ever ambiguous, **ask** - never assume.

## Fundamentals checklist (never miss one)

Every control scheme must have a **valid, direct path to every weapon slot**
(`1` sidearm, `2` primary, `3` second primary, `4` special), and an explicit way to
get back to each. This is checked before anything else and verified in every run.
Other fundamentals of the same kind: move, turn, aim, shoot, interact, reload,
crouch/prone, jump/vault, sights, pause. A scheme without a path to each is
incomplete, no matter how well the rest works.

## Human-validation protocol (2026-12-22, the owner)

Cheap evidence beats speculative instrumentation. Before any change (or diagnosis)
that touches the UX, ask the owner in **sets of three yes/no questions** - one set for
data, one for input, one for validation as needed - instead of presuming a design,
inventing an implementation, or guessing from logs. Use the answers as the evidence.

Rules:
- Never assume a controller mapping, gesture, or button meaning: ask.
- Three questions per set, each answerable yes/no, each narrowing the problem.
- State what each answer would rule in or out before asking (so the set is useful).
- After the set, propose at most one design and ask before implementing.
- Keep instrumentation only for things the owner cannot observe (stale buffers,
  per-camera state); the headset experience is the owner's to report.

## Dead code is a bug class (learned 2026-12-23)

Twice in one session a fix existed in source but was never reached: `LeftGripToggles` sat
in a branch `LeftGrip` never takes, and `MagnifierLive.NearClip` had no caller at all.
Before claiming a fix, grep for a call site (or add one) and log from inside the method.
A method with no caller is not a fix.

## Change discipline (learned 2026-12-22)

A wholesale remap broke working controls (lasers moved off D-pad Left, weapon cycle moved
off the bumper layer) while fixing others. Rules from now on:

1. **Do not remap a control that works unless the owner asks for it.** Redesign only the
   controls named in the request; keep every other binding byte-identical.
2. **One control per change, one change per build.** List the exact bindings changed in the
   build message; anything not listed must be unchanged.
3. **Before/after evidence.** For every changed binding, quote the old value and the new
   value, and the log line that proves the new one fires.
4. **No silent default changes.** Config defaults only affect fresh configs; if an existing
   cfg must change, back it up and say so.
5. **A layer is not free.** Adding an alt layer may suppress a base action; list the
   suppressed actions explicitly.
6. **Revert first on a complaint.** If the owner questions a change, restore the previous
   binding before proposing a new one.

## Top-down model (how an input becomes an action)

    hardware button
      -> OpenXR interaction profile (/interaction_profiles/valve/frame_controller_valve)
      -> OpenXR action (our action set: dpadup, trigger, grip, ...)
      -> Unity XR InputDevice usage (DpadUp, Trigger, PrimaryButton, ...)
      -> logical button name in TouchKeys (Buttons / DpadDirs / Fallbacks)
      -> context (menu, bench, vehicle, alt layer, left-bumper layer)
      -> game action -> Unity KeyCode pressed through SendInput

Every layer can drop or steal an input. Debug from the top: is the hardware
button reported (probe), is the usage bound (OpenXRInputSetup), is the logical
button resolved (fallback), is a layer suppressing it, is the action mapped.

## Regression log (2026-12-22 session)

| Symptom | Cause | Resolution |
|---|---|---|
| Mod not loading, no VR | `UnframeVR.Sdk.dll` was built but not deployed | deploy all `UnframeVR.*.dll`; build.ps1/csproj fixed |
| LeftGrip press broke ADS | LeftGrip added as a D-pad modifier, consuming the stick/trigger path | reverted; modifiers must not share a control with combat |
| Walking stopped after Frame profile work | `ThumbrestTouch` bound to thumbstick touch, so holding the stick counted as a D-pad modifier | Frame thumbrest binding removed |
| D-pad did nothing | Frame interaction profile not requested; SteamVR fell back to Oculus Touch (no D-pad) | request `XR_VALVE_frame_controller_interaction` before instance creation |
| D-pad still dead in one run | D-pad delivered as the XInput gamepad dpad with Steam Input on | OpenXR D-pad preferred; gamepad dpad only as fallback |
| Next weapon crashed | V10 slots are `WeaponBase`; cast to `Weapon` threw | `TryCast<Weapon>()`, skip non-Weapon slots |
| ADS suppressed while near foregrip | grab flag stayed true for the whole trigger hold | grab owns only the first 0.25 s |
| Working lasers/weapon-cycle moved | wholesale remap during a "map it all out" request | to be reverted; see change discipline |
| Config changes not applied | BepInEx keeps existing cfg values; TouchMap was a custom old string | back up and update the cfg explicitly |

## Known open issue: NVG alignment

Evidence (`journal/run-20261222-230221`, `[NVG]` lines): the game's own `NVGs` object at
`Cinemachine Camera/NVGs` was mounted into `OperatorVR NVG Mount/OperatorVR NVG Flip`
(`Mounted 0.00 s after the goggles came on`), lens `Lens (1)` reported `facing 0 deg`,
`aspect 0.29`, `w=0.9 cm`, with `NvgEyeRelief=0.03, NvgScale=1, NvgTilt=0`. The user reports
the NVG image looks misaligned. Not yet diagnosed: compare the mounted lens centre with the
eye/head centre per eye, and check whether the game's eyepiece being disabled
(`eyepiece='-'`) after mounting is expected. Do not "fix" this by moving settings blindly.
