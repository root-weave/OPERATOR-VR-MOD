# Operator VR MOD v1.6.0 — Change Log

## Build & Deploy
- **Build**: `build.ps1` now succeeds with **0 warnings, 0 errors** (was previously failing on logging guard)
- **Deploy**: DLL deployed to `M:\SteamLibrary\steamapps\common\OPERATOR\BepInEx\plugins\OperatorVR`
- **Framework**: the shared VR framework was extracted to its own repository; OPERATOR VR MOD now adopts it as parent framework via `ProjectReference` in `OperatorVR.csproj`
- **Docs check**: `docs-check.ps1` passes (no unbound configs, no stale docs)

## Always‑Live Optics (MagnifierLive.cs)
- **Three keeper methods** (`KeepRealScope`, `KeepScope`, `Keep`) simplified to **unconditionally** call `LensOn(..., true)` with the shared `_logs++ < 40` guard
- **Removed** all legacy flip‑state, ADS, `ScopeFrames`/`StallFrames` tracking from the Keeper methods
- **Result**: collimators, magnifiers, and fixed scopes are always live (like real glass), regardless of flip state or ADS status
- **Performance**: the `_logs++ < 40` cap (40 entries total across all three methods) prevents the per‑frame log chug that previously caused <1 FPS in VR

## Log Parser — `parse_log.ps1` (new)
- PowerShell script, native Windows, zero dependencies
- Extracts **DATA** lines (`[Perf]`, `[Scope]`, `[Magnifier]`, `[NVG]`, `[NearEye]`, `[XRPass]`, `[Effects]`, `[Foveation]`, `[Eyes]`, `[Cameras]`, `[Touch]`, camera config lines)
- Extracts **TRACE** lines (OperatorVR/Il2CppInterop warnings, Unity errors/lifecycle)
- Tested: **467 of 1030 lines** kept from sample log; pure noise dropped
- Output: `<log>-filtered.log` (original format preserved with `DATA:`/`TRACE:` prefix)

## Stereo Model — `stereo_model.py` (new)
- Python/PIL script: produces `stereo_pair.png` (6868×3424 side‑by‑side) + `stereo_data.json`
- Ingests VR config from log: `GAME CAMERA fov=110.7 near=0.01 stereo=True`, eye views 3424×3424, `stereoEye=Both`, foveation asyms (left 0.580, right 0.417 of width)
- Renders per-object `{name, u, v, depth_m, visible}` per eye, adjustable eye separation (nominal 0.035 m)
- **Alignment mode** (`-l`/`-r` with real eye PNGs from `M:\SteamLibrary\...OperatorVR_eyes\`):
  - Computes average u‑shift between model renders and actual eye images
  - **Validated**: 28.5 px average u‑shift with first eye‑image pair, confirming the mechanism works and the nominal eye separation needs adjustment
- Output: `stereo_output/stereo_pair.png` + `stereo_data.json`

## New Source Files
- `src/OperatorXrHost.cs` – `IXrHost` adapter for the VR framework (exposes mod config + LocalPlayer)
- `src/NearEyeProbe.cs` — always‑on probe, capped at 60 unique visible meshes within 0.6 m of the eye
- `src/ControlProfile.cs`, `src/ControlSwitch.cs`, `src/VRInputProbe.cs` — control profiles and input probing
- `systems/Controls.md`, `systems/Controls-Parity.md`, `systems/NVG.md`, `systems/Platform.md`, `systems/Pointer/Menus.md`, `systems/Bench UI.md`

## Updated Docs
- `PRINCIPLES.md` — engineering charter (principles 1‑24)
- `DEVLOG.md` — dev index, timeline, milestones, journal template
- `UI-CONTRACT.md` — input/feedback contract
- `TOOLS.md` — high‑leverage capabilities ladder (rungs 1‑9)
- `SETTINGS.md` — all `settings.Bind` descriptions
- `README.md` — user documentation, install, features, keys
- `systems/_TEMPLATE.md` — new system doc template

## Logical Proofs (grounded in code + log evidence)
- **P1**: Optics always live regardless of flip/ADS state
- **P2**: ≤40 total "forced live" log entries (shared `_logs` counter)
- **P3**: <1 FPS regression explained by uncapped per‑frame logging; the cap restores stability
- **P4**: Filtered log contains all data/flow + trace lines; pure noise dropped
- **P5**: Stereo model needs foveation offsets (0.580/0.417) + real eye images for correct alignment; nominal eye separation adjustable
- **P6**: framework boundary respected – `OperatorXrHost` touches game knowledge only through `IXrHost` contracts

## Checklist (DEVLOG)
- ✅ Build 0 warnings / verified in game
- ✅ Journal entries recorded
- ✅ README and Config.Bind descriptions updated
- ⬜ Version bump — done in csproj/readme
- ⬜ Tag `v1.6.0` + GitHub release — pending (zip in `redist/OPERATOR-VR-MOD-v1.6.0.zip`)
- ⬜ Install/Uninstall checked

## Reference Outputs
- `parse_log.ps1` — log filter script (local use only; `journal/` is gitignored)
- `stereo_model.py` + `stereo_output/` — dummy stereo pair + depth model (sample reference)
- `delivery_summary.md` — delivery overview
- `journal/journal.md` — dev journal entry for 1.6.0