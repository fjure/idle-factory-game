# F007 rubric result (T631, anchors 2.0.0)

Scope: `reviews/rubric-anchors.md` version 2.0.0 (owner-approved 2026-12-08), scoring procedure section 6. Reviewers: Art Director (session `t631-ad-fresh-01`) and UI/UX Reviewer (session `t631-uiux-sonnet-fresh-01`), both dated 2026-12-08. Score files: `art-director-<look>.json` and `ui-ux-<look>.json` in this folder, all eight validated against the section 7 schema.

The result per look and dimension is the mean of the two final scores (section 6 step 4). SC-002 requires every dimension mean to be at least 4 and none below 3. This file records the check per look. It makes no direction choice. Scores taken under 1.0.0 are not averaged with these (section 6 step 5); see `disagreements.md` for the history.

## Result table (final scores, AD / UI/UX / mean)

| Dim | Dimension | F006 | F007-A | F007-B | F007-C |
|---|---|---|---|---|---|
| D1 | `silhouettes` | 2 / 2 / 2 | 4 / 4 / 4 | 4 / 5 / 4.5 | 5 / 5 / 5 |
| D2 | `materials` | 2 / 2 / 2 | 2 / 2 / 2 | 2 / 2 / 2 | 2 / 3 / 2.5 |
| D3 | `environmentCoherence` | 1 / 1 / 1 | 4 / 4 / 4 | 4 / 4 / 4 | 4 / 4 / 4 |
| D4 | `composition` | 1 / 1 / 1 | 4 / 4 / 4 | 1 / 1 / 1 | 1 / 1 / 1 |
| D5 | `densityAndClutter` | 1 / 2 / 1.5 | 2 / 2 / 2 | 2 / 2 / 2 | 2 / 2 / 2 |
| D6 | `stateReadability` | 2 / 3 / 2.5 | 2 / 2 / 2 | 4 / 4 / 4 | 2 / 2 / 2 |
| D7 | `animation` | 1 / 1 / 1 | 4 / 3 / 3.5 | 4 / 3 / 3.5 | 4 / 3 / 3.5 |
| D8 | `consistencyAcrossClasses` | 2 / 2 / 2 | 2 / 2 / 2 | 1 / 1 / 1 | 1 / 1 / 1 |

Remaining spreads of exactly 1 (no discussion needed, section 6 step 3): F006 D5 and D6, B D1, C D2, and D7 on A, B and C.

## SC-002 check per look

| Look | Means below 4 | Means below 3 | SC-002 |
|---|---|---|---|
| F006 | all eight (D1 to D8) | all eight | FAIL |
| F007-A | D2, D5, D6, D7, D8 | D2, D5, D6, D8 | FAIL |
| F007-B | D2, D4, D5, D7, D8 | D2, D4, D5, D8 | FAIL |
| F007-C | D2, D4, D5, D6, D7, D8 | D2, D4, D5, D6, D8 | FAIL |

No look passes SC-002 under anchors 2.0.0. Per section 6 step 4, a failure blocks unless the owner records an exception. This file chooses no direction.

## phoneL640 reports (reported, not scored)

Section 2 treats phoneL640 as the FR-011a reduced check, binding at M6. Each reviewer's figures are reported here as given.

### Art Director

- F006: cue about 22.95 to 23.9 pt (below 24); body about 510 px; types hard to tell apart in grayscale; key-colour bands; 0 px of UI over bodies.
- A: the left HUD covers 13.5k / 21.2k body px (100 % / 200 %); the Mine panel covers 420 / 4,608 px; the paused cue is cut by the right HUD at 200 %.
- B: the camera zoom shows only 2 to 3 machines; the action bar covers 14.2k / 23.5k px and the top strip 8.7k / 15.9k px; cues are cut by the viewport edge; no red cue is visible.
- C: about 2 machines visible; the ore-vein panel covers 5.2k / 3.5k px, the action bar 2.0k / 9.6k px; the amber cue is cut.

### UI/UX Reviewer

- F006: body about 510 px; cue about 22.95 pt; key void; 0 bodies under UI.
- A: about 9 of 12 bodies framed; 3 of 9 bodies under UI (100 % / 200 %); the left HUD hides the red cue; the Mine panel covers the paused smelter.
- B: all 12 bodies reach outside the view; about 2 visible; 4 to 6 under UI; top-row cues cut.
- C: same pattern; 2 framed; the Mine panel covers a body and the amber cue.
- All looks: the HUD columns (about 75 px and about 125 px) shrink the world rectangle to about 375 x 263 px.
