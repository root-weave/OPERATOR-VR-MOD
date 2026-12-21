# OperatorVR dev index

Dev-only file: it is never packed into the release zip. It tracks our builds,
the milestones, and the index for the next release.

## Baseline (revert point)
- Tag: `baseline-1.5.0` (points at the last committed release state, fda5e84)
- Revert: `git checkout baseline-1.5.0`
- Working branch: `main`
- Note: the working tree can be ahead of the tag (uncommitted work is not in a tag).

## Build timeline
| Date | Version | Milestone | Status |
|---|---|---|---|
| 12/18/2026 | fork of 1.3/1.4 | start on Unity 6.7 | baseline |
| 12/19/2026 | 1.5.0 | injection fix, V10 bench UI, laptop hybrid, controls, tooling | baseline |
| 12/20/2026 | 1.6.0 (proposed) | immersive NVG (solved mount, lens holding, ECOTI) | current |
| 12/21/2026 | UnframeVR 0.1 | Core extracted to its own repo (UnframeVR); OPERATOR is its first adapter | in progress |

## Next release (1.6.0) - table of contents
- [ ] README: rewrite the NVG changelog (the "Dummy overlay" lines are stale)
- [ ] version bump: Plugin.cs, OperatorVR.csproj, README.md, install.bat, redist.ps1
- [ ] install.bat / uninstall.bat checked
- [ ] redist zip: `dist\OPERATOR-VR-MOD-v1.6.0.zip`
- [ ] tag `v1.6.0` + GitHub release (attach the zip)
- [ ] journal entry

## Milestones
- Unity 6.7 support (BepInEx be.794 + LibCpp2IL from Cpp2IL PR #636, metadata v112)
- Injector fixed: every component and Harmony patch loads
- V10 weapon bench UI adapted (rig camera seam, held mod, bubbles, boxes)
- Mission laptop hybrid + infil panel
- Immersive NVG system (head mount solve, lens holding, ECOTI inventory)
- Controls: hysteresis, haptic vocabulary, edge buffering, forced keyboard/mouse
- Tooling: journal, PRINCIPLES.md, universal build scripts, one-step release zip

## Index
- `journal\journal.md` - running findings and post-mortems
- `PRINCIPLES.md` - engineering charter
- `README.md` - user documentation
- `dist\` - release artifacts (gitignored)

## Definition of done (per milestone)
- [ ] Builds with 0 warnings
- [ ] Verified in game (or explicitly marked unverified)
- [ ] DEVLOG timeline row updated
- [ ] Journal entry written (Context / Evidence / Change / Verified / Next)
- [ ] README and the matching Config.Bind description updated if user-facing
- [ ] Release checklist ticked when it closed a release item

## Milestone naming
Each milestone gets one stable name, used in DEVLOG, the journal, README and the
commit message (e.g. `NVG-immersive-mount`), so the history is greppable across all docs.

## Journal entry template
```
### <date> - <milestone name>
- Context: what was being done
- Principle(s): <comma-separated principle numbers>
- Evidence: the log line / capture / measurement that drove it
- Change: what changed
- Verified: in game / unverified
- Next: the next step
```

## Drift check
`docs-check.ps1` runs at the end of every build (warn only):
- FAIL: a config field declared but never bound, or no DEVLOG row for the current version
- WARN: stale keys in the game cfg, settings missing from the README, source newer than the newest journal log

## Refactor queue (shared primitives - adopt with functional work, not blind batches)
- [x] Log.Once / Log.Rate primitive (src\Log.cs), adopted in NightVision + VRPointer
- [x] Restore scope primitive (src\Restore.cs), adopted in NightVision suppression
- [ ] Restore in LaptopPanel / VRMenus / WeaponBench (when next touched)
- [ ] ScanCache for throttled scene lookups (only where a file is being changed anyway)
- [ ] Patch.Apply wrapper for the Harmony registrations
- [ ] ViewAuthority - the single camera decision point (do last)
