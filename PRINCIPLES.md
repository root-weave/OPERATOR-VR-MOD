# OperatorVR Engineering Principles

The charter for every change in this project. When a change conflicts with one of
these, the change is wrong.

1. **Surgical changes.** Every line has a reason. No speculative widening, no
   shotgun fixes. If a change isn't necessary for the stated problem, it doesn't go in.
2. **Nothing unused, nothing out of place.** Dead code is deleted, not commented out.
   Retired config keys are removed. Diagnostics live only while they're used.
3. **Evidence first.** Every fix is driven by a log line, a capture or a measurement -
   never a hunch. When the mechanism is unknown, instrument before remedying.
4. **One source of truth.** One projection, one owner per system, one place that
   decides. Two cameras, two mappings or two NVG implementations are a defect even if
   both appear to work.
5. **Singular identity.** If something represents one physical thing, select exactly
   one instance by an explicit criterion and suppress the rest. Never render the union
   of variants.
6. **Restore contracts.** Anything we take over - camera, parent, layer, scale, cursor
   lock, input - is restored to its *original* value (not an assumed default) on exit,
   on error and on VR stop.
7. **Fail safe, degrade visibly.** Every game access is guarded; a failure logs once
   and falls back to the game's own behaviour. It never aborts the rest of the mod.
8. **Never abort silently.** Exceptions in load/apply paths are logged with type and
   message while the remaining systems still load.
9. **Configuration over rebuilds.** Tunable values (sizes, thresholds, shader
   overrides) go in config, so an experiment costs a text edit, not a compile.
10. **Minimal surface at the game boundary.** All game-specific access lives in thin,
    reflection-tolerant adapters; our own logic stays plain C#.
11. **Prove it with the same instrument.** A fix is verified by the same log or capture
    that diagnosed it - before/after, not "looks better".
12. **Performance budget.** No per-frame whole-scene scans. Cache, throttle, and
    measure (`ModTime`) before merging.
13. **Document the contract.** Every feature that touches the game states what it
    assumes and why it exists.
14. **Principles are living.** A new discovery can add, refine or retire a rule -
    that is expected, not a failure of the charter. Every change to this file is
    recorded in the journal with what was learned and why, and is mirrored to the
    global `surgical-engineering` skill. A rule is never silently dropped; it is
    superseded with a stated reason.
15. **Instrument once, then cut.** When the mechanism is unknown, design one
    complete **measurement set** that answers every open question at once - all
    relevant fields, both states (before/after, flat/VR), and the invariants you
    expect - and fix from that data. Don't add one log line per guess, and don't
    re-measure what a good measurement set already told you. A measurement set
    may include multiple probes (log counters, captures, console commands, state
    dumps) - the "one" discipline is planning all points before the run, not
    limiting yourself to a single probe. Good measurement sets are cheap to keep
    and expensive to keep adding: measure once, cut twice.
16. **One primitive per mechanic.** When the same mechanic appears a third time
    (restore, throttled lookup, once-log, patch apply), extract it into one named
    primitive with one owner. Duplication at the mechanic level is a defect even
    when every copy works - the copies drift apart.
17. **UX is the requirement.** Every timing, threshold, size or lockout is a UX
    decision, not an implementation detail. If the value isn't dictated by the game
    or by the user, don't pick it silently - make it configurable with a documented
    default and ask the user when it matters. A technically correct system that
    feels wrong is a failed system. Performance and comfort are the only
    constraints allowed to argue against UX, and they must say so explicitly.
18. **Documentation is not evidence.** A README, comment or changelog describes the
    past; it may be stale, version-specific or simply wrong. Before concluding that
    a limitation exists, verify it against current runtime evidence (logs, captures,
    measurements). Quote a document as a hypothesis, never as a finding.
19. **Design from first principles.** Before touching an issue, restate it from
    first principles: the observable, the mechanism, what is known as fact versus
    assumed. This charter is the immutable framework - solutions are derived from
    it, never adopted because they are familiar or documented. Only after the
    re-derivation do you instrument or cut.
20. **The unmodified game is the specification.** In VR, start from flat
    behaviour and change only what VR physically requires: head pose, stereo,
    input routing, UI that assumes camera = view, and the FOV narrowing that can't
    exist. Every other difference from flat is debt, however helpful it seems.
21. **Every mutation carries a verdict.** Each change to game state is classified
    VR-required, incidental or unknown. Unknown is a debt marker, not a maybe.
    Incidental changes are reverted, or kept only behind a config with a stated
    reason.

## Praxis - the always-on loop

The rules above are not a ritual for planning meetings. They run on every change,
and especially mid-debug:

1. **Restate from first principles**: the observable, the facts, the assumptions,
   the mechanism.
2. **Classify**: does the game already do this (VR-required / incidental / unknown),
   and which space and owners does it touch?
3. **If the mechanism is unknown, build ONE instrument** - never remedy by
   widening.
4. **Make the smallest change** that addresses the named mechanism.
5. **Verify with the same instrument**; if it moved but didn't fix it, re-read the
   data instead of widening.
6. **Record** the verdict and the rule it applied in the journal.

22. **Reverse-engineer before you modify.** No system is touched until its dossier
    states what is known as fact and what is hypothesis - each with its evidence.
23. **What gets measured gets done.** Every system has one instrument and one
    dossier. What isn't recorded isn't known.
24. **Separate functional from cosmetic.** Any object that participates in game
    logic - drives a pass, a raycast, a projection, a stencil or a state - is
    functional: never moved, scaled, frozen or restyled as decoration. Restyle only
    the cosmetic shell around it.

25. **Measurement gates must be runtime-observable, never pre-configured.** An
    instrument may not require the user to set a config value before it will report
    (the user cannot verify what they haven't seen yet). If an instrument is
    inactive until a config is set, redesign the gate to be always-on when the
    system is active, and let the log accumulate entries that the user can review
    after the session. Never make observation conditional on a value that answers
    the question you're trying to answer.

26. **Follow the data path, not the symptom.** For any visual or state bug, write
    down producer -> buffer -> consumer before changing a mask, a near plane or a
    material. A fix at the wrong layer is a guess even when it compiles.
27. **Never take over an output you do not own.** If you repoint a texture, a mask,
    a layer or a material that another system writes, name its producer, say why,
    and restore it. Knowing the producer comes before taking the value.
28. **External state is part of the build.** Config files, deployed DLLs and a
    running game process are inputs to your change. Inspect them before concluding
    that a change did nothing.

