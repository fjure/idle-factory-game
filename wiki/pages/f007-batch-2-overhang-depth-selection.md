---
title: F007 batch B2 overhang tap selection by depth
type: decision
sources: [S066]
updated: 2026-11-29
---

# F007 B2: overhang tap selection by depth (T645, #843, PR #844)

Merged at b7f7f037 (main c4d36abc) after remediation of review conditions. Resolves UX-4 as left open by [B1 look profile and layout](./f007-batch-1-look-profile-and-layout.md); plan context in [F007 plan overview](./f007-plan-overview.md). (S066)

## The rule (contract look-profile rule 7)
- Owner decision 2026-11-27, option (b) "depth decides". A tap inside the front-most machine's body envelope (`FactoryWorldLayout.MachineRectOf`, layout-owned, independent of the art) selects that machine. Where envelopes overlap, the highest `SortKeyOf` (front row) wins. (S066)
- Order in `WorldTapResolver`: visible attention-marker icon first, then depth selection on flagged layouts only, then the registered hit shape fallback (`TryHit`). Registered hit shapes stay disjoint and at least 44 pt (rule 6); only the selection inside an overlap differs from them. (S066)
- Per-profile flag `LayoutPitch.DepthSelectsOverlap` (`LayoutPitchSettings.depthSelectsOverlap`, default off). F006 stays bit-identical: its resolution path, identity and hash are unchanged, and `WorldTapPriorityTests` (7) and `LayoutIndependenceTests` (20) pass unchanged. (S066)
- `FactoryWorldLayout.TryHitByDepth` is a closed form over one column and at most 3 rows, with 0 allocations over 15000 resolves. (S066)

## Fail-closed preconditions
- For a flagged pitch only, `LayoutPitch.Problems` rejects a pitch width below the 70 px plate and a pitch height below `DepthMinPitchHeightPixels` (35 px, twice the envelope reach below the plate centre). Unflagged pitches are untouched. (S066)
- A pitch tighter than the 54 px envelope height MUST set the flag; this is documented but not yet enforced (D1). (S066)

## Envelope approximates the opaque pixel
Selection is by the layout-owned envelope, not the painted silhouette. The Architect flagged that the first rule wording over-claimed "opaque pixel"; it was reworded to envelope language and the approximation is recorded as a known limitation. No shipped look-profile asset sets the flag yet. (S066)

## Deferred carry-overs (tasks.md T645 block)
- D1 (T619): set the flag on the first dense `F007-A` pitch and add a Validate problem for a dense pitch without it, then update dense-pitch tests. (S066)
- D2 (T617): re-check that markers and touch circles of machines behind stay tappable under front envelopes at the dense pitch; the icon still wins. (S066)
- D3 (T634): record in the M2 UX check that "front wins" is decided by the envelope; check front, back and edge selection per direction. (S066)

## Process lessons
- The full PlayMode suite needs `-TimeoutSeconds` of at least 3000; a shorter run times out and the first QA run was stopped mid-run, leaving `.unity-test-runner.lock` that must be removed before the next run. (S066)
- Independent Architect and UI/UX conditions caught a contract wording that over-claimed; remediation went back to the same worker and QA ran on the remediated commit. Reviewer name belongs in the rebaseline-map row for a replaced test (the T610 plate-footprint test was replaced by the real rule-7 test). (S066)
- Tests at merge: OverhangTapTests 123, LayoutPitchTests 30, EditMode 3324, PlayMode 3700; test ids missing 1 (mapped), added 5; settings noise OK. (S066)
