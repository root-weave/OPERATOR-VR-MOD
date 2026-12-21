# System: Bench UI (weapon modding)

Method: `il2cpp-reverse-engineering` skill. Evidence: journal, UI-CONTRACT, runtime logs.

## Purpose
At the armory bench you modify a weapon: attach-point bubbles (one per mount),
Move/Cycle/Remove boxes (the cogwheel is Cycle) and drag/snap while a mod is held.
The game lays this out for a flat screen in screen-space coordinates.

## Entry points / singletons
- `WeaponAttachmentPlacementRig`: `Cam`, `OverlayCanvas`, `UiContent`,
  `SnapScreenPercent=8`, `FreeDragDepth=0.6`; exposes `SetCamera(Camera)`.
- `WeaponAttachmentPlacementController`: `held`, `slotMarkers`, `slotButtons`,
  `slotGears`, `compatibleRails`, `snapRail/snapSlot/snapValid`, `LateUpdate`,
  `CoveredByScreen(Vector3)`.
- `AttachmentControls`: Move/Cycle/Remove buttons with their own `rail`, `rect`,
  `baseScale`, own `LateUpdate`.

## Type map
| Type | Role |
|---|---|
| `WeaponAttachmentPlacementController` | owns markers/buttons/gears and snapping |
| `AttachmentControls` | owns the move/cycle/remove cluster |
| `WeaponAttachmentSlot` | a rail/mount on the weapon; bubbles belong to it |
| `WeaponAttachmentPlacementRig` | camera + canvas + content for the mod screen |

## Data flow
```
game: weapon + rails -> controller lays out bubbles/boxes in screen space -> canvas
us:   postfix after the game's LateUpdate -> each marker/box moved onto its rail
      (world position), sized in metres, alpha lifted for readability
```

## Spaces and owners (UI only)
- Mod screen canvas: `SVR` after conversion (panel camera is its event camera).
- Bubbles/boxes: `S3D` display objects anchored to weapon rails by us.
- Click logic: game-owned (`EventSystem` + pointer position from `VRPointer`).

## Mutations and takeovers
| Mutation | Verdict | Restore |
|---|---|---|
| `img.rectTransform.position = rail.position` (markers) | VR-required (game clusters them in VR) | `Restore` scope |
| Box/gear world width forced (1.75-2 cm) | VR-required (flat sizes are mm on the panel) | `Restore` scope |
| Alpha lifted 0.38 -> 0.6, hover 0.9 | VR-required (readability) | `Restore` scope |
| Inactive cogwheel switched on while cluster shown | VR-required UX (game leaves it inactive) | switched back off |

## Facts (with evidence)
- Native attach marker: 16 px wide on the 3840-px canvas (`w=21.333` at CanvasScaler
  1.333), alpha 0.9 flat (journal 2026-12-19).
- The game writes `WorldToScreenPoint(...)` into marker world positions (x, y, z=distance).
- The old pre-V10 legacy UI was analysed for weeks before the V10 system was found
  (post-mortem #2).

## Hypotheses (labelled)
- Only a subset of bubbles shows because several markers share one rail and are drawn
  at the same point, or because their graphics are inactive before we position them -
  would be proven by the `[Pointer] Mount markers/boxes shown at the weapon` count vs
  `slotMarkers.Count` per rail.
- The cogwheel stays missing because its GameObject's parent is inactive, not the
  button itself - the log would say `Box '<name>': its object is inactive (parent off?)`.

## Open questions
- Why does the cursor miss boxes by 5-10% while the bubbles are correct?
- How does the mod list scroll (wheel) in the game's UI, and can we inject it?

## VR-required delta
World-anchored bubbles and boxes at real mounts, metric sizing, readability alpha,
panel-space conversion. The game's flat layout is the specification; only the
presentation is changed.

## Verdicts
- Own position at the rail: kept.
- Drag-to-rotate on the bench: kept (`IsPointerOverGameObject` postfix).
- Scroll wheel: open - not implemented.
