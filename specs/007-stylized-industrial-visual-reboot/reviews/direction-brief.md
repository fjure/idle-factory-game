# F007 M3 direction brief (T635, Issue #831)

Art Director (recommendation lens; High tier), assembled for the parent. Date 2026-12-11. Base: `origin/main` 5420e557. Contract: [`contracts/evidence-and-decision.md`](../contracts/evidence-and-decision.md) "Decision brief (M3) — required sections". Covers FR-014, FR-015, FR-016, FR-022 and US3 scenarios 1 to 3. Constitution VII applies: this brief recommends, the owner decides in T636 (`reviews/direction-decision.md`). The Art Director did not produce any of the scored assets and scores nothing here (contract "Independence").

**Labels.** Every statement carries one label.

- **[F]** Fact, with its source (file and section). Numbers inside a fact are also marked *measured* or *estimated* as in the source (FR-014).
- **[A]** Assumption or inference. Not yet evidenced; it says how it would be checked.
- **[R]** Recommendation by the Art Director.

All performance numbers are **dev build** numbers from the Pixel 11 Pro (or the named device). None is an SC-011 release number [F: `performance-m2.md` label legend].

---

## 1. Context and constraints

### 1.1 What is being decided

- [F] M3 picks the direction for production, or sends the design back for revision. It also fixes the production geometry (pitch and arrangement) and the machine-area factor. The record holds `chosen`, `conditions[]`, `rejected[]` with reasons, `geometry` and `machineAreaFactor` (≥ 1.5) [F: `data-model.md` DirectionDecisionRecord; spec FR-005, FR-016, SC-004].
- [F] Nothing is produced for M5 before that record exists (SC-013). M4 to M6 tasks are generated only after it (FR-003, FR-004).
- [F] If no candidate meets the wanted quality, the design is revised and re-prototyped; the technically easiest candidate is not picked by default (US3 scenario 2).
- [F] The projection stays 2:1 isometric unless the owner approves a change after a trade-off analysis (FR-015, US3 scenario 3). **No option in this brief changes the projection**, so no projection approval is needed [F: `audit-f007.md` row "2 Projection": A, B and C all keep the 2:1 camera].

### 1.2 Spec constraints that bind every option

- [F] Presentation only: no change to production, economy, content, unlocks, offline progress, determinism or save format (FR-001). Parity holds for F006, A, B and C (hashes, taps, save bytes) [F: `ux8-per-profile-f007-m2.md` "Parity result for C"; `po-f007-m2.md` §2].
- [F] 12 locations, location identity, unlock order, one machine per location, selection by location and layout independence stay (FR-005, A-5). Locations may move closer together (FR-005, clarification 2026-11-27).
- [F] Machines at least 1.5 times their F006 median body area at the default framing that still shows all 12 locations, on phone portrait and tablet (SC-004, FR-022). The owner may raise the factor at M3.
- [F] SC-002 rubric: every dimension mean ≥ 4 and none below 3 for the approved direction's prototype and the final build. A failure blocks unless the owner records an exception (spec SC-002 "Owner authority").
- [F] URP 17.6.0 and Unity 6000.6.0f1 stay; a render-pipeline change is out of scope; renderer and settings changes are allowed when justified and approved through the plan and the budgets (spec A-4).
- [F] Indicators must not be the dominant shapes with all locations occupied (FR-029); the lamp housing must be lower in salience than the F006 badge (FR-027b).

### 1.3 Budgets (frozen F004/F006 set, R17) and the M2 allowance

| Budget | Frozen value | Source |
|---|---|---|
| Emulator FPS | 60 | [F: `research.md` R17] |
| Present-interval p95 | 19 ms | [F: R17] |
| Steady-state allocations | 0 per frame | [F: R17] |
| World-art texture | 8 MB (M2 measured A and B against 16 MB by owner answer Q1a) | [F: R17; `owner-checkpoints.md` checkpoint 1 Q1, Q1a] |
| Atlas page | 1 MiB (re-measure kept the cap) | [F: R17; `page-cap-astc.md`; wiki `f007-directions-and-measurement-plan.md` result 2026-11-29] |
| SetPass | ≤ 0.86 delta against F006 same state | [F: R17] |
| Shader variants | 490 per graphics API | [F: R17] |
| APK | 150 MB | [F: R17] |

- [F] Budget set v2 is drafted for the M4 task and needs owner approval; it is recorded in Art Bible v2 (FR-032; draft in `performance-m2.md` §8).

### 1.4 Devices

- [F] Authoritative phone: Google Pixel 11 Pro, Android 17, Tensor G6, PowerVR CXTP-48-1536, 1080 x 2410 at 420 dpi, 60 Hz render rate fixed for runs, ASTC LDR supported; GLES runs on ANGLE over Vulkan [F: `devices-f007.md` "Identity", "Display", "Texture compression"].
- [F] No tablet exists; the tablet class is the Windows player's tablet resolution and tablet performance is not measured on hardware (OD7-3/OD7-9; SC-011).
- [F] Reference emulator `IdleFactory_Test_API_36`, 1080 x 2400 [F: `performance-m2.md` §1].
- [F] Comparison captures are editor Play Mode captures with the real run camera at commit `e0c7b023`, not player builds [F: `comparison/README.md` "Commit"; `po-f007-m2.md` US2-1 caveat (a)].

### 1.5 Evidence base

