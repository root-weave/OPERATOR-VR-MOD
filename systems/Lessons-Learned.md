# Lessons Learned

Each lesson is one failure, its root cause, the rule it produced, and where the rule now
lives. A lesson is only learned when it is written down and enforced somewhere.

Companions: `systems/Contracts.md`, `PRINCIPLES.md`, `systems/Knowledge-Index.md`,
`POST-MORTEM-1.6.0.md`.

Legend: **Kind** - process / code / evidence / tooling.

## 1.6.0 session

| ID | Lesson | Kind | Root cause | Rule now | Lives in |
|---|---|---|---|---|---|
| L-1 | A method with no caller is not a fix. | code | `MagnifierLive.NearClip` was written, logged and documented, but nothing called it; the 30 cm plane was never applied. | Grep for the call site (or add one) and log from inside the method before claiming a fix. | `Input-Contracts.md`, C-E3 |
| L-2 | Verify a branch is reachable before tuning it. | code | `LeftGripToggles` sat in a branch `LeftGrip` never takes; the foregrip toggle looked implemented but never ran. | Trace the actual call path, not the intended one. | `Input-Contracts.md` |
| L-3 | Don't invent a plane "just in case". | code | The near plane was added to hide the gun, but it also culled anything close - including a reticle in front of the magnifier. | Physical truth: things in the way render. Remove a guard that changes what is shown unless it has a named mechanism. | C-R2, PRINCIPLES 19 |
| L-4 | Follow the data path end to end before touching an optic. | code | We changed masks and near planes while the real question - which camera draws the reticle, and which texture the lens samples - was unmapped. | Map producer -> render target -> consumer for every visual before a fix. | C-R3, `Knowledge-Index.md` |
| L-5 | Never overwrite an output another system owns without knowing its producer. | code | `PointLensAt` repoints any square RenderTexture in the lens material to the scope camera's target; if the game composites the reticle into that texture later, the repoint discards it. | Identify who writes a texture before taking it over; restore it. | C-R6, K-005 |
| L-6 | Config is state, not defaults. | tooling | BepInEx keeps existing cfg values, so a default change silently did nothing until the cfg was edited by hand. | Back up the cfg, edit it explicitly, and say which keys changed. | C-I8 |
| L-7 | A running game blocks the build. | tooling | The DLL copy fails while `OPERATOR.exe` holds it. | Close the game first (`CloseMainWindow`), then build. | `build.ps1` flow |
| L-8 | A black scope dump means "the render target has no content", not "the camera didn't render". | evidence | We clear scope cameras to black; a black PNG only proves nothing was drawn on top of the clear. | Read a dump together with the camera state (enabled, target, mask), never alone. | C-R5, K-004 |
| L-9 | Delegate only when the delegate is available. | tooling | The exploration subagent ended on a usage limit; the work had to be done in-session. | Check the result; do the work directly when a delegate fails. | this session |
| L-10 | Measure the thing the owner can see, and let the owner report the headset. | evidence | We burned turns scanning pixels when the owner already knew the images were null. | Ask, then instrument only what the owner cannot observe. | C-E4 |
| L-11 | One control per change; revert first on a complaint. | process | Wholesale remaps broke working controls while fixing others. | Quote before/after, list every changed binding, revert before re-proposing. | C-E5, C-E6 |
| L-12 | Docs are part of done. | process | README stayed stale for a whole release cycle; `docs-check` warns about exactly this. | Update the docs and the journal in the same change as the code. | `docs-check.ps1` |
| L-13 | A capture without a trace can't confirm a feature. | evidence | The zoom layer left no log line, so a passing run proved nothing about it. | Every new mechanics gets one throttled log line. | C-V6 |

## Standing lessons (kept from earlier sessions)

| ID | Lesson | Lives in |
|---|---|---|
| S-1 | Revert first when the owner questions a change. | `Input-Contracts.md` |
| S-2 | Instrument once, then cut (PRINCIPLES 15). | `PRINCIPLES.md` |
| S-3 | Prove it with the same instrument (PRINCIPLES 11). | `PRINCIPLES.md` |
| S-4 | The unmodified game is the specification (PRINCIPLES 20). | `PRINCIPLES.md` |
