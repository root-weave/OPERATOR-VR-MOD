# Contracts

Every contract is a promise the mod makes to the player or to the game. A contract is
either **enforced in code**, **verified by a run**, or **open** (not yet verified).
Change a contract only with evidence and the owner's approval.

Companions: `PRINCIPLES.md` (why), `systems/Input-Contracts.md` (input detail),
`systems/Lessons-Learned.md` (what taught us each one), `systems/Knowledge-Index.md`
(the facts and hypotheses behind them), `POST-MORTEM-1.6.0.md` (how 1.6.0 measured up).

Legend: **Status** - enforced / verified / open. **Evidence** - code path, log line, or run.

## Input contracts

| ID | Contract | Status | Evidence |
|---|---|---|---|
| C-I1 | No resting-state inputs. Hover or touch-rest is never an action or a modifier. | enforced | `Input-Contracts.md` |
| C-I2 | One owner per control per context. | enforced | `Input-Contracts.md` |
| C-I3 | No double binding: one action = one input, one input = one action. Layers may not duplicate an action. | enforced | `Input-Contracts.md`, owner rule 2026-12-23 |
| C-I4 | Primary combat actions (Aim, Shoot, Interact, move, turn) are never captured by grip/D-pad/mode logic. | enforced | `Input-Contracts.md` |
| C-I5 | Every weapon slot (1 sidearm, 2 primary, 3 second primary, 4 special) has a direct path in and back. | verified | run-011803: D-pad Up/Down/Right fired |
| C-I6 | Terminology: primary = slots 2 and 3 (two long guns), sidearm = slot 1, special = slot 4. Ask when ambiguous. | enforced | `Input-Contracts.md` |
| C-I7 | The D-pad is the D-pad: no cross-hand chords and no stick-as-dpad fallback that depends on resting state. | enforced | `Input-Contracts.md` |
| C-I8 | Config is edited explicitly and backed up first; BepInEx keeps existing cfg values. | enforced | this session, cfg backups in `journal/` |

## Rendering and optics contracts

| ID | Contract | Status | Evidence |
|---|---|---|---|
| C-R1 | Optics are always live: a lens shows its picture whether flipped up or down, and whether or not you aim. | verified | run-012817: flipped up/down, lens on |
| C-R2 | Physical truth: if the gun or housing is in the way it renders. No arbitrary near plane "just in case". | enforced | `MagnifierLive.cs` (ScopeNear removed) |
| C-R3 | The picture the eye sees is the texture the lens samples; the lens is pointed at the scope camera's current target. | enforced | `Watch` -> `PointLensAt` |
| C-R4 | A scope camera is re-enabled if the game switches it off while its optic is equipped. | verified | run-012817, run-032416 |
| C-R5 | Scope cameras are cleared to black each frame, so no stale pixels survive at the housing edge. | enforced | `MagnifierLive.cs` clear flags |
| C-R6 | Anything the mod takes over (camera mask, layers, materials, parent, cursor) is restored exactly when VR stops. | enforced | `VREffects.cs`, `VRMenus.cs` mask restore |
| C-R7 | The reticle of a magnified collimator is visible through the magnifier. | **open** | red blob in only one scope dump; see PP-1 |

## VR lifecycle contracts

| ID | Contract | Status | Evidence |
|---|---|---|---|
| C-V1 | VR injects through the OpenXR runtime the player selected (SteamVR by default). | verified | run-011803: vr=True |
| C-V2 | Every controller profile the code relies on is requested before the OpenXR instance exists. | verified | Frame D-pad works |
| C-V3 | The mod never starts the game without the owner's consent. | enforced | owner instruction |
| C-V4 | A build is clean (0 errors) and deploys the complete DLL set (framework DLLs included). | enforced | `build.ps1` |
| C-V5| Per-frame work is capped and cached; no whole-scene scans every frame. | enforced | PRINCIPLES 12; `_logs` caps |
| C-V6 | Debug logging is throttled and capped; a probe never runs every frame. | enforced | `_logs++ < 40` pattern |

## Evidence contracts

| ID | Contract | Status | Evidence |
|---|---|---|---|
| C-E1 | Every fix is verified by the same instrument that showed the fault. | enforced | PRINCIPLES 11 |
| C-E2 | Documentation is not evidence: a README or comment never outranks a log. | enforced | PRINCIPLES 18 |
| C-E3 | A method with no caller is not a fix: a fix must have a reachable call site and a log from inside. | enforced | this session: `NearClip`, `LeftGripToggles` |
| C-E4 | UX-touching changes are validated with the owner first (3 yes/no questions per set). | enforced | `Input-Contracts.md` |
| C-E5 | One control per change, one change per build, with before/after values quoted. | enforced | `Input-Contracts.md` |
| C-E6 | A change that is questioned is reverted before a new one is proposed. | enforced | `Input-Contracts.md` |
