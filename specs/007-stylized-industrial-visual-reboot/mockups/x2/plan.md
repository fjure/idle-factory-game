# F007-X2 — programme plan (2026-12-17)

Owner brief: "F007-X2 – Integrated Visual Identity, Living Factory & Playable Vertical Slice" (2026-12-17), §1–§17. It keeps the V-brief (D2 conditional approval), the A-brief (animation, industrial life, game feel) and the X-brief (holistic redesign) binding for traceability (V01–V08, A01–A08).

This plan turns the brief into phases with gates. It is the parent's plan, not yet `tasks.md`: task IDs are assigned with the R1.1 session, which owns `spec.md` and `tasks.md` (see §6).

## 1. What the owner already decided in this brief

| Topic | Decision | Effect |
|---|---|---|
| Round X | Approved as conceptual foundation; no single design frozen | Every X element may still be replaced on merit (§16) |
| Composition | **C3+** is the lead (C3 growth + C2 hall + D2 machines + Warm Industrial + motion + life + architecture); C1 fallback only | No second full composition prototype |
| Interface | A dedicated **U4 Industrial Command** direction; U3 console out unless clearly better | Replaces the "hybrid" recommendation as a starting point |
| Convenience | **Bulk buy ×10 / ×25 / Max, problem indicator, next-goal indicator** folded into F007 (decision-brief Q5) | New spec FRs + Edit Mode tests; hold-to-buy evaluated |
| Sound and haptics | Part of the experience (decision-brief Q4); defaults decided after hearing/feeling them | Audio Design lens activates; independent toggles |
| Motion energy | Purposeful, family-specific, decoupled from sim speed (decision-brief Q3) | Real 3D animation for all five families |
| Prestige | Persistent site-level identity; show the reset and the restarted factory | New visual axis separate from factory level |
| Evidence | Pixel device, combined worst case, no browser-only claims | Gate V below |

Open points that stay with the owner (asked with visuals, plain language, at the gates below): the C3+ variant, the machine-interaction concept in U4, the progression look per level, the prestige-era look, sound/haptic defaults, final acceptance.

## 2. Phases and gates

Phases overlap where they do not share files or the Unity/emulator/GPU leases.

### Phase 1 — Integrated design pass (browser + Blender, no Unity) → **Gate D (owner)**

Hours-scale mockups per "Mockups before building"; real D2 renders, not schematics.