| Record | What it gives |
|---|---|
| [`comparison/`](comparison/README.md) | 70-cell capture matrix, sheets, motion clips, whole-site context frames (T629) |
| [`rubric/result.md`](rubric/result.md) | SC-002 scores, anchors 2.0.0 (T631) |
| [`trials-f007.md`](trials-f007.md) | SC-003, SC-005, SC-008 blind trials (T630) |
| [`performance-m2.md`](performance-m2.md) | Pixel, emulator and Windows performance, build-report memory (T632) |
| [`playtest-f007-m2.md`](playtest-f007-m2.md) | Play-Tester session (T633) |
| [`uiux-f007-m2.md`](uiux-f007-m2.md), [`po-f007-m2.md`](po-f007-m2.md), [`world-conformance-f007-m2.md`](world-conformance-f007-m2.md) | M2 reviews (T634) |
| [`ux8-per-profile-f007-m2.md`](ux8-per-profile-f007-m2.md) | UX-8 suites per profile, C parity leg, release check (T652) |
| [`owner-checkpoints.md`](owner-checkpoints.md) | Checkpoints 1 to 3, owner hands-on T644, owner decisions in batch 9 |
| `directions/A.md`, `B.md`, `C.md`, `C-spike.md` | Briefs and integration notes (T616 to T628) |

- [F] SC-009 was skipped by the owner on 2026-12-08 ("Skip it"); this brief cites no SC-009 result [F: `owner-checkpoints.md` "Owner decisions during M2 batch 9"].

---

## 2. The options

The contract asks for A, B, C and "revise". The owner suggested a mix of A and C during hands-on play [F: `owner-checkpoints.md` T644]. It is evaluated here honestly as **Revise R1, "C shapes and light, A colours"**. A full redesign round is listed as **Revise R2** for completeness.

### 2.0 Measured comparison at a glance

**Rubric means (SC-002, anchors 2.0.0; AD and UI/UX reviewer)** [F: `rubric/result.md` result table]

| Dim | F006 | A | B | C |
|---|---|---|---|---|
| D1 silhouettes | 2 | 4 | 4.5 | **5** |
| D2 materials | 2 | 2 | 2 | 2.5 |
| D3 environment coherence | 1 | 4 | 4 | 4 |
| D4 composition | 1 | **4** | 1 | 1 |
| D5 density and clutter | 1.5 | 2 | 2 | 2 |
| D6 state readability | 2.5 | 2 | **4** | 2 |
| D7 animation | 1 | 3.5 | 3.5 | 3.5 |
| D8 consistency across classes | 2 | 2 | 1 | 1 |
| SC-002 | FAIL | FAIL | FAIL | FAIL |

- [F] Why the low scores fall where they do (Art Director justifications in `rubric/art-director-{A,B,C}.json`):
  - D4 and D8 of B and C score 1 because at the `phoneP-card` default framing the card covers machine bodies and the viewport edge crops machines and cues; A's smaller scale avoids it.
  - D6 of A and C scores 2 because the unplated upgrade chevron has 1.70 to 2.19:1 contrast against the art it touches; B plates it (5.1:1).
  - D2 of C scores 2 because "the cool key light pulls steel, iron and concrete into one blue-grey family"; D2 of A and B scores 2 for flat greys or over-saturated copper.
  - D5 scores 2 everywhere because identical deck panels form connected regions.
- [A] Most of C's weak dimensions (D2, D4, D6, D8) are camera framing, indicator plating and colour, not shape or animation. Most of A's weak dimensions (D2, D5, D6, D8) are colour depth, floor repetition and indicator plating. This is the basis for R1; it is an inference from the justifications, not a re-score.

**Blind trials (fresh-agent namers)** [F: `trials-f007.md` Results]

| Look | SC-003 silhouettes | SC-005 materials | SC-008 storage-full | SC-008 frames |
|---|---|---|---|---|
| F006 control | fails (miner/smelter names swapped) | n/a | 16/16 | 8/8 |
| A | meets | 5/8, fails | **0/16** | 4/8 |
| B | meets (after supplement) | 6/9, fails | 12/16 | 8/8 |
| C | fails (press/assembler names swapped) | 4/5 on 5 valid prompts | 4/16 (small sample) | 4/8 |

- [F] SC-003 as run measures shape distinctness plus name guessing; the F006 control and C failed by a wholesale name swap while the shapes were grouped consistently. It cannot separate looks until a legend or cluster scoring is used [F: `trials-f007.md` finding (a)].
- [F] A's storage-full glyph and the upgrade chevron are confused with each other; C shows the same pairing [F: finding (b)]. Iron reads as steel in every look [F: finding (c)].

**Machine-area factor against F006 (dense state, proposed geometry, median body area)** [F: sidecars `comparison/<look>-proposed-<class>-t100-dense.json` and `comparison/F006/F006-same-<class>-t100-dense.json`, field `medianMachineAreaPx`, *measured*; ratios computed for this brief]

| Class | F006 px | A | B | C |
|---|---|---|---|---|
| emuP (phone portrait) | 4,111.5 | 17,756 = **4.3x** | 36,492 = 8.9x | 19,868.5 = **4.8x** |
| tabL (tablet) | 8,448 | 17,742 = **2.1x** | 35,360.5 = 4.2x | 20,685.5 = **2.4x** |
| phoneP-card | 1,852 | 4,398.5 = 2.4x | 37,874 = 20.4x | 16,796 = 9.1x |
| phoneL640 | 509.5 | 3,971 = 7.8x | 3,786 = 7.4x | 11,227 = 22.0x |

