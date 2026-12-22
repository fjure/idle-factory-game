---
title: F007 batch 10 M3 direction brief and owner decision (T635, T636)
type: decision
sources: [S074]
updated: 2026-12-11
---

# F007 batch 10: M3 direction brief (T635) and owner decision (T636)

Follows [batch 9 evidence](./f007-batch-9-m2-evidence.md) and [batch 9 reviews and owner hands-on](./f007-batch-9-m2-reviews-and-owner.md). Batch 10 merged T635 #831 (PR #898, ac8370ed, commit 03b180a4); T636 is the owner decision recorded by the parent (3ed4bd7e). (S074)

## Brief (T635, Art Director, `reviews/direction-brief.md`)
- **Recommendation:** revise R1, "C shapes and light, A colours". C's lit meshes, silhouettes, animation, renderer and 2D ASTC environment stay; the C ramp rows are rebuilt from A's per-material palette (at most 96 colours), the key light is warmed towards the A dusk with running lamps on, the deck field gets more value separation, and iron gets its own ramp. (S074)
- **Why C as base:** colour in C lives in one ramp texture and a light, so it is cheap to change; shape, 3D light and smooth motion cannot be added to pixel art without redrawing every frame. C keeps its measured advantages (D1 5, lowest memory and SetPass, 60 Hz on the Pixel). (S074)
- **Rejected:** B (owner: too hyper-realistic); A not as is (world art 15.1 MB against the 8 MB budget, integer-scale camera with no clean fit at 640x360, fails SC-002); R2 a new concept round (not needed). R1 is unbuilt and unmeasured, so its quality is a forecast; SC-002, SC-005 and SC-008 must be re-scored on it. (S074)
- **Binding conditions for any direction (T644 cross-look problems):** smaller calmer indicators (FR-029), a machine card that does not jump when "storage is full" toggles, a storage-full glyph distinct from the upgrade chevron, trunks per World Bible v0.3 s1 (W-01), an empty-location "build here" mark, the whole loop in view at default framing. (S074)
- **Geometry (FR-005):** pitch 70x54 art px (the F006 lattice), 3 columns portrait, 4 landscape, machine-area factor 2.0 against SC-004's 1.5 floor; continuous zoom is allowed for a mesh look and is the route to fit the loop at 640x360 with 44 pt hit areas (assumption A3). (S074)
- **Implied work:** Art Bible v2 (major version) and a World Bible v0.4 clarification; budget set v2 after a 10-minute Pixel soak, a release-build check and an allocation attribution run; the effort of about 4 to 6 tasks is labelled an assumption. Agent-decided defaults are in brief section 6.2. (S074)
- **QA nits (PASS, non-blocking):** FR-022 is read through SC-004 scope; playtest D2 applies to both A and C, not A only; the indicator-ratio lower bound 0.45 differs from the UI/UX review's about 0.5; the R1 effort is an assumption. (S074)

## Owner decision (T636, `reviews/direction-decision.md`, 2026-12-11)
- **Q1:** "Mix A+C (Recommended)", that is R1. Work starts with 2 to 3 recoloured stills for the owner to choose from, then one in-engine batch and a look on the phone before M4 production scales. (S074)
- **Q2:** the whole loop is always in view (vein, all 12 locations, depot; machines at least twice today's size). The owner also asked to orient the look and presentation more towards the game "Idle Obelisk Miner". The parent recorded this as a reference for qualities, not a template: F007 copies none of that game's art, characters, layout or branding, the parent asks in the R1 mockup round which qualities are meant, and the Art Director turns them into generic Art Bible v2 rules. (S074)
- **Q3:** item icons and cosy details move to the next feature after F007; the cross-look conditions still apply inside F007. (S074)
- **Brief section 6.2 agent defaults adopted as written;** the owner may still veto any of them. SC-013: the record is committed before any M5 Issue exists. (S074)
- **Next gates:** T637 (cleanup plan, tasks M4 to M6 regenerated with the R1 mockup round first, analyze, ledger, sync), the mockup round, Art Bible v2 and World Bible v0.4, budget set v2, re-scoring SC-002, SC-005 and SC-008 on R1. (S074)

What production shows since 2026-12-22: [F007 finale 3D look](./f007-finale-3d-look.md). See [directions and measurement plan](./f007-directions-and-measurement-plan.md), [batch 9 performance](./f007-batch-9-m2-performance.md).

## Owner clarification of the reference (2026-12-11)

The owner named the qualities meant by the reference, verbatim in `specs/007-stylized-industrial-visual-reboot/reviews/direction-decision.md`:
- strong, saturated colours with variety;
- simple, large UI with unobtrusive secondary elements such as badges;
- rewarding animation, possibly a little slower.
For the next feature, icons should replace text everywhere: the skill tree shows an icon plus the name, and a tap opens the description.
