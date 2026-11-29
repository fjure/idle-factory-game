---
title: F007 batch B1 look-profile seam and layout pitch
type: decision
sources: [S065, S066]
updated: 2026-11-29
---

# F007 B1: look-profile seam (T609) and pitch as instance data (T610)

Part of F007 batch B1 (main 16a49455). Plan context: [F007 plan overview](./f007-plan-overview.md). Sibling pages: [indicators and build-out](./f007-batch-1-indicators-and-buildout.md), [art pipeline v2 and release check](./f007-batch-1-art-pipeline-v2-and-release-check.md), [gates and owner decisions](./f007-batch-1-gates-and-owner-decisions.md). (S065)

## T609 look-profile seam (#805, PR #836)
- Merged at 63bc6dc4 after a Software Architect High review (APPROVE_WITH_CONDITIONS on d249a531, then APPROVE). B1/B2 were fixed, N2, N3/N4 and N6 resolved, N5 recorded in the contract. N1 (the shipped default must be named in presentation settings, not `LookProfile.CreateF006()`) was deferred to T615 #811. (S065)
- Owner decision 2026-11-27: `JsonContentAuthorityTests` exempts `LookProfile` as a PresentationTuningAssets type, protected by a reflective guard that the type references no simulation type. (S065)
- Tests at merge: EditMode 3218, PlayMode 3535, DevTools 78, test-id check missing 0. (S065)

## T610 pitch as instance data (#806, PR #838)
- Pitch is wired through `LatticeLayoutBuilder.UsePitch` and the bootstrap; the profile pitch overrides the composition asset's `layoutPitch` (to be documented). Switching profile rebuilds the layout and refits the camera, which keeps a single writer. (S065)
- Architect findings F1-F4 were met: an honest plate-footprint test, a fail-closed guard for the F006-lattice deck and links, logged marker extents, and a hit-width check with a readable floor. (S065)
- T609 N3 carry-over: determinism parity now uses a profile that differs in pixels per unit and pitch, through a real-bootstrap switch test; the T609 rig drove `RunSession.Advance` directly with equal 24 PPU, so its tap parity was near-tautological. (S065)
- Fail-closed by design: a dense pitch draws no deck or links until T619, and a dev build logs two guard errors on switching to a dense profile. `TheBootstrapSwitchNeedsTheEditorSceneLoader` is an ignored placeholder; the first `Resolve()` uses the default readable floor 24 because the floor is known only after `ZoomFor`. (S065)
- Tests at merge: EditMode 3256, PlayMode 3620, DevTools 79, missing ids 0. (S065)

## Overhang tap selection (UX-4) moves to T645
Owner decision 2026-11-27, option (b) "depth decides": registered hit shapes stay disjoint and at least 44 pt, and a tap on overlapping layout-owned body envelopes selects the front row, gated per profile so F006 stays bit-identical. T610 merged without claiming rule 7 / UX-4. T645 (#843) was later implemented in batch B2: see [F007 B2 overhang depth selection](./f007-batch-2-overhang-depth-selection.md). (S066)
