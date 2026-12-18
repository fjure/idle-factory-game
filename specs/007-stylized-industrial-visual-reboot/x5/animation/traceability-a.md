# F007-X5 traceability A01-A08 (animation workstream)

Design: `architecture.md` (section numbers below). Owner view: `storyboards.html`. Earlier rows: `mockups/x/traceability.md` rows A01-A08 (2026-12-17). Brief: `x5/brief-x5-integrated-production-experience.md` section 9.

| ID | Requirement (short) | Design section | Work package | Future evidence | Status |
|---|---|---|---|---|---|
| A01 | Purposeful production cycles per family, visible material change, not only rotation/oscillation/scale/pulse/particles | 3.2 (phases, poses, `visible`/`heat`/`pop` channels), 3.8 (per-family character), 3.9 (throughput levels), 3.10 (era traits), 5.3 (roles and props per family) | A9 (Miner, Smelter), A10 (Press, Assembler, Depot) | Real X4-quality Unity animations, Miner and Smelter first, default-zoom Pixel clips (architecture section 10); character-distinctness test; silhouette-mask test (A02) | Conceptually approved (owner 2026-12-18); balanced intensity; storyboards are not implementation evidence |
| A02 | Motion readable at normal phone size | 3.2 (`amplitude`, weights), 4.2 (L2 detail tier keeps primary channels at overview), 7 (readability row), D2 amplitude floor (`d2-animation-proposal.md:137`) | A11 | SC-015 silhouette-mask test, running-versus-stopped 5 s test (>= 90 %), Pixel default-zoom clips | Designed; binding check pending |
| A03 | Activity follows real operating states (running, paused, missing input, waiting, disabled, full storage); presentation separate from simulation | 3.3 (state to clip table, precedence), 2.3 (data flow), 6 (honesty), `MachineVisualState` (`StateCueSet.cs:12-19`) | A4, A5 | Play Mode state-follow tests (synthetic and real `RunSession`); I-1 Off-signature distinctness test; indicator glyph unchanged | Designed |
| A04 | Upgrade, bulk, stage, construction, research, prestige feel; bulk coalescing; never delays simulation | 3.7 (hook table, ring queue, tiers, limits), 3.9 (levels as bounded quantity/mechanics feedback of throughput) | A6 | Event Play Mode tests (bulk 25 levels one pulse per location, stage replaces pulse, prestige wave timing, Core hash identical, offline no events); clips of each tier; sound/haptic sinks deferred | Designed; sound and haptic ids deferred |
| A05 | Environmental animation, small distraction budget | 3.2 (`environment[]`, Full only), 3.6 (off in Reduced/Off), `d2-animation-proposal.md:148` | A9 (after the machine slice) | Environment clip, distraction budget review with the owner; cost counted in the budget run | Scope kept small; set to be chosen with the owner (not in this storyboard) |
| A06 | Data-driven, validated, human- and agent-editable animation definitions; one animation system | 3.1 (JSON decision), 3.2 (model), 2.2 (reuse versus DevTools), 5 (rig contract), 4.1 | A1, A2, A3 | Validator tests (one fixture per `ANIM_*`), schema in CI, Python manifest check in `scripts/test-art-pipeline.ps1`, `RigFidelityTests`; deletion of `MeshMotion` path (A5) | Designed |
| A07 | Full / Reduced / Off semantics preserved, accessibility, performance (CPU p99 0.25 ms, 0 recurring GC, shared materials, no MPB) | 3.6 (modes, information invariant), 3.5 (speed decoupling, only bounded levels), 3.9 (batch factor quantised, no unbounded rate), 4 (loop, cost model, batching), 4.2 (unchanged gate, instrumentation) | A4, A7, A8 | Device PERF-7 runs (Full/Off/Reduced at 2/6/12 machines), `GC.GetAllocatedBytesForCurrentThread` test, SetPass Full versus Off, source scan for MPB, `HasPropertyBlock()` check, SC-010 still-frame test | Designed; the baseline does not meet 0.25 ms p99 (X3.1: 386-406 us), cause unexplained, independent investigation `x5/perf/animation-cpu-investigation.md` in progress; gate unchanged |
| A08 | Visual evidence: device clips and editor captures per family, states, levels, events, modes | 7, 10 (evidence for the next review), `d2-animation-proposal.md` section 5 recording list | A9, A11 | Production-system clips at default zoom on the Pixel (Miner and Smelter first), running-versus-stopped, states, levels, events, Reduced and Off, labelled Unity-Editor or Gerat; storyboards do not count | Planned |

## Cross-links to the integrated brief

- Brief section 9 "Preserve Full, Reduced and Off": section 3.6 and risk 7 (spec amendment for non-running poses).
- Brief section 9 "speed independent from unbounded economic production-rate": section 3.5.
- Brief section 8 (eras with real mechanics): section 3.4 (era masks, `replace`).
- Brief section 12 (coalesce bulk, independent motion/audio/haptics settings): section 3.7 and 3.6; audio and haptics settings are out of this workstream.
- Brief sections 13-14 (CPU p99 0.25 ms, 0 recurring allocations, shared materials not MPB): section 4.

## Open items that block a status change from "Designed"

1. (Closed 2026-12-18) Owner chose balanced intensity and bounded throughput levels, see `decision.md`.
2. Result of the independent CPU investigation; the gate stays 0.25 ms p99.
3. Spec amendment for stopped-machine poses (replaces "frame 0" for non-running states).
4. Art workstream: X4 Press, Assembler, Depot geometry with the rig contract (architecture 5).
5. Core read value for depot fill level (architecture 5.3), if not already available.
6. Game Systems confirmation of the throughput-level bands on the batch factor (architecture 3.9) and the additive `ThroughputLevel` in the presentation model.
7. Revision of the storyboards to recipe-correct inputs (bars, plates) before the owner sees them again.