- [F] B's ratios are inflated by cropping: under the real run camera B does not show all 12 locations at 1080 x 2400, so SC-004's "still shows all 12" condition is not met by B as captured [F: `po-f007-m2.md` §3 SC-004; `playtest-f007-m2.md` D1].
- [F] SC-006 dead area is 0.0 for A, B and C on every cell because the backdrop fills the safe area; its salience half is a judgement, not a pixel count [F: `po-f007-m2.md` §3 SC-006].

**Pixel performance and build memory (dev build)** [F: `performance-m2.md` §3A, §3B, §4.2, §6, §8]

| Item | F006 | A | B | C | Label |
|---|---|---|---|---|---|
| 60 Hz held, p95 present interval | yes, 16 ms | yes, 16 ms | yes, 16 ms | yes, 16 ms | measured |
| GPU busy mean | 1.9 ms | 2.6 ms | 2.3 to 2.9 ms | 2.8 ms | measured |
| SetPass mean per frame | 38.8 | 46.0 | 41.6 to 42.8 | **16.2 to 16.7** | measured, machine mix uncontrolled |
| Triangles | about 830 | | | about 10,780 | measured (wiki `f007-batch-9-m2-performance.md`) |
| World-art memory | 3.72 MB | **15.1 MB (over 8 MB)** | 2.61 MB | 1.65 MB + 0.64 MB meshes | measured (build report) |
| Largest page | 1.30 MB (pre-existing) | 1.00 MiB (at cap) | 0.34 MB | 0.28 MB | measured |
| Allocations per frame | about 5.0 KB / 79 | 5.0 to 5.2 KB / 79 to 81 | 5.1 KB / 79 | 5.3 to 5.4 KB / 85 to 87 | measured, unattributed |
| Overdraw at top zoom (mean; peak) | 4.6; 15 | 6.7; 14 | 5.3; 8 | 6.6; 26 | **estimated** (Editor proxy) |
| Cold load to playable | 3.8 to 4.1 s every look (max 4.40 s) | | | | measured |
| Emulator FPS | 45 to 50 every look, including F006 | | | | measured; ranks nothing |
| APK | 48.9 MB for one APK with all looks; no per-direction delta | | | | measured |
| Shader variants | 367 for the whole dev build, not per direction | | | | estimated |

- [F] Two phone items were not run by owner decision 2026-12-10 ("Ohne Handy abschließen"): the 10-minute sustained repeat and the release-config check for B. No drift verdict and no release-B verdict exist [F: `performance-m2.md` §9; `owner-checkpoints.md` batch 9 table].

**Reviews** [F: `uiux-f007-m2.md` Verdict; `world-conformance-f007-m2.md` §4, §7; `playtest-f007-m2.md` Defects]

| Look | UI/UX verdict | World conformance (P / Pt / F of 33 rows) | Play-Tester |
|---|---|---|---|
| A | FAIL: badge covers neighbour's chevron (F3), 640 x 360 (F4), indicator salience (F5) | 22 / 3 / 1; best mood match | vein and store half off screen (D2); switched-off only a small badge (D3) |
| B | FAIL: crop at 1080 x 2400 (F1), selection frame overdrawn (F2), F3, F4, F5 | 19 / 5 / 1 | vein and store not visible, third column cut (D1) |
| C | CONDITIONAL: 640 x 360 fails (F4), salience marginal (F5) | 18 / 6 / 1 | lowest machine-to-pad contrast; quietest motion |

- [F] FR-011a: at 640 x 360 the real run camera shows about 6 machines in A, 2 to 4 in B and 2 in C; F006 shows all 12. FAIL for all three prototypes [F: `uiux-f007-m2.md` §2].
- [F] W-01 (Major, all looks): no functional trunk is drawn, so the player cannot see where output goes [F: `world-conformance-f007-m2.md` §5 W-01].

**Owner hands-on on the Pixel (T644, 2026-12-11)** [F: `owner-checkpoints.md` "Hands-on play (T644, O-1)"]

- [F] A: liked best overall, "A has more colours". B: rejected, "the assets look too hyper-realistic". C: "I almost like C even more than A, but it definitely lacks colour." A and C: "A mix of A and C might be great."
- [F] Problems in all looks (owner-confirmed "Für alle Looks"): badges far too large and obtrusive; the machine card moves up and down while the "storage is full" line appears and disappears; visual elements and item icons are missing, so it looks "much more like a dry app" than a cosy game.
- [F] These three problems are not direction discriminators [F: same section, "Consequences"].

### 2.1 Option A: Enhanced Pixel Art (approve as is, with conditions)

- **Strengths**
  - [F] Owner's favourite on the phone, for its colour [F: T644].
  - [F] Best composition score (D4 4) and the only look that keeps a readable composition at `phoneP-card` [F: `rubric/result.md`; AD justification].
  - [F] Best mood match to World Bible v0.3: haze exactly `dusk_sky_1`, lamps exactly `lit_0`/`lit_1` [F: `world-conformance-f007-m2.md` §6].
  - [F] Meets SC-003 silhouettes; clearest placement ghost [F: `trials-f007.md`; `playtest-f007-m2.md` A].
  - [F] Least new tooling: the pixel pass already existed [F: `research.md` R04 rationale].
