# U²VR Core boundary

`U2VR.Core` is the game-agnostic half of U²VR. It may reference Unity engine modules,
HDRP/URP, OpenXR, the Input System, BepInEx and Il2CppInterop.

It must never reference `Assembly-CSharp`, `Assembly-CSharp-firstpass`, or any
game-specific assembly or type. Game-specific knowledge lives in an adapter
(e.g. `U2VR.Adapters.Operator`) and reaches Core only through the contracts.

Run `.\check-boundary.ps1` from this folder, or from the repo root:

```powershell
powershell -File U2VR\check-boundary.ps1
```

The check fails on a game reference in the Core project file or a game identifier
in Core source. It is deliberately dumb and grep-based: a boundary that needs a
clever check is not a boundary.
