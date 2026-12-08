# Independent trials record (Feature 007, SC-003, SC-005, SC-008, T630)

T630 was prepared and scored by one Test/QA-lens worker (Claude Sonnet, Medium tier), recorded 2026-12-08. The packets were built from the T629 comparison matrix ([`comparison/`](comparison/)). Every namer was a fresh agent (Claude Sonnet, Medium tier, Read tool only) that saw one packet folder, never a key, the matrix, another packet or another namer's work. The answer keys stayed outside the repository until scoring ended. They are released in [`trials-f007/keys/`](trials-f007/keys/). The packets and their task texts are in [`trials-f007/`](trials-f007/) ([`README.md`](trials-f007/README.md), [`NAMER-PLAN.md`](trials-f007/NAMER-PLAN.md)). This record does not choose a direction.

## Status

| Criterion | Evidence | Result |
|---|---|---|
| SC-003 silhouette naming, 4 machine types, at least 90% of valid tiles per type | packets `sc003/` (F006 `m6f7`, A `d8h5`, B `b8f7` + supplement `h5u5`, C `z6b4` + supplement `b5y4`); scores in [`results/score-final.json`](trials-f007/results/score-final.json) | A **meets** the rule; B **meets** it after the supplement; C **fails** (press and assembler names swapped); the F006 control **fails** (miner and smelter names swapped). See finding (a): the method limits what this measures |
| SC-005 material prompts, at least 80% of valid prompts | packets `sc005/` (`k4k4` = A, `a3y5` = B, `t6m6` = C) | A 5/8 and B 6/9 **fail**; C 4/5 meets the rule on 5 valid prompts only (steel and iron only). Iron is never recognised (finding c) |
| SC-008 state naming under grayscale and three CVD filters, plus reduced-motion and one-stopped frames | packets `sc008/` (F006 `q6s8`, A `n4t7`, B `e9c7` + supplement `t5p6`, C `y6q4` + supplement `j4a8`) | F006 control and B **meet** the F006 baseline on all four tested states except one confounded state each (see tables); A and C **fail storage-full** (0/16 and 4/16). Waiting and inactive are not testable (finding e) |
| SC-009 owner timed trial | not built | **NOT RUN, owner decision 2026-12-08** ("Skip it"), as for F006 |

## Method

- **Source**: matrix cells `<look>-<geo>-<class>-t<text>-<state>.png` with body masks and layout JSON from T629. Looks A, B and C use the "proposed" geometry; the F006 control uses its frozen cells with the key-green background replaced by flat neutral.
- **SC-003**: 40 silhouette tiles per set (10 per type: miner, smelter, press, assembler), cut from the body masks, shuffled with a seeded order, shown without labels. The namer names each tile with one of the four type names. The namer is not told which outline belongs to which type.
- **SC-005**: 10 material crops per set (steel, copper, iron, concrete, and mixed prompts), free naming per crop. The Art Director updated the key before scoring: prompts with mixed or non-material regions are excluded (A 8 valid, B 9, C 5). The excluded prompts and reasons are in the score file.
- **SC-008**: per-filter sheets (grayscale, deuteranopia, protanopia, tritanopia) of state tiles around machine bodies, plus 8 frames per set (reduced-motion frames and one-stopped frames, each under the filters). The namer names machine type and state per tile and the set of stopped machines per frame. Frame scoring is set equality of (row, col, state). Per-state rates are compared with the F006 arm in the same method and the recorded F006 baseline (1.0 on every state).
- **Scoring**: [`tools/art-pipeline/trials/f007/f007_trials.py`](../../../tools/art-pipeline/trials/f007/f007_trials.py) `score-all`, with tests in `tools/art-pipeline/tests/test_f007_trials.py`. Seeds are in `seeds.json` (SC-003 7030, SC-005 7050, SC-008 7080).

### Blinding

- Opaque per-series set codes derived from the seeds and a secret salt; numbered file names; the look behind a code is only in the keys.
- PNGs are rebuilt from raw pixels (no metadata); the F006 key-green is replaced by a flat neutral so F006 sheets do not stand out.
- A leak scan checks every packet file (names, text, PNG chunks) for look names, keys and answers. It was clean.
- Each namer received one folder and the instruction to read nothing else.

## Deviations

1. **Proportional pass rule.** The spec's absolute counts (9/10 per type for SC-003, 8/10 for SC-005) assume a full set. Because defect tiles are removed, the rule is applied to the valid tiles: at least 90% per type (SC-003) and at least 80% of valid prompts (SC-005).
2. **Defect-tile exclusion.** The first packet builder let some tiles through that could not be named fairly: a silhouette cut by the frame edge or under half the median area of its type, and state tiles with more than 30% of the body box (plus 24 px margin) outside the frame or under UI rectangles. These tiles are excluded and listed separately, never counted as misses. The builder now rejects them (with tests). Replacement tiles come from supplementary sets with new opaque codes (SC-003 `h5u5` for B and `b5y4` for C; SC-008 `t5p6` for B and `j4a8` for C) answered by fresh namers. The first-round results for B and C are kept in [`results/score-first-round-superseded.json`](trials-f007/results/score-first-round-superseded.json) and marked **superseded by packet defect**. The merged results (original valid tiles plus supplement tiles) are in [`results/score-final.json`](trials-f007/results/score-final.json).
3. **Chevron as cue.** The upgrade chevron is a cue, not a state. A state name given to a chevron is reported as a finding ("chevronConfusions"), not scored as a state error.
4. **Kept stopped machine.** In the one-stopped frames the stopped machine is detected from the body-box difference against the reduced frame (slot 0 for every look).