- **Weaknesses**
  - [F] World art 15.1 MB, almost twice the frozen 8 MB, already at M2 scope (stage 0, one stage-1 machine, one finish tier) [F: `performance-m2.md` §4.2, §6].
  - [A] M5 adds stages 1 to 3 and finish tiers for every machine (OD7-16); with full frame loops per stage this grows to a multiple of 15 MB. Only part-layer stages on one base loop could hold it, which is unproven. Check: page plan per stage in M4.
  - [F] Integer scaling is kept for A (R15), and at 640 x 360 A shows only about 6 machines [F: `research.md` R15; `uiux-f007-m2.md` §2].
  - [A] Pixel art cannot shrink below scale 1 without losing crispness, so A has no clean route to fit the whole factory at 640 x 360. Check: an M4 camera spike.
  - [F] Storage-full 0/16 (glyph confused with the chevron); materials D2 2, SC-005 fails; chevron contrast 1.70 to 1.87:1 [F: `trials-f007.md`; AD justification D6].
  - [F] A's skyline reads as a city (W-06); A depot overhangs the kerb by about 0.9 units [F: `world-conformance-f007-m2.md` W-06; `directions/A.md` §9 "Depot (M2)"].
- **Rubric**: see 2.0; fails D2, D5, D6, D8.
- **Trials**: SC-003 meets; SC-005 fails; SC-008 fails storage-full.
- **Performance and memory**: 60 Hz, GPU busy 2.6 against 1.9 ms, SetPass +19 % (measured); world art over budget (measured).
- **Production effort** [A]: per machine family, a Blender render plus the pixel pass, palette quantisation and hand clean-up per frame; the first Smelter was rejected and redone [F: wiki `f007-batch-7-remaining-machines.md` "T618 first review rejected the Smelter"]. Effort per stage scales with frame count.
- **Maintainability** [A]: any form change means re-rendering and re-cleaning every frame of every stage; the RGBA32 page budget is the binding limit.
- **Fit for free building, conveyors, regions** [A]: rotation needs extra sprite sets per facing (memory); conveyors as tiled pixel strips are cheap; a new region needs a new D48 RGBA32 environment set, which pushes against the page and memory budget.

### 2.2 Option B: Stylized 3D-to-2D

- **Strengths**
  - [F] Best state readability: D6 4, storage-full 12/16, frames 8/8; chevron plated at 5.1:1 [F: `rubric/result.md`; `trials-f007.md`; AD justification D6].
  - [F] SC-003 met; memory 2.61 MB ASTC 6x6 [F: `trials-f007.md`; `performance-m2.md` §4.2].
  - [F] Its Blender models are the base of C's meshes [F: `research.md` R06 "using the same models as B"].
- **Weaknesses**
  - [F] **Rejected by the owner** on taste: "too hyper-realistic" [F: T644].
  - [F] Crops the factory at 1080 x 2400 (vein and store not visible, third column cut); D4 and D8 score 1 [F: `playtest-f007-m2.md` D1; `rubric/result.md`].
  - [F] UI/UX FAIL on five findings; depot reads like a machine (W-09); warm lamps unlit (W-05) [F: `uiux-f007-m2.md`; `world-conformance-f007-m2.md` §5].
  - [F] Release-config check for B not run [F: `performance-m2.md` §9 gap 2].
- **Rubric / trials**: see 2.0.
- **Performance and memory**: 60 Hz, GPU +0.4 to +0.95 ms, SetPass +7 to +10 % (measured).
- **Production effort** [A]: model, Cycles render of every frame plus emissive and shadow layers per stage; highest render time per family.
- **Maintainability** [A]: any change re-renders frame sequences; memory levers (L1 to L7) add pipeline steps [F: `directions/B.md` §13.2].
- **Fit for free building, conveyors, regions** [A]: rotation needs re-rendered sprite sets per facing; conveyors and regions as pre-rendered tiles are feasible but render-heavy.
- [R] Do not take B forward. Keep its indicator plating (5.1:1 plate contrast) as a rule for any direction.

### 2.3 Option C: Hybrid 2.5D (approve as is, with conditions)

- **Strengths**
  - [F] Best silhouettes (D1 5); smooth 30 fps loops [F: `rubric/result.md`; AD justification D1, D7].
  - [F] Owner almost preferred it to A [F: T644].
  - [F] Lowest memory (1.65 MB + 0.64 MB meshes) and lowest SetPass (about 16 against 39) [F: `performance-m2.md` §4.2, §6].
  - [F] Uses the F006 pitch (70 x 54), so the F006 deck suites pass under C (`ReducedMotionWorldTests` 3/3) [F: `directions/C.md` §19 "Pitch"; `ux8-per-profile-f007-m2.md` table].
  - [F] UI/UX: the only prototype not failed outright at 1080 x 2400 (CONDITIONAL) [F: `uiux-f007-m2.md` Verdict].
  - [F] Its colour comes from a per-material ramp texture, one row per material [F: `directions/C.md` §3 "Material read"].
- **Weaknesses**
  - [F] "Definitely lacks colour" (owner); the cool key light merges steel, iron and concrete into one blue-grey family (D2 2.5); deck field above the ground band (W-04); warm lamps unlit (W-05) [F: T644; AD justification D2; `world-conformance-f007-m2.md` W-04, W-05].
  - [F] Lowest machine-to-pad contrast of the four looks [F: `playtest-f007-m2.md` C; wiki `f007-batch-9-m2-reviews-and-owner.md`].
  - [F] Storage-full 4/16 (small sample); chevron contrast 2.19:1 [F: `trials-f007.md`; AD justification D6].
  - [F] D4 and D8 score 1 because the card and the viewport crop machines at `phoneP-card` [F: AD justification D4, D8].
  - [F] Shipping C changes the shipped renderer: M2 runs it through a dev-only second URP asset with a Universal Renderer (Forward); the shipped asset keeps one 2D renderer [F: `research.md` R06 amendment ARCH-2]. This is a renderer change inside URP 17.6, not a pipeline change (spec A-4), but it touches variants, the release check and the DevOps gate (FR-038).
  - [F] C needed four parent fix tasks in M2: T648 lit clay, T649 LF export, T650 scene lighting, T651 content-key check [F: wiki `f007-batch-7-remaining-machines.md`, `f007-batch-9-m2-evidence.md`].
  - [F] Overdraw peak 26 at the top zoom (estimated), the highest [F: `performance-m2.md` §8].
