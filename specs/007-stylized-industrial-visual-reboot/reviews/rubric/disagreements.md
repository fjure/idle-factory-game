# F007 rubric disagreements and process record (T631)

Procedure: `reviews/rubric-anchors.md` section 6 step 3. A spread of more than 1 point between the two reviewers on a look and dimension is discussed, then recorded here as kept or revised. Reviewers: Art Director (AD, session `t631-ad-fresh-01`) and UI/UX Reviewer (UX, session `t631-uiux-sonnet-fresh-01`).

**Honest note on history.** Section 6 step 3 asks for each revised score to be a new commit of that reviewer's JSON file, with the earlier value in Git history. That did not happen: the files were not committed per revision. Only the final 2.0.0 files are committed with this PR. The earlier values below are therefore preserved here only, taken from the score files of each round (kept outside the repository). Intermediate scores of the crosswise revisions in section B are not preserved as files; the first-round and final values are.

## A. Disagreements under anchors 1.0.0 (first scoring round)

Three spreads above 1. All were resolved in discussion before the anchors were revised to 2.0.0. These 1.0.0 scores are not averaged with the 2.0.0 scores (section 6 step 5).

### A1. F007-A, D4 `composition`

| | Score | Justification |
|---|---|---|
| AD (first) | 1 | 1(c): at phoneL640 t200 the Mine panel covers 4,608 body px and the paused cue sits under the right HUD column; the left HUD covers 13.5k body px at t100. Card open covers nothing. Weakest: A-proposed-phoneL640-t200-dense. |
| UX | 4 | Anchor 3 holds on emuP, emuL, tabL, phoneP-card (dead share 0, all 12 framed, no UI over bodies); 5(g) weak at phoneP-card (body about 4,400 px); phoneL640 overlap scored in D8. |

Discussion: the reviewers differed on whether the phoneL640 overlap belongs to D4 at all. UX scored it under D8. AD accepted that phoneL640 is the FR-011a reduced check (binding at M6), so its overlap is reported, not binding, in D4.
Outcome: **revised**. AD 1 to 4. Reason: wording of the 640x360 scope (judged on the other capture classes, phoneL640 reported separately). AD's final 1.0.0 line also names a 5(e) failure (haze and skyline band high-contrast in the blur test), which is why it stopped at 4. UX kept 4.

### A2. F007-B, D5 `densityAndClutter`

| | Score | Justification |
|---|---|---|
| AD | 2 | 3(c) fails: the riveted deck panel floor forms uniform areas larger than four location cells (bottom rows, tabL and partial). No 1-property (own-machine cue overlap read as allowed, see section 6 5(h)). Weakest: B-same-tabL-t100-partial. |
| UX (first) | 4 | Anchor 3 holds (3(c) borderline: floor band near four cells); 5(e) and 5(g) hold; 5(h) shimmer not checked, no pan evidence (emuP dense same). |

Discussion: AD's 3(c) finding rested on the partial-state captures. UX had not opened them.
Outcome: **revised**. UX 4 to 2. Reason: judgement; after opening the partial-state captures UX confirmed the plain riveted deck panels form uniform areas over four cells (tabL and partial). AD kept 2.

### A3. F007-C, D5 `densityAndClutter`

| | Score | Justification |
|---|---|---|
| AD | 2 | 3(c) fails: empty deck panels below and beside the lattice form uniform areas larger than four location cells (emuP, tabL, partial). No 1-property. Weakest: C-same-tabL-t100-partial. |
| UX (first) | 4 | Anchor 3 holds; 5(e) and 5(g) hold, 5(f) mixed: bloom light pools on the floor add salience beside machines; 5(h) not checked (emuP dense same). |

Discussion: same cause as A2. UX had not opened the partial-state captures.
Outcome: **revised**. UX 4 to 2. Reason: judgement, as in A2. AD kept 2.

## B. Disagreements under anchors 2.0.0

The owner approved 2.0.0 on 2026-12-08 after a clarification round (see section C). Both reviewers rescored from scratch. Two spreads above 1 appeared in the first 2.0.0 round.

### B1. F006, D7 `animation`

| | First score | Justification (first) | Final | Justification (final) |
|---|---|---|---|---|
| AD | 3 | Anchor 3 holds: press bar steps with glow at the bar end, wedge stripes cycle, disc turns; badged machines still; SC-010 static; no pan/zoom in evidence. 5(h) fails (lockstep). F006-same-emuP-t100-dense-motion. | 1 | Revised (6 step 3): 1(a) holds. Press and miner run only a fixed 4-12 px yellow glint that blinks in place (bar and wedge pixels do not move; measured per frame), a lamp blink per D7 Terms. Disc and smelter animate. |
| UX | 1 | 1(a) holds: press and miner run only a small yellow glint/blink (status-lamp type, Terms), no moving part; assembler and smelter spokes turn; stopped near static; reduced identical; no pan/zoom in evidence. | 1 | 1(a) holds: press bar and miner wedge outlines stay fixed (orange centroid x steady, count changes only from a 4 to 12 px yellow glint blinking in place), a status-lamp blink; stopped near static; reduced identical; no pan/zoom in evidence. |

