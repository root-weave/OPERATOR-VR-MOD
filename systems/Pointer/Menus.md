# System: Pointer / Menus

Method: `il2cpp-reverse-engineering` skill. Evidence: journal, UI-CONTRACT, runtime logs.

## Purpose
The game is driven by a mouse cursor and screen-space canvases. In VR, the cursor
must be driven by the controller ray, and flat canvases must become readable world
panels - without the game noticing that its UI moved.

## Entry points / singletons
- `VRPointer` (MonoBehaviour): maps the VR ray onto the targeted panel, writes the
  game cursor position; Harmony patches on `EventSystem.IsPointerOverGameObject`,
  `WeaponAttachmentPlacementController.LateUpdate`, `AttachmentControls.LateUpdate`.
- `VRMenus` (MonoBehaviour): converts overlay canvases to world-space panels
  (Head or Bench anchor), owns `worldCamera` and the camera `cullingMask` while
  menus are open (`_maskSaved` / `_maskBefore`, restored on close and on VR stop).
- `EventSystem` / `GraphicRaycaster`: the game's own click dispatch (we only feed
  position and pointer-over).

## Type map
| Type | Role |
|---|---|
| `VRPointer` | ray -> panel -> viewport -> mouse position; hover/click mapping |
| `VRMenus` | canvas space conversion, panel placement, mask ownership |
| `ModPlacementCanvas` | the bench's mod screen canvas (target) |
| `WeaponAttachmentPlacementRig` | exposes `SetCamera(Camera)` - we point it at the panel camera |
| `GraphicRaycaster` | per-canvas raycast registry (I3: only the targeted one enabled) |
| `EventSystem` | input dispatch owner |

## Data flow
```
controller ray -> VRPointer -> panel plane intersection -> viewport (nx, ny)
nx, ny -> game cursor position -> game EventSystem -> GraphicRaycaster -> buttons
VRMenus: canvas renderMode/worldCamera/position -> our panel; mask snapshot -> restore
```

## Spaces and owners (UI only)
- Game menus/laptops/ATAK: `S2D`/`S3D` - game-owned; we only read.
- Our converted panels: `SVR` - position owned by `VRMenus`, input by `VRPointer`.
- Invariants I1-I5 from `UI-CONTRACT.md` (one space per canvas, one event camera,
  one enabled raycaster, camera mapping round-trips, every takeover restores).

## Mutations and takeovers
| Mutation | Verdict | Restore |
|---|---|---|
| Convert overlay canvas -> world space, set `worldCamera` | VR-required | original mode, camera, parent, transform |
| Culling mask change while menus open | VR-required | snapshot in `VRMenus`, restored on close and stop |
| Cursor lock/visibility forced while driving a menu | VR-required | original lock state and visibility |
| Reposition bench bubbles/boxes at rail transforms | VR-required (game clusters them in VR) | `Restore` scope |

## Facts (with evidence)
- Cursor lock toggling by the game confined and rescaled the mouse per screen; fixing
  it required forcing `Cursor.lockState = None` while a menu is driven (journal).
- The equipment inventory keeps the cursor locked while open and its canvas reports
  `selectable=False graphic=False`; the exemption covers Inventory, Gear Bench,
  Character Modding, PlayMenu (journal).
- Two projections fought over the same point (panel camera vs game camera): clicks
  now use the panel camera everywhere and the rig camera is set to the same (journal).
- The laptop was targeting correctly; the inventory stole the target earlier (journal).

## Hypotheses (labelled)
- Cursor 5-10% mismatch on the bench is a residual projection/scale difference between
  the panel camera and the game's raycast camera - would be proven by an I4 round-trip
  log > 0.1 px naming the two cameras.
- Scroll wheel is dead because the game's input module reads the mouse wheel, which we
  never inject - would be proven by identifying the input module and its scroll path.

## Open questions
- Which input module does the game use (legacy `StandaloneInputModule` or Input System)?
- Where is the remaining bench cursor offset introduced?

## VR-required delta
Head-locked reading distance, world-space panelisation, pointer-driven cursor, cursor
lock exemption, camera mask ownership while panels are open.

## Verdicts
- Panel camera as the single click projection: kept (one source of truth).
- Bench bubble repositioning: kept (own position at the rail).
- Scroll wheel injection: not implemented - needs the input module identified first.
