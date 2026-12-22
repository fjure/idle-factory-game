# Implementation Plan: Visual Direction Reboot — Stylized Industrial 2.5D

**Branch**: `feat/007-stylized-industrial-visual-reboot` | **Date**: 2026-11-27 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/007-stylized-industrial-visual-reboot/spec.md`, clarified 2026-11-27 with 3 plus 5 owner answers.

## Summary

F007 replaces the current D24 pixel-art presentation with a richer, stylized industrial look. It changes no gameplay, economy, content or save state.

The approach is evidence first:

- **M1** audits the F006 look, including a physical-phone baseline.
- **M2** builds three full-parity in-engine prototypes in one development build. They are switched through a presentation-only **look profile** (`contracts/look-profile.md`) and share one dusk lighting mood (World Bible v0.3):
  - **A** Enhanced Pixel Art at D48;
  - **B** Blender-rendered high-resolution sprites;
  - **C** hybrid real-time 3D machinery on the Universal Renderer.
- M2 then compares the three with the current look through a capture matrix, independent trials, a quality rubric, and phone, emulator and Windows performance.
- **M3** is the owner's decision.
- **M4** writes Art Bible v2, the pipeline v2 freeze and budget set v2.
- **M5** replaces the asset families incrementally; they go live as they merge.
- **M6** is the final acceptance.

Tasks are generated now for M1–M3 only. M4–M6 are generated after the decision (research R01).

## Technical Context

**Language/Version**: C# for Unity `6000.6.0f1` (.NET Standard 2.1). Python, as pinned in `tools/art-pipeline/pyproject.toml`, for the pipeline, checks, trial and measurement scripts.

**Primary Dependencies**: Existing.

- URP 17.6.0, with the 2D Renderer, plus the Universal Renderer for the C1 prototype only (R06).
- UI Toolkit, Input System and Unity Test Framework.
- Blender 5.2.1 with `rig-v3.blend`, derived from `rig-v2`.
- ComfyUI with Z-Image-Turbo, for concepts and material textures only.

**No new Unity package.** A package change would need a separate plan decision (AGENTS.md).

**Storage**: No save or content change.

- Presentation assets:
  - `LookProfile`;
  - `MachineBuildOutStages`;
  - `LayoutPitchSettings`, which extends `WorldCompositionSettings`.
- The development-build profile selection may sit in the display-preferences file.
- Art lives in:
  - `art-source/f007/`;
  - `Assets/IdleFactory/Art/F007/Prototype/{A,B,C}/` (M2);
  - `Assets/IdleFactory/Art/F007/` (M5).

**Testing**:

- Edit Mode, Play Mode, and the tagged `StandalonePlayer` tests;
- the art-pipeline pytest suite;
- the emulator journey per look;
- the phone measurement scripts;
- independent trials and the rubric;
- owner trials (R18, R19).

**Target Platform**: Android ARM64 IL2CPP on the physical phone (Google Pixel 11 Pro, Android 17), plus the emulator at 1080x2400 and 420 dpi, plus the Windows Standalone player. No physical tablet exists. The tablet class is captured through the Windows player's tablet resolution.

**Project Type**: A single Unity 2D game repository with offline art tooling.

**Performance Goals**: M2 measures against the F004/F006 frozen budgets (R17). M4 sets budget set v2, which the owner approves. Budget set v2 covers:

- texture and atlas memory;
- the page rule, re-measured for ASTC (R13);
- variants and SetPass;
- 0 steady-state allocations;
- phone frame pacing, plus a 10-minute sustained run.

**Constraints**:

- FR-001, and the 12-location model (densified on screen only, FR-005).
- One camera writer. The integer camera model stays in M2.
- Machines link only to the depot (OD-2).
- Scene and prefab changes go through Unity tooling only.
- Resource leases. The `emulator` lease also covers the phone (R16).
- Prototype assets are excluded from release builds.

**Scale/Scope (M1–M3)**:

- 3 directions × (4 machines + depot + environment + indicators + effects + 2 stages of 1 machine type).
- A capture matrix of 70 cells. It is derived from 5 class variants (phoneP-card counts twice, at 100 % and 200 % text) × 2 factory states × 7 look and geometry columns (F006 in the same geometry only; A, B and C each in both geometries).
- One renderer spike (C1).
- About 20 new or extended test files.

## Constitution Check

*GATE: passed before Phase 0. Rechecked after Phase 1 design.*

| Principle | Evidence | Result |
|---|---|---|
| I. Correct observable behaviour | FR-001 is guarded by the determinism parity test across profiles. Every SC has a method (R18). Hypotheses are labelled and named for measurement. | PASS |
| II. Domain architecture, explicit state | All new state is authored presentation data, and an ownership table exists (data-model). Nothing enters the domain or the save. The build-out stage is a pure function of level. | PASS |
| III. Deterministic, data-driven | Profiles, pitch and stage thresholds are authored assets. Renders are seeded and reproducible within a stated tolerance. The capture fixtures are seeded. | PASS |
| IV. Tests protect behaviour | Contract tests per rule (look-profile). Pipeline checks. An explicit re-baseline list. No silent deletion (R19). | PASS |
| V. Simplicity | One seam (look profile) reuses the catalog, layout, effects and camera. There is no per-direction branch and no scene copies. See Complexity Tracking for the Universal Renderer prototype. | PASS (one justified item) |
| VI. Measured performance | The phone, emulator and Windows ABA. The page cap is re-measured before relaxing it. Budget set v2 is approved before M5. | PASS |
| VII. Human authority | Q1–Q3 and the five clarify answers are recorded. M3 is owner-only. WB v0.3, Art Bible v2 and budget v2 need owner approval. The geometry is approved in principle, and its details are decided at M3. | PASS |
| VIII. Traceability | FR/SC → R → contract → test (table below). Tasks for M4–M6 are regenerated and analysed after M3. | PASS |
| IX. Independent review | Producers never review their own work. The rubric and trials run in separate sessions. Plan reviews are listed below. | PASS |
| X. Safe delivery, durable knowledge | Prototype isolation, versioned bibles, provenance, wiki ingest after the plan and per batch. | PASS |

## Owner decisions

| ID | Decision (2026-11-27) | Source |
|---|---|---|
| OD7-1 | F006 closes in parallel. AD-1, AD-4 and AD-7 move to F007. PERF-9 is closed by the M1 phone baseline. C-68 stays with F006. | Spec Q1 |
| OD7-2 | All three directions are built at full prototype parity. | Spec Q2 |
| OD7-3 | A physical phone provides the performance evidence. | Spec Q3 |
| OD7-4 | One shared dusk mood, through World Bible v0.3. | Clarify 1 |
| OD7-5 | Families go live as they merge; a temporary style mix is accepted. | Clarify 2 |
| OD7-6 | A short upgrade effect plus 2–3 build-out stages per machine type, from existing levels. Refined by OD7-15: 3 stages, plus a prestige finish tier; OD7-16: 4 stages. | Clarify 3 |
| OD7-7 | A small integrated status indicator replaces the free-standing badges. | Clarify 4 |
| OD7-8 | Denser on-screen location geometry is approved in principle. The concrete geometry is decided at M3. | Clarify 5 |
| OD7-9 | Phone: **Google Pixel 11 Pro, Android 17**. No tablet is available (owner, 2026-11-27). The SoC, GPU, resolution and refresh rate are read from the device in T601. | R16 |
| OD7-10 | *Pending (M2)*: World Bible v0.3 approval, before M2 scoring. | R21 |
| OD7-11 | *Pending (M2)*: approval of the rubric anchors, before scoring. | R18 |
| OD7-12 | *Pending (M3)*: the direction, the geometry, the machine-area factor and their conditions. | FR-016 |
| OD7-13 | **Yes**: the owner plays each direction on the Pixel before M3 (O-1, 2026-11-27). | PO-1, FR-016a |
| OD7-14 | **Yes**: three owner go/adjust checkpoints in M2 (after briefs and WB v0.3; after one machine per direction; at the C1 result). There is no elimination without the owner's explicit word (O-2). | PO-2, FR-016a |
| OD7-15 | **Hybrid** (O-3). Build-out stages follow the level milestones (refined by OD7-16) and drop back with prestige. In addition, a persistent facility finish tier comes from the persisted `PrestigeCount` and survives resets. Neither adds a reward or a save field. | GS-1, GS-2, FR-027a, FR-027c |
| OD7-16 | **Four looks** (2026-11-29): build-out stages 0–3 at the speed milestones 10, 25 and 50, one per milestone a player can reach; stage 3 is the fully built look. Level 100 gets no look in F007 because it is unreachable before a prestige. Standing rule: a feature that makes a further speed milestone reachable adds the matching stage for every machine type. Finish tiers 1/3/6 stay unchanged. | FR-027a, T646 |

## Implementation lane

- **Lane: MAQA**, as in F004 and F006.
- **Gates.** The bootstrap gates verified for F006 still hold on `main` `ac49f6c8`. They are re-verified by the parent before `$speckit-maqa-sync`: labels, `maqa-config.yml` commands, constitution and wiki.
- **Task IDs.** The range T600–T699 is reserved; no existing Issue title uses it (R20).
- **Batch end.** Each batch ends with the `after_implement` hooks (`$speckit-wiki-ingest`, `$speckit-learn-review`) and the hook gate.
- **M2 and the Play-Tester.** M2 changes no core loop. The Play-Tester runs once on the prototype build to report on feel, and the report goes to the owner.
- **Resource labels and batch gate (OPS-7).** Issues carry `resource:unity`, `resource:emulator` and `resource:gpu` as needed. Phone performance captures hold `unity,emulator,gpu`. Every batch ends with `scripts/test-unity.ps1 -StandaloneWindowsPlayer`.

## Dependencies

| Dependency | Status | Use |
|---|---|---|
| F006 on `main` (`ac49f6c8`) | Closing in parallel (OD7-1) | Layout seam, effects, markers, stages, shell, capture rigs, trial seeds |
| F006 T549 verdict | Pending | Gate for M5 merges only (FR-002) |
| `IdleFactory.DevTools` (`IDLEFACTORY_DEV`) | Exists | Hosts the prototype profile switch and the references (R07) |
| `PresentationSpriteCatalog` registry, `FactoryWorldLayout`, `LatticeLayoutBuilder`, `WorldTapResolver`, `EffectPool`, `PresentationAnimationClock` | Exist | Reused behind the look profile |
| `tools/art-pipeline`, `rig-v2.blend`, `F004ArtIntegration`, `F006SpriteImportPostprocessor`, `AtlasPageBudgetTests` | Exist | Extended (R14) |
| `scripts/test-unity.ps1` and `scripts/check-after-implement-hooks.ps1` art-path triggers | Cover `Art/F004/` only | A DevOps task adds `Art/F006/` and `Art/F007/` (contracts/art-pipeline-v2.md) |
| Blender MCP, ComfyUI MCP, Unity MCP | Blender and ComfyUI MCP are listed in the planning session, but no real tool call has been verified. Unity MCP refused the connection (ECONNREFUSED) | Verified by a real call per assignment; the CLI fallback is recorded (AGENTS.md, `docs/integrations/mcp-readiness.md`) |

## Design

### Components

- **Look profile seam** (`Assets/IdleFactory/Unity/Presentation/Look/`): `LookProfile`, `LookProfileResolver` and the required-key validation. World views ask the resolver instead of fixed catalogs. Profile selection lives in DevTools (development builds only).
- **Layout pitch**: `LayoutPitchSettings` feeds `LatticeLayoutBuilder` and `FactoryWorldLayout` without changing location identity (R09).
- **Machine view v2**: body, shadow, emissive mask and overlay parts per `MachineArtEntry`, plus an indicator view at the `indicatorAnchor` (R10). For C, a mesh view with the same API.
- **Build-out stage**: a pure `stage(level)` from `MachineBuildOutStages` (R11).
- **Environment**: world-boundary and background art per profile, replacing the black void (R15, AD-4).
- **Pipeline**: the `render-hd` and `mesh-export` routes, the checks and provenance (contracts/art-pipeline-v2.md), and `F007SpriteImportPostprocessor`.
- **Evidence tooling**:
  - the comparison capture driver and the sheet generator;
  - the dead-area and machine-area scripts;
  - the rubric JSON schema;
  - the phone measurement scripts (R08, R16, R18).

### Data flow

The data flow is unchanged from F006:

`RunSession` snapshot → presentation models (machine, attention, stage, depot) → world views.

The look profile chooses only the art, layout pitch and camera policy that the views apply. No path flows from presentation back to the simulation.

### Art and technical art

Directions are briefed in `reviews/directions/*.md` against World Bible v0.3, which supplies the mood. Assets follow the pipeline v2 prototype rules. The Art Director reviews every family, and the Technical Artist reviews import, atlases and passes. Interactive modelling uses the Blender MCP; final renders come from the headless batch.

### Performance

R16 and R17. The C1 feasibility spike measures phone frame time before the full C prototype is built. The page cap is re-measured for ASTC.

### Test strategy

See R19. The determinism parity test across profiles is the FR-001 guard. All suites stay green with `F006` as the shipped default throughout M1–M3.

### Requirement traceability (M1–M3 scope; M4–M6 at regeneration)

| Requirement | Research | Contract or record | Test or evidence |
|---|---|---|---|
| FR-001, FR-009 | R07 | look-profile rules 1, 4 | `LookProfileDeterminismParityTests`, `ReleaseBuildExcludesPrototypeAssets` |
| FR-002 | R02 | — | F006 closeout record; merge-gate check before M5 |
| FR-003, FR-004 | R01 | — | Analyze after regeneration; SC-013 git check |
| FR-005, FR-026 | R09 | look-profile rules 6, 7 | `LookProfileLayoutIndependenceTests`, `OverhangTapTests` |
| FR-006 | R03 | evidence: `audit-f007.md` | Audit review (Art Director, Technical Art, UI/UX) |
| FR-007, FR-007a | R04–R06, R21 | `directions/*.md`, WB v0.3 | World Designer and Art Director reviews; owner approval |
| FR-008, FR-010 | R04–R06 | look-profile required keys | `LookProfileResolutionTests`; prototype review |
| FR-011–FR-013 | R08 | evidence: capture rules | Sheet generator (0 missing cells) |
| FR-014, FR-032 | R13, R16, R17 | `performance-m2.md` | Phone, emulator and Windows ABA; page-cap measurement |
| FR-015 | R04–R06 | — | All three use isometric 2:1 |
| FR-016 | — | evidence: decision brief | Owner record |
| FR-020, FR-021, FR-027a | R11, R14 | art-pipeline-v2 checks | IoU check, `MachineBuildOutStageTests` |
| FR-027, FR-027b, FR-028, FR-029 | R10 | indicator keys | Blind naming, timed trial, salience review |
| FR-030, FR-031 | R12 | look-profile rule 10 | Reduced-motion tests, flash check |
| FR-034 | R14 | art-pipeline-v2 provenance | Pipeline refusal tests |
| FR-037, SC-002 | R18 | `rubric-anchors.md` | Rubric JSON |
| FR-038 | R20 | — | Review records |

### Review waves and role disposition

1. **Plan reviews** (before tasks; read-only, separate sessions). **Done 2026-11-27** on `4238827e`. All ten lenses return APPROVE WITH CONDITIONS, with no blocker. The findings and dispositions are in `reviews/plan-reviews.md`, and the accepted ones are applied in this revision. Three owner decisions (O-1 to O-3) are open. The lenses were:
   - Software Architect (High): look-profile seam, C1 renderer;
   - Art Director: direction definitions R04–R06 and rubric approach;
   - Technical Artist: R13, R14;
   - Performance Engineer: R16, R17;
   - UI/UX: R10, R15;
   - World Designer: R21;
   - Game Designer/PO: scope and milestones;
   - Test/QA: R18, R19;
   - Game Systems (Low): R11;
   - DevOps (Low): the R16 lease wording and the art-path triggers.

   Findings are recorded in `reviews/plan-reviews.md`.
2. **M1 batch**: Art Director, Technical Artist, UI/UX and Performance on the audit.
3. **M2 batches**:
   - per direction: Art Director, Technical Artist, Software Architect (seam) and Test/QA;
   - once for the whole M2: UI/UX, World Designer, Performance and Play-Tester.
4. **M3**: owner.

### Proposed work breakdown (input to `$speckit-tasks`, M1–M3)

**Phase 0 — Gates and set-up (parent).**

- T600: re-verify the MAQA gates.
- T601: record the Pixel 11 Pro identity (OD7-9), with the SoC, GPU, resolution, density and refresh rate read through `adb`. Check that a profiler-free development APK installs and starts.
- T602: DevOps, Low tier. Covers four changes:
  - name the phone under the `emulator` lease, require `-Serial` when two devices are connected, and require `gpu` for phone performance runs, in AGENTS.md and `docs/agents/workstation-pitfalls.md` (OPS-1, OPS-2, OPS-6, OPS-8);
  - extend the art-path arrays and doc lines to `Art/F004/`, `Art/F006/` and `Art/F007/` (OPS-3);
  - record the manual diff-review rule for URP and quality settings (OPS-5);
  - create the `reviews/` skeleton.

**M1 — Audit.**

- T603: baseline captures and the metric scripts (dead area, machine body area, silhouette IoU on captures), each with pytest known-answer fixtures (QA-8). Pin the fixture seeds and commits in `reviews/comparison/fixtures.json` (QA-9). Freeze the F006 baseline values with the script version.
- T604: Pixel baseline of the F006 look (closes F006 PERF-9). It follows the device protocol (R16) and measures:
  - ABAB runs;
  - GPU time;
  - overdraw;
  - cold load;
  - a 10-minute sustained run;
  - ASTC extension support.
- T605: audit record, constraint dispositions and problem register.
- T606: audit review.

**M2 — Foundations** (sequential before the directions).

- T607: World Bible v0.3, authored by the World Designer and approved by the owner (OD7-10).
- T608: rubric anchors, approved by the owner (OD7-11).
- T609: look-profile seam. It covers:
  - a bootstrap-owned resolver and an `ILookProfileSource` injected at `BeforeSceneLoad` (ARCH-6);
  - per-profile requirement tables (ARCH-5);
  - a dev-only holder scene added only for `IDLEFACTORY_DEV` builds (ARCH-1);
  - the invalid-id fallback (ARCH-11);
  - the parity test per R19, with its negative control (QA-1, QA-2, ARCH-7);
  - the DevTools test runner path with a non-zero count gate (QA-4).

  The architect review is High tier.
- T610: pitch as instance data in world units. It converts `PivotOfCell` and `DeckTileRect` and their 16 call sites, and adds the pitch to `LayoutComposition` equality and `IdentitySuffix` (ARCH-4). It also makes the hit size profile-aware (ARCH-10), and adds the `OverhangTapTests` assertions (UX-4) and the 44 pt and no-overlap negative case (QA-12).
- T611: indicator view at the anchor, plus the scripted, plated or outlined glyph family adapted from the S3 = b shapes. The glyph keeps a floor of at least 24 pt at `n_min` on every class, with a per-class pt test, and a contrast of at least 3:1 to its plate (UX-1, UX-3). Keep-out is per look (AD-7).
- T612: `MachineBuildOutStages` (stages 0–2 at levels 10 and 25, extended by T646 to stages 0–3 at 10, 25 and 50 per OD7-16; drops back with prestige) and `FacilityFinishTiers` (2–4 steps from the persisted `PrestigeCount`; survives resets). Both are pure presentation functions with Edit Mode tests, including the prestige-reset behaviour. Game Systems reviews both thresholds for "no reward, no pacing". The fixture levels and prestige counts must be reachable by a real player (GS-3).
- T613: pipeline v2 prototype. It covers:
  - `rig-v3`, the `render-hd` route and the checks in the updated contract (union-bbox alignment, key colour, reproducibility pins, prompt lint);
  - `F007SpriteImportPostprocessor`, with dilate or premultiply, padding and tight meshes (TA-4 to TA-7).
- T614: ASTC page-cap re-measurement. The Pixel is authoritative, and the emulator's ASTC support is recorded. The sweep runs byte-matched and texel-matched pages, 3 cold loads each, and reports the maximum (TA-3, PERF-2).
- T615: comparison capture driver; sheet generator with the sidecar validator (QA-9); release-isolation check. The isolation check extends `check-release-build.ps1` to cover `BuildReport.packedAssets`, prototype profiles and `UniversalRendererData`, with a positive control on the dev build and an Edit Mode reference guard (QA-3).

**M2 — Directions** (parallel by direction once foundations merge, subject to the `gpu` and `unity` leases).

Each direction has a brief, a first machine (the input to owner checkpoint 2), the remaining machines with the depot and stage and tier art, and environment plus integration:

| Direction | Brief | First machine | Remaining machines, depot, stage and tier | Environment and integration |
|---|---|---|---|---|
| A | T616 | T617 | T618 | T619 |
| B | T620 | T621 | T622 | T623 |
| C | T624 | T625 C1 spike, owner gate T643, then T626 | T627 | T628 |

**M2 — Comparison.**

- T629: capture the full matrix.
- T630: independent trials (silhouettes, blind naming including static and reduced-motion frames, materials) and the owner's timed trial. Precondition: F006 T546 is on `main`, otherwise T641 runs first (PO-3).
- T631: rubric scoring by two reviewers.
- T632: `performance-m2.md`.
- T633: Play-Tester on the prototype build.
- T634: UI/UX review, including the per-direction interaction check (UX-7) and the reduced 640 × 360 check (FR-011a), plus the World Designer review using the trace test (SC-007).

**M3 — Decision.**

- T635: decision brief.
- T636: owner decision record.
- T637: post-decision cleanup plan (full list, ARCH-12), regeneration of the M4–M6 tasks, and `analyze`.

**Added by the plan reviews.**

- T638: re-baseline map and test-id comparison script (QA-5). It runs before the first M2 code task.
- T639, T642, T643, T644: owner sessions (O-1, O-2): checkpoint 1 after the briefs and WB v0.3 (T639), checkpoint 2 after the first machines (T642), the C1 gate (T643), and hands-on Pixel play before T635 (T644). See `tasks.md`.
- T640: conditional revise loop if the owner chooses "revise" at M3, with scope and budget set at that time (PO-7).
- T641: fallback reproduction of the F006 readability baseline if F006 T546 is not on `main` when T630 starts (PO-3).

**Closeout per batch.** Parent hooks, as in AGENTS.md.

### M4–M6 addendum (T637, 2026-12-11)

Written by the parent after the M3 decision (`reviews/direction-decision.md`: Revise R1, "C shapes and light, A colours"). The tasks are T653–T688 in `tasks.md`, Phases 6–9, grouped into seven story Issues (ledger WU53, WU54, WU56, WU57, WU59, WU60, WU62) after the process slimming of 2026-12-11. The cleanup of the rejected looks is in `reviews/cleanup-plan.md`.

**Requirement traceability (M4–M6)**:

| Requirement | Tasks |
|---|---|
| Decision conditions 1–6 (brief §3.3) | T656, T674 (1, 3); T657 (2); T658, T678 (4, 5); T659 (6) |
| FR-005, FR-011a, FR-022, FR-025; SC-004, SC-006 | T659, T661, T676, T682 |
| FR-017, FR-018, FR-033 (Art Bible v2), WB v0.4 | T667, T668, T669 |
| FR-019, FR-034 (pipeline v2, provenance) | T670 and every family task |
| FR-032; SC-011 (budget set v2) | T664, T672, T669, T685 |
| FR-035, FR-035a (live on merge, mixed state) | T673, T674–T680 |
| FR-020, FR-021, FR-027a, FR-027c; SC-003, SC-005 | T655, T663, T676, T677, T683 |
| FR-023, FR-024, FR-026; SC-007 | T658, T675, T678, T679, T686 |
| FR-027, FR-027b, FR-028, FR-029; SC-008, SC-009 | T656, T663, T674, T683 |
| FR-030, FR-031; SC-010 | T660, T680, T682 |
| FR-036; SC-012 | T657, T686 |
| FR-038 Play-Tester | T681 (once for M5) |
| SC-001, SC-002, SC-014 | T662, T684, T687 |
| FR-003, ARCH-12 (cleanup) | T666, T671, T688 |
| FR-039 | batch closeout, T688 |

**Plan decision PD-R1 (renderer)** (drafted 2026-12-22 for PR #914, valid once the independent review recorded in that PR passes): the release build carries two URP renderers.

- `IdleFactoryURP.asset` keeps the 2D Renderer at index 0, still the default, and adds `IdleFactoryUniversalRenderer.asset` (Universal Renderer, Forward) at index 1. The factory camera of `CoreGameFoundation.unity` selects index 1 and is the only camera that does.
- Reason: the 3D machines of the shipped F007-C look draw in the `UniversalForward` pass, which the 2D Renderer does not run. Every other camera and all sprite-only tooling stay on the 2D Renderer.
- Unchanged: Gamma colour space, HDR, MSAA, depth texture, opaque texture and post-processing stay off; every quality level uses `IdleFactoryURP.asset`.
- `IdleFactoryUniversalURP.asset` holds the same two renderers with index 1 as its default. The F007-C profile names it for tools and tests that create their own camera. The shipped game never switches to it: `LookRendererHook` accepts the shipped profile without a development switch.
- Alternative rejected: only the Universal Renderer. Every other camera and the sprite-only tools and captured baselines would change with it, for no gain on the phone. The factory camera itself uses index 1 for every look, the F006 fallback included.
- Guards: `RenderPipelineConfigurationTests` (exactly these two renderers, their order, the camera index), `LookProfileIsolationTests` and `PrototypeReferenceGuardTests` (no DevTools or prototype asset in the shipped scene), `scripts/check-release-build.ps1` (any other Universal renderer in a release build is a finding).
- Evidence so far: Pixel 11 Pro (GLES3) measurements and the RC10 screenshots described in the F007 closure report on the F007-X branch. Open: the shader variant count per graphics API of the final commit, and a Vulkan run.

**Review roster (M4–M6)**: the mandatory roles of FR-038 per task, as named in each task. Game Systems/Economy runs only if a stage or tier threshold changes, because the M2 review (T612, T646) already covered the thresholds. Security/Privacy stays omitted: no trust boundary or persisted data changes.

## Project Structure

### Documentation (this feature)

```text
specs/007-stylized-industrial-visual-reboot/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── look-profile.md
│   ├── art-pipeline-v2.md
│   └── evidence-and-decision.md
├── checklists/requirements.md
├── reviews/              # created by M1–M6 tasks (see contracts/evidence-and-decision.md)
└── tasks.md              # $speckit-tasks (M1–M3 now; M4–M6 after M3)
```

### Source code (repository root)

```text
Assets/IdleFactory/
├── Unity/Presentation/Look/          # LookProfile, LookProfileResolver, required keys (new)
├── Unity/Presentation/World/         # existing seam; LayoutPitchSettings, indicator and stage views (extended)
├── DevTools/                         # profile switch, prototype profile references (extended; IDLEFACTORY_DEV only)
├── Editor/Art/                       # F007SpriteImportPostprocessor, atlas settings per look (new or extended)
├── Art/F007/Prototype/{A,B,C}/       # M2 prototype assets (removed or archived after M3)
├── Art/F007/                         # M5 production assets
└── Tests/{EditMode,PlayMode}/F007/   # contract tests
tools/art-pipeline/                   # render-hd and mesh-export routes, checks, capture and metrics scripts, trials
art-source/f007/                      # briefs, Blender sources, rig-v3, render params, provenance
docs/world/world-bible-v0.3.md        # M2 (FR-007a)
docs/art/F007-art-bible-v2.md         # M4
```

**Structure decision**: extend the existing Unity 2D project and art tooling in place. There is no new assembly except the `Look` folder inside `IdleFactory.Unity`, so asmdef boundaries are unchanged. The prototype references stay inside `IdleFactory.DevTools`.

## Complexity Tracking

| Item | Why needed | Simpler alternative rejected because |
|---|---|---|
| Universal Renderer world camera for the C prototype (C1) | The only way to render real-time lit 3D machinery at screen resolution in URP 17. The 2D Renderer gives meshes no 3D lighting, and the camera stack cannot mix renderer types (R06). It is confined to a dev-only profile. | C2 (RenderTexture) adds a fill-rate and resolution trade-off. C3 (fake-lit inside the 2D Renderer) would not test the hybrid honestly. Skipping C conflicts with OD7-2. |
| Three full prototypes | Owner decision OD7-2 | Reduced-fidelity screening was offered and declined |
