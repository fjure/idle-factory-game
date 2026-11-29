---
title: F007 batch B5 World Bible v0.3 dusk mood and rubric anchors
type: decision
sources: [S069]
updated: 2026-11-29
---

# F007 B5: World Bible v0.3 (T607) and rubric anchors (T608)

Both are docs-only and owner-approved on the batch branch. (S069)

## T607 World Bible v0.3 (#803, PR #856, 910ef589)
`docs/world/world-bible-v0.3.md`. Version bump is MINOR plus a clarification in section 7. Owner approval OD7-10 is recorded in section 15, 2026-11-29. (S069)
- **Dusk mood with measurable anchors** (WCAG relative luminance Y): ground band Y 0.045 to 0.115; void floor Y at least 0.028 for 99.5 % of pixels; lamp core at least 6:1 over the ground field, sampled outside the glow; sky never brighter than Y 0.30. (S069)
- **Hue rule.** Warm hue (key 42 deg, tolerance 12) comes only from lamps and emissive parts; ground, sky zenith and fill are cool steel blue (218 deg, tolerance 12, so 206 to 230). The sky horizon haze is the one muted warm-mauve exception. (S069)
- Three new mood swatches (`dusk_sky_0`, `dusk_sky_1`, `dusk_far_0`) sit outside the 48 palette ids. `floor_0` is retired as a field tone, `floor_2` becomes the field swatch, and `ui_bg` is no longer the camera clear (authored background art replaces it). (S069)
- **Art Director renderability note.** A, B and C are renderable with conditions: A keeps Global Light2D at 1.0 and an additive Light2D accent of at most 12, and needs the 2D-light strip relaxed; B uses emissive lamps without bloom and the Standard view transform; C keeps its darkest ramp step at Y 0.045 or more, at most 4 lamp point lights, and a neutral-or-cool key that must not warm the ground. (S069)
- Infrastructure rules separate functional trunks from cosmetic runs (no flow marks, mounted on walls and frames, nothing parallel to a trunk); stage legibility is stated per stage against the dusk bands. (S069)

## T608 rubric anchors (#804, PR #855, 286e1484)
`reviews/rubric-anchors.md`. Owner approval OD7-11. (S069)
- Eight dimensions (D1 silhouettes ... D8 consistencyAcrossClasses), each with anchors 1, 3 and 5 written from observable criteria; F006 is scored, not an anchor (avoids the circularity found in plan review PR-AD-4). (S069)
- Calibration readings CAL-1 and CAL-2 on two sample captures, a JSON score schema under `reviews/rubric/*.json`, and a disagreement rule. (S069)
- **Owner decisions.** Only fresh sessions score (no brief or asset authors). One anchor-1 property already gives a 1. Aliases are optional. D7 motion evidence is added to T629. `data-model.md` now says 8 dimensions. (S069)
- Blinding is limited: matched framing and shuffled order mitigate it. (S069)

See [directions and measurement plan](./f007-directions-and-measurement-plan.md) and [visual identity](./visual-identity-art-direction.md).
