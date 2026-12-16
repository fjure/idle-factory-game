# F007 rubric result for R1 (T662, anchors 2.0.0)

Scope: `reviews/rubric-anchors.md` version 2.0.0 (owner-approved 2026-12-08), scoring procedure section 6. R1 is the shipped look C (profile `F007-C`) after #903 (PR #911). It is recorded in the score files under the schema look id `F007-C`. F006 is re-scored on the same capture set.

- Evidence: `reviews/comparison-r1/`, capture commit 1dd9b809.
- Reviewers: Art Director (`t662-ad-fresh-01`) and UI/UX Reviewer (`t662-uiux-sonnet-fresh-01`), both dated 2026-12-16 and independent of the R1 producers. The disagreement round is recorded in `disagreements.md`.
- Score files: `art-director-{R1,F006}.json` and `ui-ux-{R1,F006}.json`. Both reviewers validated them against the section 7 schema extracted from the anchors file (jsonschema 4.26, Draft 2020-12, format checker): 0 errors.
- FR-029 salience review: `art-director-salience-fr029.md`.

## Result table (final scores, AD / UX / mean)

| Dim | Dimension | F006 | R1 (F007-C) | T631 C (for reference) |
|---|---|---|---|---|
| D1 | `silhouettes` | 2 / 2 / 2 | 5 / 4 / **4.5** | 5 |
| D2 | `materials` | 2 / 2 / 2 | 2 / 2 / **2** | 2.5 |
| D3 | `environmentCoherence` | 1 / 1 / 1 | 4 / 4 / **4** | 4 |
| D4 | `composition` | 1 / 1 / 1 | 2 / 2 / **2** | 1 |
| D5 | `densityAndClutter` | 2 / 2 / 2 | 2 / 2 / **2** | 2 |
| D6 | `stateReadability` | 2 / 2 / 2 | 2 / 2 / **2** | 2 |
| D7 | `animation` | 3 / 3 / 3 | 3 / 3 / **3** | 3.5 |
| D8 | `consistencyAcrossClasses` | 2 / 2 / 2 | 2 / 2 / **2** | 1 |

The T631 column comes from different reviewers and captures, so it is a trend only. It is not averaged with these scores.

## SC-002 check

| Look | Means below 4 | Means below 3 | SC-002 |
|---|---|---|---|
| F006 | all eight | D1–D6, D8 | FAIL |
| R1 | D2, D4, D5, D6, D7, D8 | D2, D4, D5, D6, D8 | **FAIL** |

R1 fails SC-002. Under section 6 step 4 a failure blocks unless the owner records an exception. T665 is where the owner can confirm with an exception, adjust or reject. This file makes no direction choice.

## What decides the failing dimensions (both reviewers agree)

- **D2 materials, 3(c):** the trunk orange (S 0.78–0.79) is more saturated than the red cue plate (S 0.75) and the amber plate (S 0.785). The faces are also flat, with no surface response (5(d)).
- **D4 composition, 3(b):** on phoneP-card with the card open, the machine group leaves 218 px above it and about 60 px below. The difference is more than one cell, and the top holds only sky and wall.
- **D5 density, 3(c):** the plain ground band in the lower third of emuP, and the identical floor panel rows on tabL, form uniform areas over four cells.
- **D6 state readability, 3(b) and 3(c):**
  - The upgrade chevron plate is about 18.6 pt and the red and amber plates about 23.9 pt, all below the 24 pt floor.
  - The grey upgrade plate reaches only 1.6–1.8:1 against the dark pad.
  - The red plate reaches 1.8–2.8:1 against press steel.
- **D7 animation, 5(h):** machines of the same type move in lockstep (correlation 0.997). 5(f), 5(g) and 5(i) are not shown in the evidence; the clips are 216 × 480.
- **D8 consistency, 3(a):** the D6 cue failures repeat on every class without a named deviation.

## Findings for T665 and the next art pass

1. **Cue sizes (engine-verified, `../performance-r1/cue-size-engine.md`).** The five state plates measure exactly 24.0 pt including the outline (22.2 pt fill) on emuP and phoneP-card at 100 % and 200 % text. The reviewers' 23.9 pt is the same value within measurement. The upgrade chevron measures 18.7 pt (17.3 pt fill) by design: `UpgradeSizeRatio` is 0.78 of `indicatorScreenPoints` = 24. This is not a #903 defect. Whether the 24 pt floor of D6 3(b) should cover the upgrade cue is a design question for R1.1. The reviewers' D6 3(b) citation applies to the chevron only.
2. Trunk colour: use a darker, duller copper with saturation below the cue colours.
3. Upgrade cue: needs a lighter rim, 3:1 or more against both the pads and the steel.
4. Phone portrait: the empty lower third (emuP), and the top margin with the card open (phoneP-card).
5. A 1 px key-green seam between ground tiles on emuP, emuL and phoneL640 t200. It is a capture artefact; on a device the clear colour shows instead. Check the tile joins.
6. The phoneP-card captures show "Smelter - level 54" in the card while the selection frame (`cardSlot=6`) is an assembler. This is probably a fixture or harness artefact; check the capture driver.

## Deviations

- The schema pattern `^reviews/comparison/.+\.png$` cannot name `comparison-r1`. Both reviewers wrote the capture paths as `reviews/comparison/../comparison-r1/<cell>.png`; every path resolves. Widening the pattern is a MINOR anchors change and is left to the anchors owner.
- No parent presentation seed was given; both reviewers recorded seed 662 and their actual viewing order.
- The pre-scoring calibration (section 6 step 1) was not re-run separately. Both reviewers cited the CAL readings where relevant (UX: CAL-1 for F006 D6).

## phoneL640 (reported, not scored)

Both reviewers report the same figures:

- hit height 49.5 pt at 100 % text and 39.3 pt at 200 % (below 44 pt, an open owner item);
- median body 1572 px and 977 px;
- cue plates below 24 pt;
- no HUD over machines or cues;
- the four machine types are still nameable at 100 %, and materials are lost.