Discussion: the two justifications were relayed. Both reviewers revised crosswise in the first exchange (the intermediate values are not preserved as files). In the second round both settled on 1. Pixel tracking showed that the press and miner show only a status-lamp glint. The "bar steps" AD had read came from a trunk-stem pulse, not from a moving press part, and a lamp blink does not count as animation under the D7 Terms.
Outcome: **revised**. AD 3 to 1; UX stays 1. Reason: measurement (pixel tracking per frame) settled what moves.

### B2. F007-B, D6 `stateReadability`

| | First score | Justification (first) | Final | Justification (final) |
|---|---|---|---|---|
| AD | 2 | 3(c) fails: red plate (Y 0.24) and its dark rim reach about 2.0 and 2.6:1 against the deck floor (Y 0.10), computed. Glyphs distinct, 48.7 pt, chevron 6:1, no cue hidden on emuP. 5(i) not run. B-same-emuP-t100-dense. | 4 | Revised (6 step 3): anchor 3 holds. Plate boundary vs its own outline is 5.1:1 (outer outline vs floor 2.84:1, measured), chevron 6:1, glyphs distinct, 48.7 pt. 5(g),(h) hold; 5(i) SC-008/009 not run. |
| UX | 4 | Anchor 3 holds on emuP (chevron boundary over mid-grey floor above 3:1, own cues over own bodies allowed); 5(i) SC-008/009 not run, caps at 4. | 4 | Anchor 3 holds: boundary read literally is the red plate vs its own dark outline, 5.1:1 (Y 0.243 vs 0.007), chevron about 6:1, glyphs distinct, no cue hidden on emuP; 5(i) not run caps at 4. |

Discussion: the reviewers measured different edges. Both revised crosswise in the first exchange (intermediate values not preserved as files). In the second round both settled on 4. The D6 Terms boundary, read literally, is the plate; the plate against its own outline is 5.1:1. The outer outline against the deck floor is 2.84:1, which would fail 3:1.
Outcome: **revised**. AD 2 to 4; UX stays 4. Reason: the literal reading of the D6 Terms. The wording gap this exposed is the open item in section D.

## C. Process record

- **Void first UI/UX run.** The first UI/UX scoring run (files in a `t631-void` folder outside the repository) is void and was never used. The parent brief omitted the calibration step (section 6 step 1) and shuffled the presentation order. It is not committed and not part of any result.
- **Owner decision 2026-12-08, "Clarify, then re-check".** After the 1.0.0 round (including the revisions in section A) the owner chose to clarify the anchors and re-check, rather than accept the 1.0.0 scores.
- **Owner decision 2026-12-08, "Approve 2.0.0".** The owner approved anchors 2.0.0 (section 9 of `rubric-anchors.md`). Both reviewers rescored all four looks from scratch under 2.0.0.
- **No averaging across versions.** The 1.0.0 scores are not averaged with the 2.0.0 scores (section 6 step 5). The result in `result.md` uses 2.0.0 files only.
- **Calibration caveats.** Both reviewers saw section 5.1 (the parent's calibration readings) before their 2.0.0 calibration, so the calibration was not blind. The AD corrected its own 2.0.0 D7 calibration reading from 3 to 1 after the pixel tracking in B1. Calibration files (`calibration.json` for 1.0.0, `calibration-2.0.0.json`) are kept outside the repository.

## D. Open items for a future anchors revision (before M6)

1. **D6 Terms: which edge counts.** D6 Terms must name which edge of a cue counts when it has both a plate and an outline. As written, the plate against its own outline passes (5.1:1 on B). An outer-edge reading, outline against the floor, would fail every outlined badge on a mid-grey floor (2.84:1 on B). B2 turned on exactly this choice. This is a wording point, so a MINOR bump if it only states the intent already applied, MAJOR if a score could change.
2. **Depot hit area in D4 1(c).** Reported by the Art Director under 2.0.0: "hit area" is not defined for the depot. In A on emuP the depot is cut by the right viewport edge; the Art Director did not count it under D4 1(c), because the depot is not a machine location. The anchors should say whether the depot's hit area counts. No score depends on it in this round.