- **Rubric / trials**: see 2.0; SC-003 failure is a method limit (finding a).
- **Performance and memory**: 60 Hz, GPU +0.9 ms (2.8 against 1.9), 13 times the triangles, allocations 5.3 to 5.4 KB / 85 to 87 per frame (measured), which is 6 to 10 % above F006.
- **Production effort** [A]: one model per machine and stage part, one shared ramp shader; no per-frame sprite sheets, so a new stage or finish tier is a model variant plus a ramp row, not a page of frames. Engineering effort is the highest (renderer, sorting, lighting, release isolation).
- **Maintainability** [A]: art changes are cheap (edit the model, re-export); the code surface is larger (mesh views, lamp pool, sorting rules, a second renderer in release).
- **Fit for free building, conveyors, regions** [F/A]: [F] free rotation, dynamic lights and any zoom are C's stated rationale, but as potential, not prototype evidence [F: `research.md` R06 rationale; `directions/C.md` §17]. [A] rotation and continuous zoom need no extra texture memory; conveyors and regions can stay 2D floor sprites in the shared style; recolouring a region is a ramp-row change.

### 2.4 Revise R1: "C shapes and light, A colours" (the owner's A and C mix)

**What it is** [R]: C's lit meshes, silhouettes, animation, renderer and 2D environment stay. A's colour world replaces C's cool, grey one:

1. The C ramp rows are rebuilt from A's per-material palette ramps (A's ≤ 96 colours, 5 to 6 tones per material) [F: `research.md` R04 "Palette"; `directions/C.md` §3].
2. The key light is warmed from neutral-cool towards the A dusk, and running machines' lamps are on, matching `lit_0`/`lit_1` as A does [F: W-05 and §6 "A ... lamps exactly `lit_0`/`lit_1`"].
3. The C deck field is brought into the WB ground band with more value separation from the machines (fixes W-04 and the low machine-to-pad contrast).
4. Iron gets its own ramp (darker, warmer, rougher than steel), because iron reads as steel in every look [F: `trials-f007.md` finding (c)].

**Why C's base and A's colours, not the reverse** [A]: colour in C lives in one ramp texture and a light, so it is cheap to change; shape, 3D light and smooth motion cannot be added to pixel art without redrawing every frame. A's environment pixels (D48, RGBA32, point filtered) would clash with smooth meshes, so the environment stays C's 2D ASTC set, recoloured.

- **Strengths** [A unless marked]
  - Answers the owner's own words: C's look with A's colour.
  - Keeps C's measured advantages: D1 5, lowest memory, lowest SetPass, 60 Hz on the Pixel [F: §2.0].
  - Targets C's measured weaknesses directly: D2 (colour and materials), W-04, W-05, low machine-to-pad contrast.
  - Continuous zoom is allowed for a mesh look (R15), which is the clean route to fit the whole factory at 640 x 360 [F: `research.md` R15 "B and C may adopt continuous zoom"].
- **Weaknesses** [A]
  - **Unbuilt and unmeasured.** No capture, score or trial exists for it. Its quality is a forecast.
  - Carries every C engineering risk: the renderer change for release, variants, sorting, overdraw peak.
  - More colour could raise clutter (D5) or let machine colours compete with the indicators (FR-029); A's boom already out-saturates the green cue (0.63 against 0.42) [F: AD justification A D2].
  - SC-002 must be re-scored on the blend; nothing guarantees ≥ 4 everywhere.
- **Rubric / trials**: none yet. [R] Re-score SC-002 and re-run SC-005 and SC-008 on the blend before M4 rules freeze.
- **Performance and memory** [A, estimated]: same as C within noise; a ramp texture and light colour change adds no geometry and no pages. Check: one Pixel ABAB run and the 10-minute soak on the blend.
- **Production effort** [A, estimated]: one short revision batch (about 4 to 6 tasks): ramp rows and iron ramp, light and lamp state, deck recolour, the indicator rework of §3.3, the camera framing rule of §5, a re-capture and re-score. Smaller than a new direction, because models, rig and integration exist.
- **Maintainability / fit for free building, conveyors, regions**: as C.

### 2.5 Revise R2: a new concept round

- [F] US3 scenario 2 allows a revision when no candidate meets the wanted quality.
- [A] A new round would cost about as much as M2 again (three briefs, first machines, world integration), and the owner has already named what he likes (A's colour, C's look).
- [R] Not recommended.

---

## 3. Recommendation

### 3.1 The recommendation

[R] **Choose "revise" in the form of R1 ("C shapes and light, A colours"), as a short, bounded revision, not a new round:**

