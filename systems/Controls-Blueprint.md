# Blueprint: controls and build work queue

This is the whole queue drawn out at once, including the parts that cannot be switched on yet.
It is a map, not a promise: an item may sit in `BLOCKED` or `DESIGN` for several builds.

Related documents: `systems/Controls.md` (current system), `systems/Controls-Parity.md`
(upstream spec and parity matrix), `DEVLOG.md` (release and refactor queues), `PRINCIPLES.md`.

## Status labels

| Label | Meaning |
|---|---|
| `DONE` | Implemented, builds, in the tree. |
| `LIVE` | Implemented and switchable now by config or hotkey. |
| `ARMED` | Implemented but needs a build/deploy (or the next game start) to be active. |
| `BLOCKED` | Needs evidence, hardware, or a decision before it can be finished. |
| `DESIGN` | Structure and intent recorded; no code yet. |
| `DEFER` | Deliberately after the Legacy profile is signed off. |

Every item has an ID so a later pass can say "C3 is blocked, move to L5" without re-litigating
the whole queue.

---

## A. Foundation (profile and observability)

| ID | Item | Status | Where | Variable / switch | Unblock |
|---|---|---|---|---|---|
| C1 | Two control profiles: Legacy and Refined | `DONE` | `src/ControlProfile.cs`, `src/Plugin.cs` | `Controls.ControlProfile` | - |
| C2 | TouchMap precedence: edited map wins, built-in default follows profile | `DONE` | `ControlProfile.TouchMap` | `Controls.TouchMap` | - |
| C3 | Parity dossier with upstream source links and matrix | `DONE` | `systems/Controls-Parity.md` | - | - |
| C4 | Edge logging (`button -> action -> key`) | `LIVE` | `TouchKeys.Set` | `General.Diagnostics` | - |
| C5 | Runtime profile toggle for A/B comparison | `LIVE` | `ControlSwitch.Update` | F11 while `Diagnostics` | - |
| C6 | Input probe for unknown hardware | `LIVE` | `src/VRInputProbe.cs` | `General.Diagnostics` | - |
| C7 | Real-play parity checklist | `BLOCKED` | `systems/Controls-Parity.md` | - | headset session |
| C8 | Startup profile banner | `DONE` | `ControlProfile.LogSummary` | - | - |

## B. Legacy parity items (upstream 1.3.0 intent)

| ID | Item | Status | Where | Variable / switch | Unblock |
|---|---|---|---|---|---|
| L1 | D-pad primary actions from the real left D-pad | `ARMED` | `TouchKeys.IsPressed` | `Controls.PhysicalDpadMode` | confirm `DpadUp..Right` usages in probe |
| L2 | Second D-pad layer (`LeftDpad*`) | `LIVE` | `TouchKeys.LeftDpadHeld` | `Controls.TouchLeftDpadButton`, `TouchLeftDpadFallbackButton` | comfort test |
| L3 | Front grip lets go when the hand moves away | `LIVE` | `LeftHand`, `TouchKeys` | `Controls.FrontGripToggle` (forced off in Legacy) | - |
| L4 | Interact as a plain click in Legacy | `LIVE` | `TouchKeys.Update` | `Controls.HoldToInteract` (forced off in Legacy) | - |
| L5 | Bench turns with the trigger swing, game drag left alone | `LIVE` | `WeaponBench`, `TouchKeys.UpdateBenchDrag` | `Menus.BenchRotateButton` (ignored in Legacy) | - |
| L6 | `DpadDown = Recenter` restored in Legacy | `LIVE` | `ControlProfile.LegacyTouchMap` | `Controls.TouchMap` | - |
| L7 | X/Y/Menu move to the right hand on Frame hardware | `ARMED` | `TouchKeys.Fallbacks` | - | confirm devices in probe |
| L8 | Haptics: one vocabulary (upstream vs current diff is the type rename) | `DONE` | `src/Haptics.cs` | `Controls.Haptics*` | optional feel pass |
| L9 | Aim dot at weapon wall and bench | `BLOCKED` | game-side | - | in-game check |
| L10 | `Menu=Escape` preserved in both maps | `DONE` | both TouchMaps | `Controls.TouchMap` | - |
| L11 | TouchMap migration for untouched old configs | `DONE` | `ControlProfile.IsBuiltIn` | - | - |
| L12 | Per-row parity verdicts filled in | `BLOCKED` | `systems/Controls-Parity.md` | - | C7 |

## C. Hardware adaptation (Steam Frame)

Source: Valve Steamworks Frame input page (see the JSON captured in the conversation and the
summary in `systems/Controls-Parity.md`).

| ID | Item | Status | Where | Variable / switch | Unblock |
|---|---|---|---|---|---|
| H1 | Offer the Frame interaction profile natively | `ARMED` | `..\UnframeVR\src\UnframeVR.Core\OpenXRInputSetup.cs` | - | runtime must expose `XR_VALVE_frame_controller_interaction` |
| H2 | Bind left D-pad, right X/Y/Menu, left View, bumpers | `ARMED` | same | - | H1 |
| H3 | Retry bumper as shoulder when the path is rejected | `ARMED` | same | - | H1 |
| H4 | All four face buttons live on the right hand | `ARMED` | `TouchKeys.Fallbacks` | - | H3 |
| H5 | Thumbrest semantics (`thumbstick/touch` vs a real rest sensor) | `BLOCKED` | binding choice | - | probe capture while resting vs pushing |
| H6 | Which button is the second D-pad layer | `BLOCKED` | `TouchLeftDpadFallbackButton` | default `LeftBumper` | comfort test |
| H7 | Native gamepad D-pad still acting alongside the mod | `BLOCKED` | game input | - | probe `Gamepad` lines |
| H8 | Valve fallback B/Y -> six top buttons ambiguity | `DESIGN` | - | - | Valve docs are ambiguous; avoid relying on fallback |
| H9 | Undocumented Touch->Frame fallback for A/X/system/trigger/squeeze/stick/haptic | `DESIGN` | - | - | not in Valve's docs |
| H10 | No Frame->Touch reverse mapping documented | `DESIGN` | - | - | not needed while Frame is native |
| H11 | Bumper vs shoulder naming conflict | `ARMED` | H3 retry | - | which path the runtime accepts |
| H12 | Left `view` / `system`, right `system` not mapped to game actions | `DESIGN` | `TouchKeys.Buttons` | `View` exists, system absent | decide after probe |

