---
title: F007 batch B3 four build-out looks
type: decision
sources: [S067]
updated: 2026-11-29
---

# F007 B3: four build-out looks at 10, 25 and 50 (T646, #847, PR #848)

Merged at 5b67f9cb (main 30724031). Extends the T612 stages described in [B1 indicators and build-out](./f007-batch-1-indicators-and-buildout.md); plan context in [F007 plan overview](./f007-plan-overview.md). Sources: plan.md OD7-16 and the T646 block of tasks.md, Issue #847, PR #848. (S067)

## Owner decision OD7-16 (2026-11-29)
- Four looks, stages 0-3, switch at the speed milestones 10, 25 and 50. The milestones compound x2, x4, x12 and x60, so 25 and 50 are both real power steps; this replaces the withdrawn proposal to move 25 to 50. (S067)
- Stage 3 is the fully built look. No look implies level 100 or "maxed". Stages drop back on prestige. `FacilityFinishTiers` is unchanged (prestige 1/3/6). (S067)
- **Standing rule (owner 2026-11-29):** a later feature that makes a further speed milestone reachable (for example level 100) adds the matching build-out stage for every machine type in that feature. Search key: further speed milestone, level 100, new build-out stage. (S067)

## Implementation
- `MachineBuildOutStages`: `ThresholdCount` 3, `StageCount` 4. `Validate` loops over strictly ascending values. `StageFor` is the sum of three `>=` comparisons: pure, total, allocation-free. (S067)
- The value set still stores three fixed fields, so a fourth threshold touches `ThresholdCount`, the fields, `StageFor`, constructors, the asset, defaults and tests. Reviewers suggest an `int[]` when a fifth stage is needed. (S067)
- The shipped asset was changed through a temporary `-executeMethod` batch editor script using `SerializedObject` (deleted afterwards), in line with the rule that assets change through Unity tooling. (S067)
- Pitfall: Unity runs generate an untracked `Assets/UI Toolkit/` folder and ProjectSettings iOS-icon noise; clean both before committing. (S067)
- Six test ids moved (renamed tests and TestCase level-50 cases), mapped in `reviews/rebaseline-map.md`. `FacilityFinishTierTests.StageAndTierComposeOrthogonally` needed level 50 to reach all 4x4 stage and tier combinations. (S067)

## Evidence
QA PASS: Edit Mode 3326/3326, Play Mode 3700/3700, test-id check and settings-noise check pass. Game Systems and Architect (Low tier) review: APPROVE_WITH_NOTES. (S067)

## Carry-overs for T617, T618 and M5
- Art provides stage-3 parts for every machine type; art lookups use `StageCount` (4), never a literal 3. (S067)
- Nothing derives "maxed" from level 100. Presentation consumes `StageFor` only, not the thresholds, at runtime. (S067)
- Art Director 2026-11-29: build stages as part layers on one animated base loop where M2 shows that is feasible. M2 still needs at least two stages of one machine type. (S067)

## Process notes
- Issue sync created only T646 (#847). The other 11 tasks without issues are Parent or Owner tasks, which by practice get no issue. (S067)
- The pixel gate stays closed (T601, T604 #801, T614 #810, T605 #802 chain) until the owner confirms the Pixel 11 Pro is connected. (S067)