1. **Mockup first (hours).** Two or three still recolours of existing C captures in A's palette (warm key, lamps on, iron ramp, deck in band) for the owner to pick from, per the owner rule "mockups before building" (2026-12-11).
2. **Build the picked variant in engine (one batch).** Include the cross-look fixes of §3.3 and the camera rule of §5.
3. **Measure and score.** Re-capture with the same matrix; re-run SC-002 (two reviewers, separate sessions), SC-005, SC-008; one Pixel ABAB run plus the 10-minute soak.
4. **Owner look on the Pixel**, then the T636 record names R1 as the direction with its geometry and factor, and M4 starts.

[R] Reject B (owner taste, framing, release gap). Keep A and C as the two parents of R1, not as candidates on their own.

### 3.2 Reasoning

- [F] No look passes SC-002, so approving any of A, B or C as is would need an owner exception [F: `rubric/result.md`].
- [F] A as is breaks the world-art budget by about two times already at M2 scope [F: `performance-m2.md` §6].
- [A] Its M5 growth (four stages, finish tiers) makes that worse, and its integer-only camera has no clean fit at 640 x 360.
- [F] C as is lacks the colour the owner asks for, and its weak dimensions sit in colour, contrast, indicator plating and framing [F: T644; AD justifications].
- [A] Those are the cheapest things to change in C, and A's palette shows the colour the owner liked.
- [F] The owner named the mix himself [F: T644].
- [R] R1 is therefore the smallest step that answers the owner's taste and the measured gaps together.

### 3.3 Conditions for any direction (cross-look problems from T644 and the reviews)

These are not discriminators; every option needs them [F: `owner-checkpoints.md` T644 "Consequences"].

1. [R] **Smaller, calmer indicators (FR-029, owner "badges far too large").** The prototypes draw the F006 badge glyph scaled to the machine, about 0.45 to 0.65 of machine height, and at 36.5 to 48.7 pt [F: `uiux-f007-m2.md` §3; AD justification D6]. See the defaults in §6.2.
2. [R] **Machine card must not jump.** The "storage is full" line must keep its space when hidden. This is a shared-shell layout defect, not art; carry it as its own small fix task when M4 to M6 tasks are generated.
3. [R] **Storage-full glyph distinct from the upgrade chevron**, re-trialled under SC-008 [F: `trials-f007.md` finding (b)].
4. [R] **Trunks drawn** (W-01): one static trunk per machine to the depot, as World Bible v0.3 s1 and OD-2 already require. This shows where output goes and adds the "something flows here" life the owner misses.
5. [R] **Empty location shows a "build here" mark** (UI/UX N4).
6. [R] **Whole loop in view** (vein, all 12 locations, depot) at the default framing; see §5.

### 3.4 Assumptions (labelled)

- [A] A1: Recolouring C through its ramp rows and light reaches A's colour richness without new models. Check: the mockup round, then the re-capture.
- [A] A2: More colour does not push D5 (clutter) or FR-029 (indicator dominance) the wrong way. Check: the re-score and the Art Director salience review.
- [A] A3: Continuous zoom for meshes fits vein, 12 locations and depot at 640 x 360 with every location's hit area still at least 44 pt. Check: an M4 camera test per class.
- [A] A4: The blend's phone cost equals C's within noise. Check: one Pixel ABAB run.
- [A] A5: The 5 KB / about 80 allocations per frame come from the shared game or dev build, not from a look, because F006 shows them too [F: `performance-m2.md` §6]. Check: the attribution run.
- [A] A6: Item icons and cosy details are a scope question, not a style question; R1 does not depend on the answer.

### 3.5 Risks

| Risk | Label | Mitigation |
|---|---|---|
| R1 is unbuilt; it might not reach SC-002 | [A] | Mockup gate before engine work; re-score before M4; owner exception only as last resort |
| Shipping the Universal Renderer changes variants, release isolation and the F004 URP foundation | [F: `research.md` R06 ARCH-2] / [A] | DevOps and Technical Art gates in M4; release check with variant counter; plan decision |
| No 10-minute drift verdict exists for any look; C showed an unexplained minute-8 gap and +8.8 MB Graphics PSS in an earlier adb set | [F: `performance-m2.md` §8, §9, §10] | Run the soak on the blend with the screen held on, before budget set v2 is approved |
| Allocations above the frozen 0 in every look, unattributed | [F: `performance-m2.md` §6] | Attribution run before budget set v2 (draft interim rule: no direction above F006 by more than 10 %) |
| C overdraw peak 26 and mean 6.6 at the top zoom against a draft limit of 7.0 | [F: `performance-m2.md` §3B, §8, estimated] | Cap the maximum zoom; re-measure on the blend |
| Reduced-motion proof missing for site worlds: `ReducedMotionWorldTests` 0/3 under A and B (the `world.layout.pitch.f006only` guard refuses a non-F006 lattice), and the 3/3 under C measures the F006 test deck, not the C site | [F: `ux8-per-profile-f007-m2.md` "Findings for T635"; `directions/C.md` §19 (e)] / [A] | A profile-aware reduced-motion test for the site environment and machines in M4 or M5 (SC-010 binding) |
| SC-003 cannot separate looks with the current method | [F: `trials-f007.md` finding (a)] | Re-run with a labelled reference sheet or cluster scoring |
| Tap wording: research R19 says a tap on a painted pixel selects that machine; the D3 envelope rule selects by layout cell | [F: `uiux-f007-m2.md` N1] | Art Bible v2 states D3 as governing |
| Comparison evidence is editor Play Mode, not player builds | [F: `po-f007-m2.md` US2-1 (a)] | Owner played the dev APK on the Pixel (T644); M5 evidence from player builds |

### 3.6 Known open items carried (not fixed here)

