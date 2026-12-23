# System: Controls (input)

Method: `il2cpp-reverse-engineering` skill. Evidence: journal, runtime logs, code.

## Purpose
The game accepts keyboard/mouse, gamepad and (in flat mode) touch UI. In VR the
motion controllers and the headset must drive the same actions, and hybrid input
(pad in hand while a keyboard is nearby) must not fight.

## Entry points / singletons
- `ControlProfile`: resolves `Controls.ControlProfile` (Legacy / Refined): TouchMap defaults,
  front-grip release policy, Interact semantics and the bench rotate button. Parity detail in
  `systems/Controls-Parity.md`.
- `VRControllers`: controller state, grip edges (`RightGripPressed/Released`,
  `LeftGripPressed/Released`), haptics vocabulary.
- `TouchKeys` / `TouchGamepad`: the virtual pad (VR contact input mapped to the game's
  pad actions).
- `PadMacros`: composed actions (e.g. tablet out, front grip toggle).
- `PadRange`, `ControlSwitch`, `HeadAim`, `AimLean`, `RunSpeed`, `AutoHoldBreath`.

## Type map
| Type | Role |
|---|---|
| `VRControllers` | XR device reads, grip hysteresis/debounce, edges |
| `TouchKeys` | pad touches -> game actions |
| `TouchGamepad` | physical pad passthrough/fallback |
| `PadMacros` | multi-input actions (tablet, front grip) |
| `ControlSwitch` | which control scheme is active (auto-switch Touch <-> pad is intended) |
| `HeadAim` | aim follows the head/eye direction where configured |

## Data flow
```
XR devices -> VRControllers (edges) -> TouchKeys/PadMacros -> game input actions
keyboard/mouse -> game (F8 forces KBM when a hybrid setup confuses it)
TouchMap (user value, else ControlProfile's default) -> TouchKeys action map
```

## Profiles
- `Controls.ControlProfile = Legacy` (default until signed off): the upstream 1.3.0 spec,
  adapted to the current game. The parity matrix and test checklist are in
  `systems/Controls-Parity.md`.
- `Refined`: the newer style.
- The profile does not fork the input path; it only selects defaults and semantics.
- `Diagnostics = true` adds an F11 test toggle (runtime only, the config is not changed) and
  an edge log (`[Touch] Edge <button> down/up -> <action> (<key>)`).
- The full queue, including what is blocked and what cannot be switched on yet, is mapped in
  `systems/Controls-Blueprint.md`.

## Facts (with evidence)
- Analog grips rest at 0.4-0.5 with a single 0.6 threshold: `down 1.00 -> up 0.50 ->
  down 1.00` chatter (journal metrics).
- Fixed with hysteresis (press 0.6, release 0.35) and 50 ms debounce; the log after
  the fix shows clean edges (`down 1.00`, `up 0.00`, `up 0.17`).
- Two-handed use: hands 0.12-0.40 m apart (snap-zone band for the support hand).
- Haptic vocabulary: grab tick (0.35/50 ms), release soft tick (0.15/30 ms), seat
  pulse reserved.
- Controller switching mid-game (Touch <-> pad) is an intended game feature
  (AutoSwitchControls).

## Mutations and takeovers
| Mutation | Verdict | Restore |
|---|---|---|
| Grip threshold replaced by hysteresis + debounce | VR-required (analog grips are noisy) | n/a (input read only) |
| `Controls.ForceKeyboardMouse` (F8) | VR-required (hybrid setups) | toggle |
| `Controls.AimPitchLockWithNvg` while goggles worn | VR-required (device rigid to head) | config |
| Left trigger releases front grip toggle | VR-required (one-handed release) | config |

## Open questions
- Mag re-seat responsiveness: is it a polling rate, a haptic window or a game-side
  cooldown?
- ADS blend speed: which curve does the game use and where can we scale it?

## VR-required delta
Controller-native edges instead of threshold reads, hybrid scheme switching,
head-driven aim where configured, NVG aim lock.

## Verdicts
- Hysteresis + debounce: kept (measured fix).
- Right stick Snap mode: kept as an option.
- Force KBM (F8): kept.
