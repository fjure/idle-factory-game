---
description: "Dependency-ordered work for the Visual Direction Reboot, milestones M1–M3 (M4–M6 are regenerated after the M3 decision)"
---

# Tasks: Visual Direction Reboot — Stylized Industrial 2.5D

**Input**: the approved artifacts in `specs/007-stylized-industrial-visual-reboot/`.

**Prerequisites**:
- `spec.md`, clarified 2026-11-27. This includes Q1–Q3, five clarify answers and the plan-review owner decisions O-1 to O-3.
- `plan.md`, with owner decisions OD7-1 to OD7-15. OD7-10 to OD7-12 are pending.
- `research.md` R01–R22, including the plan-review amendments.
- `data-model.md`.
- The contracts `contracts/look-profile.md`, `contracts/art-pipeline-v2.md` and `contracts/evidence-and-decision.md`.
- `quickstart.md`.
- `reviews/plan-reviews.md`.
- `component-diagram.md` and `software-architecture.md`.
- The constitution.

**Scope**: M1 (audit), M2 (foundations, three full-parity prototypes and the comparison) and M3 (owner decision) only. M4–M6 appear as a placeholder phase. Their tasks are generated after the M3 decision record exists, followed by `$speckit-analyze`, the ledger refresh and `$speckit-maqa-sync` (FR-004, research R01).

**Tests**: Every implementation Issue ends with its named tests green.

- Run `scripts/test-unity.ps1 -TestFile <file>` first, then the suite of its ledger unit.
- Art tooling runs through `scripts/test-art-pipeline.ps1`. Exit 3 is a blocker, never a pass.
- Tests that need `IDLEFACTORY_DEV` run through the DevTools runner path from T609, with a gate that fails on 0 discovered tests (QA-4).
- Test work belongs to each task. It is never a separate red-only Issue.
- No test is deleted or re-baselined without an entry in `reviews/rebaseline-map.md`, checked by the T638 script (QA-5).

**Implementation lane**: MAQA, as in F004 and F006.

- Each task is one MAQA Issue unless it is marked *Parent* or *Owner*.
- Issues are created only by an owner-approved `$speckit-maqa-sync` run.
- Every accepted dependency is merged to `origin/main` before its dependents start.
- After QA PASS the parent merges only through `scripts/maqa-merge.ps1 -Issue <n>`.
- Every batch ends with `scripts/test-unity.ps1 -StandaloneWindowsPlayer` (needs `unity,emulator`), the `after_implement` hooks, the hook gate and the stale-worktree report.

**Roles and skills**:
- Role sections come from `docs/agents/roles-and-reviews.md`. Workstation rules come from `docs/agents/workstation-pitfalls.md`.
- Claude Code workers may use these `unity:*` skills as knowledge only, after reading `docs/agents/unity-plugin-skills.md`:
  - `unity:manage-sprite-atlas` for import and atlases;
  - `unity:sprite-editor` for pivots;
  - `unity:validate-urp-render-graph-renderer-feature` and `unity:urp-postprocessing` for the C1 renderer;
  - `unity:ui-uitk` for card checks.
- Model tiers follow `AGENTS.md`: Medium (`sonnet`) by default.
  - T609 and T625 run at Medium with `high` reasoning, and the architect review of T609 is High (`opus`).
  - The Art Director's rubric and recommendation work in T608 and T635 runs at High.
  - DevOps (T602) runs at Low (`haiku`).

**Shared resources**:
- `unity`, `emulator` and `gpu` are leased through `scripts/resource-lease.ps1` with owner `issue-<n>`.
- The `emulator` lease also covers the Pixel 11 Pro on the shared ADB server (`resource-lease.ps1:18`).
- Every run with two devices attached passes `-Serial`.
- Pixel and emulator performance captures need `unity,emulator,gpu`.
- Blender and ComfyUI work needs `gpu`. Interactive MCP work also takes the `gpu` lease, under the session name.
- Issues carry the matching `resource:*` labels.

**Task IDs**: T600–T699 are reserved for F007. No `maqa` Issue title uses T6xx (checked 2026-11-27). This file uses T600–T647 (T645 added 2026-11-27 after the T610 review, T646 on 2026-11-29, T647 on 2026-11-30 for checkpoint 2, T648 and T649 on 2026-12-01 after checkpoint 2, T650 on 2026-12-03 T651 on 2026-12-08 during T629, and T652 on 2026-12-09 after T634). M4–M6 continue after T652.

