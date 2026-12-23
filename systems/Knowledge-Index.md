# Knowledge Index

A single graph of what we know about this project and where each piece is written down.
Every claim is a node with an ID; every relationship is an edge. Docs, contracts,
lessons and hypotheses all reference the same IDs, so a fact lives in exactly one place
and is linked, not copied.

Companions: `systems/Contracts.md`, `systems/Lessons-Learned.md`, `PRINCIPLES.md`,
`POST-MORTEM-1.6.0.md`.

## Node kinds

| Prefix | Kind | Meaning | Confidence rule |
|---|---|---|---|
| EXO | Exogenous | Knowledge from outside this codebase: the game's internals, engines, hardware, tools. | Inferring from interop names or logs is `medium`; a run proving it is `high`. |
| OBS | Observation | A fact seen in a log, capture or dump. | Always `high` for what it literally says; interpretation is separate. |
| HYP | Hypothesis | An explanation not yet proven. | `low`/`medium` until a run confirms it. |
| DEC | Decision | An owner-approved choice. | `high` (the owner's). |
| CON | Contract | A promise (see `Contracts.md`). | Links to its contract ID. |
| LES | Lesson | A rule earned from a failure (see `Lessons-Learned.md`). | - |
| SYS | System / doc | A file, subsystem or document. | - |

## Nodes

### Exogenous knowledge (EXO)

| ID | Statement | Source | Confidence | Used by |
|---|---|---|---|---|
| EXO-1 | OPERATOR's optics stack is `UltimateScopes`: a `ScopeController` exposes `DualRenderCamera` (a `Camera`), `LensRenderer`, `_scopeMaterial`, `CurrentMagnification` and `effectActive`; the camera renders the world into a RenderTexture that the lens material samples. | interop type names + run logs | high | C-R3, HYP-1 |
| EXO-2 | `FlipSightBehavior` (on a magnifier mount) expresses flipped state as `TargetIndex` vs `StowedIndex`. | code uses it | high | C-R1 |
| EXO-3 | `ScopeInputSetter` manages the scope's `camEnabled`, its ADS, `ScopeCamera`, low-res mode and magnification. | run logs | high | OBS-3 |
| EXO-4 | The game composites the scope image through HDRP custom passes named `ScopeLateComposite`, containing a `ScopeLayerPass` and a `ReticleFlagPass`. | `[Effects]` log | medium-high | HYP-1 |
| EXO-5 | Reticle meshes are named `Reticle (1)`, `exps3_reticle`, `Sight Picture`, `NVG Reticle`, `rmr_reticle`, `lco_reticle`. | probe log | high | OBS-2 |
| EXO-6 | The scope camera's culling mask was `0x9B041FF7`: it includes layer 0 but not layer 16. | probe log | high | OBS-2 |
| EXO-7 | `RealisticScopeEffectV2` is the game's other scope kind; it draws onto its `_mr` lens. | code + interop | medium | C-R3 |
| EXO-8 | Weapon slots are `WeaponBase`; only some entries cast to `Weapon` (a straight cast threw `InvalidCastException`). | crash + fix | high | L-14 |
| EXO-9 | The Steam Frame controller uses the OpenXR profile `/interaction_profiles/valve/frame_controller_valve`; it has a physical D-pad and no thumbrest. The profile must be requested before the OpenXR instance is created. | run logs + docs | high | C-V2 |
| EXO-10 | If the Frame profile is not requested, SteamVR falls back to an Oculus Touch profile that has no D-pad. | run logs | medium | C-V2 |
| EXO-11 | HDRP custom passes have injection points (`BeforeRendering`, `BeforePostProcess`, `AfterPostProcess`); passes that are not stereo-aware must be switched off in VR. | code + engine docs | high | C-V5 |
| EXO-12 | Unity IL2CPP through Il2CppInterop requires `TryCast`, hides compiler-generated local functions, and honours `[HideFromIl2Cpp]`. | engine docs + session | high | EXO-8 |
| EXO-13 | BepInEx keeps existing values in an already-created cfg; changing a default does nothing for existing installs. | observed | high | C-I8 |
| EXO-14 | The game has a depth-of-field feature for scopes (`GameManager.dofEnabled`, `redDotDOFEnabled`, `scopeDOFEnabled`). | interop | medium | C-V5 |

### Observations (OBS)

| ID | Statement | Source | Confidence |
|---|---|---|---|
| OBS-1 | Red-pixel scan of scope dumps: 1189 red pixels in one 1024 image (`scope-04`, earlier run), 21 in another, and 0 in every 512 image of the latest run. | pixel scan | high (for the numbers) |
| OBS-2 | `[Reticle]` probe: `ScopeController.ReticleRenderer` was not found by reflection; most reticle renderers are on layer 0 with `inScopeMask=True`; `rmr_reticle (1)` and `lco_reticle (1)` were on layer 16 with `inScopeMask=False`. | run-015019 | high |
| OBS-3 | Magnifier flipped up and down: `cam 'Scope Camera' enabled=True target=ScopeRT lensEnabled=True`. | run-012817 | high |
| OBS-4 | The lens material `Scope Material Base Clone` showed a 1024x1024 RenderTexture in `_SceneRender` while the camera drew 512x512; `PointLensAt` repointed it to the camera's target. | run log | high |
| OBS-5 | `DarkMagnifierAside` was blacking the lens when the magnifier flipped aside (`aside: lens dark`); with it false the lens stays live. | run-012817 + config | high |
| OBS-6 | Continuous zoom works: the owner confirmed it. | owner | high |

### Hypotheses (HYP)

| ID | Hypothesis | Predicts | Status |
|---|---|---|---|
| HYP-1 | The reticle is composited after the scope camera renders (`ScopeLateComposite` / `ReticleFlagPass`), so it never enters the scope RT. | The reticle is absent from every scope dump even when the eye sees it. | consistent with OBS-1, EXO-4; unproven |
| HYP-2 | `PointLensAt` repointing `_SceneRender` to the raw camera target discards a reticle-composited texture. | The reticle returns if the repoint is skipped while the texture is fresh. | plausible from OBS-4; unproven |
| HYP-3 | The reticle is outside the scope camera's frustum or back-face culled from the camera's position. | The reticle is missing regardless of texture; would not explain the one red frame. | weak |
| HYP-4 | Some collimator reticles live on layer 16, which the scope camera excludes. | Those specific reticles never appear; layer-0 ones could. | supported by OBS-2 |

### Decisions (DEC)

| ID | Decision | Owner |
|---|---|---|
| DEC-1 | Keep `DpadLeft=SwitchSecondary` (works; naming is semantic only). | owner |
| DEC-2 | Keep current collimator-reticle behavior and document it as a known limitation for now. | owner |
| DEC-3 | Continuous zoom = RightBumper + right stick, owning `ZoomOptics` + mouse wheel; Y-held zoom and sight-switch zoom removed. | owner |
| DEC-4 | Physical truth over an arbitrary near plane. | owner |
| DEC-5 | `DarkMagnifierAside=false`. | owner |

### Systems and documents (SYS)

| ID | Path | Role |
|---|---|---|
| SYS-1 | `systems/Contracts.md` | the contract registry (C-*) |
| SYS-2 | `systems/Lessons-Learned.md` | the lessons (L-*, S-*) |
| SYS-3 | `PRINCIPLES.md` | the engineering charter (1-25) |
| SYS-4 | `POST-MORTEM-1.6.0.md` | the 1.6.0 post-mortem |
| SYS-5 | `systems/Input-Contracts.md` | input contracts and regression log |
| SYS-6 | `systems/Frame-Controls-Map.md` | the full control map |
| SYS-7 | `src/MagnifierLive.cs` | always-live optics, lens/target, reticle probe |
| SYS-8 | `src/TouchKeys.cs` | control mapping, zoom layer |
| SYS-9 | `src/PadMacros.cs` | slots, sight switch, magnifier flip |

## Edges

| From | Edge | To | Note |
|---|---|---|---|
| HYP-1 | explains | OBS-1 | reticle never reaches the RT |
| HYP-1 | supported-by | EXO-4 | the reticle flag pass exists |
| HYP-2 | explains | OBS-4 | repoint discards the composite |
| HYP-2 | would-fix-by | DEC-2 | only if the owner reopens it |
| OBS-2 | refutes | "scope mask excludes layer 0" | layer 0 is included |
| HYP-4 | supported-by | OBS-2 | layer 16 excluded |
| OBS-3 | satisfies | C-R1, C-R4 | magnifier live and camera on |
| OBS-1 | requires | C-R5 | black dumps are ambiguous |
| EXO-1 | requires | C-R3 | lens must sample the camera's target |
| OBS-6 | satisfies | DEC-3 | zoom confirmed |
| DEC-2 | defers | HYP-1, HYP-2 | revisit on owner request |
| L-1 | enforced-by | C-E3 | dead code is a bug class |
| L-4 | enforced-by | C-R3 | map the data path |
| L-5 | enforced-by | C-R6 | restore what you take over |
| L-12 | enforced-by | `docs-check.ps1` | docs are part of done |
| C-R7 | depends-on | HYP-1, HYP-2, HYP-4 | open contract |
| SYS-1..4 | index-into | this file | one graph, many documents |

## How to add a node

1. Pick the prefix and the next free number.
2. Write one statement, its source, its confidence and what uses it.
3. Add its edges.
4. Reference the ID from the document that discusses it (never restate the fact there).
5. When a hypothesis is proven, keep the ID, set the status, and change its kind note to `OBS`/`EXO`.
