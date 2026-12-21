# System: Platform (XR bring-up, cameras, VR lifecycle)

Method: `il2cpp-reverse-engineering` skill. Evidence: journal, DEVLOG, code.

## Purpose
The game is a flat Unity 6 HDRP title. The mod runs it in stereo VR through OpenXR
inside IL2CPP: start XR, make the main camera stereo, keep the game's render pipeline
working per eye, and put everything back when VR stops (F4).

## Entry points / singletons
- `OpenXRBootstrap`: `StartVR`, `StopVR`, `Teardown`, `IsRunning` (F4 toggles).
- `OpenXRNative`: XR loader/initialization, `RenderMode` (MultiPass default).
- `XRFeature`, `XRPassLog`, `NvFoveation`, `ExtraCameras`, `GpuAudit`, `GpuSpikeWatch`.
- `VRDiagnostics` / `UiDiagnostics` / `LaptopDiagnostics`: the diagnostics mode.

## Type map
| Type | Role |
|---|---|
| `OpenXRBootstrap` | lifecycle owner: start/stop, camera setup, teardown |
| `OpenXRNative` | native XR calls and stereo render mode |
| `XRFeature` | XR input device feature reads (float/vector2) |
| `NvFoveation` | NVIDIA variable-rate-shading foveation |
| `ExtraCameras` | auxiliary cameras (scopes etc.) under VR |

## Data flow
```
F4 -> StartVR -> XR loader init -> main camera stereo (MultiPass) -> game renders per eye
F4 -> StopVR -> Teardown -> restore camera (aspect/projection/worldToCamera), mask, CXR
```

## Facts (with evidence)
- Game: Unity 6000.7.1f1, HDRP; BepInEx be.794 + LibCpp2IL built from Cpp2IL PR #636
  (metadata v112) - without it BepInEx rejects the patch (journal).
- SinglePassInstanced only draws the left eye in this game; MultiPass is the default.
- After leaving XR the game camera can keep the XR aspect and projection matrices:
  `ResetAspect()`, `ResetProjectionMatrix()`, `ResetWorldToCameraMatrix()` are now
  called after `Teardown()` (code, this session).
- `VRMenus` snapshots the camera culling mask while menus are open and restores it
  (`_maskSaved`/`_maskBefore`).

## Hypotheses (labelled)
- stopVR black-while-ADS is a leftover scope camera / render target or HDRP frame
  settings that no reset clears - would be proven by logging which camera renders
  black and its frame settings after stop.
- Dropped gun cannot be picked up: the interaction scan may not see it because of a
  layer or a hidden renderer - would be proven by the interact scan log naming it.

## Open questions
- Which HDRP frame settings keep the black view after stopVR while ADS?
- Why is a dropped gun not interactable?

## VR-required delta
Stereo camera, per-eye rendering, XR input, foveation, camera lifecycle restore on
stop. Everything else stays the game's.

## Verdicts
- MultiPass: kept (only stereo mode that draws both eyes).
- Camera mask snapshot/restore: kept.
- Reset* after teardown: kept (unverified in-game).
