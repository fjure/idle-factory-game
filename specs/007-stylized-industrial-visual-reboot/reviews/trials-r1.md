# Independent trials record, R1 re-run (Feature 007, SC-003, SC-005, SC-008, T663)

T663 was prepared and scored by one Test/QA-lens worker (Claude Sonnet, Medium tier), recorded 2026-12-16. The packets were built from the R1 re-capture ([`comparison-r1/`](comparison-r1/), commit 1dd9b809): R1 is the shipped look C with T655 to T659, and the control is the frozen F006 look. Every namer was a fresh agent (Claude Sonnet, Medium tier, Read tool only), none of them a T630 namer, that saw one packet folder and never a key, the evidence, another packet or another namer's work. The keys stayed outside the repository until scoring ended and are released in [`trials-r1/keys/`](trials-r1/keys/). Packets and task texts: [`trials-r1/`](trials-r1/) ([`README.md`](trials-r1/README.md), [`NAMER-PLAN.md`](trials-r1/NAMER-PLAN.md)). The five verbatim namer replies are in [`trials-r1/answers/`](trials-r1/answers/); the score file is [`trials-r1/results/score-final.json`](trials-r1/results/score-final.json). This record does not choose a direction.

## Status

| Criterion | Evidence | Result |
|---|---|---|
| SC-003 silhouette naming, 4 machine types, at least 90% of valid tiles per type, now with a labelled reference sheet | `sc003/h5y9` (F006 control), `sc003/x4t2` (R1) | F006 control **meets** (40/40); R1 **meets** (40/40). The method no longer fails on name swaps, but it does not separate F006 from R1 either: both shapes sets are separable (finding a) |
| SC-005 material prompts, at least 80% of valid prompts, iron against steel | `sc005/f5g2` (R1) | R1 5/10 **fails** the rule. Iron is now told apart on the two dark stack prompts (2/2) and never confused with copper; the two press-bed prompts are mixed regions (finding c) |
| SC-008 state naming under grayscale and three CVD filters, plus reduced-motion and one-stopped frames; waiting and inactive now included | `sc008/s9y5` (F006 control), `sc008/g2c3` (R1) | R1 **meets** the F006 baseline on all six states (every rate 1.0) and 8/8 frames, storage-full 16/16 (T630: 4/16). The F006 control also scores 1.0 on all states and 8/8 frames |
| SC-009 owner timed trial | not built | **NOT RUN, owner decision 2026-12-08** |

## Method

- **Source**: `comparison-r1/` cells. R1 = look C, proposed geometry for tiles and materials, same geometry for the motion frames. F006 control = `F006-same-*` cells (in the root of `comparison-r1/`, no `F006/` subfolder). Looks A and B are not re-captured and not re-trialled.
- **SC-003 method change (brief 6.2: labelled reference sheet or cluster scoring).** Chosen: **labelled reference sheet.** Each packet has `reference.png`, one row per machine type with its name and two example silhouettes of that set at the same pixel scale as the numbered tiles. Reference silhouettes are never numbered tiles and the builder avoids an identical outline where the pool allows it. Reason: T630 finding (a) showed that naming unlabelled outlines measured name guessing (wholesale name swaps); the sheet removes the guess, keeps the single-pass namer protocol and reuses the existing scorer. Cluster scoring would have needed a new scorer and an assignment step. 40 tiles per set, 10 per type; pass rule 90% of valid tiles per type (T630 deviation 1 carried).
- **SC-005**: 10 region prompts on the R1 dense emuP frame (C only; there is no F006 control, as in T630). The material truth is taken from the mesh builder's material assignment (`art-source/f007/prototype/C/machines/c_machines_build.py`: `paint`/`paint_lt` steel, `cast` iron, `copper`), not from the picture: 4 steel (press crown, three assembler bodies), 4 iron (two smelter stacks, two press beds), 2 copper (press hydraulic cylinders). The region file with the basis is in [`trials-r1/keys/sc005-regions.json`](trials-r1/keys/sc005-regions.json).
- **SC-008**: per-filter sheets (grayscale, deuteranopia, protanopia, tritanopia) of 30 state tiles (8 running, 8 missing-input, 4 storage-full, 2 paused, 4 waiting, 4 inactive) plus 8 whole frames (dense reduced-motion and one-stopped, each in the four filters). Waiting and inactive come from the new `waiting` supplement cells of the re-capture (3 waiting, 3 inactive, 6 running). Frame scoring is set equality of (row, column, state). Per-state rates are compared with the F006 arm and the recorded F006 baseline (1.0 per state).
- **Scoring**: `f007_trials.py score-all`, tests in `tools/art-pipeline/tests/test_f007_trials.py`. Seeds are in `seeds-r1.json` (SC-003 7130, SC-005 7150, SC-008 7180) with a fresh salt.

