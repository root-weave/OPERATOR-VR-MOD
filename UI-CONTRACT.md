# UI-CONTRACT

The single reference for how UI crosses between flat screen, world and VR in this
mod. No UI change is made before its row exists here.

## The rule

Every UI object belongs to exactly one space, and each space has exactly one owner
for position, one for visibility and one for input.

| Space | Meaning | Position owner | Input |
|---|---|---|---|
| `S2D` | flat screen (canvas units) | the game's layout | game EventSystem |
| `S3D` | world-attached (chest, head, bench, wall) | the object it is parented to | game raycast / our pointer |
| `SVR` | our VR panel | `VRMenus` (Head or Bench anchor) | `VRPointer` |

Classification is per **root canvas**; nested canvases inherit the root's space and
event camera.

## Owners are per level

`Component.enabled`, `GameObject.SetActive`, `Renderer.forceRenderingOff`,
`Canvas.worldCamera`, `Transform.parent/localScale`, `Camera.cullingMask` and HDRP
frame settings are different owners. The register tracks them separately.

## Takeover register (restore contract)

Every mutation of game state is registered in a `Restore` scope and returns the
*original* value. Static audit of the codebase (2026-12-20):

| Kind | Sites |
|---|---|
| `forceRenderingOff` | 24 |
| component / canvas `.enabled` | 50 |
| `worldCamera` | 8 |
| `layer` | 17 |
| `SetParent` | 41 |
| `localScale` | 44 |
| `Cursor.lockState` | 5 |
| `cullingMask` | 10 |
| HDRP frame settings | 69 |
| `sortingOrder` | 6 |

## Invariants (asserted at runtime in Diagnostics mode)

- **I1** a canvas is in exactly one list (converted XOR skipped).
- **I2** every converted canvas has exactly one event camera and one position owner.
- **I3** exactly one raycaster is enabled - the targeted canvas's.
- **I4** the camera that maps the mouse is the camera that raycasts (round-trip < 0.1 px).
- **I5** every takeover has a matching restore; no unrestored count.

Violations log as `[UI] INVARIANT I<n> broken by '<object>': <detail>`.

## Known issue map
| Issue | Rule broken | State | Principle |
|---|---|---|---|
| Bench bubbles clumped | position owner (trusted the game's clustered VR projection) | fixed: own position at the rail | 15 |
| Box / cogwheel sizing, click misses | owner + I3 | in progress | 15 |
| Cursor misalignment, WASD drift | I4 | in progress | 1,15 |
| NVG tubes / ECOTI offset, aim dragging the device | S3D device: rigid to head, held every frame | mount done, ECOTI open | 20,24 |
| NVG variants cycling | singular identity | suppression re-asserted | 5,15 |
| NVG reticles missing | layer takeover (layer 16 not in the camera mask) | fixed | 20 |
| IR laser / reticles missing | draw-order takeover (pass layer masks) | mask widened, stencil toggle available | 20,24 |
| Magnifier active when flipped down | owner (always-live bypassed the flip check) | fixed | 24 |
| ATAK | - | S3D, game-owned: works natively out of the box - the mod only reads it, never manages its canvases or housing (principle 20/21) | 20,21 |
| stopVR grey world / flat loadout black | I5 | instrumented, open | 15 |
| Infil screen not shown | owner | floating as a panel | 15 |
| ESC menu size | SVR angular-size rule | boosted | 17 |

## Labelled hypotheses (not facts)

- The ATAK screen appearing upside down is probably the chest/phone rotation being
  inherited; not yet observed with the head-yaw fix.
- The ATAK housing being invisible is probably BodyHider hiding it as gear; the log
  shows `Tablet hidden ... (0 screen canvases)`.

## Process

1. Classify the object (space + owners) and add its row.
2. Change only what the row says.
3. Verify with the same log or capture that found the problem.
4. Update the row if reality differs - this document is the memory.

## Process (per principle)

Each change is classified by the principles that govern it. When a change conflicts
with a principle, the change is wrong. Principles are reviewed before every
significant change, and the principle numbers are recorded in the journal entry.