**Scene and settings rule**:
- Scenes, prefabs, `.asset` files, URP assets and `ProjectSettings/` change only through Unity tooling (MCP, the Inspector, or a temporary `-executeMethod` editor script). They are never edited as hand-written YAML.
- Changes to the URP pipeline or quality settings are reviewed by hand with their diff (OPS-5).
- The shipped default look stays `F006` throughout M1–M3. Release builds never contain prototype assets (look-profile rule 4).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: may run concurrently after its dependencies, on disjoint paths and worktrees. A Unity or GPU lease still serializes the runs.
- **[US#]**: the user story in `spec.md`.
- Setup, foundational and closeout tasks carry no story label.
- Every task names its role and lenses, tier, paths, validation, resources and the requirements it covers.
- *Parent* and *Owner* tasks have no MAQA Issue. The parent ticks them after verification.

## Issue mapping

| Task | Issue | Resources | Notes |
|---|---|---|---|
| T600, T601, T606, T639, T642, T643, T644, T636, T637, T640, T641 | *parent* or *owner* | varies | Gates, device record, reviews, owner checkpoints, decision |
| T602 | new | none | DevOps docs and art-path triggers |
| T603 | new | unity, emulator | Baseline captures and metric scripts |
| T604 | new | unity, emulator, gpu | Pixel baseline |
| T605 | new | none | Audit record |
| T607 | new | none | World Bible v0.3 (World Designer) |
| T608 | new | none | Rubric anchors |
| T609–T613, T615, T638 | new | unity (T613: gpu) | Foundations |
| T614 | new | unity, emulator, gpu | ASTC page-cap sweep |
| T645 | #843 | unity | Overhang taps resolve by depth (owner decision b, 2026-11-27) |
| T616, T620, T624 | new | gpu (concepts only) | Direction briefs |
| T617–T619, T621–T623, T625–T628 | new | unity, gpu | Prototype art and integration |
| T647 | new | unity | Dev-only first-machine showcase for checkpoint 2 (parent addition 2026-11-30) |
| T629 | new | unity, emulator | Capture matrix |
| T630, T631 | new | none | Trials and rubric (independent sessions) |
| T632 | new | unity, emulator, gpu | Performance M2 |
| T633, T634 | new | unity, emulator | Play-Tester and UX/World reviews |
| T635 | new | none | Decision brief |

---

## Context Orchestration Process

### Parent Orchestrator Rules

- **Order.** Execute work units in ledger order. Units that the ledger marks as parallel candidates may run together once their prerequisites are verified. Task-level `[P]` markers are local hints only.
- **Completion.** Task checkboxes are the completion checklist. A unit is complete only when every referenced task is checked after parent verification. GitHub Issues remain the MAQA workflow-status authority, and checkboxes are mirrored from them (`scripts/maqa-sync-task-checkboxes.ps1`).
- **Fresh sessions.** Use a clean subagent session for each delegated unit, with one authoritative MAQA Issue and one worktree. Include the full handoff packet. Do not rely on prior conversation state.
- **Write scope.** Keep each worker inside its listed write scope. A worker stops before editing an unassigned path or a shared serialized Unity asset. Scenes, prefabs, `.asset` files, URP assets and `ProjectSettings/` change only through Unity tooling.
- **Tests.** Test work is fail-first where practical. A red-only unit is never accepted.
- **Leases.** Acquire the leases a unit needs before spawning its worker, and release them after QA and merge. Use `scripts/resource-lease.ps1` with owner `issue-<n>`:
  - `unity` for every Unity run;
  - `emulator` for any `adb` use, including the Pixel 11 Pro, and for Android or player runs (pass `-Serial` when two devices are attached);
  - `gpu` for Blender, ComfyUI and every performance capture.
- **Owner gates are blocking.** No production of direction assets before checkpoint 1 (T639). No remaining-machine art before checkpoint 2 (T642). No C machine art before the C1 gate (T643). No scoring before the WB v0.3 approval (T607) and the rubric-anchor approval (T608). No M3 brief before hands-on play (T644). No M4–M6 work before T636 and T637.
- **Model tier.** Follow the AGENTS.md routing:
  - Medium by default;
  - Medium with `high` reasoning for T609 and T625;
  - High for the architect review of T609 and for the Art Director in T608 and T635;
  - Low for T602.

  Escalate only with a recorded reason.
- **Independent review.** Producers never review their own assets, briefs, Bible text or rubric scores. Reviewers and trial sessions are fresh sessions.
- **Parent checks.** The parent inspects diffs, runs targeted verification, checks for unrelated changes, and fixes or re-delegates inconsistencies before starting a dependent unit.
- **Final validation.** The parent owns final validation and reruns the gates even when another agent helped interpret results. Workers and QA never run the `after_implement` hooks.

### Required Subagent Handoff Packet

Every assignment includes:

- the work unit ID, phase, task ID, MAQA Issue, exact task text and exact paths;
- the role, review lenses, complexity tier and model/reasoning level;
- the relevant `spec.md` FR, SC and edge cases, the `plan.md` owner decisions OD7-1 to OD7-15, the `research.md` R-ids including their "Plan review amendments", the `data-model.md` rows, the `contracts/` sections and `reviews/plan-reviews.md` finding IDs;
- the non-negotiable constraints:
  - no production, economy, content, unlock, offline, prestige or save change (FR-001);
  - presentation derives from authoritative state, with the existing badge precedence as the only state source (FR-027);
  - the shipped default look stays `F006` in M1–M3;
  - prototype assets only under `Art/F007/Prototype/<A|B|C>/` and `art-source/f007/prototype/`, and never in release builds;
  - no machine-to-machine links (FR-024, WB v0.3);
  - the glyph keeps at least 24 pt at `n_min`;
  - zero steady-state allocations;
  - atlas pages stay at most 1 MiB until T614 passes on the Pixel and the owner accepts;
  - the approved brief and WB version for visual work;
- the accepted prerequisite commits and the current implementation status;
- the allowed and forbidden paths and tools. The Blender MCP or ComfyUI MCP is used only after a real tool call in the worker session, and final pixels come only from the headless batch;
- Unity `6000.6.0f1`, the target classes (emuP, emuL, tabL, phoneP-card, 640×360) and devices (Pixel 11 Pro, emulator, Windows player), and the required validation with the exact commands;
- the relevant wiki pages, chosen from `wiki/INDEX.md` (for example `wiki/pages/f007-plan-overview.md` and `wiki/pages/f007-directions-and-measurement-plan.md`);
- the required response:
  - files changed;
  - task IDs completed;
  - tests run, with results and counts;
  - expected failures;
  - assumptions;
  - unresolved risks;
  - parent follow-up;
  - a done/blocked verdict.

### Parent Verification Gate

For each unit, the parent:

1. Inspects `git diff -- <unit paths>` plus every extra path the worker reported, and confirms edits stay in scope or are justified adjacent changes.
2. Runs the targeted `scripts/test-unity.ps1 -TestFile <file>` commands (recompiling first, with a total above 0), `scripts/test-unity.ps1 -DevTools` for DevTools-assembly tests once T609 provides it, `powershell -NoProfile -File scripts/test-art-pipeline.ps1` where art tooling or assets changed (exit 3 is a blocker), and the suite named in the unit.
3. Rereads the contract and data-model sections for any public boundary change: the look profile, layout pitch, indicator anchor, build-out stage or finish tier, or the pipeline manifest.
4. Confirms the following are unchanged unless the unit names them:
   - Core, content and save paths;
   - `Library/`;
   - unassigned serialized assets;
   - the shipped URP asset;
   - `ProjectSettings/` noise, checked with `scripts/check-settings-noise.ps1 -Commit <sha>`. URP and quality changes get a manual diff review.

   It also runs `scripts/check-release-build.ps1` once T615 provides the prototype checks, and `tools/test-ids/compare_test_ids.py` once T638 provides it.
5. Requires independent QA PASS on the exact commit, plus the named specialist reviews, before marking the unit.

### Context Compaction Recovery

After compaction:

1. Read this process, the ledger and the checklist before editing.
2. Run `git status --short` and `scripts/resource-lease.ps1 -Status`, and inspect existing diffs.
3. Resume at an earlier partially changed unit if one exists. Otherwise resume at the first ledger unit with unchecked tasks whose prerequisites are accepted.
4. Reconstruct state from Issue status, merged commits, mirrored checkboxes, diffs, review and owner-checkpoint records, and targeted tests.
5. Finish and verify a partial unit before opening another worker.

### Work Unit Ledger

Ledger convention:

- One unit per task.
- Rows are in dependency (execution) order.
- Every prerequisite names an earlier unit.
- The Tasks column is the only mapping between units and tasks.
- Conditional units (WU39 T641, WU49 T640) run only when their condition holds. Otherwise the parent closes them as not needed, with a recorded reason.

Generated 2026-11-27 after the `$speckit-analyze` remediation (45 units, M1–M3; T645 added as WU18 on 2026-11-28, T646 as WU19 on 2026-11-29 T647 as WU29 on 2026-11-30 and T648 as WU31 on 2026-12-01, so the later units moved up each time, 49 units). It is refreshed when T637 regenerates the M4–M6 tasks.

| Unit | Phase | Tasks | Atomic scope and touched paths | Prerequisites | Required handoff sources | Parent verification |
|------|-------|-------|--------------------------------|---------------|--------------------------|---------------------|
| WU01 | Phase 1: Setup and gates (no story) | T600 | Parent-only. `specs/007-stylized-industrial-visual-reboot/reviews/gates.md` | None | plan.md "Implementation lane"; reviews/plan-reviews.md | Gate result recorded with date and evidence; diff limited to the record. |
| WU02 | Phase 1: Setup and gates (no story) | T601 | Parent-only. `specs/007-stylized-industrial-visual-reboot/reviews/devices-f007.md` | WU01 | research.md R16; plan.md OD7-9 | Device record complete (SoC, GPU, Android build, resolution, refresh, ASTC support); dev APK starts on the Pixel; leases released. |
| WU03 | Phase 1: Setup and gates (no story) | T602 | `AGENTS.md`, `docs/agents/workstation-pitfalls.md`, `scripts/check-after-implement-hooks.ps1`, `scripts/test-art-pipeline.ps1`, `scripts/test-unity.ps1`, `specs/007-stylized-industrial-visual-reboot/reviews/` skeleton | WU01 | reviews/plan-reviews.md OPS-1 to OPS-8; research.md R16, R20; contracts/art-pipeline-v2.md | `scripts/test-art-pipeline.ps1` exit 0; hook-gate dry run detects `Art/F006/`; diff limited to the listed paths; QA PASS. |
| WU04 | Phase 1: Setup and gates (no story) | T638 | `tools/test-ids/compare_test_ids.py`, `tools/test-ids/tests/`, `specs/007-stylized-industrial-visual-reboot/reviews/rebaseline-map.md`, `scripts/test-unity.ps1` (`-CheckTestIds`), `docs/agents/workstation-pitfalls.md` | WU03 | research.md R19 amendment; reviews/plan-reviews.md QA-5 | pytest green; a planted missing id fails; diff limited to the listed paths; QA PASS. |
| WU05 | Phase 2: M1 — Current-state visual audit (US1, P1) | T603 | `tools/art-pipeline/metrics/`, `tools/art-pipeline/tests/metrics/`, `specs/007-stylized-industrial-visual-reboot/reviews/comparison/fixtures.json`, `reviews/comparison/F006/` | WU03 | spec.md FR-006, FR-011, FR-011a, FR-012, SC-003, SC-004, SC-006; research.md R08, R18; contracts/evidence-and-decision.md | pytest green; `scripts/test-art-pipeline.ps1` exit 0; the determinism re-capture is identical; sidecars validate; QA PASS. |
| WU06 | Phase 2: M1 — Current-state visual audit (US1, P1) | T604 | `specs/007-stylized-industrial-visual-reboot/reviews/baseline-device.md` Scheduling note: WU02, WU03; parallel candidate with WU05 (separate lease windows). | WU02, WU03, WU05 | research.md R16, R17; spec.md FR-014, FR-032, SC-011 | The record labels every number (dev build, measured) with its method; device protocol followed; leases released; QA PASS. |
| WU07 | Phase 2: M1 — Current-state visual audit (US1, P1) | T605 | `specs/007-stylized-industrial-visual-reboot/reviews/audit-f007.md` | WU05, WU06 | spec.md US1, FR-006; research.md R03; docs/art/F004-art-bible-v1.md | Every F004 rule id has a per-direction disposition; every problem links evidence; AD-1, AD-4 and AD-7 are present; QA PASS. |
| WU08 | Phase 2: M1 — Current-state visual audit (US1, P1) | T606 | Read-only review. `specs/007-stylized-industrial-visual-reboot/reviews/audit-review.md` | WU07 | reviews/audit-f007.md; spec.md US1 | Review record exists with verdicts from fresh, non-producing sessions; findings fixed by the T605 author; no code diff. |
| WU09 | Phase 3: M2 foundations (blocking for US2) | T607 | `docs/world/world-bible-v0.3.md` | WU07 | docs/world/world-bible-v0.2.md; research.md R15, R21 amendments; spec.md FR-007a, FR-024 | Every WD-1 to WD-8 and AD-2 item is covered; Art Director renderability note present; owner approval recorded before WU41; World Designer review; no other diff. |
| WU10 | Phase 3: M2 foundations (blocking for US2) | T608 | `specs/007-stylized-industrial-visual-reboot/reviews/rubric-anchors.md` Scheduling note: WU07; parallel candidate with WU09. | WU07, WU09 | spec.md SC-002, FR-037; research.md R18 amendment | Anchors written for 8 dimensions, calibration recorded, F006 not used as an anchor, schema defined; owner approval recorded; no other diff. |
| WU11 | Phase 3: M2 foundations (blocking for US2) | T609 | `Assets/IdleFactory/Unity/Presentation/Look/`, `Assets/IdleFactory/Unity/Bootstrap/CoreGameFoundationBootstrap.cs`, `Assets/IdleFactory/Unity/Presentation/PresentationSpriteCatalog.cs`, `Assets/IdleFactory/DevTools/`, `Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity`, `Assets/IdleFactory/Editor/PlatformBuildCommands.cs`, `Assets/IdleFactory/Art/F007/Profiles/F006.asset`, `Assets/IdleFactory/Tests/EditMode/F007/`, `Assets/IdleFactory/Tests/PlayMode/F007/`, `scripts/test-unity.ps1` (`-DevTools`) | WU03, WU04 | contracts/look-profile.md; data-model.md LookProfile; research.md R07, R19 amendments; reviews/plan-reviews.md ARCH-1, ARCH-5 to ARCH-7, ARCH-11, QA-1 to QA-4 | `scripts/test-unity.ps1 -TestFile` for `LookProfileResolutionTests`, `LookProfileDeterminismParityTests` and `LookProfileInvalidSelectionTests`; `-DevTools` run with a count above 0; full suites with the same pass set; `F006/BaselineMatrixTests` green; check-settings-noise; High-tier architect review; QA PASS. |
| WU12 | Phase 3: M2 foundations (blocking for US2) | T610 | `Assets/IdleFactory/Unity/Presentation/World/SlotLattice.cs`, `FactoryWorldLayout.cs`, `WorldCompositionSettings.cs`, `Assets/IdleFactory/Unity/Presentation/CameraScaleModel.cs`, the 16 call sites, `Assets/IdleFactory/Tests/EditMode/F007/LayoutPitchTests.cs`, `Assets/IdleFactory/Tests/PlayMode/F007/OverhangTapTests.cs` | WU11 | contracts/look-profile.md rules 6–7; data-model.md LayoutPitchSettings; research.md R09 amendment; ARCH-4, ARCH-10, UX-4, QA-12 | `-TestFile` for the new tests; `F006/LayoutIndependenceTests`, `WorldLayoutParityTests` and `WorldTapPriorityTests` unchanged and green; full suites; T638 id check; QA PASS. |
| WU13 | Phase 3: M2 foundations (blocking for US2) | T611 | `Assets/IdleFactory/Unity/Presentation/World/MachineIndicatorView.cs`, the scripted glyph family under `tools/art-pipeline/`, `Assets/IdleFactory/Tests/EditMode/F007/IndicatorGlyphSizeTests.cs`, `Assets/IdleFactory/Tests/PlayMode/F007/IndicatorAnchorTests.cs` Scheduling note: WU11; parallel candidate with WU14 and WU17. | WU11 | spec.md FR-027, FR-027b; research.md R10 amendment; UX-1 to UX-3, AD-7, AD-8 | `-TestFile` for both tests; pipeline pytest for contrast; `scripts/test-art-pipeline.ps1` exit 0; `StateCueSetTests` unchanged; QA PASS with UI/UX and Art Director lenses. |
| WU14 | Phase 3: M2 foundations (blocking for US2) | T612 | `Assets/IdleFactory/Unity/Presentation/World/MachineBuildOutStages.cs`, `FacilityFinishTiers.cs` plus their assets, `Assets/IdleFactory/Tests/EditMode/F007/BuildOutStageTests.cs`, `FacilityFinishTierTests.cs` Scheduling note: WU11; parallel candidate with WU13 and WU17. | WU11, WU13 | spec.md FR-027a, FR-027c; data-model.md; research.md R11 amendment; GS-1 to GS-3 | `-TestFile` for both tests (boundaries, prestige drop-back, tier persistence, no state write); Game Systems review recorded; QA PASS. |
| WU15 | Phase 3: M2 foundations (blocking for US2) | T613 | `tools/art-pipeline/blender/rig-v3.blend`, `tools/art-pipeline/` render-hd and mesh-export routes and checks, `Assets/IdleFactory/Editor/Art/F007SpriteImportPostprocessor.cs`, the `AtlasPageBudgetTests` extension | WU03 | contracts/art-pipeline-v2.md; research.md R05, R14 amendments; TA-4 to TA-8, AD-9, AD-10 | `scripts/test-art-pipeline.ps1` exit 0; reference re-render within tolerance; Edit Mode importer test; QA PASS with Technical Art and Art Director lenses. |
| WU16 | Phase 3: M2 foundations (blocking for US2) | T614 | `specs/007-stylized-industrial-visual-reboot/reviews/page-cap-astc.md`; isolated test atlases only | WU02, WU15 | research.md R13 amendment; TA-1, TA-3, PERF-2, QA-11 | Record with a pass or fail verdict per size and the maximum of 3 cold loads on the Pixel; `AtlasPageBudgetTests` still at 1 MiB; leases released; QA PASS. |
| WU17 | Phase 3: M2 foundations (blocking for US2) | T615 | capture driver, `tools/art-pipeline/comparison/make_sheets.py` and tests, `scripts/check-release-build.ps1`, `Assets/IdleFactory/Tests/EditMode/F007/PrototypeReferenceGuardTests.cs` Scheduling note: WU11; parallel candidate with WU13 and WU14. | WU11, WU13, WU14 | contracts/evidence-and-decision.md; contracts/look-profile.md rule 4; research.md R07, R08 amendments; QA-3, QA-9 | pytest green; release check on the release APK and the Windows build plus the dev-build positive control; variant count 490; QA PASS. |
| WU18 | Phase 3: M2 foundations (blocking for US2) | T645 | Overhang tap selection by depth (owner decision 2026-11-27, option b). `Assets/IdleFactory/Unity/Presentation/World/WorldTapResolver.cs`, `Assets/IdleFactory/Unity/Presentation/World/FactoryWorldLayout.cs`, `Assets/IdleFactory/Unity/Presentation/World/WorldCompositionSettings.cs` (per-profile flag), `Assets/IdleFactory/Tests/PlayMode/F007/OverhangTapTests.cs`, `specs/007-stylized-industrial-visual-reboot/contracts/look-profile.md` rule 7 | WU12, WU13 | contracts/look-profile.md rules 6–7; reviews/plan-reviews.md UX-4; T610 #806 architect review (F1, overhang recommendation); spec.md FR-005, FR-026 | `-TestFile` for `OverhangTapTests` (the real rule-7 test per class and text scale); `F006/WorldTapPriorityTests` and `LayoutIndependenceTests` unchanged and green; full suites; T638 id check; architect and UI/UX review; QA PASS. |
| WU19 | Phase 3: M2 foundations (blocking for US2) | T646 | Four build-out looks, stages 0–3 at levels 10, 25 and 50 (owner decision 2026-11-29, OD7-16). `Assets/IdleFactory/Unity/Presentation/World/MachineBuildOutStages.cs`, `MachineBuildOutStageSettings.cs` and its asset in `Assets/IdleFactory/Art/F007/Settings/` (Unity tooling only), `Assets/IdleFactory/Tests/EditMode/F007/BuildOutStageTests.cs`, `reviews/rebaseline-map.md` | WU14 | spec.md FR-027a and clarification session 2026-11-29; plan.md OD7-16; data-model.md MachineBuildOutStages; research.md R11 | `-TestFile` BuildOutStageTests (boundaries 9/10, 24/25, 49/50, level 100 = stage 3, prestige drop-back, three-threshold validation, overrides); shipped asset equals the default; test-id comparison; Game Systems Low review recorded; QA PASS. |
| WU20 | Phase 4: M2 — Three directions in the real game (US2, P1) | T616 | `specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md` | WU07, WU09 | research.md R04 amendment; docs/world/world-bible-v0.3.md; spec.md FR-007, FR-020, FR-021 | Brief covers every R04 item; concepts labelled; prompt lint passes; World Designer lens; no other diff. |
| WU21 | Phase 4: M2 — Three directions in the real game (US2, P1) | T620 | `specs/007-stylized-industrial-visual-reboot/reviews/directions/B.md` Scheduling note: WU07, WU09; parallel candidate with WU20 and WU22. | WU07, WU09, WU20 | research.md R05 amendment; WB v0.3; spec.md FR-007 | Brief covers every R05 item, including the memory levers and the 192 px test; no other diff. |
| WU22 | Phase 4: M2 — Three directions in the real game (US2, P1) | T624 | `specs/007-stylized-industrial-visual-reboot/reviews/directions/C.md` Scheduling note: WU07, WU09; parallel candidate with WU20 and WU21. | WU07, WU09, WU20, WU21 | research.md R06 amendment; AD-1; WB v0.3 | Brief covers the fair-C items and the model-versus-rendering-flaw rule; no other diff. |
| WU23 | Phase 3: M2 foundations (blocking for US2) | T639 | Owner checkpoint. `specs/007-stylized-industrial-visual-reboot/reviews/owner-checkpoints.md` | WU09, WU20, WU21, WU22 | the three briefs; WB v0.3; spec.md FR-016a | Owner's go or adjust per direction recorded verbatim with the date; no ranking. |
| WU24 | Phase 4: M2 — Three directions in the real game (US2, P1) | T617 | `art-source/f007/prototype/A/`, `Assets/IdleFactory/Art/F007/Prototype/A/` (first machine), `F007-A` profile | WU11, WU13, WU15, WU18, WU20, WU23 | directions/A.md; contracts/art-pipeline-v2.md; contracts/look-profile.md | Pipeline checks; resolution test for the A keys present; flash ≤ 3/s; provenance complete; Art Director review by another session; QA PASS. |
| WU25 | Phase 4: M2 — Three directions in the real game (US2, P1) | T621 | `art-source/f007/prototype/B/`, `Assets/IdleFactory/Art/F007/Prototype/B/` (first machine), `F007-B` profile Scheduling note: WU11, WU13, WU15, WU21, WU23; parallel candidate with WU24 (gpu and unity serialized). | WU11, WU13, WU15, WU21, WU23, WU24 | directions/B.md; contracts/art-pipeline-v2.md | Pipeline checks, including reproducibility and alignment; provenance; Art Director review; QA PASS. |
| WU26 | Phase 4: M2 — Three directions in the real game (US2, P1) | T625 | `Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset`, DevTools pipeline switch, `Assets/IdleFactory/Tests/PlayMode/F007/C1SortingTests.cs`, `specs/007-stylized-industrial-visual-reboot/reviews/directions/C-spike.md` | WU11, WU13, WU17, WU22 | research.md R06 amendment; contracts/look-profile.md rule 9; ARCH-2, ARCH-3, PERF-6, OPS-5 | `C1SortingTests`; `RenderPipelineConfigurationTests` unchanged; release check with no `UniversalRendererData` and 490 variants; Pixel gate numbers recorded; manual URP diff review; High-tier architect review; QA PASS. |
| WU27 | Phase 4: M2 — Three directions in the real game (US2, P1) | T643 | Owner gate. `reviews/owner-checkpoints.md` | WU26 | directions/C-spike.md; spec.md FR-016a | Owner decision (continue, adjust or stop C) recorded verbatim. |
| WU28 | Phase 4: M2 — Three directions in the real game (US2, P1) | T626, T649 | `art-source/f007/prototype/C/`, `Assets/IdleFactory/Art/F007/Prototype/C/` (first machine), `F007-C` profile; T649 (parent addition 2026-12-01): `tools/art-pipeline/art_pipeline/mesh_export.py`, `tools/art-pipeline/tests/test_f007_c_miner.py` (LF writers and hashes) | WU15, WU26, WU27 | directions/C.md; C-spike.md; contracts/art-pipeline-v2.md mesh-export | Mesh-export checks; Unity-render IoU step; Art Director review; QA PASS. Skipped only if WU27 recorded "stop C". |
| WU29 | Phase 4: M2 — Three directions in the real game (US2, P1) | T647 | Dev-only first-machine showcase for checkpoint 2 (parent addition 2026-11-30). `Assets/IdleFactory/DevTools/` (scene `F007FirstMachines`, showcase driver, `F007LookProfiles` holder registration of `F007-A` and `F007-B` through Unity tooling), `Assets/IdleFactory/Editor/PlatformBuildCommands.cs` (dev-only scene list, editor-domain type check for dev scenes), `Assets/IdleFactory/Unity/Presentation/` (`LayeredMachineView`), `Assets/IdleFactory/Tests/EditMode/F007/`, `Assets/IdleFactory/Tests/PlayMode/F007/`, `specs/007-stylized-industrial-visual-reboot/reviews/checkpoint-2/` | WU24, WU25 | contracts/look-profile.md rules 3, 4, 10; directions/A.md; directions/B.md; directions/C-spike.md §7 (F9, S4); spec.md FR-016a | `-TestFile` for the new tests; full suites; T638 id check; release check (`ReleaseBuildExcludesPrototypeAssets`) green; dev APK built with 0 missing scripts in the scene build log; architect, Art Director and UI/UX reviews; QA PASS. No device run. |
| WU30 | Phase 4: M2 — Three directions in the real game (US2, P1) | T642 | Owner checkpoint. `reviews/owner-checkpoints.md` Scheduling note: WU24, WU25 (WU28 joins when available). | WU24, WU25, WU29, WU28 | the first-machine captures on the Pixel; spec.md FR-016a | Owner's go or adjust per direction recorded verbatim. |
| WU31 | Phase 4: M2 — Three directions in the real game (US2, P1) | T648 | Lit clay frame (parent addition 2026-12-01, checkpoint-2 finding 1). `Assets/IdleFactory/Art/F007/Prototype/C/Rendering/F007CClay.shader` and `.mat`, `Assets/IdleFactory/Tests/DevTools/FirstMachineShowcaseTests.cs`, `Assets/IdleFactory/Tests/PlayMode/F007/F007CMinerRenderTests.cs`, `reviews/directions/C.md` section 7 amendment | WU28, WU30 | directions/C.md section 7; reviews/checkpoint-2/device-report.md finding 1; owner-checkpoints.md Q10 | The shading test fails on the flat clay and passes on the lit clay; Edit Mode, Play Mode and DevTools suites green; Art Director review of the clay frame; QA PASS. |
| WU32 | Phase 4: M2 — Three directions in the real game (US2, P1) | T618 | `art-source/f007/prototype/A/`, `Assets/IdleFactory/Art/F007/Prototype/A/` (remaining machines, depot, stage 1, finish tier 1); parent addition 2026-12-01 (checkpoint-2 findings 2 and 3): stopped-state still frame in the shared showcase/`LayeredMachineView` path, A upgrade-glyph anchor clear of the boom | WU24, WU30, WU19 | directions/A.md; spec.md FR-027a, FR-027c, SC-003 | IoU ≤ 0.70 for every pair and stage; `LookProfileResolutionTests` covers all A machine keys; QA PASS. |
| WU33 | Phase 4: M2 — Three directions in the real game (US2, P1) | T619 | A environment, infrastructure, boundary, `F007-A` `LayoutPitchSettings`, effects, site patch | WU32, WU12 | directions/A.md; WB v0.3; spec.md FR-023 to FR-025, FR-030, FR-031 | `ReducedMotionWorldTests` and the allocation test under `F007-A`; parity test; UX-7 check recorded in `directions/A.md`; QA PASS with the World Designer lens. |
| WU34 | Phase 4: M2 — Three directions in the real game (US2, P1) | T622 | `art-source/f007/prototype/B/`, `Assets/IdleFactory/Art/F007/Prototype/B/` (remaining machines, depot, stage and tier, 192 px test); parent addition 2026-12-01 (checkpoint-2 findings 2 and 3): verify the B stopped-state still frame, B glyph on the body Scheduling note: WU25, WU30; parallel candidate with WU32. | WU25, WU30, WU32 | directions/B.md; SC-003 | IoU per pair and stage; resolution tests; QA PASS. |
| WU35 | Phase 4: M2 — Three directions in the real game (US2, P1) | T623 | B environment, infrastructure, boundary, pitch, effects, site patch | WU34, WU12 | directions/B.md; WB v0.3 | As WU33, under `F007-B`. |
| WU36 | Phase 4: M2 — Three directions in the real game (US2, P1) | T627 | `art-source/f007/prototype/C/`, `Assets/IdleFactory/Art/F007/Prototype/C/` (remaining machines, depot, stage and tier); parent addition 2026-12-01 (checkpoint-2 finding 2): C rail and spin still in the stopped states | WU28, WU30 | directions/C.md | IoU through the render step; resolution tests; QA PASS. |
| WU37 | Phase 4: M2 — Three directions in the real game (US2, P1) | T628, T650, T651 | C environment (2D), infrastructure, boundary, pitch, effects, finish-tier patch, lamp lights; T650 (parent addition 2026-12-03): look C owns its key light and ambient in the real scene (look switch path, Play Mode tests); T651 (parent addition 2026-12-08): the N2 content-key check resolves mesh machine keys through the mesh catalog | WU36, WU12 | directions/C.md; C-spike.md | As WU33 under `F007-C`, plus `C1SortingTests` on the full scene. |
| WU38 | Phase 4: M2 — Three directions in the real game (US2, P1) | T629 | `specs/007-stylized-industrial-visual-reboot/reviews/comparison/` Scheduling note: WU33, WU35, WU37 (or WU27 with "stop C"). | WU33, WU35, WU37, WU27 | contracts/evidence-and-decision.md; research.md R08 | The sheet generator reports 0 missing cells (70 plus the 640×360 checks); re-capture identical; QA PASS. |
| WU39 | Phase 4: M2 — Three directions in the real game (US2, P1) | T641 | Conditional, parent-only. `reviews/trials-f007/f006-baseline.md` | WU05 | research.md R18 (PO-3) | Runs only if F006 T546 is not on `main` when WU40 starts; record from an independent session. |
| WU40 | Phase 4: M2 — Three directions in the real game (US2, P1) | T630 | Independent sessions. `reviews/trials-f007/` Scheduling note: WU38; WU39 if it ran. | WU38, WU39 | research.md R18; spec.md SC-003, SC-005, SC-008, SC-009 | Trial records with shuffled inputs and a hidden key; owner timed trial recorded; the sessions are not producers. |
| WU41 | Phase 4: M2 — Three directions in the real game (US2, P1) | T631 | `reviews/rubric/` Scheduling note: WU38, WU09 (approved), WU10 (approved); parallel candidate with WU40, WU42 to WU45. | WU38, WU09, WU10, WU40 | reviews/rubric-anchors.md; spec.md SC-002 | Two reviewers in separate sessions; JSON validates against the schema; spreads above 1 discussed. |
| WU42 | Phase 4: M2 — Three directions in the real game (US2, P1) | T632 | `reviews/performance-m2.md` | WU38 | research.md R16, R17; spec.md FR-014, FR-032, SC-011 | Every number labelled; W007-D protocol followed; budget set v2 draft items present; leases released; QA PASS. |
| WU43 | Phase 4: M2 — Three directions in the real game (US2, P1) | T633 | `reviews/playtest-f007-m2.md` | WU38 | roles-and-reviews.md Play-Tester; spec.md FR-038 | Report states build, channel and evidence; feel statements labelled; no host input injection; goes to the owner. |
| WU44 | Phase 4: M2 — Three directions in the real game (US2, P1) | T634, T652 | `reviews/uiux-f007-m2.md`, `reviews/world-conformance-f007-m2.md`, `reviews/po-f007-m2.md`; T652 (parent addition 2026-12-09): C leg of the FR-001 parity rig, test-only look-source fixture so the UX-8 named suites run under every profile, `reviews/ux8-per-profile-f007-m2.md`, release check | WU38 | spec.md US2, FR-025, FR-026, FR-029, FR-036, SC-007; research.md R18 (UX-7) | Three records from fresh read-only sessions; named F006 suites green per profile; no code diff. |
| WU45 | Phase 5: M3 — Owner chooses the direction (US3, P1) | T644 | Owner session. `reviews/owner-checkpoints.md` | WU38 | spec.md FR-016a | Owner's hands-on impressions for every direction recorded. |
| WU46 | Phase 5: M3 — Owner chooses the direction (US3, P1) | T635 | `specs/007-stylized-industrial-visual-reboot/reviews/direction-brief.md` | WU40, WU41, WU42, WU43, WU44, WU45 | contracts/evidence-and-decision.md "Decision brief"; constitution VII | Every required brief section present, including "revise"; facts, assumptions and recommendation labelled; no other diff. |
| WU47 | Phase 5: M3 — Owner chooses the direction (US3, P1) | T636 | Owner decision. `reviews/direction-decision.md`; wiki ingest | WU46 | data-model.md DirectionDecisionRecord | Owner words recorded verbatim; the commit predates any M5 Issue (SC-013). |
| WU48 | Phase 5: M3 — Owner chooses the direction (US3, P1) | T637 | Parent-only. Cleanup plan; `tasks.md` regeneration (M4–M6); analyze; ledger; sync | WU47 | research.md R01, R07 (ARCH-12); spec.md FR-003, FR-004 | `$speckit-analyze` has no CRITICAL; the ledger validates; the release check passes after cleanup. |
| WU49 | Phase 5: M3 — Owner chooses the direction (US3, P1) | T640 | Conditional, parent-only. Revised brief and new task ids | WU47 | spec.md US3 scenario 2 | Runs only if WU47 recorded "revise"; the loop is recorded in the decision file. |

## Phase 1: Setup and gates (no story)

- [X] T600 *Parent* Re-verify the MAQA gates on `origin/main`:
  - the constitution has no placeholders;
  - `.specify/branch-convention.yml` is present;
  - the wiki is initialised;
  - the labels `maqa`, `maqa:in-progress`, `maqa:in-review`, `maqa:blocked` and `resource:unity|emulator|gpu` exist;
  - `maqa-config.yml` holds the real Unity commands;
  - `$speckit-analyze` has no open CRITICAL finding;
  - the orchestration ledger validates for `specs/007-stylized-industrial-visual-reboot/tasks.md`.

  Record the result in `specs/007-stylized-industrial-visual-reboot/reviews/gates.md`. **Covers**: constitution VIII; plan "Implementation lane".
- [X] T601 *Parent* Record the Pixel 11 Pro in `specs/007-stylized-industrial-visual-reboot/reviews/devices-f007.md`, reading the values through `adb -s <serial>`:
  - model, SoC and GPU, Android 17 build;
  - resolution, density and refresh-rate modes;
  - whether ASTC is supported (`GL_KHR_texture_compression_astc_ldr`).

  Then install and start a profiler-free development APK of `main` (`-noProfilerAutoconnect`). **Resources**: unity, emulator. **Covers**: OD7-9; research R16.
- [X] T602 DevOps (Software Architect lens; Low, `haiku`). Changes:
  - `AGENTS.md` "Shared workstation resources" and `docs/agents/workstation-pitfalls.md` "Emulator and adb":
    - name the physical phone under the `emulator` lease;
    - require `-Serial` when two devices are attached;
    - require `unity,emulator,gpu` for phone performance runs;
    - adb starts from the main checkout, for the phone too.
  - Extend the art-path arrays in `scripts/check-after-implement-hooks.ps1:157` and `scripts/test-art-pipeline.ps1:46`, plus the doc lines `check-after-implement-hooks.ps1:20`, `test-art-pipeline.ps1:27` and `test-unity.ps1:31`, to `Assets/IdleFactory/Art/F004/`, `Art/F006/` and `Art/F007/`.
  - Add the manual diff-review rule for URP and quality settings to `docs/agents/workstation-pitfalls.md`.
  - Create the empty skeleton `specs/007-stylized-industrial-visual-reboot/reviews/{comparison,rubric,trials-f007,directions}/` (with `.gitkeep`).

  **Validation**: `scripts/test-art-pipeline.ps1` still exits 0. A dry run of `check-after-implement-hooks.ps1 -FeatureDir specs/006-world-first-factory-experience` now detects `Art/F006/` changes. **Resources**: none. **Covers**: OPS-1, OPS-2, OPS-3, OPS-5, OPS-6, OPS-8; research R16, R20.
- [X] T638 Test/QA Engineer as implementer of test tooling (Software Architect lens; Medium). Two deliverables:
  - `tools/test-ids/compare_test_ids.py`, with pytest in `tools/test-ids/tests/`. It lists every `[Test]` and `[TestCase]` id under `Assets/IdleFactory/Tests/` at a given ref, compares against `origin/main`, and fails unless every missing or renamed id appears in `specs/007-stylized-industrial-visual-reboot/reviews/rebaseline-map.md`.
  - Create the map with its header and the QA-5 candidate list (from `reviews/plan-reviews.md`) as "not yet moved".
  - Wire the script into `scripts/test-unity.ps1` as an optional `-CheckTestIds` step, documented in `docs/agents/workstation-pitfalls.md`.

  **Validation**: pytest green; a planted deleted test id fails. **Resources**: none. **Covers**: QA-5; research R19; FR-036.

## Phase 2: M1 — Current-state visual audit (US1, P1)

**Goal**: an evidence-based audit of the F006 look, including the Pixel baseline.

**Independent test**: open `reviews/audit-f007.md`. It has captures for every class and state, the frozen baseline metrics, a disposition per F004 rule and direction, and a ranked problem register that includes AD-1, AD-4 and AD-7.

- [X] T603 [US1] Technical Artist (Test/QA lens; Medium), after T602. Five deliverables:
  1. **Metric scripts** in `tools/art-pipeline/metrics/`, each with pytest known-answer fixtures in `tools/art-pipeline/tests/metrics/`:
     - `dead_area.py`: the SC-006 share of key-colour pixels inside the safe area outside the UI rectangles. The UI rectangles come from a JSON layout dump; areas hidden by the card count as UI.
     - `machine_area.py`: the SC-004 median body area, excluding the shadow, with overhang reported separately.
     - `capture_iou.py`: the SC-003 silhouette IoU on captures.
  2. **Capture builds.** A reserved clear key colour for capture builds only. The key colour is never in art (QA-8), which a check enforces.
  3. **Fixture list** `specs/007-stylized-industrial-visual-reboot/reviews/comparison/fixtures.json`. It pins the seed ids and commits of the F006 trial fixtures for the *partial* state (5 occupied, stage 1, mixed running and one missing-input) and the *dense* state (12 occupied, latest stage, mixed states including storage full, paused, missing input and upgrade available) (R08, QA-9).
  4. **Captures.** Capture the F006 look for emuP 1080×2400, emuL 2400×1080, tabL 2560×1600 (Windows player), phoneP-card 720×1280 at 100 % and 200 % text, and 640×360 at 100 % and 200 % text, each in both states. They go to `reviews/comparison/F006/` with JSON sidecars per `contracts/evidence-and-decision.md`.
  5. **Frozen values.** Freeze the baseline values, together with the script version, in `reviews/comparison/F006/baseline-metrics.json`.

  **Validation**:
  - pytest green;
  - one cell captured twice is pixel-identical (determinism);
  - `scripts/test-art-pipeline.ps1` exits 0.

  **Resources**: unity, emulator. **Covers**: FR-006, FR-011, FR-011a, FR-012, FR-013; SC-003, SC-004, SC-006; QA-8, QA-9.
- [X] T604 [P] [US1] Performance Engineer (Test/QA lens; Medium), after T601 and T602. Pixel baseline of the F006 look under the device protocol from research R16 (cool-down start, fixed refresh rate, charging state, brightness, Game Mode, battery saver off; ABAB order):
  - frame pacing (p95, p99, intervals ≥ 33 ms and ≥ 50 ms);
  - GPU frame time;
  - one overdraw capture;
  - PSS;
  - cold load time to the first frame;
  - a 10-minute sustained run on W006-V with thermal status;
  - an emulator control run in a separate lease window.

  Record it in `specs/007-stylized-industrial-visual-reboot/reviews/baseline-device.md`, with every number labelled "dev build" and its method. This closes F006 PERF-9; F006's parent cites it. **Resources**: unity, emulator, gpu. **Covers**: FR-014, FR-032; SC-011; PERF-1, PERF-7, PERF-9; OD7-1.
- [X] T605 [US1] Art Director (author) with Technical Artist and UI/UX co-signing their rows (Medium), after T603. Write `specs/007-stylized-industrial-visual-reboot/reviews/audit-f007.md`:
  - **Index**: the baseline captures and metrics from T603 and T604.
  - **Render inventory**: rendering settings (URP 2D, Gamma, Unlit sprites, HDR and post off, integer camera) and scene composition.
  - **Asset inventory**: per family, with texture memory from the Android build report.
  - **Reusable seams**: the presentation-architecture seams per `plan.md` "Dependencies".
  - **Constraint dispositions**: one row per rule of `docs/art/F004-art-bible-v1.md` §2, §3, §5, §6, §7, §8, §10, §14 and §16, with preserve, relax, replace or remove for each of A, B and C, plus the reason and its evidence or hypothesis.
  - **Problem register**: ranked, with evidence links, including AD-1, AD-4 and AD-7 and the six problems in the spec's "Current visual state".

  **Validation**: every F004 rule id appears in the table; every problem links a capture or record. **Resources**: none. **Covers**: FR-006; US1 scenarios 1–3.
- [X] T606 *Parent* Audit review: independent read-only Art Director (second session), Technical Artist, UI/UX Reviewer and Performance Engineer on the T605 commit. Findings go to `reviews/audit-review.md` and are fixed by the T605 author. **Covers**: constitution IX.

## Phase 3: M2 foundations (blocking for US2)

**Purpose**: shared seams, tooling, rules and measurements that all three directions need. No direction asset is produced before T609, T610, T611, T613 and T615 are merged and T639 has passed.

- [X] T607 World Designer (Art Director lens; Medium), after T605. Author `docs/world/world-bible-v0.3.md` per research R21 and its amendments:
  - **Mood**: the shared dusk mood with new §3 mood words, plus measurable anchors (ground, sky and lamp swatches, key and fill hues, a ground luminance band, a minimum void luminance).
  - **Dark base**: remove "dark base" from §1 and §5, with a migration table for the existing ground family.
  - **Unchanged**: state that the site name, tagline and all strings stay as they are.
  - **Infrastructure rules** (FR-024): only trunks end at the depot; cosmetic runs never connect two machines; cosmetic runs use their own vocabulary with no flow marks, arrows or motion; nothing runs parallel to a trunk; every element has a purpose line. The trace-test question is "can this be traced from machine X to machine Y?", and the answer must be no.
  - **Background rules**: anonymous, silhouette only, no signage, power hardware, vehicles, people, roads or exits; the sky is a mood band only.
  - **Grouping rules**: never by the production chain.
  - **Stage legibility**: open deck, walled yard and gantry line stay legible.
  - **Forbidden terms**: extend the list (pylons, signage, roads, vehicles).
  - **Version**: record MINOR (non-additive) or MAJOR with the reason, and add the §7 clarification.

  The Art Director confirms in writing that the mood is renderable in A, B and C. Owner approval (OD7-10) is recorded in the document before T631 scores. **Resources**: none. **Covers**: FR-007a, FR-023, FR-024; SC-007; WD-1 to WD-8, AD-2; OD7-4, OD7-10.
- [X] T608 [P] Art Director with UI/UX Reviewer (High tier for the Art Director), after T605. Write `specs/007-stylized-industrial-visual-reboot/reviews/rubric-anchors.md`:
  - anchors 1, 3 and 5 for each of the 8 visual dimensions (silhouettes, materials, environment coherence, composition, density and clutter, state readability, animation, consistency across classes), written from reference criteria;
  - F006 is not an anchor;
  - calibration on two sample captures;
  - the disagreement rule (a spread of more than 1 point is discussed and recorded);
  - the blinding limitation and its mitigation (matched framing, shuffled order);
  - the JSON schema for `reviews/rubric/*.json` per `data-model.md` RubricScore.

  The owner approves before any score is taken (OD7-11). **Resources**: none. **Covers**: SC-002, FR-037; AD-4, AD-5, AD-6, PO-4.
- [X] T609 Gameplay Developer (Software Architect High review, Test/QA lens; Medium, high reasoning), after T602 and T638. The look-profile seam per `contracts/look-profile.md`.
  - **Runtime types** in `Assets/IdleFactory/Unity/Presentation/Look/`: `LookProfile.cs` (fields per `data-model.md`, including `requirementTable`), `LookProfileResolver.cs`, `ILookProfileSource.cs` and `LookProfileRequirementTable.cs`.
    - The bootstrap (`Assets/IdleFactory/Unity/Bootstrap/CoreGameFoundationBootstrap.cs`) owns one resolver instance and passes it to the world views, the camera settings and the effect pool. No new statics (ARCH-6).
    - The existing static registry in `PresentationSpriteCatalog.cs` becomes the `F006` profile's table (ARCH-5).
  - **Dev-only parts**:
    - `DevTools` injects `ILookProfileSource` at `BeforeSceneLoad`, mirroring `DefaultTimeScaleSource`, and adds a profile selector to `DevToolsOverlay.cs`.
    - A dev-only holder scene `Assets/IdleFactory/DevTools/Scenes/F007LookProfiles.unity`, created through Unity tooling, holds the prototype profile references. `Assets/IdleFactory/Editor/PlatformBuildCommands.cs` adds it to the build scenes only when `IDLEFACTORY_DEV` is in `extraScriptingDefines` (ARCH-1).
    - An unknown persisted id falls back to the shipped default with a log entry. Release builds ignore the key (ARCH-11).
  - **Shipped asset**: the `F006` profile at `Assets/IdleFactory/Art/F007/Profiles/F006.asset`, created through Unity tooling. It reproduces today's look exactly.
  - **DevTools test runner**: a path with a temporary `csc.rsp` and `-assemblyNames`, plus a non-zero-count gate (QA-4), scripted in `scripts/test-unity.ps1 -DevTools`.
  - **Tests**:
    - `Assets/IdleFactory/Tests/EditMode/F007/LookProfileResolutionTests.cs`: fail closed on a missing key or a wrong size; F006 parity of every resolved sprite.
    - `Assets/IdleFactory/Tests/PlayMode/F007/LookProfileDeterminismParityTests.cs` (R19 amendment):
      - a per-tick hash of the full authoritative state;
      - a fixed time source;
      - scripted build, upgrade, Overdrive, prestige and offline-gap inputs;
      - taps through `WorldTapResolver`, with identical id sequences;
      - a mid-run switch case;
      - identical save bytes;
      - a negative control with a planted mutating profile;
      - a guard that `Look/` uses no simulation write API.
    - `LookProfileInvalidSelectionTests.cs`.
    - The DevTools-assembly variants run under the new runner.
  - **Validation**:
    - the full suites have the same pass set as the base;
    - no visible change in the F006 look (`F006/BaselineMatrixTests` green);
    - `scripts/check-settings-noise.ps1 -Commit <sha>`;
    - the release build check from T615, once it lands, passes on this commit.
  - **Resources**: unity.
  - **Covers**: FR-001, FR-009, FR-035a; SC-012; look-profile rules 1–5; ARCH-1, ARCH-5, ARCH-6, ARCH-7, ARCH-11; QA-1, QA-2, QA-4.
- [X] T610 Gameplay Developer (Software Architect and Test/QA lenses; Medium, high reasoning), after T609. Pitch as instance data.
  - **Pitch conversion**: move `PivotOfCell` and `DeckTileRect` from static with `const` pitch (`Assets/IdleFactory/Unity/Presentation/World/SlotLattice.cs:20-41`, `FactoryWorldLayout.cs:477-493`) to instance methods of `FactoryWorldLayout`. Migrate all 16 call sites.
  - **`LayoutPitchSettings`**: add it to `WorldCompositionSettings.cs` with `pitchWorld` in world units, an optional `groupRule` and `minHitPoints` ≥ 44. Include the pitch in `LayoutComposition` equality and `IdentitySuffix` (`WorldCompositionSettings.cs:84-110`), so the camera refits (ARCH-4).
  - **Hit size**: make `CameraScaleModel.cs:281` profile-aware, keeping the single camera writer (ARCH-10).
  - **Tests**:
    - `Tests/EditMode/F007/LayoutPitchTests.cs`: F006 parity at the default pitch; a denser pitch keeps ids, unlock order, ≥ 44 pt and no overlap; a deliberately overlapping layout fails validation (QA-12).
    - `Tests/PlayMode/F007/OverhangTapTests.cs` on the dense layout per class and at 100 %/200 % text: a tap on an opaque pixel of the front-most machine selects that machine; the selection frame stays visible; hit-shape separation is measured in pt at `n_min`; a cue-anchor-to-owner check for grouped bays (UX-4).
    - The existing `F006/LayoutIndependenceTests`, `WorldLayoutParityTests` and `WorldTapPriorityTests` run unchanged.
  - **Resources**: unity.
  - **Covers**: FR-005, FR-026; look-profile rules 6–7; ARCH-4, ARCH-9, ARCH-10; UX-4; QA-12.
- [X] T611 [P] Gameplay Developer for the view, plus Asset Artist on the scripted route for the glyphs (UI/UX Reviewer, Art Director and Test/QA lenses; Medium), after T609.
  - **View**: an indicator view at `indicatorAnchor` (`Assets/IdleFactory/Unity/Presentation/World/MachineIndicatorView.cs`). It is driven only by the existing badge precedence (no second precedence rule) and shows no indicator on running machines.
  - **Glyph family**: plated or outlined, adapted from the S3 = b shapes, under `tools/art-pipeline/` on the scripted route, with the upgrade glyph on the same plate family (AD-1).
  - **Glyph rules**:
    - at least 24 pt at `n_min` on every class, including 720×1280 and 640×360;
    - strokes of at least 2 art px or the equivalent;
    - contrast of at least 3:1 between glyph and plate (UX-1, UX-3).
  - **Placement**: keep-out derived per look (AD-7). The upgrade glyph may move to the side when the denser pitch collides (AD-8).
  - **Tests**:
    - `Tests/EditMode/F007/IndicatorGlyphSizeTests.cs` (pt per class);
    - pipeline pytest for contrast;
    - `Tests/PlayMode/F007/IndicatorAnchorTests.cs` (anchor inside the body and the hit area; no overlap with a neighbour's indicator on the dense layout).
  - **Resources**: unity.
  - **Covers**: FR-027, FR-027b, FR-028, FR-029; R10; UX-1, UX-2, UX-3, AD-7, AD-8.
- [X] T612 [P] Gameplay Developer (Game Systems/Economy Low review, Test/QA lens; Medium), after T609. Two pure presentation functions.
  - **`MachineBuildOutStages`** (`Assets/IdleFactory/Unity/Presentation/World/MachineBuildOutStages.cs` plus its asset): "Exactly 2 ascending machine levels (default 10 and 25; the second may move to 50 after Game Systems review), giving stages 0–2". It follows the current level and drops back on prestige.
  - **`FacilityFinishTiers`** (`FacilityFinishTiers.cs` plus its asset): "1–3 ascending prestige counts, giving 2–4 tiers including tier 0". It reads the persisted `PrestigeCount` only, never writes it, and survives resets.
  - **Composition**: stage × tier combine orthogonally (FR-027a, FR-027c).
  - **Game Systems review**: records in the Issue that both threshold sets come from existing data (the `milestones` in `Assets/IdleFactory/Content/Iron/iron-factory-content.json`, and the prestige count). It confirms "no reward, no currency, no unlock, no pacing", and that the fixture levels and prestige counts are reachable by a real player (GS-3).
  - **Tests**: `Tests/EditMode/F007/BuildOutStageTests.cs` and `FacilityFinishTierTests.cs` (boundaries; the drop-back after prestige for stages; persistence of tiers across prestige; no write to state).
  - **Resources**: unity.
  - **Covers**: FR-027a, FR-027c; R11; GS-1, GS-2, GS-3; OD7-15.
- [X] T613 Technical Artist with 3D and Render Artist (Art Director and Test/QA lenses; Medium), after T602. Art pipeline v2 prototype per `contracts/art-pipeline-v2.md`.
  - **Rig and route**:
    - `tools/art-pipeline/blender/rig-v3.blend`, derived from `rig-v2.blend`, with the same camera and a three-light dusk set from the WB v0.3 anchors (it may start before T607 merges, then retunes);
    - `render.py` parameters;
    - the `render-hd` route: passes `beauty`, `shadow`, `emissiveMask` and optional `normal`; union-bbox trim with one pivot; dilate or premultiply; a manifest row per `data-model.md` MachineArtEntry.
  - **Checks**: canvas, pivot and frames; flash; IoU; indicator anchor; indicator contrast; texture-memory estimate; pass alignment (emissive ⊆ beauty alpha); key-colour absence; reproducibility (CPU, fixed seed, denoiser off, pinned Blender and OIDN; ΔE ≤ 2 on ≥ 99 %, plus an SSIM threshold set from a two-render test); prompt lint for generated inputs.
  - **Provenance**: the v2 additions.
  - **Unity import**: `Assets/IdleFactory/Editor/Art/F007SpriteImportPostprocessor.cs` with PPU per look, filtering, mips, ASTC/BC7 per platform, padding ≥ 2^mips or limited mips, tight meshes, and Sprite Atlas v2 per family with pages ≤ 1 MiB. Extend `AtlasPageBudgetTests` per look, staying strict at 1 MiB.
  - **Mesh export** (C): the route and its checks (TA-8).
  - **Tests**: pytest for every new check (known-answer fixtures); an Edit Mode importer test.
  - **Validation**: `scripts/test-art-pipeline.ps1` exits 0. A re-render of the reference asset reproduces within tolerance.
  - **Resources**: unity, gpu.
  - **Covers**: FR-019, FR-034; R05, R14; TA-4 to TA-8, AD-9, AD-10.
- [X] T614 [P] Performance Engineer with Technical Artist (Test/QA lens; Medium), after T601 and T613. ASTC page-cap sweep per research R13 and its amendment:
  - an isolated dev APK with test atlases;
  - byte-matched ASTC 6×6 pages of 1448² (≈ 0.9 MiB) and 2048² (≈ 1.8 MiB), plus a texel-matched RGBA32 versus ASTC control;
  - 3 cold loads each on the **Pixel** (authoritative) and on the emulator, reporting the maximum, with the `isLoading` gate;
  - record whether the emulator supports ASTC natively.

  Record it in `specs/007-stylized-industrial-visual-reboot/reviews/page-cap-astc.md` with a pass or fail verdict per size. `AtlasPageBudgetTests` stays at 1 MiB unless the Pixel passes and the owner accepts a change at M4. **Resources**: unity, emulator, gpu. **Covers**: FR-032; R13; TA-1, TA-3, PERF-2, QA-11.
- [X] T615 [P] Technical Artist with DevOps (Test/QA lens; Medium), after T609. Three deliverables:
  1. **Capture driver**: drives the look, geometry, class, text scale, state and seed, and writes PNGs plus JSON sidecars (fields per research R08 amendment).
  2. **Sheet generator** `tools/art-pipeline/comparison/make_sheets.py`:
     - rows F006, A, B, C; columns *same* and *proposed* geometry;
     - rejects sidecars that do not match their file name or commit;
     - lists missing cells against the 70-cell matrix plus the 640×360 reduced check.
  3. **Release isolation** in `scripts/check-release-build.ps1`:
     - checks `BuildReport.packedAssets` by path and GUID;
     - fails on `Art/F007/Prototype/`, any `LookProfile` with `isPrototype`, any `UniversalRendererData`, and prototype atlas names in the built data;
     - positive control: the dev build must contain the holder scene;
     - the shipped default is named in the shipped presentation settings (contract rule 4): wire a serialized `LookProfile` reference to `Art/F007/Profiles/F006.asset` on the bootstrap through Unity tooling, fail closed when it is missing, and drop `LookProfile.CreateF006()` from the start-up path (deferred from T609, architect finding N1, 2026-11-27);
     - asserts the release variant count is unchanged (490);
     - an Edit Mode guard `Tests/EditMode/F007/PrototypeReferenceGuardTests.cs` checks that no asset or assembly outside DevTools references prototype paths, and that none are under `Resources/` or `StreamingAssets/`.

  **Tests**: pytest for the sheet generator. A release-build check run on a release APK and the Windows build, plus the dev-build control. **Resources**: unity. **Covers**: FR-009, FR-011, FR-011a, FR-012, FR-013; SC-012; look-profile rule 4; QA-3, QA-9; ARCH-1, ARCH-2.
- [X] T645 Gameplay Developer (Software Architect and Test/QA lenses, UI/UX Reviewer; Medium, high reasoning), after T610 and T611 and before T617. Overhang tap selection by depth (owner decision 2026-11-27, option b, from the T610 architect review).
  - **Rule**: the registered hit shapes stay disjoint and at least 44 pt (contract rule 6). A tap on overlapping, layout-owned body envelopes (`MachineRectOf`, art-independent) selects the front row (highest `SortKeyOf`). A visible attention-marker icon still beats the machine. The rule is gated per profile, so F006 stays bit-identical, and `WorldTapPriorityTests` and `LayoutIndependenceTests` run unchanged.
  - **Where**: `WorldTapResolver`, `FactoryWorldLayout` and the profile or `LayoutPitch` flag. Closed form over at most 3 rows, with 0 allocations.
  - **Tests**: the real rule-7 test (a tap on an opaque pixel of the front-most machine selects that machine) per class (emuP, emuL, tabL, phoneP-card, 640×360) at 100 % and 200 % text. Every machine keeps at least one pitch of vertical hit extent, at least 44 pt at `n_min`. It replaces the plate-footprint-only test from T610 (architect finding F1).
  - **Contract**: amend `contracts/look-profile.md` rule 7 with "selection of overlapping art resolves by depth".
  - **Resources**: unity. **Covers**: UX-4; look-profile rule 7; FR-005, FR-026.
  - Carry-overs from the T610 review for later tasks:
    - T611 makes the indicator, marker and badge anchors and keep-outs per-look and pitch-aware (F3: the F006 markers at +28 px fall into the neighbour's cell at a 46 px pitch).
    - T619, T623 and T628 migrate `FactoryDeckView.CellSize`, `DepotLinkModel` and the `DeckPlan` pivots and edges to the layout pitch before a prototype ships a non-F006 pitch (F2; T610 only adds a fail-closed guard).
    - A whole-art-pixel check of pitch × PPU for point-filtered profiles is deferred (F4).
  - Carry-overs from the T611 UI/UX and Art Director review, for the M2 Art Director review and T639:
    - C1: measure FR-029 salience of the 26 px plates (about 128 % of the F006 badge area, two plates per body).
    - C2: record a waiver for the hourglass thin strokes (6.9 %) or thicken them.
    - C3: record the `cue_ok` upgrade-plate decision in the Art Bible.
    - C4: add the up/down arrow pair to the SC-008 naming trial.
    - C5: fill `reviewedBy` in the indicator provenance.
  - Carry-overs from the T645 Software Architect and UI/UX review (2026-11-29), for later tasks:
    - D1 (T619, which authors the first dense `F007-A` pitch): set `depthSelectsOverlap` on that pitch. Add the `LayoutPitch` Validate problem "pitch height below the 54 px body envelope without `DepthSelectsOverlap`", and update the dense-pitch tests that build an unflagged pitch. Until then, contract rule 7's "MUST set the flag" is not enforced.
    - D2 (T617): when the indicators are wired at the dense pitch, re-check that the markers and touch circles of a machine behind stay tappable where they lie inside a front envelope. The icon itself still wins.
    - D3 (T634, M2 UX check): record that "front wins" is decided by the layout-owned envelope, not by the painted silhouette. Check front, back and edge selection per direction.
- [X] T646 Gameplay Developer (Game Systems/Economy Low review, Test/QA lens; Medium), after T612 and before T618. Four build-out looks: stages 0–3 at the speed milestones 10, 25 and 50 (owner decision 2026-11-29, OD7-16). It replaces the withdrawn 25 → 50 proposal, which had overlooked that the milestones compound (x2, x4, x12, x60).
  - **Where**: `MachineBuildOutStages` (`Assets/IdleFactory/Unity/Presentation/World/MachineBuildOutStages.cs`): `ThresholdCount` 2 → 3, a third default `50`, and `Validate`, `TryCreate`, the per-definition overrides and the stage lookup generalised from the fixed pair to the threshold list (still pure, total and allocation-free). `MachineBuildOutStageSettings` and its shipped asset in `Assets/IdleFactory/Art/F007/Settings/` carry 10, 25 and 50, changed through Unity tooling (a batch editor script or Unity MCP, not hand-edited YAML). Stages still drop back on prestige. `FacilityFinishTiers` stays unchanged (1/3/6).
  - **Tests**: boundary cases in `Tests/EditMode/F007/BuildOutStageTests.cs` at levels 9/10, 24/25 and 49/50 (level 100 stays stage 3), prestige drop-back, validation of exactly three strictly ascending thresholds, and per-definition overrides with three thresholds. `TheShippedAssetLoadsAndEqualsTheDefault` stays green. Map any changed test ids in `reviews/rebaseline-map.md`.
  - **Docs**: already recorded in spec.md (clarification session 2026-11-29, FR-027a, key entity), plan.md OD7-16 and the T612 note, data-model.md, research.md R11 and component-diagram.md. Update the code's doc comments to match.
  - **Art note for T617, T618 and M5**: stage 3 is the fully built look (complete housings, paint, lamps, plaque); no look implies a level-100 or "maxed" state. Build the stages as part layers on one animated base loop where M2 shows this is feasible (Art Director review 2026-11-29). The M2 requirement (at least two stages of one machine type) is unchanged.
  - **Standing rule (owner 2026-11-29)**: a later feature that makes a further speed milestone reachable, such as level 100, adds the matching build-out stage for every machine type in that feature.
  - **Resources**: unity. **Covers**: FR-027a; OD7-15, OD7-16; GS-1, GS-3.
- [ ] T639 *Owner* Checkpoint 1 (O-2), after T607, T616, T620 and T624. The owner reviews World Bible v0.3 and the three briefs, and gives go or adjust per direction. This is not a ranking. A brief changes only on the owner's explicit word. Record it in `specs/007-stylized-industrial-visual-reboot/reviews/owner-checkpoints.md`. **Covers**: FR-016a; OD7-14.

## Phase 4: M2 — Three directions in the real game (US2, P1)

**Goal**: each direction reaches full parity in one development build, switchable through the look profile:

- Miner, Smelter, Press, Assembler and Depot;
- environment, infrastructure and world boundary;
- states and the integrated indicator;
- at least one animated process;
- stage 0–1 of one machine type;
- finish tiers 0–1 on one machine type plus a site patch;
- the card on a selected machine;
- the dusk mood.

**Independent test**: in a dev APK, switch between `F006`, `F007-A`, `F007-B` and `F007-C`. Every profile resolves (fail closed). The parity test is green. The release build check passes.

Rules that apply to every direction task:

- assets go only to `art-source/f007/prototype/<A|B|C>/` and `Assets/IdleFactory/Art/F007/Prototype/<A|B|C>/`;
- the brief is the governing document; nothing is shipping;
- provenance is per `contracts/art-pipeline-v2.md` with `artBibleVersion: "none (prototype brief)"`;
- the Art Director reviews independently and producers never review their own output;
- the Blender MCP or ComfyUI MCP is used for iteration only after a verified real tool call in the session, and final pixels come only from the headless batch.

### Direction A — Enhanced Pixel Art

- [X] T616 [P] [US2] Art Director (World Designer lens; Medium), after T605 and T607. Write `specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md` per research R04 and its amendment:
  - D48, at most 96 colours, ramps of 5–6 tones, selective outlines, limited ordered dither on large flat areas;
  - L2 Light2D capped at 12 per screen, palette ramp first and then the additive accent;
  - page plan of 9 frames per 512² page;
  - material, lighting and colour references (concept images labelled `CONCEPT — not in-engine evidence`; prompt lint applies);
  - machine purpose sketches per FR-021;
  - the infrastructure purpose list;
  - stage legibility.

  **Resources**: gpu, only if concepts are generated. **Covers**: FR-007, FR-008, FR-020, FR-021; AD-3, TA-9.
- [X] T617 [US2] Asset Artist (Art Director, Technical Artist and Test/QA lenses; Medium), after T609, T611, T613, T645, T616 and T639. The **first machine** in A (Miner, stage 0, run loop, indicator anchor), produced on the pixel route at D48, imported and wired into the `F007-A` profile. It also wires T611's `MachineIndicatorView` and `LookProfile.CueAnchors` into the world views for prototype profiles, and imports the T611 indicator glyphs from `art-source/f007/prototype/indicators/` through the T613 postprocessor into the F007 requirement table (T611 QA follow-up, 2026-11-28). It is the input for checkpoint 2. **Tests**: profile resolution for the A keys present; flash ≤ 3/s; pipeline checks. **Resources**: unity, gpu. **Covers**: FR-008, FR-020, FR-021.
- [X] T618 [US2] Asset Artist (same lenses; Medium), after T617 and T642. The remaining A machines (Smelter, Press, Assembler), the Depot with fill states EMPTY/LOW/HIGH/FULL, and stage 1 plus finish tier 1 of one machine type. **Tests**:
  - silhouette IoU ≤ 0.70 for every pair at every stage;
  - `LookProfileResolutionTests` covers all A machine keys.

  **Resources**: unity, gpu. **Covers**: FR-008, FR-020, FR-021, FR-027a, FR-027c; SC-003.
- [X] T619 [US2] Asset Artist for the art, Technical Artist for integration (Art Director, World Designer and Test/QA lenses; Medium), after T618 and T610. Covers:
  - A environment: floors, foundations, infrastructure per the WB v0.3 rules, world boundary and background;
  - the proposed denser pitch as an `F007-A` `LayoutPitchSettings`;
  - effects on the shared clock (one process effect per machine type, plus completion);
  - the site patch for finish tier 1.

  **Tests**:
  - `ReducedMotionWorldTests` and the profile-parameterised allocation test (`[Category("StandalonePlayer")]`) under `F007-A`;
  - parity test green;
  - the UX-7 interaction check in `directions/A.md`.

  **Resources**: unity, gpu. **Covers**: FR-008, FR-023, FR-024, FR-025, FR-030, FR-031; SC-007, SC-010.

### Direction B — Stylized 3D-to-2D

- [X] T620 [P] [US2] Art Director (World Designer lens; Medium), after T605 and T607. Write `reviews/directions/B.md` per research R05 and its amendments:
  - 128 px per world unit, canvas about 427×341;
  - stylized PBR, edge wear and AO;
  - soft shadows in R8 with multiply blend;
  - emissive mask without bloom, Standard view transform, a one-asset AgX comparison;
  - 12–16 frames, with moving parts as overlay sprites where that saves frames;
  - the memory levers;
  - a one-machine 192 px test;
  - references, purpose sketches, infrastructure list and stage legibility, as for A.

  **Resources**: gpu, only if concepts are generated. **Covers**: FR-007, FR-008, FR-020, FR-021; TA-1, TA-2, AD-9.
- [X] T621 [US2] 3D and Render Artist (Art Director, Technical Artist and Test/QA lenses; Medium), after T609, T611, T613, T620 and T639. The **first machine** in B (Miner; model in `art-source/f007/prototype/B/`; render-hd passes; import; `F007-B` profile). Input for checkpoint 2. **Tests**: pipeline checks, including reproducibility and alignment. **Resources**: unity, gpu. **Covers**: FR-008, FR-020, FR-021.
- [X] T622 [US2] 3D and Render Artist (same lenses; Medium), after T621 and T642. The remaining B machines, the Depot with fill states, stage 1 and finish tier 1 of one type, and the 192 px test for one machine. **Tests**: IoU per pair and stage; resolution tests. **Resources**: unity, gpu. **Covers**: FR-008, FR-020, FR-021, FR-027a, FR-027c; SC-003.
- [X] T623 [US2] 3D and Render Artist for the art, Technical Artist for integration (Art Director, World Designer and Test/QA lenses; Medium), after T622 and T610. B environment, infrastructure, boundary and background, the proposed pitch, effects and the finish-tier site patch, with the same tests as T619 under `F007-B`. **Resources**: unity, gpu. **Covers**: as T619.

### Direction C — Hybrid 2.5D

- [X] T624 [P] [US2] Art Director (World Designer lens; Medium), after T605 and T607. Write `reviews/directions/C.md` per research R06 and its amendments, making it a fair brief (AD-1):
  - a ramp or toon shader with 3 bands and a rim;
  - a contact-shadow blob;
  - at most 4 warm real-time lamp lights, or emissive plus probes;
  - a dusk-direction key light;
  - C reuses B's models where practical, with a rule for telling a model flaw apart from a rendering flaw;
  - 2D floor and environment in the B style;
  - references, purpose sketches, infrastructure list and stage legibility.

  **Resources**: none. **Covers**: FR-007, FR-008, FR-010.
- [X] T625 [US2] Technical Artist with Gameplay Developer (Software Architect High review, Performance and Test/QA lenses; Medium, high reasoning), after T609, T611 and T624. **C1 feasibility spike**:
  - **Pipeline**: a dev-only second URP asset `Assets/IdleFactory/DevTools/Rendering/F007C_UniversalURP.asset`, created through Unity tooling. It uses a Universal Renderer (Forward), with depth and opaque textures off, MSAA, HDR and post off, and at most 1 shadow cascade or blob shadows only. DevTools assigns it through `QualitySettings.renderPipeline` before the first frame. The shipped URP asset keeps one 2D renderer (`RenderPipelineConfigurationTests` unchanged).
  - **Scene**: one machine mesh plus the 2D floor.
  - **Sorting decision**: depth-placed sprites versus transparent-queue meshes with sorting orders. Order tests cover floor, mesh, shadow, marker, effect, selection frame and indicator with overhang (`Tests/PlayMode/F007/C1SortingTests.cs`).
  - **Gate on the Pixel**, W007-D one-machine scene: frame p95 ≤ 16.7 ms and GPU ≤ 8 ms at 60 Hz (hypothesis thresholds); variant and SetPass deltas.
  - **Isolation**: the release build check from T615 passes, with no `UniversalRendererData` in release.
  - **Review**: the URP and quality diff is reviewed by hand.

  The result goes to `reviews/directions/C-spike.md` and to the owner (T643). **Resources**: unity, emulator, gpu. **Covers**: FR-010, FR-014; R06; ARCH-2, ARCH-3, ARCH-13; PERF-6; OPS-5.
- [X] T626 [US2] 3D and Render Artist with Technical Artist (Art Director and Test/QA lenses; Medium), after T625, T643 and T613. The **first machine** in C (Miner mesh, the toon shader, the `F007-C` profile with mesh prefab set and renderer), unless the owner stopped or adjusted C at T643. Input for checkpoint 2 (C may join checkpoint 2 later than A and B). **Tests**: mesh-export checks; a Unity-render silhouette IoU step. **Resources**: unity, gpu. **Covers**: FR-008, FR-010, FR-020, FR-021.
- [X] T649 [US2] Technical Artist (Test/QA lens; Medium), after T626. Parent addition 2026-12-01 (found during T648): on a fresh checkout of `main` the art-pipeline suite fails three tests in `tools/art-pipeline/tests/test_f007_c_miner.py` (manifest hash, provenance completeness, headless-Blender regeneration). T626 recorded sha256 hashes of CRLF working-tree bytes, but `.gitattributes` stores `*.json` and `*.py` with `eol=lf`, and the headless Blender exporter writes the mesh sidecar and mesh info in Windows text mode (CRLF). The batch 6 close (PR #871, commit 76c7faac) already made `tools/art-pipeline/blender/export_mesh.py` write LF, regenerated the C Miner hashes and recorded the pitfall. T649 covers the rest: `art_pipeline/mesh_export.py` writes its manifest row and provenance with LF (`newline="\n"`), and a regression test asserts that every hashed `.json`/`.py` of the C Miner provenance is LF and that every text writer on the export path forces LF. The Art Director review record of T626 stays unchanged. **Tests**: `scripts/test-art-pipeline.ps1` passes on a fresh checkout with no local edits, including the headless-Blender regeneration test. **Resources**: gpu (headless Blender). **Covers**: FR-020, FR-021.
- [X] T627 [US2] 3D and Render Artist (same lenses; Medium), after T626 and T642. The remaining C machines, the Depot with fill states, stage 1 and finish tier 1 of one type. **Tests**: IoU through the render step; resolution tests. **Resources**: unity, gpu. **Covers**: as T622.
- [X] T628 [US2] Technical Artist with Asset Artist (Art Director, World Designer and Test/QA lenses; Medium), after T627 and T610. C environment (2D), infrastructure, boundary, proposed pitch, effects, finish-tier patch and lamp lights, with the same tests as T619 under `F007-C`, plus `C1SortingTests` on the full scene. **Resources**: unity, gpu. **Covers**: as T619, plus FR-010.
- [X] T650 [US2] Technical Artist (Test/QA and Art Director lenses; Medium), after T628, before the C captures of T629. Parent addition 2026-12-03 (found during T629, owner decision 2026-12-03 "fix first, re-capture C"): look C draws lit meshes, but the real game scene (`CoreGameFoundation`) has neither a key light nor an ambient colour for them. Only the dev rigs (`F007CSpikeRig`, `FirstMachineShowcase`, the C world capture tests) create the dusk key light (`DuskKeyLight`) and set the flat ambient (0.20, 0.23, 0.30), so when the player switches to C in the game the C machines render black. Make the C look own its lighting in the real scene: applying a mesh profile through the shipped look switch establishes the key light and ambient from one owned definition (no per-rig copies), and switching to another look restores the previous lighting state without leaking or duplicating lights; the dev rigs reuse that path where practical. The T629 capture driver's light injection for C is removed in T629, not here. **Tests**: a Play Mode test on the real scene that applies C and fails when the C machine pixels are black or near-uniform (minimum luminance spread inside the body mask); a Play Mode test that switches C → A → C and checks the lighting state is restored for A and not duplicated for C; the named C suites (world, lit floor, sort, SRP Batcher) stay green. **Resources**: unity, emulator. **Covers**: FR-020, FR-021.
- [X] T651 [US2] Gameplay/Presentation developer with Technical Artist (Software Architect and Test/QA lenses; Medium), after T650, before the C captures of T629. Parent addition 2026-12-08 (found during T629 R3; same owner rule as T650, 2026-12-03: "fix first, re-capture C"): the development look switch to C is refused in the real game. `CoreGameFoundationBootstrap` installs the T609 N2 content-key check (`LookProfileResolver.SetContentKeyCheck`), which reloads the gameplay content against `SpriteCatalogKeyResolver(candidate)`; look C draws its machines as meshes, so its sprite catalog has no machine presentation keys and the check fails with `presentation.key.unresolved` (`F003-MACHINE-ASSEMBLER`). The resolver nulls the catalog and falls back to F006, so the C mesh world and its T650 light never become active. Make the N2 check judge what the profile actually renders: for a mesh-world profile, the machine presentation keys resolve through its mesh catalog (and every other key through its sprite catalog); a sprite profile is checked exactly as before. Fail closed stays: a mesh profile that lacks a machine mesh, or any profile that lacks a non-machine key, is still refused with the coded error. **Tests**: Edit Mode tests for the key check (mesh profile with full mesh catalog passes; mesh profile missing one machine mesh is refused; sprite profile missing one sprite key is refused, unchanged); a Play Mode test on the real scene that switches to C through the shipped development switch and resolver path (no direct `LookViews` apply), asserts look C is active, the mesh world is built and exactly one `MeshLookLighting.KeyLightName` light exists, then switches back to F006. **Resources**: unity, emulator. **Covers**: FR-001, FR-020, FR-021.

### Owner checkpoint 2 and C1 gate

- [X] T647 [US2] Technical Artist with Gameplay Developer (Software Architect, Art Director, UI/UX and Test/QA lenses; Medium), after T617 and T621, before T642. Parent addition 2026-11-30: contract `look-profile.md` rule 3 (fail closed, no fallback between profiles) and the start-up content-key check keep a one-machine prototype profile out of the real game, and no task showed the B render-hd layers at runtime, so checkpoint 2 had no in-engine view. A **dev-only first-machine showcase**: a DevTools scene `F007FirstMachines` that `PlatformBuildCommands.Run` adds only to `IDLEFACTORY_DEV` builds, like `F007LookProfiles`. It shows each direction's first machine on its own floor plate at the profile's camera scale, with the run loop, the six indicator states, the reduced-motion pose (frame 0) and a direction switch A/B (C joins after T626 through the same seam). For B it composites the render-hd layers (base, overlay strip, half-resolution emissive and shadow) through a reusable `LayeredMachineView` in `Assets/IdleFactory/Unity/Presentation/` that T622 and T623 reuse in the world. It registers `F007-A` and `F007-B` in the `F007LookProfiles` holder scene through Unity tooling, and the build fails closed when a DevTools type of either dev scene does not resolve in the editor domain (C-spike F9; T626 still owns S4 for every dev build path). It builds the profiler-free dev APK (GLES3, `-noProfilerAutoconnect`) and writes the capture plan to `reviews/checkpoint-2/`. No Pixel or emulator run (that is T642, with the owner). Release isolation is unchanged. **Tests**: Edit Mode for layer alignment, frame timing and the showcase data; Play Mode for the showcase scene (each available direction resolves, reduced motion shows frame 0, the indicator cycle, 0 missing scripts); `ReleaseBuildExcludesPrototypeAssets` and the release check stay green. **Resources**: unity. **Covers**: FR-016a, FR-020, FR-021.
- [X] T642 *Owner* Checkpoint 2 (O-2), after T617, T621 and T647, with T626 joining when it is available. The owner sees the first machine of each direction in-engine on the Pixel and gives go or adjust per direction. Record it in `reviews/owner-checkpoints.md`. **Covers**: FR-016a.
- [X] T648 [US2] Technical Artist (Art Director and Test/QA lenses; Medium), after T626 and T642. Parent addition 2026-12-01 from checkpoint-2 finding 1: the C clay frame renders as one flat grey value (127,127,127) on the Pixel and the workstation, so the model-versus-render tag (C brief section 7, owner Q10) cannot be judged. Make `F007CClay` a neutral, untextured, **lit** clay: Lambert shading from the main (key) light plus the scene ambient, still no ramp, rim, emissive, lamps or shadow, at the same pose, camera and scale as the C frame; amend C brief section 7 to match. **Tests**: a DevTools showcase test and the Play Mode Miner render test that fail on a single-value clay silhouette (a minimum luminance spread and a minimum number of distinct luminance levels inside the machine mask); the clay-coverage, IoU and SRP Batcher tests stay green. **Resources**: unity, gpu. **Covers**: FR-020, FR-021; Q10.
- [ ] T643 *Owner* Checkpoint 3 (O-2), after T625. The owner reads `C-spike.md` and decides to continue, adjust or stop C. If C is stopped, the M3 brief records this, and T626–T628 are closed as not planned only on the owner's explicit word (OD7-2 stands otherwise). **Covers**: FR-016a; OD7-2, OD7-14.

### Comparison

- [X] T629 [US2] Technical Artist (Test/QA lens; Medium), after T619, T623 and T628, or after T619 and T623 if T643 recorded "C stopped". Run the full capture matrix with the T615 driver:
  - 5 class variants × 2 states × 7 look and geometry columns (70 cells);
  - the 640×360 reduced check per direction (dense state, 100 % and 200 % text, proposed geometry);
  - one APNG strip per direction of the animated process;
  - the rubric D7 motion evidence per look (owner decision 2026-11-29, T608 §10 Q2): a 10 s clip or a frame sequence of at least 30 fps from the same rig, fixture and commit, with reduced motion off, plus the SC-010 reduced-motion capture with one stopped machine among running machines.

  Output goes to `reviews/comparison/`. **Validation**: the sheet generator reports 0 missing cells; one cell re-captured is identical. **Resources**: unity, emulator. **Covers**: FR-011, FR-011a, FR-012, FR-013, FR-022; SC-004, SC-006 measurements; QA-9.
- [X] T630 [P] [US2] Independent trial sessions (Test/QA lens; Medium), after T629, plus *Owner* for the timed trial. Precondition: F006 `reviews/readability-f006.md` (T546) is on `main`; otherwise T641 runs first.
  - Silhouette naming per direction: grayscale, shuffled, 10 trials per type (SC-003).
  - Blind state naming in grayscale and three CVD filters, including static frames with reduced motion on and one stopped machine among running machines (SC-008).
  - Material prompts (SC-005).
  - The owner's timed trial on mixed-state captures (SC-009).

  Use `tools/art-pipeline/trials`. Output goes to `reviews/trials-f007/`. **Resources**: none. **Covers**: SC-003, SC-005, SC-008, SC-009; UX-2; PO-3.
- [X] T631 [P] [US2] Rubric reviewers (Art Director, plus one of UI/UX or World Designer; separate sessions; High tier for the Art Director), after T629, T608 (approved) and T607 (approved). Score F006, A, B and C on the 8 dimensions against `rubric-anchors.md`, writing `reviews/rubric/<reviewer>-<look>.json`. A spread of more than 1 point is discussed and recorded. **Resources**: none. **Covers**: SC-002; FR-037.
- [X] T632 [P] [US2] Performance Engineer (Test/QA lens; Medium), after T629. Measure per direction on the Pixel (authoritative) and the emulator, plus a Windows control, under the device protocol, ABAB, at W007-D:
  - **W007-D**: 12 running machines with effects, fixed seed, three zoom stops, one stage, fixed camera path; 30 s warm-up, 60 s sample; a 10-minute sustained run.
  - **Metrics**:
    - FPS, p95, p99, intervals ≥ 33 ms and ≥ 50 ms;
    - GPU ms and an overdraw capture;
    - on-device draw and pass counts;
    - PSS and world-art GPU memory from the build report (including mips, shadow and emissive layers);
    - APK delta, variants, cold load, sustained drift and thermal status.
  - **Spot check**: one release-config check for B.

  Every number is labelled "dev build", "measured" or "estimated". Output: `reviews/performance-m2.md`, with each direction against the frozen budgets and a draft of the budget set v2 items (PERF-5). **Resources**: unity, emulator, gpu. **Covers**: FR-014, FR-032; SC-011; PERF-1, PERF-3, PERF-4, PERF-5, PERF-8, PERF-9.
- [X] T633 [P] [US2] Play-Tester (Medium), after T629. A player session per direction on the dev APK, on the emulator (adb screenshots only, no host input injection). It reports clarity, feedback, readability and feel, labelled as inference, to `reviews/playtest-f007-m2.md` for the owner. **Resources**: unity, emulator. **Covers**: FR-038; constitution IX.
- [X] T634 [P] [US2] UI/UX Reviewer, World Designer and Game Designer/Product Owner (read-only, separate sessions; Medium), after T629.
  - **UI/UX**: the per-direction interaction check (select the front, back and edge machine in the dense state, open the card, no covered cue or frame; UX-7), the 640×360 reduced check (FR-011a), indicator salience against machinery (FR-029), the card framing at 200 % text, and the named F006 suites green under each profile (UX-8).
  - **World Designer**: the WB v0.3 conformance and trace test (SC-007).
  - **Game Designer/Product Owner**: checks the prototypes against US2 scenarios 1–5, FR-001 (parity test evidence), FR-020 and FR-021, and the measurability of the M2 success-criteria results (constitution IX).

  Output: `reviews/uiux-f007-m2.md`, `reviews/world-conformance-f007-m2.md` and `reviews/po-f007-m2.md`. **Resources**: unity, emulator. **Covers**: FR-025, FR-026, FR-029, FR-036; SC-007; UX-7, UX-8.
- [ ] T641 *Parent* Fallback, run only if F006 T546 is not on `main` when T630 starts. An independent session reproduces the F006 readability baseline (blind naming plus the owner's timed trial on F006 captures from T603) with the same tools, in `reviews/trials-f007/f006-baseline.md`. **Covers**: SC-008, SC-009; PO-3.

## Phase 5: M3 — Owner chooses the direction (US3, P1)

**Goal**: a recorded owner decision based on real evidence. "Revise" is a real option.

**Independent test**: `reviews/direction-decision.md` exists, names the chosen direction (or "revise"), the conditions, the geometry and the machine-area factor, links the evidence, and predates every M5 Issue.

- [X] T644 *Owner* Hands-on play (O-1), after T629. The owner plays each direction on the Pixel through a profiler-free dev APK with the look switch. The parent prepares the APK and holds `unity,emulator`. Impressions go to `reviews/owner-checkpoints.md`. **Covers**: FR-016a; OD7-13.
- [X] T652 [US2] Test/QA developer with Gameplay/Presentation developer (Software Architect and Test/QA lenses; Medium), after T634, before T635. Parent addition 2026-12-09 (found by the T634 Product Owner and UI/UX reviews; owner decision 2026-12-09 "Yes, add T652"; same "fix first" rule as T650 and T651): the M2 evidence for the direction decision has two test gaps and a stale release check. (1) FR-001 parity has no C leg: `LookParityRig` and `LookProfileDeterminismParityTests` cover only F006, `PrototypeAId` and `PrototypeBId`. Add `PrototypeCId` (mesh world) so the determinism and parity assertions also run for C. (2) The UX-8 named suites (`CardCameraTests`, `TextScaleLayoutTests`, `RunHudLayoutTests`, `F006/LayoutIndependenceTests`, `F006/ReducedMotionWorldTests`, `RunKeyboardFocusTests`) can run only at F006, because a profile reaches the game only through `DevLookProfileSource` and the `F007LookProfiles` holder scene, and a plain editor run falls back to F006 silently. Add a test-only look-source fixture in a test assembly (not shipped; the T629 capture driver's `CaptureLookSource` is the pattern) and a supported way to run those suites under F007-A, F007-B and F007-C (for example a profile parameter on `scripts/test-unity.ps1`, or profile-parameterised fixtures). A run fails loudly when the requested profile is not the active one; it never falls back to F006. Run each suite under all four profiles and record counts and results in `specs/007-stylized-industrial-visual-reboot/reviews/ux8-per-profile-f007-m2.md`. Failures under A, B or C are recorded there as findings for T635, not fixed here: no product code changes to make them pass. (3) Run `scripts/check-release-build.ps1` on the result and record its output in the same record: the dev look switch and the test fixture stay out of the release build. **Tests**: the C parity leg; a fixture self-test that fails when the requested profile is not active. **Resources**: unity, emulator. **Covers**: FR-001, FR-020, FR-021, UX-8.
- [X] T635 [US3] Art Director (recommendation; High) with the parent (assembly), after T630, T631, T632, T633, T634 and T644. Write `specs/007-stylized-industrial-visual-reboot/reviews/direction-brief.md` per `contracts/evidence-and-decision.md`:
  - context and constraints;
  - the options A, B, C and "revise", each with strengths and weaknesses, rubric and trial results, measured and estimated performance and memory, production effort, maintainability, and fit for free building, conveyors and regions;
  - a recommendation, with labelled assumptions and risks;
  - the implied Art Bible v2 and WB changes;
  - the proposed production geometry and machine-area factor (≥ 1.5);
  - the smallest set of owner questions.

  **Resources**: none. **Covers**: FR-014, FR-015, FR-016, FR-022; US3 scenarios 1–3.
- [X] T636 *Owner* Decision (OD7-12), after T635. The parent records the owner's words verbatim in `reviews/direction-decision.md` (data-model DirectionDecisionRecord), and ingests it into the wiki. **Covers**: FR-016; SC-013.
- [ ] T637 *Parent* After T636:
  - the cleanup plan for rejected looks (assets, profiles, the dev scene, the second URP asset if C is rejected, per-profile tests, and the test-player build inputs, followed by a release check; ARCH-12);
  - regenerate `tasks.md` for M4–M6 within T645–T699;
  - `$speckit-analyze`, the ledger refresh and `$speckit-maqa-sync`.

  **Covers**: FR-003, FR-004; R01.
- [ ] T640 *Parent* Conditional, only if T636 is "revise". Write a revised brief with scope and budget agreed with the owner, then re-run the affected T616–T635 steps as new task ids, and record the loop in the decision file. **Covers**: US3 scenario 2; PO-7.

## Phase 6: M4–M6 placeholder (US4–US8)

The tasks for these stories are generated by T637 after the M3 decision. The plan fixes these anchors in advance:

- Art Bible `F007-AB v2.0` (R22), with a migration table and owner sign-off before any production;
- budget set v2 with the PERF-5 contents, approved by the owner;
- pipeline v2 freeze and its reproducibility tolerance;
- the production camera policy (R15);
- families replaced one at a time, live on merge (FR-035a), each with a before/after sheet, suites, journey and budget check;
- the M5 family merges wait for F006 T549's verdict on `main` (FR-002);
- M6 reruns the capture matrix, the trials, the rubric and the performance runs on release builds, and the owner gives a verdict per surface and class, with 640×360 binding (SC-001, SC-002, SC-011, SC-014).

## Batch closeout (every batch, parent)

After each batch's merges, the parent runs:

1. `scripts/maqa-sync-task-checkboxes.ps1 -TasksFile specs/007-stylized-industrial-visual-reboot/tasks.md`;
2. `$speckit-wiki-ingest specs/007-stylized-industrial-visual-reboot`;
3. `$speckit-learn-review`;
4. `$speckit-wiki-lint`;
5. `scripts/check-after-implement-hooks.ps1 -FeatureDir specs/007-stylized-industrial-visual-reboot`;
6. `scripts/maqa-stale-worktrees.ps1`.

These steps cover FR-039.

Then the parent hands off to a fresh session per AGENTS.md.

---

## Dependencies and execution order

### Gates (strict)

- T600 → every Issue.
- T602 and T638 → all code and test tasks.
- T605 → T607, T608 and the briefs (T616, T620, T624).
- T607, T616, T620 and T624 → T639 (checkpoint 1) → first machines (T617, T621).
- T609 → T610, T611, T612, T615 and T625.
- T613 → all asset tasks.
- T617 and T621 → T647 (first-machine showcase) → T642 (checkpoint 2) → T618 and T622.
- T625 → T643 (C1 gate) → T626 → T627 → T628.
- T619, T623 and T628 (or T643 recording "C stopped") → T629 → T630, T631, T632, T633, T634 and T644 → T635 → T636 → T637 (or T640).
- T628 → T650 → T651 → the C captures of T629 (parent additions 2026-12-03 and 2026-12-08).
- T634 → T652 → T635 (parent addition 2026-12-09).
- T546 of F006 on `main`, or T641 → T630.
- WB v0.3 approval (T607) and rubric approval (T608) → T631.

### Proposed batches

| Batch | Tasks | Resources |
|---|---|---|
| B0 | T600, T601, T602, T638 | unity, emulator; no contention |
| B1 (M1) | T603, T604, then T605 and T606 | unity, emulator, gpu in turn |
| B2 (foundations) | T607, T608 (docs, parallel); T609 → T610, T611, T612, T615; T613; T614 | unity serial; gpu for T613 and T614 |
| B3 (briefs) | T616, T620, T624 → T639 | none or gpu |
| B4 (first machines and spike) | T617, T621, T625 → T647 → T642, T643 | gpu and unity in turn |
| B5 (full prototypes) | T618, T619, T622, T623, T626, T627, T628 | gpu-bound, serialized per lease; disjoint paths per direction |
| B6 (comparison) | T629 → T630, T631, T632, T633, T634, T644 → T635 → T636 → T637 | emulator and gpu in turn |

### Parallel examples

Work-unit ordering in the ledger controls orchestration. `[P]` markers are local hints only. Parallel candidates are named in the ledger's Prerequisites column, and the parent verifies each one before any dependent unit starts.


- **B2**: T611 and T612 run in parallel after T609 (different files; one `unity` lease at a time for test runs). T607 and T608 are docs-only and run in parallel with any code task.
- **B3**: the three briefs T616, T620 and T624 run in parallel (different files).
- **B5**: A, B and C art run in parallel on disjoint paths (`Prototype/A`, `B`, `C`). Renders serialize on `gpu`, and Unity imports serialize on `unity`.
- **B6**: trials (T630), rubric (T631) and the UX/World review (T634) are read-only and run in parallel. T632 and T633 need the emulator lease in turn.

## Subagent Handoff Examples

**Test-oriented unit: WU11/T609 (look-profile seam)**

- **Assignment**: a Gameplay Developer with the Software Architect (High review) and Test/QA lenses, Medium tier at `high` reasoning. Start after WU03 and WU04 are accepted. The parent holds `unity`.
- **Context to give**:
  - the T609 text;
  - `contracts/look-profile.md` rules 1–5 and its test list;
  - `data-model.md` LookProfile and its ownership rows;
  - research R07 and R19 with their amendments;
  - findings ARCH-1, ARCH-5, ARCH-6, ARCH-7, ARCH-11 and QA-1 to QA-4;
  - spec FR-001, FR-009 and FR-035a;
  - `wiki/pages/f007-plan-overview.md` and `wiki/pages/f006-world-presentation-design.md`.
- **Test-first**: it writes `LookProfileResolutionTests` and `LookProfileDeterminismParityTests` first, including the planted mutating-profile negative control. They must fail before the resolver exists.
- **Allowed changes**: only the paths in the WU11 row. No Core, content, save or shipped URP asset changes. Scenes change only through Unity tooling.
- **Report**: test counts (Edit Mode, Play Mode, DevTools runner above 0), the parity hashes, the F006 baseline-matrix result, and the settings-noise check.

**Implementation unit: WU25/T621 (first machine, direction B)**

- **Assignment**: a 3D and Render Artist with the Art Director, Technical Artist and Test/QA lenses, Medium tier. The parent holds `gpu` and `unity` in turn.
- **Context to give**:
  - the T621 text;
  - `reviews/directions/B.md`;
  - `docs/world/world-bible-v0.3.md`;
  - `contracts/art-pipeline-v2.md`;
  - research R05 and R14 with their amendments;
  - spec FR-020 and FR-021;
  - `wiki/pages/f007-directions-and-measurement-plan.md` and `wiki/pages/art-production-pipeline.md`.
- **Rules**: verify a real Blender MCP call before using it. Final pixels come only from the headless `render-hd` batch. No reference screenshots go into img2img.
- **Allowed changes**: only `art-source/f007/prototype/B/`, `Assets/IdleFactory/Art/F007/Prototype/B/` and the `F007-B` profile asset.
- **Report**: check results, the reproducibility diff, the provenance path, the memory estimate, and captures for checkpoint 2.

## Implementation strategy

- **MVP of this phase**: US1 (M1 audit). It is useful on its own, because it fixes the baseline and closes F006 PERF-9.
- **Next**: the M2 foundations, which keep the F006 look unchanged and are verifiable by parity and release checks. Then the directions in checkpointed increments, each stopping at an owner checkpoint.
- **Then**: M3 ends this task set. Production (US4–US8) starts only after T637 regenerates the tasks.

### Context-orchestrated subagent strategy

- The parent sends a compact packet per Issue: the unit row, the task text, contract sections, R-ids with amendments, finding IDs, wiki pages, paths, commands, leases and risks.
- Medium tier by default. T609 and T625 run at `high` reasoning, with a High-tier architect review. The Art Director's rubric and recommendation work runs at High. T602 runs at Low.
- Reviews, trials and rubric scoring run in fresh sessions. QA fixes go back to the same worker.
- Owner checkpoints (WU23, WU27, WU30, WU45, WU47) are hard stops. The parent prepares evidence and records the owner's words; it never decides in the owner's place.