## Results

### SC-003 silhouettes (correct / valid tiles per type)

| Look | Miner | Smelter | Press | Assembler | Excluded defect tiles | Result |
|---|---|---|---|---|---|---|
| F006 control (`m6f7`) | 0/10 | 0/10 | 10/10 | 10/10 | 0 | FAIL |
| A (`d8h5`) | 10/10 | 8/8 | 9/9 | 10/10 | 3 (29, 33, 34) | meets rule |
| B (`b8f7` + `h5u5`) | 10/10 | 10/10 | 10/10 | 10/10 | 17 replaced | meets rule |
| C (`z6b4` + `b5y4`) | 10/10 | 10/10 | 0/10 | 0/10 | 15 replaced | FAIL |

First round, superseded by packet defect: B 6/10, 6/10, 5/10, 6/10 (fail); C 5/10, 7/10, 0/10, 0/10 (fail).

### SC-005 materials (correct / valid prompts)

| Look | Prompts | Steel | Copper | Iron | Concrete | Result |
|---|---|---|---|---|---|---|
| A (`k4k4`) | 5/8 | 1/1 | 3/3 | 0/2 | 1/2 | FAIL (80% of 8 needs 7) |
| B (`a3y5`) | 6/9 | 3/3 | 3/3 | 0/2 | 0/1 | FAIL (needs 8) |
| C (`t6m6`) | 4/5 | 4/4 | none valid | 0/1 | none valid | meets rule on 5 prompts |

Excluded prompts (mixed or UI regions): A 2, B 1, C 5. The reasons are in the score file.

### SC-008 states (correct / valid tiles; machine type correct)

| Look | running | missing-input | storage-full | paused | Machine type | Frames (8) |
|---|---|---|---|---|---|---|
| F006 control (`q6s8`) | 24/24 | 32/32 | 16/16 | 7/8 | 87/88 | 8/8 |
| A (`n4t7`) | 24/24 | 32/32 | 0/16 | 8/8 | 88/88 | 4/8 |
| B (`e9c7` + `t5p6`) | 28/28 | 32/32 | 12/16 | 8/8 | 88/88 | 8/8 |
| C (`y6q4` + `j4a8`) | 28/28 | 32/32 | 4/16 | 8/8 | 88/88 | 4/8 |

Against the F006 baseline (1.0 per state): the F006 control misses paused by one tile (0.875, deuteranopia, named running). A and C miss storage-full (0.00 and 0.25). B misses storage-full at 0.75 (4 tiles named waiting, one per filter, all in the supplement). The four frame failures in A and C are the reduced-motion frames, where the storage-full slots were named waiting; every one-stopped frame is correct in the four looks. Excluded defect tiles: B 8 per filter, C 4 per filter (lists in the score file). First round, superseded: B 56/88 machine types and C 72/88 (the permutation effect of defect tiles).

## Findings

- **(a) SC-003 measures shape distinctness plus name guessing.** The F006 control fails SC-003 by a wholesale miner/smelter name swap (every miner called smelter, every smelter called miner; press and assembler 10/10). Look C fails it by a press/assembler swap (all 20 swapped; miner and smelter 10/10). In both cases the shapes were separable and consistently grouped; the namers were never told which outline is which type and permuted the names. The metric therefore reads shape distinctness plus name guessing, not recognition of a known machine. This is a method limit for T635: a legend or a labelled reference sheet (or scoring clusters, not names) is needed before SC-003 can separate looks. The F006 SC-003 baseline came from a different method (it was not measured as blind naming of unlabelled outlines), so the F006 control failing here is not a regression and no baseline comparison is valid.
- **(b) A's storage-full glyph and the upgrade chevron are confusable.** In A, all 16 storage-full tiles were named waiting, and the chevron (upgrade marker) was named storage-full in 8 of 8 chevron tiles. C shows the same pairing (storage-full named waiting in 12 of 16 tiles; chevron named storage-full in 4 of 4). Because the namers had to guess glyph meaning, this is partly the glyph-guess confound, but the glyph/chevron pair is the weak spot in A and C. The F006 control showed the chevron named waiting 8 times and no storage-full miss.
- **(c) Iron reads as steel in every look.** Iron is 0/5 across A, B and C (named steel). The Art Director key treats this as an art finding, not a packet defect.
- **(d) C shows no clean copper or concrete in the evidence.** The other matrix cells were searched for clean copper or concrete surfaces for C and none is usable; C's SC-005 therefore covers only steel and iron.
- **(e) Waiting and inactive are not testable.** The T629 evidence contains no waiting or inactive tiles; only running, missing-input, storage-full and paused are scored.
- **(f) Small j4a8 sample.** After the stricter rejection, the supplement `j4a8` has only 4 tiles per filter (16 tiles), so only 16 replacement tiles back C's SC-008 result (the other C tiles are the original valid ones). `t5p6` has 8 tiles per filter (32 in total). Treat the C storage-full figure (4/16) as a small-sample result.
- **Unguided permutation.** The F006 control and C both show wholesale name permutation (see a). SC-008 is less exposed because the state glyphs carry the cue, but the storage-full/waiting swap shows the same effect.

## Limits

- All takers were agents; no human named a tile.
- One namer per set; no inter-rater data.
- No direction is chosen here. The score files and keys are in [`trials-f007/results/`](trials-f007/results/) and [`trials-f007/keys/`](trials-f007/keys/); the 15 verbatim namer replies are in [`trials-f007/results/naming/`](trials-f007/results/naming/).
