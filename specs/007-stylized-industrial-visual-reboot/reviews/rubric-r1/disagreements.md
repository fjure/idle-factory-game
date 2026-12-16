# F007 R1 rubric disagreements (T662, anchors 2.0.0)

Procedure: `reviews/rubric-anchors.md` section 6 step 3. Reviewers: Art Director (AD, session `t662-ad-fresh-01`, Opus) and UI/UX Reviewer (UX, session `t662-uiux-sonnet-fresh-01`, Sonnet), both fresh sessions that did not produce or lens-review T653, T655, T656 or T658, both dated 2026-12-16. The parent relayed each side's justification verbatim; no score was changed before the relay.

Unlike T631, every value is in Git history: first-round files in commit 853fd991, the AD revision in 94d55256, the UX revision in 077ccff7.

## Spreads above 1 after the first round

| Look | Dim | AD first | UX first | Outcome |
|---|---|---|---|---|
| R1 (F007-C) | D2 `materials` | 2 | 4 | UX **revised** 4 to 2; AD kept 2 |
| R1 (F007-C) | D4 `composition` | 2 | 4 | UX **revised** 4 to 2; AD kept 2 |
| F006 | D6 `stateReadability` | 4 | 2 | AD **revised** 4 to 2; UX kept 2 |

### R1 D2 materials

- AD 2: 3(c) fails; the trunk dominant colour (239,166,52) has HSV S 0.78, above the red cue plate (232,87,58) at S 0.75 (C-proposed-emuP-t100-dense, tabL dense).
- UX 4: anchor 3 held by eye, "3(c) narrow".
- Discussion: UX sampled the pixels (trunk (228,155,47) S 0.79, red plate S 0.75, amber plate S 0.785) and agreed that the measurement overturns the by-eye call. AD noted the trunks are utilities in the 3(c) wording, so the property fails as written.
- Outcome: UX revised to 2 (measurement). AD kept 2.

### R1 D4 composition

- AD 2: 3(b) fails on C-proposed-phoneP-card-t100-dense; the machine group leaves 218 px above and 59 px below inside the framing rectangle (y 98 to 843), a difference above one location cell (108 px). The extra space at the top holds only sky, wall and the water tower.
- UX 4: dead area 0.0 and SC-004 met; checked on emuP only.
- Discussion: UX re-measured phoneP-card (218 px against 64 px to the cell edge; AD measured to the body edge) and agreed that 3(b) applies to the card-open default framing (section 2).
- Outcome: UX revised to 2. AD kept 2.

### F006 D6 stateReadability

- AD 4: anchor 3 held; badges about 24 to 25 pt, plate or outline at least 3:1.
- UX 2: 3(b) and 3(c) fail on the unplated upgrade chevron (glyph about 19 pt, outline 1.35:1 against the floor); the same capture class as CAL-1, which the anchors score 2.
- Discussion: AD re-checked every pixel at the chevron boundary and found edges against the orange trunk dash at 2.58:1.
- Outcome: AD revised to 2 (3(c)). UX kept 2.

## Other changes in the round

- UX revised F006 D7 from 1 to 3. The first-round 1(c) call counted the state badge region as body motion. The stopped bodies are static, matching the AD's reading. The spread was 2 before the round and was not one of the relayed items. It is recorded here because the round changed it.
- Both reviewers independently measured the R1 cue plates on emuP t100 dense (2.63 px/pt):
  - the upgrade chevron is about 18.6 pt with outline (17.1 pt fill), and its glyph is about 14 × 11 pt;
  - the red and amber plates are about 23.9 pt.

  This contradicts the "24 pt plated indicators" in #903 (T656 and the T659 hit heights). Both reviewers now cite 3(b) in R1 D6 and D8. Scores are unchanged (still 2). This is a finding for T665 and the next art pass, not a rubric disagreement.

## Remaining spreads

None above 1. One spread of exactly 1 needs no discussion: R1 D1 (AD 5, UX 4).

## Engine check of the cue sizes (2026-12-16)

The T664 measurement in engine (`../performance-r1/cue-size-engine.md`, measured, editor) confirms both reviewers' screen readings:

- The five state plates are 24.0 pt with the outline. The reviewers measured 23.9 pt, which is the same value within measurement, so the state plates meet the 24 pt floor.
- The upgrade chevron is 18.7 pt by design (`UpgradeSizeRatio` 0.78).

The "below the #903 claim" note in the section above therefore applies only to the upgrade cue, and it is a design choice, not a defect. No score changes. The D6 and D8 3(b) citations stand for the upgrade cue under the anchor wording.