- [F] SC-009 not measured at M2 (owner skip 2026-12-08); binding at M6 [F: `owner-checkpoints.md`].
- [F] SC-003 method limit (finding a) [F: `trials-f007.md`].
- [F] A storage-full glyph against the chevron [F: `trials-f007.md` finding (b)].
- [F] W-01 no trunks; W-03 the run camera shows little boundary and stage content [F: `world-conformance-f007-m2.md` §5].
- [F] B and C cropped by the run camera (B at 1080 x 2400; C at `phoneP-card`) [F: `playtest-f007-m2.md` D1; `comparison/README.md` "Decisions and notes"].
- [F] Phone gaps: 10-minute soak and release check B [F: `performance-m2.md` §9].
- [F] Emulator paces 45 to 50 FPS for every look including F006, so the emulator budget ranks nothing [F: `performance-m2.md` §6].
- [F] A world art 15.1 MB over 8 MB [F: `performance-m2.md` §4.2].
- Carried from the parent packet, for the feature close: the T630 QA nits; the T632 QA nits (`performance-m2.md` §7 item 2, the §6 "≥ 50 ms" cell, and the summary paragraph after the §6 table); the rubric wording nits for D6 (edge case) and the depot hit area; the `data-model.md` RubricScore dimension count (10 → 8) to be confirmed at close.

---

## 4. Implied Art Bible v2 and World Bible changes (for R1)

[F] Art Bible v2 is a new document `docs/art/F007-art-bible-v2.md` that supersedes `F004-PAB v1.1.2` section by section, with a migration table and owner sign-off (R22, FR-017, FR-018). A change of density, palette, shading or outline rules is a major version (FR-033). [R] Each row below is a proposed rule for M4, not a decision.

### 4.1 Art Bible v2 (major version)

| Topic (FR-018) | Proposed rule for R1 | Basis |
|---|---|---|
| Projection and camera | 2:1 isometric orthographic, unchanged; continuous zoom between "whole loop fits" and the current prototype scale; `CameraScaleModel` and crispness tests re-baselined, never deleted | [F: `research.md` R15]; [R] |
| Machines | Real-time meshes, one shared ramp (toon) shader, SRP Batcher compatible; rigid-transform animation on the shared clock | [F: `directions/C.md` §3] |
| Colour | Ramp rows built from A's per-material palette ramps (5 to 6 tones per material); warm accents `lit_0`/`lit_1` on lamps and the smelter mouth; iron gets its own ramp distinct from steel | [F: `research.md` R04; `trials-f007.md` finding (c)]; [R] |
| Light | One dusk key light, warmer than C's, plus flat ambient (`MeshLookLighting`); lamps on while running, off when stopped; contact-shadow blobs only, no shadow cascade; lit floor | [F: owner answers Q6, G2 in `owner-checkpoints.md`]; [R] |
| Environment | 2D sprites, ASTC 6x6, bilinear, mips off on atlas pages, 1 MiB page cap, C's 96 PPU; deck field inside the WB ground band | [F: `performance-m2.md` §4.2, §8 page rule; W-04] |
| Value separation | Machine body against its pad at least the environment value-step (1.3) | [F: wiki `f007-batch-8-environments-and-world-integration.md` "Value-step rule"]; [R] |
| Indicators | See §6.2 defaults; normative glyph on a plate, plate contrast ≥ 3:1 | [F: spec FR-027b; R10]; [R] |
| Motion | Reduced motion holds a still pose for machines and environment; the flash limit carries over | [F: FR-030, SC-010] |
| Silhouettes | Worst-pair IoU ≤ 0.70 over every stage, tier and frame | [F: `po-f007-m2.md` US2-2; SC-003] |
| Selection | The D3 envelope rule governs (layout cell, not painted pixel) | [F: `uiux-f007-m2.md` N1]; [R] |
| Renderer | World camera on the Universal Renderer (Forward) in release; UI unchanged; variant count reported per graphics API against budget set v2 | [F: `research.md` R06 ARCH-2]; [R] |
| Migration | F004/F006 machine and depot sprites: replaced in M5; floor, boundary, background: replaced; F006 indicator badges: replaced by the v2 indicator; UI Toolkit UI: kept | [F: R22 migration rule]; [R] |

### 4.2 World Bible (v0.3 to a v0.4 clarification)

- [F] The conformance review found no WB v0.3 text conflict that needs a new version; W-04 may need a one-line clarification [F: `world-conformance-f007-m2.md` §7].
- [R] Proposed clarifications only:
  1. **Trunk depiction at the production pitch (W-01):** one static trunk per machine to the depot, drawn under the machines, never parallel to a cosmetic run; shown in the default framing.
  2. **Ground band (W-04):** the deck field counts as ground for the s9 band.
  3. **Lamps (W-05):** running machines and the gantry show lit warm lamps.
  4. **Framing (W-03):** the default view shows the vein, all 12 locations and the depot.
  5. **Mood checker (W-14):** name the task that builds `mood_anchors.py`.
- [A] "Cosy" details must still carry a stated industrial purpose (WB s10, s11 forbid people, vehicles and signage). If the owner wants cosier touches beyond that, it is a World Bible change he decides, not an art detail.

---

## 5. Proposed production geometry and machine-area factor

