# System: <name>

One file per game system we mod. The dossier is the memory - not the conversation.
Method: see the `il2cpp-reverse-engineering` skill.

## Purpose
What the system does in the unmodified game (the specification).

## Entry points / singletons
MonoBehaviours in the scene, static singletons, Update/LateUpdate owners, patchable methods.

## Type map
| Type | Role |
|---|---|

## Data flow
Who produces, who consumes, who owns position/visibility/input.

## Spaces and owners (UI only)
S2D / S3D / SVR per root; position, visibility, input, draw-order owners.

## Mutations and takeovers
| Mutation | Verdict (VR-required / incidental / unknown) | Restore |
|---|---|---|

## Facts (with evidence)
- Fact - evidence: log line / capture / interop member.

## Hypotheses (labelled)
- Hypothesis - would be proven by: ...

## Open questions
- ...

## VR-required delta
What VR changes about this system and why (head pose, stereo, input, camera=view, FOV).

## Verdicts
Kept / reverted / config-gated, with the reason.
