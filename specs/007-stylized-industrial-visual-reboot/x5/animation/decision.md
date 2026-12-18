# F007-X5 animation decision record (2026-12-18)

Source: `x5/owner-feedback-interim-2026-12-18.md`, sections "Animation decision" and "Performance and integration" (binding).

## Decision

- Purposeful production cycles approved as a conceptual foundation. **Balanced** intensity is the default; families keep distinct mechanical character (weight, force, precision, heat, material transformation).
- **Three bounded visual throughput levels**, not speed alone: representative material quantities, extra mechanical activity, richer sequences, consistent with recipes, simulation states and global inventory.
- **Era-specific** mechanical and technological animation traits.
- Storyboards are **not** implementation evidence.
- Do not relax performance budgets; the animation CPU overhead is investigated independently, not assumed to be noise.

## What changed in the design (`architecture.md` revision 2)

| Topic | Before | Now |
|---|---|---|
| Intensity | Owner question Q1 open | Balanced shipped; `intensity` profiles kept as data; per-family `character` block with five parameters and a distinctness check (3.8) |
| Throughput | Optional 3-step `paceScale` from `ActivityPace`, default 1.0 (owner Q2) | `ThroughputLevel` 0..2 from the quantised batch factor `k` (bounded, hysteresis, cycle-start only); quantities, extra movers and sequences masked by `minLevel`; speed only 1.0/1.08/1.15 (3.5, 3.9) |
| Recipe fit | Not tied to content | Per family recipe table with file:line in `iron-factory-content.json` and `gameplay-content-v2.md:70`; Press shows 2 bars, Assembler 2 plates; prop-escape rule against machine-to-machine transport (3.9) |
| Eras | Generic variant masks | Drive and mechanism per era, inserted/overlapping phases, role replacement as sparse deltas; material bank unchanged (3.10) |
| CPU | Wall-clock p99 treated as having a noise floor; relaxed differential gate proposed | No noise assumption; gate unchanged (Full p99 <= 0.25 ms); sub-marker instrumentation; investigation `x5/perf/animation-cpu-investigation.md` (in progress) governs interpretation (4.2) |
| Evidence | Storyboards plus clips | Real X4-quality Unity animations, Miner and Smelter first, default-zoom Pixel clips (section 10) |

## Agent-decided defaults (owner may veto)

Character values per family (3.8 table); level bands k = 1 / 2-3 / >= 4 (Game Systems to confirm); level speed factors 1.0 / 1.08 / 1.15; 1 s hysteresis; era cycle scales.

## Open items

Level-band validation, additive `ThroughputLevel` in `MachinePresentationModel`, storyboard revision (bars/plates), investigation result, Press/Assembler/Depot X4 geometry.
