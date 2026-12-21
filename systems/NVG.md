# System: Night Vision (NVG / NODs / ECOTI)

Method: `il2cpp-reverse-engineering` skill. Evidence: journal, UI-CONTRACT, runtime logs.

## Purpose
Night-vision goggles worn on the head: the game amplifies the IR scene, draws IR-only
objects (lasers, illuminators, reticles), composites through the lens shader, and
shows it on the lens meshes. An ECOTI thermal clip-on adds a thermal layer. In flat
mode the game narrows the FOV so the lenses fill the view - impossible in VR.

## Entry points / singletons
- `PlayerNetworking.nvgsOn` (goggles state), `Camera.main` (game camera).
- `NVGs` roots (several variants; one under `Cinemachine Camera`, one under `GAME CAMERA`).
- The `NVG PASS` custom-pass volume: `NVG IR Aperture`, `IR OBJECTS`, `NVG World Motion Vectors`,
  `NVG Reticle Bloom`, `NVG IR Laser Bloom` (BeforePostProcess), `NVGAutogate` (BeforeTransparent),
  `NVGGrain` (AfterPostProcess).

## Type map
| Type | Role |
|---|---|
| `NvgLensFollower` | drives the lens renderers (`LensRenderers`, `NumLenses`, `LensRadius`) |
| `NvgLensStencilCustomPass` | aperture mask (`material`, `stencilShader`) |
| `NvgIrLaserBloomCustomPass` | IR laser glow |
| `NvgReticleBloomCustomPass` | reticle glow |
| `NvgLensMotionVectorsRestorePass` | motion vectors for the lens |
| `NVGAutogateCustomPass` | gain per tube |
| `NVGGrainCustomPass` | grain |
| `HWSReticleBrightness` | day + NVG reticle renderers and brightness |
| `EcotiController` | ECOTI display mode/settings/material bindings |
| `EcotiLensCoverage` | ECOTI capture: `Draw { Renderer renderer; int submesh }`, `material`, `coverage` (NOT exposed to managed code) |
| `EcotiThermalSource`, `EcotiThermalCapturePass`, `EcotiSensorPrepass` | thermal sources and capture |

## Data flow
```
game camera -> IR passes (IR OBJECTS draws IR devices by layer; bloom/gain/grain)
           -> NVG IR Aperture (stencil limits to lens)
           -> lens material 'RealisticNVG 2' (floats only - samples a global image)
           -> lens meshes -> eyes
ECOTI: thermal sources -> capture pass -> lens coverage -> display material -> seam on screen
Reticles: layer 16 renderers -> main camera (only if layer in mask)
```

## Spaces and owners
- Goggle housing + lenses: **S3D worn** - rigid to the head.
- Lens image: **S2D capture** read by the lens shader.
- Reticles: layer 16, game-owned.
- ECOTI seam: game-owned viewport, offset from the tube window.

## Mutations and takeovers
| Mutation | Verdict | Restore |
|---|---|---|
| Reparent NVGs under head mount, keep authored pose | VR-required | original parent + pose |
| Freeze `NvgLensFollower` | VR-required (device cannot move with aim) | re-enable |
| Move NVG reticle renderers to the on-top layer | kept (layer 16 is shared with IR objects, which must stay naked-eye invisible) | MenusOnTop.Release |
| Add layer 16 to camera mask | **reverted** - made IR objects naked-eye visible | - |
| Widen `IR OBJECTS` layer mask | **reverted** - incidental, unproven; flat works with the original | - |
| `NvgStencilPass` toggle | config, default true (diagnostic) | - |

## Facts (with evidence)
- The lens material has no texture properties - the image is a global (log dump).
- The pano exposes 3 lenses but only 1 renderer per follower (log).
- All NVG passes are enabled in VR when goggles are on (log).
- The goggles are authored under `Cinemachine Camera` (log).
- The NVG reticle sits on layer 16; the camera mask `0x5CEF3F` excludes it (bind log + mask).
- IR laser: invisible naked-eye (pass), invisible through goggles (fail) - 2026-12-21 test.
- NVG mount tracking is correct and independent of arms (pass).

## Hypotheses (labelled)
- IR laser invisibility is upstream of the lens (IR OBJECTS layer/material) - would be proven by the IR device inventory naming it with an IR material.
- Freezing the followers may have emptied the static lens registry the passes read (`NvgLensFollower.ActiveLensRenderers`, `LensWorldCenters`, `HasActiveLenses`, `s_driver`) or closed `NvgViewGate` - would be proven by the `[NVG] Registry:` probe (added 2026-12-21) showing empty/closed while worn vs populated/closed vs open natively.
- The ECOTI oval offset comes from a flat-screen viewport - would be proven by an exposed viewport/info field difference.
- The first-frame native housing is the game's own variant before suppression re-asserts.

## Open questions
- Why does one tube show noise while another shows the image?
- Do `EcotiSensorPrepass.info` (Vector4[]) or `ScaleId` encode the seam rect?
- Which layer are the IR devices on, and what shader do they use?

## VR-required delta
Head-lock the device (the game parents it to the aim camera); stop lens animation (aim-driven); keep reticles visible without exposing the IR layer; the FOV narrowing cannot exist.

## Verdicts
- Mount + solution: kept (head-relative, physical).
- Follower freeze: kept.
- Reticle layer move: kept (unverified in-game).
- Layer-16 mask and IR mask widening: reverted.
- ATAK: out of scope - game-owned, works natively.

## Functional / cosmetic split (designed 2026-12-21)
- Functional set (never moved, frozen, scaled or restyled): lens renderers from NvgLensFollower.LensRenderers, the followers, the aperture stencil, the IR passes. Verdict: VR-required delta is NONE for this set - it must behave exactly as flat.
- Cosmetic set (ours to style): every other renderer under the NVGs roots - housing, frames, straps, covers. Head-lock and scale apply only here.
- Why: moving functional geometry breaks the link between the lens position and the game's screen-space IR composite - that is why the native NVG shows the IR laser and ours did not.
- Status: queued - implement with a matching in-game verification (bubbles/IR laser visible, housing sized as preferred).
