# Post-mortem - OPERATOR VR MOD v1.6.0

Category: feature release (VR control overhaul, optics, tooling).
Status: shipped to the game folder; release tag pending.
Companions: `systems/Contracts.md`, `systems/Lessons-Learned.md`,
`systems/Knowledge-Index.md`, `PRINCIPLES.md`.

## Summary

1.6.0 makes OPERATOR playable in PC VR with a full controller map, always-live
optics that follow real-life physics, a continuous zoom layer, and a harness that
iterates against real VR runs. Most systems are verified in runs. One contract is
open: the collimator reticle is not reliably visible through the magnifier (C-R7).

## What shipped

| Area | Outcome |
|---|---|
| VR injection | SteamVR/OpenXR; Steam Frame controller profile requested before the instance. |
| Controls | No-double-bind map; D-pad slots, LeftBumper layer, X tap/double/hold, foregrip toggle, recenter chord. |
| Zoom | RightBumper + right stick drives the game's own zoom path. |
| Optics | Always live; black-cleared scope cameras; camera re-enable; no arbitrary near plane; magnifier stays lit when flipped aside. |
| Tooling | Harness, log parser, stereo model, scope dumps, docs-check. |
| Docs | README rewritten (patchnotes, controls guide, AI disclosure), contracts, lessons, knowledge index, this post-mortem. |

## What went well

- **The owner in the loop.** Every uncertain control design was checked in sets of
  three yes/no questions; the zoom design was confirmed ("perfect").
- **The harness.** Real VR runs with captured BepInEx logs turned guesses into facts
  (D-pad slots, X gestures, magnifier flip state).
- **Surgical inputs.** The no-double-bind rule and the "revert first" discipline kept
  working controls working.
- **The Frame D-pad root cause.** Requesting the interaction profile before the
  OpenXR instance fixed a dead D-pad at the correct layer.

## What went wrong

| # | Problem | Impact |
|---|---|---|
| 1 | Two "fixes" were dead code (`NearClip` had no caller; `LeftGripToggles` was unreachable). | Wasted runs; false confidence. |
| 2 | The 30 cm near plane was added "just in case" and could cull what the eye should see. | Wrong model; removed. |
| 3 | The collimator reticle was investigated before the data path (camera -> RT -> lens) was mapped. | The open contract C-R7 remains. |
| 4 | `PointLensAt` repoints a game-owned texture without knowing its producer. | Possible cause of the missing reticle (HYP-2). |
| 5 | The README stayed stale for the whole cycle. | Docs drift; fixed late. |
| 6 | Config defaults silently did nothing on an existing install. | Confusion; explicit cfg edits + backups now. |
| 7 | A capture without a log line proved nothing about the zoom layer. | Had to rely on the owner's report. |
| 8 | Time spent on pixel scans the owner did not want. | Focus lost; stopped. |

## Root causes

1. **Fix applied at the wrong layer.** Symptoms were patched before the mechanism was
   mapped. (L-1, L-2, L-4)
2. **No end-to-end data-flow ownership.** No document said who produces the scope
   texture and who consumes it. (L-4, L-5)
3. **Docs not part of done.** (L-12)
4. **External state treated as defaults.** (L-6)

## Actions

| Action | Owner | Status |
|---|---|---|
| Contracts registry (`Contracts.md`) | team | done this change |
| Lessons + knowledge index cross-linked | team | done this change |
| Reopen C-R7 only with a data-flow instrument (reticle layer/parent, RT producers) | owner decides | open |
| Zip + tag `v1.6.0` | owner | pending |
| NVG polish, bench modding | owner | open |

## Open items

- C-R7: collimator reticle through the magnifier. Next instrument: log, per scope RT,
  every writer (camera and custom passes) and the reticle's layer, parent and distance
  from the scope camera.
- NVG in VR (lens image, alignment).
- Weapon bench modding jank.

## Verdict

A good release with one honest gap and a set of rules that now make the gap cheaper
to close. The recurring failure was not knowing the mechanism before cutting; the
remedy is the mapping discipline recorded in L-4 and C-R3.
