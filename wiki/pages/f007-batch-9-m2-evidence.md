---
title: F007 batch 9 M2 evidence (captures, trials, rubric, reviews, owner hands-on)
type: decision
sources: [S073]
updated: 2026-12-11
---

# F007 batch 9: the three directions in the real game (M2 evidence)

Batch 9 merged T650 #885 (PR #886, 98ddea65), T651 #887 (PR #888, d63369fd), T629 #825 (PR #884, dda0ad8b), T633 #829 (PR #889, 7d55b639), T630 #826 (PR #890, b2a593b3), T631 #827 (PR #891, b14921ec), T634 #830 (PR #892, 93d4d2c7), T652 #893 (PR #894, 5ba37ae0), T632 #828 (PR #895, 1a3cdd51; see [performance page](./f007-batch-9-m2-performance.md)) and the docs PR #896 (3fec2ab8). None of these records chooses a direction; T635 assembles the recommendation and T636 records the owner decision. (S073)

## Parent additions before the captures
- **T650:** look C draws lit meshes, but the real scene had no key light or ambient, so C machines rendered black outside the dev rigs. A mesh profile now owns the dusk key light and flat ambient from one definition, and switching away restores the previous lighting without leaking lights. (S073)
- **T651:** the T609 N2 content-key check judged C by sprite keys, so the dev switch to C was refused (`presentation.key.unresolved`) and fell back to F006. The check now judges what the profile renders (the mesh catalog for a mesh world). Owner rule since 2026-12-03: fix first, then re-capture C. (S073)
- **T652:** FR-001 parity now has a C leg (hashes, taps and save bytes equal F006; only the 96 PPU camera differs). `scripts/test-unity.ps1 -LookProfile F006|F007-A|F007-B|F007-C` applies a profile to the whole test assembly and fails if the log lacks `LOOK_PROFILE_UNDER_TEST active=<id>`; an assembly-level `ITestAction` did not run in this runner, a `[SetUpFixture]` did. Release check PASS on the C-containing commit (658 variants over 79 shaders on the Windows player, budget 490 applies per API). (S073)

## Captures and trials
- **T629:** 70-cell matrix (5 class variants x 2 states x 7 columns) at one commit (`e0c7b023`), real run camera, `editor-playmode` build kind; the F006 re-capture is byte-identical to the frozen baseline (30/30 files). Equal framing means the same run camera, so per-look scale differs. Caveat: not player builds. (S073)
- **T630 (SC-003, SC-005, SC-008):** fresh-agent namers, keys outside the repository until scoring. SC-003: A meets, B meets after a supplement, C fails (press and assembler swapped), F006 control fails. SC-005: A 5/8 and B 6/9 fail; C 4/5 on only five valid prompts; iron is never recognised. SC-008: F006 and B hold the baseline; A and C fail the storage-full state (0/16 and 4/16). **SC-009 was skipped by the owner on 2026-12-08, so T635 must cite no SC-009 result.** (S073)
- **T631 rubric (anchors 2.0.0, owner-approved):** no look passes SC-002. Means: A strong on D1 4, D3 4, D4 4, D7 3.5 and weak on D2, D5, D6, D8 (2); B best on D6 (4) but D4 and D8 at 1; C best on D1 (5) but D4, D6, D8 low; F006 fails all eight. Per procedure a failure blocks unless the owner records an exception. Lesson: revised scores were not committed per round, so earlier values survive only in `rubric/disagreements.md`. (S073)

Reviews (Play-Tester, UI/UX, PO), open items for T635 and the owner's hands-on impressions are on [batch 9 reviews and owner hands-on](./f007-batch-9-m2-reviews-and-owner.md); performance is on [batch 9 performance](./f007-batch-9-m2-performance.md).

See [batch 8](./f007-batch-8-environments-and-world-integration.md), [directions and measurement plan](./f007-directions-and-measurement-plan.md).