### Blinding

Opaque per-series set codes; numbered file names; PNGs rebuilt from raw pixels (no metadata); the F006 key-green replaced by a flat neutral; the leak scan over every packet file (names, text, PNG chunks) was clean. Each namer received one folder.

## Deviations

1. **Reference sheet** for SC-003 (above); the first-round naming method of T630 is not used, so the SC-003 result is not comparable one-to-one with T630.
2. **No concrete prompt** in SC-005. The plinths are narrow and mixed with the dark pad, so no single-material concrete region could be cut. SC-005 covers steel, iron and copper only.
3. **Two SC-005 iron prompts are mixed regions.** Prompts 4 and 5 (press beds) contain the dark bed and a beige plinth bevel in one box. The preparer's key calls them iron by the mesh row; a namer cannot be fairly asked to name them iron. Results are given with all 10 prompts (the rule applied as run) and without those two.
4. **Chevron as cue** (T630 deviation 3 carried). Both SC-008 namers saw the white upgrade chevron on the miner at row 1 column 3 and the press at row 3 column 2 of every frame and excluded it as "not a state" (`s9y5`: unsure judgement; `g2c3`: "up-chevron badge = not a state"). No chevron row was named waiting or storage-full, so `chevronConfusions` is empty (T630: A 8/8, C 4/4 chevrons named storage-full).
5. **Packet defect, task text**: the SC-008 `TASK.md` of both sets listed the last frame as `frame_8.png`; the file is `frame_08.png`. `g2c3` noted it and read `frame_08.png`; `s9y5` reported 8 frame answers, so all frames were read and no re-run was needed. The generator now writes the zero-padded name (test added); the committed packet text is unchanged.
6. **Selection outline tiles.** In each `g2c3` tile sheet one badge-free assembler tile carries a thin solid outline (grayscale 20, deuteranopia 13, protanopia 5, tritanopia 6). The namer called them running, unsure, and read the outline as a selection highlight. They are correct; the outline is a possible ambiguity for a real player (finding f).
7. **Reference-identical tiles.** Set `h5y9` (F006 control) has 17 of 40 tiles whose outline is identical to a reference silhouette, because the F006 art repeats identical outlines per type; `x4t2` (R1) has 0. Reported with and without them below.

## Results

### SC-003 silhouettes with a reference sheet (correct / valid tiles per type)

| Look | Miner | Smelter | Press | Assembler | Excluded defect tiles | Result |
|---|---|---|---|---|---|---|
| F006 control (`h5y9`) | 10/10 | 10/10 | 10/10 | 10/10 | 0 | meets rule |
| R1 (`x4t2`) | 10/10 | 10/10 | 10/10 | 10/10 | 0 | meets rule |

Without the tiles identical to a reference silhouette (F006 control only): the 23 remaining tiles are all correct (miner 7/7, smelter 2/2, press 4/4, assembler 10/10). R1 has no such tiles, so its 40/40 stands as is. Press and assembler (T630: all swapped for C) and miner and smelter (T630: all swapped for F006) are now named correctly, which supports T630 finding (a): the shapes were always separable and the old failures were name guessing.