## D. Verification queue

| ID | Check | Status | Needs |
|---|---|---|---|
| V1 | Legacy checklist in `systems/Controls-Parity.md` | `BLOCKED` | headset |
| V2 | Same actions in Refined, back to back (F11) | `BLOCKED` | headset + `Diagnostics` |
| V3 | Probe capture: every Frame control pressed once | `BLOCKED` | headset + `Diagnostics` |
| V4 | Existing cfg keeps the user's edited TouchMap | `DESIGN` | a test with an edited map |
| V5 | No native double action on the D-pad | `BLOCKED` | V3 |

## E. Build gates (what can be turned on when)

| Gate | Contains | Turn-on test |
|---|---|---|
| Build 1 (current) | C1-C6, L1-L7, H1-H4, H11 | config `ControlProfile = Legacy`, `Diagnostics = true` |
| Build 2 | H5, H6, H7, L9, L12 | after V3 evidence |
| Build 3 | C7, V1, V2, V5 | after mapping decisions |
| Build 4 | Legacy sign-off | checklist all green or explicitly accepted |
| Build 5 | Refined work | `DEFER` |

Things that cannot even be turned on yet: H5-H10, V1-V5, L9, L12. They are mapped here so
later passes do not rediscover them.

## F. Repo release queue (from `DEVLOG.md`)

| ID | Item | Status | Note |
|---|---|---|---|
| R1 | README NVG changelog rewrite | `BLOCKED` | needs the final NVG wording |
| R2 | Version bump (`Plugin.cs`, csproj, README, install.bat, redist.ps1) | `DESIGN` | do at release, not per fix |
| R3 | install.bat / uninstall.bat check | `DESIGN` | after R2 |
| R4 | Redist zip `dist\OPERATOR-VR-MOD-v1.6.0.zip` | `DESIGN` | after R2/R3 |
| R5 | Tag + GitHub release | `BLOCKED` | credentials and a release decision |
| R6 | Journal entry per milestone | `LIVE` | required by docs-check |

## G. Refactor queue (from `DEVLOG.md`)

| ID | Item | Status | Note |
|---|---|---|---|
| F1 | Restore scope primitive in LaptopPanel / VRMenus / WeaponBench | `DEFER` | adopt with functional work |
| F2 | ScanCache for throttled scene lookups | `DEFER` | only where a file is touched |
| F3 | Patch.Apply wrapper for Harmony registrations | `DEFER` | after controls stabilize |
| F4 | ViewAuthority single camera decision point | `DEFER` | do last |

## H. Open variables (single place to come back to)

| Variable | Current | Meaning |
|---|---|---|
| `Controls.ControlProfile` | `Legacy` | Legacy vs Refined |
| `Controls.TouchMap` | profile default | user map wins if edited |
| `Controls.TouchDpadButton` | `LeftThumbrest` | modifier for right-stick virtual D-pad |
| `Controls.TouchLeftDpadButton` | `RightThumbrest` | modifier for left-stick virtual D-pad |
| `Controls.TouchLeftDpadFallbackButton` | `LeftBumper` | second layer when the above is absent |
| `Controls.PhysicalDpadMode` | `Auto` | Auto / On / Off for the real left D-pad |
| `Controls.FrontGripToggle` | `true` (forced off in Legacy) | distance release vs trigger toggle |
| `Controls.HoldToInteract` | `true` (forced off in Legacy) | swing-to-look interact |
| `Menus.BenchRotateButton` | `RightGrip` (ignored in Legacy) | bench pointer turn gate |
| `General.Diagnostics` | `false` | probe, edge log, F11 |

## I. Dependency sketch

```
H1 Frame profile
  -> H2 bindings -> H3 bumper retry -> H4 right-hand face buttons
  -> V3 probe -> H5 thumbrest meaning
              -> H6 layer button
              -> H7 native double input
              -> L1 D-pad verdicts
  -> V1/V2 -> C7/L12 -> Build 4 Legacy sign-off -> Build 5 Refined
```

## J. What "mapped but not usable" means here

These are recorded so a later build can pick them up without re-derivation:

- H5: if `thumbstick/touch` is "thumb on stick", using it as a thumbrest modifier will fight
  turning and walking. The structure allows changing the modifier button, but the binding
  source itself lives in UnframeVR.
- H7: if the game also acts on the D-pad as a gamepad, the mod's mapping and the game's own
  action both fire. Resolving it needs a suppression point in the game's input layer, which is
  not yet located.
- H8/H9/H10: Valve's fallback documentation is incomplete; the blueprint avoids depending on it
  by binding the Frame profile natively.
- L9: the aim dot is game-side and has no mod hook identified.
- V1-V5: no amount of code can replace a headset session.
