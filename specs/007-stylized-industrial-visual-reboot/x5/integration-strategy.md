# F007-X5 Gate A: consolidated integration strategy

Status: draft by the parent orchestrator, 2026-12-18. Binding inputs: `brief-x5-integrated-production-experience.md` (§3, §18) and `brief-x5-performance-addendum.md` (§3, §6–§8). This document is the strategy deliverable for Gate A. It decides the order and which code is production. It does not change `spec.md` or `tasks.md` yet. Those change in WP-S below, after the owner has seen this.

## 1. Branch facts (checked with git on 2026-12-18, after `git fetch`)

| Branch | Head | Relation | Content by path |
|---|---|---|---|
| `origin/main` | 1790da6c (#912) | — | Production game, R1 look (direction C) on URP with the **2D renderer** (`Assets/IdleFactory/Rendering/IdleFactoryURP.asset`, `IdleFactory2DRenderer.asset`), **Gamma** colour space (`m_ActiveColorSpace: 0`). |
| `claude/f007-t700-portrait` | 1746095e | main is an ancestor (33 commits ahead, 0 behind) | 26 commits of the R1.1/D2 decision chain up to 4447a688 (docs, `art-source/f007/spike-d2`, `DevTools/SpikeD2`, mockups), then 7 T700 commits (104 files: `Unity/UI`, `Unity/Presentation`, tests, `ProjectSettings.asset`, Android manifest/activity). |
| `claude/f007-x3-slice` | fc9770af | base 4447a688 | Only `DevTools/SpikeX3` (299 files, ~328k lines incl. generated meshes), `DevTools/SpikeD2` additions, X3.1/D2 evidence, three run scripts, one line in `scripts/test-unity.ps1`. |
| `claude/f007-x4-art` | 0ccd63de | base x3-slice | Only `DevTools/SpikeX4` (170 files), 6 DevTools tests, two run scripts. |
| `claude/f007-x-holistic-exploration` | 24ed6010 | older main | Docs and evidence only (mockups X2–X4, Blender tool `mockups/x4/tools/x4_blender.py`, renders, device data, X5 briefs). |

**No file overlap** exists between the 7 T700 commits and the X3.1 or X4 spike (`comm` of both name lists is empty). T700 can therefore land independently of the visual work.

Finding outside this task: the main checkout's local `main` has 4 agent-doc commits (40847ebd..61c699a5) that are not on `origin/main`, and it lacks #912. This needs the owner's or the main session's attention. It is not changed here.

## 2. Classification: production, experimental, evidence tooling

| Item | Class | Decision |
|---|---|---|
| T700 portrait-only changes (`Unity/UI`, `Unity/Presentation`, `ProjectSettings`, Android plugin, tests) | **Production** | Merge into main through its own PR after the full final regression (§4). |
| R1.1/D2 decision chain on the T700 branch (docs, `SpikeD2`, `art-source/f007/spike-d2`) | Reviewed experiment + evidence | **Revised 2026-12-18 after T700 run 1:** only its `specs/` state goes to main (docs commit f0823715 on `claude/f007-t700-main`). The D2 spike code violates the DevTools isolation tests (3 Edit Mode failures, `x5/t700-final-regression.md`) and stays on the spike branches. |
| `DevTools/SpikeX3` (X3.1 slice: game wrapper, animator, camera, dock UI, rules) | **Experimental** | Never promoted as is. Its ideas move into new production code (WP-A, WP-C, WP-U). The spike stays on its branch as reference and as the measurement baseline (X3.1 = 2.60 ms). |
| `DevTools/SpikeX4` (scene, three styles, URP asset copy, movers) | **Experimental** | Same. The shader family and the light rig are inputs to WP-R, not production code. |
| `mockups/x4/tools/x4_blender.py`, `make_x4_sheets.py` | Evidence tooling that becomes production tooling | Promoted in WP-P to `art-source/f007/x5/` with provenance, tests and the mover-node contract. Reproducibility never overrides art quality (brief §5): hand refinements are allowed and recorded. |
| `scripts/f007-x3slice/*`, `scripts/f007-x4/*`, `scripts/f007-d2*` | Evidence tooling | Stay with their spikes. The phone protocol (PERF-7, Perfetto `gpu_work_period`) is reused, not rewritten. |
| X3.1 Core presets for the slice | Experimental | Production flows use the authoritative Core through the existing application layer, not slice presets (brief §11). |

Rule for every later package: the production result goes into the production assemblies (`Assets/IdleFactory/Unity/**`, Presentation boundary). Spikes are read, not merged. No second animation, camera or UI system may exist next to the production one (brief §3).

## 3. Conflicts and how they are resolved

| Conflict | Resolution |
|---|---|
| Production uses the URP **2D renderer**; X4 needs the Universal (3D, forward) renderer with real-time lights and shadows. | Architecture decision in WP-R, taken on measured data from Gate A. A renderer switch for the game is a cross-boundary change: it needs a plan decision, the Software Architect and Technical Art lenses, and full regression with the URP settings diff reviewed by hand (pitfalls: "Review URP and graphics/quality asset diffs by hand"). |
| Gamma colour space in production and in X4 (X4 gap). | Agent-decided default for WP-R: evaluate Linear on the device in the same matrix and decide with measurements; record it in `spec.md` under "Agent-decided defaults", where the owner can veto it. It is hard to reverse for authored colours, so the change happens once, before new asset families are produced. |
| R1.1 tasks T691–T699 (toon ramp, blob shadows, "no PBR", cables, R1 camera) vs. the X5 direction (Soft Stylized with selected PBR traits, X4 geometry, adaptive camera). | X5 supersedes R1.1 where they overlap. Proposal for the spec update (WP-S): T691/T692/T694/T695 superseded by V01/V03/V06/A01; T693 (camera, incl. the #910 regression) folds into WP-C; T696 (hitches) folds into the Gate A 33–50 ms investigation; T697–T699 replaced by Gate C evidence. Needs the owner's confirmation, because it closes an approved story. |
| Traceability §3 still lists "640 × 360 landscape class" (FR-036). | Superseded by FR-011b (portrait only, 2026-12-17). Updated in WP-S. |
| X3.1 dock UI vs. U4 Industrial Command vs. the R1 production HUD. | One UI: V08 picks a visual system from the mockups. Implementation replaces the production HUD in place (UI Toolkit) and keeps the X3.1 interaction gains (adaptive dock, 200 % text, bulk buy, hold-to-buy). |
| Animation: D2 JSON definitions + X3.1 animator vs. X4 Spin/Swing/Pump movers. | One production animation system (WP-A), data-driven and validated. The X4 movers were for the art study only. |

## 4. T700 integration plan and full final regression

The integrated commit is the head of the clean branch `claude/f007-t700-main` (origin/main + the decision chain's specs + the T700 commits; 85bea29a at the time of writing). Run 1 on the old composition is recorded in `x5/t700-final-regression.md`.

1. Close gaps on the branch (running now): UiIcon portrait-strip coverage, landscape remnants in Python art tooling and `lattice-geometry.json`, static check of orientation lock and `configChanges`.
2. On that exact commit, under `unity,emulator`:
   - `scripts/test-unity.ps1` full Edit Mode;
   - full Play Mode with `-TimeoutSeconds 3000`;
   - the Windows test player `-StandaloneWindowsPlayer`;
   - `scripts/check-settings-noise.ps1 -Commit <sha>`;
   - `scripts/test-art-pipeline.ps1`;
   - the test-id comparison `python tools/test-ids/compare_test_ids.py --repo . --base origin/main --head HEAD`;
   - a URP/graphics diff review;
   - one emulator journey showing the portrait lock.
3. Classify every failure against the base 4447a688 baseline (already measured: 3 Edit Mode + 23 lifecycle Play Mode failures pre-existing, SessionLog 200 % flaky). Pre-existing failures go into a follow-up list, never silently removed.
4. PR into main only with the owner's OK (not given yet).

Evidence file: `x5/t700-final-regression.md`.

## 5. Dependency-ordered work packages

| WP | Content | Depends on | Unity / device | Gate |
|---|---|---|---|---|
| **G-A1** | This strategy | — | — | A |
| **G-A2** | T700 gaps + full final regression + PR (owner OK) | — | unity, emulator | A |
| **G-A3** | X4 rendering-cost isolation matrix on the Pixel (addendum §3) | measurement build | unity, emulator, gpu | A |
| **G-A4** | Scalability 2/6/12 (+LOD, anim off, sustained 10 min); investigation of the 33–50 ms frames | G-A3 build | unity, emulator, gpu | A |
| **G-A5** | Bottleneck report and candidate rendering architectures with measured quality/performance trade-offs | G-A3, G-A4 | — | A |
| WP-S | Spec/tasks update: X5 phase (new task IDs checked against issue titles), superseded R1.1 tasks, FR-036 portrait, agent-decided defaults | G-A1, owner feedback | — | before B |
| WP-R | Production render path: renderer, colour space, shader family "Soft Industrial" with PBR traits, light architecture (baked/selective shadows, light budget), budget tests | G-A5 + owner choice if the budget needs a trade-off | unity, phone | B |
| WP-P | Asset pipeline X5 (promote `x4_blender.py`, mover-node contract, LOD rules, asset-quality reference) → Miner rework, Smelter, then Press, Assembler, Depot | WP-R direction; owner look per family; **mass production only after the §7 gate** | gpu | B |
| WP-A | Production animation system A01–A08 (design in `x5/animation/`) | node contract (shared with WP-P); not blocked by performance | unity | B |
| WP-C | Adaptive portrait camera V02, unifies `CameraScaleModel` and the X3.1 camera, includes T693/#910 (design in `x5/camera/`) | T700 merged | unity | B |
| WP-U | V08 UI redesign (mockups in `x5/mockups/v08/`) → owner pick → plan → implementation | T700 merged; owner pick | unity | B |
| WP-E | Environment V03/V06, factory levels 2–4, expansion areas | WP-R, WP-P | gpu, unity | B |
| WP-X | Prestige eras with technological differences, real prestige flow | WP-P, WP-E | unity | B |
| WP-F | Representative player flows on the authoritative Core (incl. research X3-09, prestige), verification of X3-01–X3-09 | WP-A, WP-C, WP-U | unity, emulator | B |
| WP-G | Game feel, audio and haptics (concept first, separate accessibility settings) | WP-A event hooks | — then unity | B |
| WP-V | Gate C: integrated device measurements, full regression, independent reviews (11 lenses), traceability | all | all | C |

What runs in parallel now (addendum §8): G-A2, G-A3/4 (they share the Unity slot one after another) and, without Unity, the design work for WP-U, WP-A and WP-C. The owner sees mockups before each package with visible output is planned.

## 6. Integration checkpoints

1. **CP-A (Gate A):** this strategy; T700 regression on the exact commit; isolated device costs; scalability table; bottlenecks with proposed solutions; owner review page.
2. **CP-R:** the rendering architecture is measured in the 12-machine benchmark within 3.5 ms GPU mean. If that is impossible without visible loss, the alternatives go to the owner with images and numbers. Budgets are never loosened silently.
3. **CP-B1:** the first playable integrated slice (one early factory with X4 Miner + Smelter, production camera, production animation, new UI shell). The owner gets an early-look screenshot or clip before the build-out.
4. **CP-B2:** all five families, dense factory, eras, flows.
5. **CP-C:** full evidence and reviews; then Gate D owner acceptance.

## 7. What this strategy deliberately does not decide

- No art-bible freeze and no mass asset production before CP-R (brief §18, addendum §7).
- No gameplay or economy change (FR-001).
- No merge into main and no new PR without the owner's OK.