1. **C3+ composition** (§2): 2–3 variants rendered in Blender from the D2 builders — hall shell, depot hub position/architecture, module shape, foreground framing, covered trenches (no radial ducts), gantry crane hero, camera for portrait and landscape. One coverage basis: machine-silhouette pixels / HUD-free area **with the U4 HUD drawn in** (§13).
2. **Architectural progression** (§3): one strip of five states mapped to factory levels 1–5 (F003 FR-008: 4/6/8/10/12 slots) — workshop → yard → plant → complex → foundry. Built as **base plate + additive module/infrastructure layers**, which resolves M9 and the conflicting "plate per level" proposal in `x/traceability.md` V06 (see §4).
3. **Prestige eras** (§4): the same level-1 factory at prestige tiers 0 / 1 / 2 / 3, with family-specific silhouette changes (V07 proposal: Smelter twin stack, Press gantry, Miner second wheel, Assembler third arm, depot architecture), foundation, hall material, light temperature. Plus a 3-frame storyboard of the reset moment ("re-founding").
4. **U4 Industrial Command interactive mockup** (§5): one HTML file covering every surface in the brief list (resources/rates, navigation, selection, machine detail, upgrade with ×1/×10/×25/Max, build, depot, research, industry/prestige, problem indicator, goal, settings incl. motion/sound/haptics), with **three machine-interaction concepts** side by side (Foreman's Tag v2, machine-mounted terminal, world cue + compact bottom sheet). 100 %/200 % text, portrait/landscape, empty and error states, grayscale check.
5. **Feedback ladder v2** (§10): event → visual / sound / haptic table with coalescing rules, including Overdrive, items, contracts, offline return, prestige as the strongest event.

Reviews (read-only, fresh, parallel): Art Direction + Technical Art; Game Design + Game Systems/Economy (bulk buy, indicators, prestige mapping); Mobile UX + UI + Accessibility; World Design. **Gate D**: owner picks the C3+ variant, the U4 interaction concept, and approves progression and prestige looks.

### Phase 2 — Specification update → **analysis gate**

With the R1.1 session: spec FRs for bulk buy (equivalence with sequential purchases, insufficient funds, stage boundaries, limits, one authoritative command), problem indicator, next-goal indicator, sound/haptics settings, prestige visual identity, architectural progression; resolve the reduced-motion contract as **FR-030 unchanged** (player setting System/On/Off; "On" stops all machine and decorative motion; automatic battery/thermal "reduced" tier is internal only) — recorded in mockups, spec and implementation alike. Approved mockups stored under `specs/007-.../mockups/x2/` and referenced from `spec.md`. Then `speckit-plan` delta, `speckit-tasks`, `speckit-analyze`, orchestration ledger refresh, MAQA sync.

### Phase 3 — Unity technical slices (one family first) → **early look**

Measured **one addition at a time** against the Gate A baseline (2.42 ms mean):
1. Miner full animation from real D2 geometry (geometry reworked where motion needs it), via the validated JSON animation definition (A06), shader-time phase pulses, no MPB/SetPass regression (A07). **Early look to the owner**: phone screenshot + clip.
2. Remaining families: Smelter, Press, Assembler, Depot — each with its own language (brief §7), visual-throughput cues instead of faster cycles (§8), state poses + glyphs for stopped/blocked/disabled.
3. Toon ramp soft shoulder + local light strategy comparison (real lights vs decal pools vs combination; light count chosen from measured benefit, not fixed at 2) (§11).
4. Bulk-buy application command + Edit Mode tests (domain lane, no Unity lease needed for the core).

### Phase 4 — Integrated playable vertical slice → **Gate S (owner on the Pixel)**

C3+ scene with architectural layers and prestige eras, U4 HUD and machine interaction, all five animated families, environmental life (crane hero, ventilation, steam, heat, operational lights), representative audio and haptics, problem and goal indicators. A scripted **player-flow sequence**: select → upgrade ×1 → bulk Max → build in a new bay → bay unlock → depot inspection → research → overdrive/item → contract → prestige reset → restarted era-1 factory → offline return. Simulated or mocked parts are labelled in a slice README.

### Phase 5 — Device validation, reviews, evidence → **Gate V (owner)**

Pixel: early/mid/full factory, max population, top stage and prestige tier, full UI, all animations, effects, lights, bulk-buy and prestige feedback, portrait/landscape, reduced motion, 200 % text, 10-minute sustained run with thermal status; GPU mean ≤ 3.5 ms, 60 FPS, memory/GC budgets. Eleven review lenses (§15), each told to challenge the integrated experience. Evidence pack: decision page, traceability v2, U4 mockup, Unity and device screenshots, per-family clips, player-flow recordings, early/mid/advanced comparison, prestige reset recording, performance tables, open findings.

## 3. Roles per phase

| Phase | Producing roles | Review lenses (independent, read-only) |
|---|---|---|
| 1 | Art Director (High) for composition/progression/prestige direction; 3D/Render artist (Medium) for Blender renders; UI/UX designer (Medium) for U4 | AD+TechArt, Game Design+Economy, Mobile UX+UI+A11y, World Design |
| 2 | Parent + R1.1 session | Product, Architect, Economy |
| 3 | Gameplay/Presentation dev, Technical Artist, Performance Engineer (Medium) | Architect, Animation/Game Feel, Performance, Test/QA |
| 4 | Gameplay/Presentation dev, Audio designer (Medium) | all eleven lenses in Phase 5 |
| 5 | Performance Engineer, Technical Artist | Art Direction, Game Design, Mobile UX, UI, Animation, Game Feel, Audio, Accessibility, Technical Art, Performance, Architecture; Play-Tester once (production, upgrades, prestige changed) |

## 4. Reconciliations this plan makes now

- **Environment plates**: `x/traceability.md` V06 proposed one plate per factory level; `x/reviews.md` M9 asked for one plate per orientation plus additive layers. X2 takes M9: one base plate per orientation; level growth and prestige eras are additive modular layers (meshes or small atlased overlays), budgeted in resident memory. V06 is updated accordingly in traceability v2.
- **Reduced motion**: FR-030 unchanged (see Phase 2). `x/motion.html`'s 0.6× "Reduced" is withdrawn.
- **Two-light limit**: an exploratory default only; Phase 3 measures and decides.
- **Hybrid UI**: superseded by U4 as the starting point.

## 5. Explicit non-goals

No new economic stages, automation, transport mechanics or balance changes. Bulk buy sums existing costs only. Visual throughput never represents quantities. No catch-up animation after offline progress.

## 6. Coordination

- `spec.md` / `tasks.md` stay owned by the R1.1 session (T690–T699 pending). X2 proposes new task IDs (T700+) and FR deltas to it in Phase 2; no parallel edits.
- R1.1 tasks overlapping X2 (T692 visual hierarchy/upgrade cue, T693 composition and camera, T694 ground, T695 liveliness) are candidates to be superseded or re-scoped by X2; the R1.1 session and the owner decide, recorded in `reviews/owner-checkpoints.md`.
- **Inputs X2 carries, not redoes** (R1.1 session, 2026-12-17):
  - Gate A owner answers (`mockups/d2/gate-a.html`, 80cae06a): light A/B/C, warm local light, framing F0–F3/F1L. X2 brief §11 already prefers Warm Industrial (B), so there is no conflict. A framing answer is the starting camera for C3+; any C3+ deviation is shown to the owner as a change against it.
  - The spec's agent-decided defaults tied to T693: the tap target is the whole bay cell; ROW 3.6; 65 % portrait coverage is exploratory, about 54 % is reachable without a layout change. X2 keeps the first. It re-checks the other two against the C3+ layout and proposes replacements only with measurements.
  - The D2 animation proposal (A01–A08, branch `claude/f007-d2-animation-5f9202`, 059ab8a7) and its owner page `mockups/d2/animation/index.html`. Its architecture (JSON + validator, one clock, state→pose, material variants) is the base for Phase 3. X2 Phase 3 follows the owner's answer there.
- Leases: Phase 1 uses `gpu` only for Blender renders; Phases 3–5 use `unity,emulator,gpu` per AGENTS.md.

## 7. Traceability

Traceability v2 (`x2/traceability.md`) extends the X matrix with brief §2–§14 items (X2-01 … X2-14) mapped to V01–V08 / A01–A08, and changes no status to ✅ without implemented 3D or device evidence (§15).
