# High-leverage capabilities

Before investigating or fixing anything, walk this ladder and use the cheapest
powerful capability that is available. *Not* using an available cheap capability is
a decision that must be justified.

| Rung | Capability | Cost | Power | Risk | Use when |
|---|---|---|---|---|---|
| 1 | Read live game state through interop (typed fields, `FindObjectsByType`) | free | high | none | always - it is what the game actually is |
| 2 | Metadata introspection (`ilspycmd` / Cecil over `BepInBe\interop`) | cheap | high | none | before touching an unfamiliar system |
| 3 | Upstream search (GitHub PRs, issues, docs) | cheap | high | none | binary/tool compatibility questions |
| 4 | Harmony observe (prefix/postfix reading inputs and outputs) | cheap | very high | low | the mechanism is unknown |
| 5 | Automatic state dumps to JSON | cheap | very high | none | comparing states, indexing over time |
| 6 | Eye / screen captures (F3) | cheap | high | none | visual questions |
| 7 | Live command console (Quantum Console, `QFSW.QC` - present in this game, `~` in game) | free | extreme | medium: runs arbitrary managed code | when you want to poke it yourself |
| 7a | Console adapter (inject / read via file bridge or direct memory) | cheap | high | low: setup cost | when you want structured data without in-game typing |
| 8 | Full decompile (Cpp2IL / Il2CppDumper method bodies) | cheap | high | none | intent still unclear after 2-4 |
| 9 | Raw memory read (`ReadProcessMemory` + metadata offsets) | high | extreme | high: crashes | last resort only |

## Rituals

1. **Name the rung.** Every investigation starts with: which rung am I on, and why
   not a cheaper, more powerful one?
2. **Inventory.** Available capabilities are listed below and in `DEVLOG.md`;
   update them when one is discovered.
3. **Unavailable is a fact.** If a rung is unavailable, record why in the dossier.
4. **Escalate, never skip downward.** If a rung fails, move to the next; never go
   back to guessing.
5. **Measure as a set.** Design your measurement set before the run: decide all
   probes (log counters, captures, console commands, state dumps) you need to
   answer the question, capture them in a single play session, and read the
   combined data. Don't add one probe per guess, and don't re-run what a good
   measurement set already told you. Good measurement sets are cheap to keep
   and expensive to keep adding: measure once, cut twice.
6. **No manual busywork.** Measurements are automatic: the user plays normally
   and the instruments report. The user never types commands or writes logs for
   the mod (unless using a console adapter, which is a deliberate setup choice).

## This project's inventory (2026-12-21)

- Interop assemblies: generated and current (`BepInBe\interop`, 210 assemblies).
- Quantum Console: `QFSW.QC` / `QFSW.QC.UI` present; `Quantum Console (SRP)` canvas
  in the game; bound to `Console = BackQuote`.
- Eye captures: `EyeCapture` (F3), orientation normalised, tagged filenames.
- Harmony: used throughout (HarmonyX from BepInBe).
- Full decompile: Cpp2IL available via BepInBe; method bodies not yet dumped.
- Raw memory: not used, not planned.
- **Principle mapping:** Rung 1 → principles 3 (evidence first), 15 (instrument set), 20 (flat spec). Rung 2 → principle 16 (one primitive per mechanic). Rung 4 → principle 13 (document the contract). Rung 5 → principle 11 (prove with same instrument set). Rung 7 → principle 17 (UX is the requirement). Rung 7a → principle 15 (measurement set discipline).

## Use when summaries (abbreviated)

| Rung | Use when (abbreviated) |
|---|---|
| 1 | Always — read live interop state first |
| 2 | Before touching an unfamiliar system |
| 3 | Binary/compatibility questions |
| 4 | Mechanism unknown; need Harmony read |
| 5 | Comparing states over time |
| 6 | Visual questions; F3 capture |
| 7 | When you want to poke the game yourself |
| 7a | When you want structured data without in-game typing (console adapter) |
| 8 | Intent still unclear after 2-4 sessions |
| 9 | Last resort only |