### SC-005 materials (correct / valid prompts), R1 (`f5g2`)

| Material | Prompts | Correct | Named instead |
|---|---|---|---|
| Steel | 1, 2, 3 (teal assembler), 6 (press crown) | 1/4 | prompts 1 to 3 named `other` ("teal-green painted metal"), prompt 6 named steel |
| Iron | 4, 5 (press beds, mixed with plinth), 8, 9 (smelter stacks) | 2/4 | 4 and 5 named steel; 8 and 9 named iron |
| Copper | 7, 10 | 2/2 | none |
| Total | 10 | 5/10 | fails (needs 8); without the two mixed bed prompts 3/8, still fails |

The three steel misses are all one cue: the namer saw a saturated teal and answered `other` (unsure that the colour fits any of the four names); it noted that steel "painted" was the closest listed name. The R1 assembler is teal by design (A's per-material palette, T655), so this is an art-direction finding for the owner, not a packet defect.

### SC-008 states (correct / valid tiles; machine type correct)

| Look | running | waiting | missing-input | storage-full | paused | inactive | Machine type | Frames (8) |
|---|---|---|---|---|---|---|---|---|
| F006 control (`s9y5`) | 32/32 | 16/16 | 32/32 | 16/16 | 8/8 | 16/16 | 44/120 | 8/8 |
| R1 (`g2c3`) | 32/32 | 16/16 | 32/32 | 16/16 | 8/8 | 16/16 | 120/120 | 8/8 |

No defect tiles were excluded (the builder rejected them). Against the F006 baseline (1.0 per state) R1 holds every state, including the previously unmeasurable waiting and inactive. The F006 control's low machine-type score (44/120) is the T630 permutation effect again: the namer guessed the type names for the F006 sprites and permuted them; states are read from glyphs, so the state rates are unaffected. Several `g2c3` state names rest on glyph-meaning guesses (circle-minus read as inactive, box as storage full), marked unsure by the namer and still correct.

## Findings

- **(a) SC-003 now measures shape separability, and both looks are separable.** F006 and R1 both reach 40/40. The reference sheet therefore removes the name-guess failure but cannot rank F006 against R1. The SC-003 requirement (a silhouette is recognisable as its machine type) is met for R1.
- **(b) The storage-full glyph and the upgrade chevron are no longer confused.** R1 storage-full is 16/16 (C in T630: 4/16, A: 0/16). Both namers set the white chevron aside as a non-state cue, so the chevron is not being read as storage-full.
- **(c) Iron against steel: partly separated, not demonstrated.** The two smelter-stack prompts (dark brown) were named iron (2/2) and no iron or steel prompt was ever named the other's name except the two mixed press-bed prompts (named steel, because the box contains pale plinth). Steel was never named iron. Against T630 (iron 0/5, always named steel) this is a change, but the evidence is two clean iron prompts and one clean neutral-steel prompt (prompt 6, correct). The teal steel is named `other`. Recommendation: treat iron as separated on dark stacks only; a re-cut of the press-bed prompts without the plinth and a steel prompt in a neutral grey would settle it.
- **(d) No concrete in the evidence.** See deviation 2.
- **(e) Waiting and inactive are now testable and pass.** 16/16 each on four filters.
- **(f) Selection outline.** A thin outline around one assembler tile per sheet raised a doubt for the namer (running, unsure). It is correct but flags that a selection highlight and a state cue look alike in grayscale.
- **(g) Tool defect fixed.** The SC-008 task text now names `frame_08.png` (deviation 5).

## Limits

- All takers were agents; one namer per set; no inter-rater data.
- The SC-005 key rests on the mesh material rows; three of ten prompts are teal-painted steel that the namer legitimately called `other`, and two are mixed regions.
- No direction is chosen here.
