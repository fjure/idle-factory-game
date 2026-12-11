---
title: F007 batch 9 M2 reviews, open items and owner hands-on (T633, T634, T644)
type: decision
sources: [S073, S074]
updated: 2026-12-11
---

# F007 batch 9: reviews, open items for T635 and owner hands-on

Companion to [batch 9 evidence](./f007-batch-9-m2-evidence.md). (S073)

## Reviews
- **Play-Tester (T633, emulator, dev APK):** all looks switchable with no error and no unlit C machine; B crops the factory at 1080x2400 and logs `presentation.scale.belowFloor`; A and C clip vein and store; C has the lowest machine-to-pad contrast; the switched-off cue is a small badge only (D3 defect). Shell defects shared by all looks (FULL badge does nothing on tap, unstable Market scroll) are outside F007. (S073)
- **UI/UX (T634):** tap selection holds in all looks (D3 envelope rule means a tap on painted overhang selects the layout-cell machine); 640x360 fails FR-011a for A, B and C; indicators too dominant (A, B fail, C marginal); the UX-8 suites could not run under a profile before T652. (S073)
- **PO (T634):** US2-1, silhouettes and FR-001 for F006, A, B met; C parity and release check were the gaps that T652 closed. (S073)

## Open for T635
- **ReducedMotionWorldTests (3 tests) fail under A and B only:** `FactoryDeckView` refuses a non-F006 lattice (`world.layout.pitch.f006only`, by design after F2) so the F006 deck has nothing to measure. T635 must decide whether an equivalent reduced-motion proof for the site environment and machines under the dense lattice is required. (S073)
- Phone gaps: 10-minute sustained repeat and release-config check for B ([performance page](./f007-batch-9-m2-performance.md)). (S073)

## Owner hands-on (T644, Pixel, 2026-12-11)
Owner leans to A (more colours); rejects B (assets too hyper-realistic); finds C almost better than A but lacking colour; suggests an A and C mix. Cross-look problems (not discriminators): badges far too large and obtrusive (FR-029), the machine card moves up and down while the "storage is full" line toggles (shared-shell layout shift), and missing item icons and cosy visual elements ("dry app"). T635 must carry these. (S073)
See [batch 9 performance](./f007-batch-9-m2-performance.md), [batch 9 evidence](./f007-batch-9-m2-evidence.md), [directions and measurement plan](./f007-directions-and-measurement-plan.md).

Outcome: T635 and T636 resolved the open items above; see [batch 10](./f007-batch-10-m3-direction-decision.md). (S074)