- [R] **Pitch: 70 x 54 art px (2.9166667 x 2.25 world units), the F006 lattice, as C used it.** No bays or grouping. Portrait 3 columns, landscape 4 columns.
  - [F] C at this pitch already measures 4.8x (phone portrait) and 2.4x (tablet) the F006 body area [F: §2.0 table].
  - [F] The F006 deck suites pass at this pitch (`ReducedMotionWorldTests` 3/3 under C) [F: `ux8-per-profile-f007-m2.md`].
  - [F] A's denser pitch (70 x 46) gave A smaller machines than its F006-pitch capture (17,756 against 23,941.5 px at emuP) [F: sidecars `A-proposed-emuP-t100-dense.json`, `A-same-emuP-t100-dense.json`].
  - [A] Tall meshes overhang their back neighbour; a denser vertical pitch would add occlusion of back-row cues.
- [R] **Framing rule: the default fit view shows the vein, all 12 locations and the depot in full, on every required class including 640 x 360**, with every location's hit area at least 44 pt (F006 FR-005, R09). The space gained by larger machines goes into showing the whole loop, not into cropping it.
- [R] **Machine-area factor: 2.0** (median body area at the default framing against F006, phone portrait and tablet). This is above the spec minimum of 1.5.
  - [F] Measured headroom under the current framing: 4.8x on phone portrait and 2.4x on tablet for C [F: §2.0].
  - [A] Widening the view to show the vein and depot costs some of that headroom, most on the tablet. If the M4 measurement of the blend on the tablet falls below 2.0 but stays at or above 1.5, the M4 record reports it to the owner rather than cropping the loop.
- [F] The factor does not bind at 640 x 360 (SC-004 names phone portrait and tablet); FR-011a fitting does [F: spec SC-004, FR-011a].

---

## 6. Questions for the owner, and what the agent decided

### 6.1 The smallest set of questions (plain language)

**Q1. Which look should we build?**
Our advice: take the mix you suggested, **C's shapes, lighting and movement with A's colours**. We would first show you 2 or 3 recoloured still pictures of C (an hour or two of work), you pick one, and only then we build it in the game for one more look on your phone.

- Yes, build the mix this way (recommended)
- Take A as it is
- Take C as it is, with more colour added later
- Something else

To look at again: all four looks side by side `reviews/comparison/sheets/sheet-emuP-t100-dense.png`; the whole site of A and C `reviews/comparison/context/A-whole-site-context-stage2-dense.png` and `reviews/comparison/context/C-whole-site-context-stage2-dense.png`; A and C moving `reviews/comparison/motion/A-same-emuP-t100-dense-motion.apng` and `reviews/comparison/motion/C-same-emuP-t100-dense-motion.apng`.

**Q2. Should the normal view always show the whole factory, from the ore vein to the store?**
In the test looks the machines got bigger, but the vein and the store were partly or fully cut off. Our advice: always show the whole loop; machines stay at least twice as big as today.

- Yes, always the whole loop (recommended)
- No, bigger machines matter more; cut the edges if needed

**Q3. Item icons and cosy touches: now or later?**
You missed item icons and cosy details ("dry app"). This overhaul is about the factory world. Icons for ore, bars and parts in the menus and cards are new interface work.

- Add them to this overhaul (more work before it is finished)
- Make them the next feature right after this one (recommended)

[F] Not asked, because they are already decided or are not owner questions:

- the projection: it stays isometric in every option (FR-015);
- B: you rejected it in T644;
- the badge size and the jumping machine card: you already said both must change, so they are conditions (§3.3);
- an SC-002 exception: not needed now, because R1 is re-scored first.

### 6.2 Agent-decided defaults (the owner may veto any line)

| Default | Reason (one line) |
|---|---|
| Indicator glyph at 24 pt at the fit view and a fixed screen size that does not grow with machine art or zoom | The prototypes scaled the F006 badge to 36.5 to 48.7 pt and 0.45 to 0.65 of machine height, which the owner called far too large (FR-029). |
| Every glyph on a plate with ≥ 3:1 contrast, including the upgrade chevron | Unplated chevrons failed at 1.70 to 2.19:1; B's plated cue scored D6 4. |
| Upgrade chevron smaller and less saturated than problem glyphs; running machines show nothing | Problems must win attention; FR-027b already says running machines show no problem indicator. |
| A new storage-full glyph shape with no upward arrow | Storage-full was confused with the chevron in A and C (finding b). |
| The "storage is full" line keeps its height when hidden | Removes the card jump the owner saw in every look. |
| Trunks drawn per WB v0.3 s1 (one per machine to the depot) | The rule is already approved; W-01 is the only shared conformance failure. |
| Continuous zoom for the chosen mesh look | R15 allows it for B and C; it is the clean fit for 640 x 360 (FR-011a). |
| Pitch 70 x 54 and machine-area factor 2.0 | See §5: measured headroom, tested pitch, fewer occlusion risks. |
| A profile-aware reduced-motion test for the site world and meshes | SC-010 is binding; the existing suite tests only the F006 deck. |
| Iron gets its own ramp, darker and warmer than steel | Iron read as steel in every look (SC-005 finding c). |
| The 10-minute Pixel soak (screen held on) and a release-build check run on the chosen look before budget set v2; the B release check is dropped | Closes the open T632 gaps for the look that ships; B is not taken forward. |
| An allocation attribution run before budget set v2 | The 5 KB per frame exists in every look including F006, so it is not a direction cost. |
| SC-003 re-run with a labelled reference sheet or cluster scoring | The blind naming method measured name guessing (finding a). |
| The D3 envelope rule governs tap selection in Art Bible v2 | Resolves the R19 and D3 wording conflict (N1) as built and tested. |
