# F007 rubric anchors (T608)

**Anchors version**: `2.0.0` (the `anchorsVersion` value in every score file).
**Authors**: Art Director (High tier), with the UI/UX Reviewer lens, in one session. The author scores nothing here except the two calibration captures in section 5. Calibration checks the anchors; it does not score F006. Version 2.0.0 is the T631 wording clarification, written by a fresh Art Director session that scored no look (section 9).
**Status**: APPROVED by the owner on 2026-12-08 (version 2.0.0, section 9). Version 1.0.0 was APPROVED by the owner on 2026-11-29 (OD7-11, section 9). A score file in `reviews/rubric/` is valid only if it names the current approved `anchorsVersion`. Scores taken under 1.0.0 are not averaged with scores taken under 2.0.0 (section 6, step 5).
**Sources**: `spec.md` SC-002 and FR-037 (also SC-003 to SC-010 where the anchors use the same observable properties); `research.md` R18 and its plan-review amendment; `data-model.md` RubricScore; `reviews/plan-reviews.md` AD-4, AD-5, AD-6 and PO-4; `reviews/audit-f007.md` sections 1.1, 1.1a and 6; `contracts/evidence-and-decision.md`; `docs/art/F004-art-bible-v1.md` (24 pt cue floor, 0.70 silhouette IoU limit).

## 1. Scope

The rubric scores the **eight visual FR-037 dimensions** on a 1–5 scale (SC-002):

| Key (JSON) | Dimension (FR-037) |
|---|---|
| `silhouettes` | D1 Machine silhouette differentiation |
| `materials` | D2 Industrial material readability |
| `environmentCoherence` | D3 Environmental coherence |
| `composition` | D4 Camera composition |
| `densityAndClutter` | D5 Visual density and clutter |
| `stateReadability` | D6 State readability |
| `animation` | D7 Animation quality |
| `consistencyAcrossClasses` | D8 Consistency across screen classes |

The other two FR-037 items are not rubric dimensions. Performance on mobile hardware is covered by SC-011 (R16, R17), and the before/after comparison by the owner's verdict in SC-001.

Scoring happens at M2 (T631: F006, A, B and C) and at M6 (the final build). The F006 baseline is **scored** with these anchors like every other look. It is not an anchor and defines no point on the scale (AD-4).

## 2. How the anchors are written and applied

Every anchor is a list of **observable properties**. Each property can be checked on the evidence named for the dimension: a capture, its JSON sidecar, a measured metric, a grayscale or colour-vision filtered view of a capture, or the motion evidence. No anchor refers to another game, a named product or a reference image, and no anchor refers to any look of this project.

- **Anchor 1** lists severe failures. Any **one** of them is enough.
- **Anchor 3** lists the properties of a competent result. **All** of them must hold.
- **Anchor 5** lists the properties of a premium result. **All** of them must hold, and they include the anchor-3 properties.

**Scoring rule** (one score per look and dimension):

| Score | Condition |
|---|---|
| 1 | At least one anchor-1 property holds. |
| 2 | No anchor-1 property holds, and at least one anchor-3 property fails. |
| 3 | Every anchor-3 property holds, and no anchor-5 property beyond them holds. |
| 4 | Every anchor-3 property holds, and some but not all anchor-5 properties hold. |
| 5 | Every anchor-5 property holds. |

**Evidence set per look.** A reviewer scores one look over its matched capture set, in the "same" geometry, plus the "proposed" geometry for A, B and C. D7 also uses the motion evidence (section 3.7). Each dimension is judged only on the captures the table below gives it. The score is the reviewer's judgment over those captures. Its one-line justification names the property that decided the score and the weakest capture. Variation between classes is scored in D8, not averaged away in D1 to D7.

**Class scope (FR-011, FR-011a).**

| Class | M2 (T631) | M6 (final build) |
|---|---|---|
| emuP, emuL, tabL, phoneP-card at 100 % and at 200 % text, both factory states | Scored. | Scored. |
| phoneL640 (640 × 360) | The FR-011a reduced check (dense, 100 % and 200 % text; proposed geometry for A, B and C, same geometry for F006) is **reported, not scored**. It decides no property of D1 to D8. The reviewer lists the anchor properties that fail on it in the session return to the parent, for the M3 brief, not in the score file. | Required class. Scored like the others, in every dimension that judges every class and in D8. |

The **smallest class** is phoneP-card at M2 and phoneL640 at M6.

**Primary evidence per dimension.** A property is checked only on the captures its dimension is judged on. The 200 % text captures are judged only in D8.

| Dimension | Judged on |
|---|---|
| D1 `silhouettes` | emuP, 100 % text, dense (partial only for 5(h)) |
| D2 `materials` | emuP and tabL, 100 % text, dense |
| D3, D4, D5 | every scored class at 100 % text, both factory states |
| D6 `stateReadability` | emuP, 100 % text, both factory states, and the emuP reduced-motion static frames |
| D7 `animation` | the motion evidence set (section 3.7) |
| D8 `consistencyAcrossClasses` | every scored class side by side; for D1, D2 and D6 properties, the classes those dimensions do not judge; every 200 % text capture |

**Default framing.** The framing that the shipped run camera's fit-all rule produces for a class in the captured build: all locations fitted into the class's unobstructed rectangle (sidecar `framingRect`), with no pan, no zoom and no hand-placed camera. For emuP, emuL, tabL and phoneL640 it is taken with no panel open. The phoneP-card class is defined with the machine card open, so its card-open capture is its default framing. A metric property uses each capture's sidecar value; on phoneP-card the open card counts as UI, as the metric defines it.

**UI, cues and covering.** "UI" means the HUD, buttons, panels, the machine card and text readouts. State badges, upgrade chevrons and attention markers are cues, not UI. A machine body, cue or hit area counts as covered when a UI element is drawn over it, whether opaque or not, or when the viewport edge cuts it: camera cropping counts as covering. A machine's own cue or chevron drawn over its own body does not hide that machine (D5 1(a), D6 3(d)); it must still meet D6 3(c).

**One defect, one dimension.** Each defect is scored in one dimension only. Any other property that names the same defect is read as holding for it.

| Defect | Scored only in |
|---|---|
| UI or the viewport edge covers a machine body, cue or hit area (100 % text) | D4 1(c), 3(d) |
| The same at 200 % text | D8 1(b), 3(d) |
| A world element (decoration, prop, another machine's art) hides part of a machine body or hit area | D5 1(a), 3(a) |
| A machine, a decoration or another cue hides a cue, or a cue overlaps another location's machine body | D6 1(c), 3(d) |
| A decoration covers a marker | D3 3(d) |
| Type naming, material reading or a cue property on a class that D1, D2 or D6 does not judge | D8 1(a), 3(a), 5(e) |
| Per-class framing values (dead area, margins, backdrop fill) | D4 |
| Shimmer, popping or jitter of art in motion | D7 1(b), 3(d) |

**Properties the evidence cannot show.**

- A property with a stated condition ("where SC-007 has been run", "where pairwise IoU is measured") applies only when the condition is met. At anchor 3, an unmet condition means the property holds. At anchor 5, an unmet condition means the property does not hold, so the dimension scores at most 4: a 5 needs positive evidence for every anchor-5 property.
- A property without a condition whose evidence is missing from the set (for example pan or zoom footage, or attention markers hidden by `markersHidden=true`) is judged on the evidence that exists. An anchor-1 property holds only if the evidence shows it. An anchor-3 property holds unless the evidence shows it failing. An anchor-5 property does not hold.
- "Measured" means a value in the capture sidecar, the trial record or the reviewer packet. A reviewer does not compute or estimate by eye a value for a property that says "where ... is measured" or "where ... has been run"; the condition is then unmet. Other metric properties follow **Metrics** below.
- "Shown" means present in the captures the dimension is judged on.
- The justification names every property decided by this rule, for example "5(i) not run".

**Metrics.** When a property names a metric, the reviewer uses the value in the capture sidecar (`deadAreaShare`, `medianMachineAreaPx`) or the trial record (SC-003, SC-005, SC-008) if one exists. If no value exists, the reviewer judges by eye and writes "by eye" in the justification.

**Grayscale and filter views.** "Grayscale" means a luminance-only conversion of the capture (Rec. 709 weights). The colour-vision filters are the three filters of the F004/F006 trial tools (`tools/art-pipeline/trials`). The "blur test" is a Gaussian blur of the grayscale capture, with a radius of 1 % of the capture's short side.

## 3. Anchors

<!-- anchor-definitions:begin -->

### 3.1 D1 `silhouettes`: machine silhouette differentiation

**Judged on**: the dense emuP captures (phone portrait) at default framing, 100 % text, in grayscale, plus a black-fill silhouette view where the body masks exist (`*-bodymask.png`); the partial emuP captures for 5(h) only. SC-003 results and pairwise IoU are used when they exist. Other classes are judged in D8 (section 2).

**Terms.** The **shared body envelope** is the outline the four types' main bodies have in common: for a look built on a fixed base silhouette, that base; otherwise, each type's main body block without its attachments. A part **sticks out** of it when it changes the type's outline in the black-fill view (or, without a mask, in the grayscale outline).

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) In grayscale, two or more of the four machine types (miner, smelter, press, assembler) cannot be told apart by a reviewer who knows the four types. (b) A type is identifiable only by hue, by a label or by an overlaid icon, not by the body shape. (c) In grayscale, machine bodies cannot be separated from plates, floor or props. |
| **3** (all) | (a) In grayscale, each of the four types can be named by a reviewer who knows the four types. (b) Each type has at least one part that sticks out of the shared body envelope and that no other type has, such as a mast, a stack, a ram or a dome. (c) In grayscale, every body separates from what lies under it by a value step or an edge. (d) Where pairwise IoU is measured, every pair is at most 0.70 (Art Bible limit). Without a supplied value, (d) holds and the reviewer does not estimate IoU (section 2). |
| **5** (all) | Anchor 3, plus: (e) each type can be named from the black-fill silhouette alone, without interior detail; (f) the distinctive part shows the machine's job: extraction, heat, force or assembly; (g) any two types differ in at least two of these three: height, footprint outline and top profile; (h) each build-out stage that appears in the emuP captures (stage 1 in partial, the latest stage in dense) keeps the type nameable under (e). |

### 3.2 D2 `materials`: industrial material readability

**Judged on**: the dense emuP and tabL captures at 100 % text, plus SC-005 prompt results when they exist. The materials are steel, copper, concrete and iron. Other classes are judged in D8 (section 2).

**Terms.** For 3(c), the **cue colours** are the chromatic cue colours (hued badge plates, glyphs and chevrons, such as red or amber). Achromatic cues (white, grey, black) are left out. Saturation is the HSV saturation of a surface's dominant colour on machines, floor, props and utilities, not of single pixels or effects. If a look has no chromatic cue, 3(c) holds.

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) When prompted with a region, two or more of the four materials cannot be told apart, because they use the same tones and the same surface treatment. (b) Surfaces are single flat fills, with no value difference between faces turned toward the light and away from it. (c) Surface noise or texture is louder than the form: in the blur test, texture contrast is stronger than the contrast between faces. |
| **3** (all) | (a) When prompted with a region, each of the four materials can be named. Where SC-005 has been run, at least 8 of 10 prompts are correct. (b) Every lit volume shows at least two face values, consistent with one light direction across the frame. (c) No material uses a saturation that competes with the state cues, so the most saturated non-cue colour is less saturated than every chromatic cue colour. |
| **5** (all) | Anchor 3, plus: (d) each material shows its own surface response at emuP default framing, for example a sharp highlight on steel, a warm sheen on copper, matte grain on concrete and a dark, forged or oxidised tone on iron; (e) contact shadow or ambient occlusion grounds every machine on its floor; (f) edge wear and detail stay readable on emuP and tabL without turning into noise (the smallest class is scored in D8 5(e), shimmer in D7); (g) the same material looks the same on machines, floor and props. |

### 3.3 D3 `environmentCoherence`: environmental coherence

**Judged on**: the dense and partial captures at every scored class, 100 % text (section 2); World Bible v0.3 and the SC-007 checklist when they exist.

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) The world is an isolated object over an empty or flat-colour void, with a hard cut edge visible on at least one side of the framing rectangle. (b) A decoration has no readable industrial purpose, or breaks a World Bible rule: it implies machine-to-machine transport, carries signage or text, or reads as a second depot or a wider world. (c) Floor, walls and props read as unrelated objects, because they use different projections, light directions or scales. |
| **3** (all) | (a) The world art reaches the edges of the framing rectangle, or ends in an authored transition such as a wall, a drop or a mood band, not in a hard cut to the clear colour. (b) Props, floor and machines share one projection, one light direction and one palette. (c) Every decoration has a stated or obvious industrial purpose. (d) No decoration covers a marker. A decoration over a machine body or hit area is scored in D5, over a cue in D6 (section 2). |
| **5** (all) | Anchor 3, plus: (e) the site reads as one continuous structure, with foreground, midground and background layers, and the background is lower in salience than the machines (it is not among the high-contrast masses in the blur test); (f) one lighting mood holds for every element, with the same key direction and the same ambient tone; (g) the utilities and props show how the site works (power, utilities, depot) without implying machine-to-machine transport; (h) where SC-007 has been run, it records no finding. |

### 3.4 D4 `composition`: camera composition

**Judged on**: every scored class at default framing, 100 % text, both factory states (phoneP-card with its card open, section 2); sidecar `deadAreaShare` and `framingRect`; the blur test. Covering at 200 % text is scored in D8.

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) On any class, more than 30 % of the safe area is neither world art nor UI (`deadAreaShare` > 0.30). (b) In portrait, the world art covers less than half of the safe-area height. (c) At default framing, a UI element or the viewport edge covers part of a machine body, a cue or a hit area (section 2, "UI, cues and covering"). |
| **3** (all) | (a) On every class, `deadAreaShare` ≤ 0.20. (b) The machine group sits inside the framing rectangle with margins on opposite sides that differ by no more than one location cell, or the imbalance holds a deliberate anchor such as the depot. (c) The machines are the largest repeated objects in the world. (d) No UI element and no viewport edge covers a machine body, cue or hit area at default framing, on any scored class (phoneP-card with its card open). |
| **5** (all) | Anchor 3, plus: (e) on every class and in both states, `deadAreaShare` ≤ 0.10, and backdrop art fills the space at lower salience than the machines (the SC-006 pairing); (f) in the blur test, the machines are the highest-contrast masses, followed by the cues, then utilities and floor, then the background; (g) the machines are large enough to name without zooming: the SC-004 area factor (median body area at least 1.5 times F006's, on the same class and state, from the sidecars' `medianMachineAreaPx`) is met on emuP and tabL (type naming per class is scored in D1 and D8); (h) all 12 locations are framed, or reachable by the panning rule the M3 decision approves. |

### 3.5 D5 `densityAndClutter`: visual density and clutter

**Judged on**: the dense and partial captures at every scored class, 100 % text (section 2); the proposed geometry for A, B and C.

**Terms.** The **world area** is the part of the framing rectangle covered by world art: not the clear colour or void, not UI. A **uniform repeated-tile area** is a connected region of world art in which one tile or one flat fill repeats with no variation (a flat untextured fill, a checker, or a panel grid whose panels are identical counts; panels that vary in wear, value or fixtures do not) and which contains no machine, location plate, utility, prop or decal. Its size is counted in location cells of the geometry shown. For 1(b), all regions of the same tile are summed; for 3(c), each connected region counts alone. A **world element** is a decoration, prop, utility or another machine's art; UI and cues are not world elements (section 2).

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) A world element hides part of a machine body or hit area, and the hidden part is not an intended overhang of the front-most machine. A machine's own cue or chevron over its own body does not count; covering by UI is scored in D4, covering of cues in D6. (b) More than half of the world area is one repeated tile with no other detail. (c) Decoration has the same detail and contrast as the machines, so that in the blur test a machine cannot be told apart from its surroundings. |
| **3** (all) | (a) No overlap of the kind in 1(a). (b) The machines carry the highest detail density in the world. (c) No uniform, repeated-tile area is larger than four location cells. (d) Empty, locked and occupied locations can be told apart without reading text. |
| **5** (all) | Anchor 3, plus: (e) detail density follows a clear order, highest on the machines, medium on utilities and site props, lowest on floor and background; (f) empty and locked locations read as prepared foundations, and their markings are lower in salience than any machine; (g) in the dense state, every machine's outline stays separable from its neighbours in grayscale, with no merging at the geometry shown; (h) withdrawn in 2.0.0: shimmer is scored in D7 3(d) only, so (h) counts as holding. |

### 3.6 D6 `stateReadability`: state readability (UI/UX lens)

**Judged on**: the emuP captures with problem states (the seeded fixtures, both factory states, 100 % text, default framing), viewed in colour, in grayscale and under the three colour-vision filters, plus the emuP reduced-motion static frames (SC-008, UX-2). Other classes are judged in D8 (section 2).

**Terms.** The upgrade chevron is a cue. A cue's **boundary** is its plate, else its continuous outline, else the glyph edge itself. For 3(c), the glyph needs at least 3:1 against its plate or outline (where it has one), and the boundary needs at least 3:1 against every tone it touches outside it. An unplated chevron over a machine body is therefore checked against every body tone its boundary touches. Measured values are used where they exist; otherwise the reviewer judges by eye. Glyph size comes from the layout JSON and `pixelsPerPoint`. SC-008 and SC-009 trial results are used when they exist.

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) Two or more machine states cannot be told apart in grayscale or under one of the colour-vision filters. (b) A state is carried by colour alone. (c) A cue is hidden by a machine, a decoration or another cue at default framing (covering by UI or the viewport edge is scored in D4). (d) On a static reduced-motion frame, a stopped machine cannot be found among running machines. |
| **3** (all) | (a) Each state has a distinct glyph shape that is readable in grayscale and under the three filters. (b) On emuP, every cue glyph is at least 24 pt at `n_min`, or emuP has a named, owner-recorded deviation. (c) Every cue meets the luminance contrast of at least 3:1 defined under **Terms**: glyph against its own plate or outline, and boundary against every tone beneath it. (d) No cue overlaps another cue, or the body of another location's machine. A cue over its own machine's body is allowed. (e) On a static reduced-motion frame, a stopped machine among running machines can be identified by its glyph. |
| **5** (all) | Anchor 3, plus: (f) running machines show no problem cue, and the body itself (work lights, motion, glow) shows running versus stopped as a secondary carrier; (g) every problem cue is recognisable at a glance, yet covers less screen area than the body it belongs to, so cues are lower in salience than machinery outside problem states; (h) each cue is anchored to its own machine, inside that machine's hit area; (i) where SC-008 and SC-009 have been run, they meet their thresholds. |

### 3.7 D7 `animation`: animation quality

**Judged on**: the **motion evidence set**, not on still captures. Stills are frozen (`timeScale=0`, reduced motion on), so they cannot show motion (see section 5.3). Per look, the set contains:

- a 10 s clip, or a frame sequence at no less than 30 fps, of the dense seeded fixture at emuP and at phoneP-card framing, with reduced motion off and normal time scale, from the same capture rig and commit as the stills;
- the same framing with reduced motion on (the SC-010 capture);
- one stopped machine among running machines in the clip.

**Terms.** A **glowing part** counts for 3(a) only when the glow sits on a part tied to the job (a furnace mouth, a heated billet, a weld point) and changes with the work cycle. A status lamp, beacon or indicator light that pulses or blinks is a state signal (D6 5(f)), not a work loop. If a type's only running motion is such a lamp pulse or blink, 1(a) holds. **Pan or zoom**: if the motion evidence contains no camera pan or zoom, 3(d) is judged on the fixed-camera clips and holds unless they show shimmer (section 2, "Properties the evidence cannot show"); the justification says "no pan/zoom in evidence".

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) Running machines do not move, or move only as a whole-sprite pulse, blink or bob unrelated to their job. (b) At default framing, popping, jitter, shimmer of static art or dropped frames are visible. (c) A stopped machine keeps its running motion, or a running machine shows none. (d) With reduced motion on, non-essential motion continues. |
| **3** (all) | (a) Each type has a work loop whose moving part relates to its job, such as a turning, reciprocating or glowing part. (b) Running and stopped are distinguishable by motion. (c) Loops wrap without a visible pop. (d) Static art does not shimmer during pan or zoom. (e) With reduced motion on, non-essential motion stops (SC-010 passes where it has been run). |
| **5** (all) | Anchor 3, plus: (f) each loop shows the phases of the process (input, work, output) within one cycle; (g) secondary motion (exhaust, sparks, glow) starts at the authored effect anchors and is lower in salience than the primary motion; (h) instances of one type are out of phase, so the grid never moves in lockstep; (i) stage and upgrade changes are animated, and the new state can be read once the change ends. |

### 3.8 D8 `consistencyAcrossClasses`: consistency across screen classes

**Judged on**: the scored class variants of one look, side by side (section 2): emuP, emuL, tabL, phoneP-card at 100 % and 200 % text. phoneL640 is reported, not scored, at M2 and is scored at M6 (FR-011a). For the D1, D2 and D6 properties, D8 looks only at the classes those dimensions do not judge. D8 scores defects only as section 2 ("One defect, one dimension") assigns them.

| Anchor | Observable properties |
|---|---|
| **1** (any) | (a) On some class, type identity or state reading is lost as a whole: none of the four machine types can be named in grayscale, or none of the problem states can be told apart from the others. A partial loss on a class fails 3(a) instead. (b) On some class, HUD or text at 200 % covers world content that must stay visible: a machine body, a cue or a hit area (covering as defined in section 2). (c) The rendering style changes between classes without a design reason: different filtering, outline weight or palette, or blur on one class and crisp edges on another. (d) Scaling artefacts are visible in the stills of some class, such as uneven pixel widths or smear (shimmer in motion is scored in D7). |
| **3** (all) | (a) On every class that D1 or D6 does not judge, every type can be named in grayscale (D1 3(a)) and every cue meets the D6 anchor-3 properties (a) to (d) and is not hidden as in D6 1(c), or the class has a named, owner-recorded deviation for D6 3(b). (b) Every scale step follows the look's own rule (integer scale for point-filtered art, a mip-safe scale for filtered art) without visible artefacts. (c) withdrawn in 2.0.0: per-class composition is scored in D4 only, so (c) counts as holding. (d) At 200 % text, no machine body, cue or hit area is covered. |
| **5** (all) | Anchor 3, plus: (e) at the smallest class (section 2), the silhouettes and materials meet the same anchor as on the D1 and D2 primary classes (the D1 and D2 readings do not drop on the smallest class); (f) withdrawn in 2.0.0: it repeated D4 5(e), which D4 scores on every class, so (f) counts as holding; (g) the salience order (machines, cues, environment) is the same on every class; (h) no class needs a named deviation. |

<!-- anchor-definitions:end -->

## 4. Blinding: limitation and mitigation (AD-6)

**Limitation.** The reviewers cannot be blind to the look. The F006 baseline is familiar to every project reviewer, and A (pixel art), B (pre-rendered, filtered) and C (real-time meshes) can be recognised from their rendering at a glance. Authorship bias is excluded by rule rather than mitigated: only fresh sessions score (item 5).

**Mitigation.**

1. **Matched framing.** Every look is shown in the same class, factory state, seed, text scale and framing rectangle, from the pinned fixtures (`reviews/comparison/fixtures.json`), with the sidecar commit and seed. Cross-look scoring uses the "same" geometry. The "proposed" geometry of A, B and C is scored as part of that look's set, never against another look's "same" cell.
2. **Shuffled order.** Each reviewer gets their own random order of the looks, from a seed the parent records. The reviewer scores dimension by dimension across all looks (D1 for every look, then D2, and so on) rather than look by look, which limits halo effects. The order is recorded in `captureSet.presentationOrder` (section 7).
3. **Neutral packets where practical.** The parent hands each reviewer packet with neutral aliases (for example `look-1` to `look-4`) in place of the look names in file names and sheet labels, and keeps the mapping. This does not make the review blind (see the limitation), but it removes the name as a cue. The score file still names the real `look`, which the parent fills in from the mapping.
4. **Independent sessions.** Reviewers score in separate sessions, without seeing each other's scores, and write each justification before any discussion (`contracts/evidence-and-decision.md`, Independence).
5. **Fresh sessions only (owner decision 2026-11-29, OD7-11).** Every T631 scoring session, including the Art Director's, is a fresh session that has authored no A, B or C brief and no A, B or C asset. This is the strict reading of constitution IX: no reviewer scores a look they produced or briefed (data-model RubricScore).

## 5. Calibration on two sample captures (AD-5)

**Purpose.** Calibration tests whether the anchors can be applied and lead to one score per dimension. It is **not** a verdict on F006 and not a comparison with any direction. The two captures are F006 baseline captures because, before M2, they are the only in-engine captures with sidecars. They are scored here as test inputs only, and these numbers are not M2 scores: F006 is scored again at T631, by independent reviewers, over its whole capture set.

**Calibrated by**: the Art Director, with the UI/UX Reviewer lens, in the T608 session (2026-11-29).

**Captures.**

| ID | Capture | Class and state | Key sidecar values |
|---|---|---|---|
| CAL-1 | [`F006-same-emuP-t100-dense.png`](comparison/F006/F006-same-emuP-t100-dense.png) | emuP 1080×2400, 100 % text, dense (seed 6040, 12 occupied, stage 2) | `deadAreaShare` 0.4236; `medianMachineAreaPx` 4,111.5; n = 3; derived cue 26.2 pt |
| CAL-2 | [`F006-same-phoneL640-t200-partial.png`](comparison/F006/F006-same-phoneL640-t200-partial.png) | phoneL640 640×360, 200 % text, partial (seed 6060, 5 occupied, stage 1) | `deadAreaShare` 0.0436; `medianMachineAreaPx` 593; n = 1; world rectangle about 376×263 px; derived cue 22.95 pt |

Both captures are frozen (`timeScale=0`) with reduced motion on, and both run from commit `83812cac`. The `markersHidden=true` flag hides the attention markers. The state badges and upgrade chevrons are still drawn and visible in both PNGs (CAL-1 shows two red, two amber and one white pause badge, plus two chevrons; CAL-2 shows one red badge). `audit-f007.md` §1.1a says "no badge is drawn in them", which does not match the PNGs. Its derived badge sizes are still the values used here.

### 5.1 Per-dimension calibration readings

The readings are per capture, to test the anchors. A real score is one value per look over the whole set (section 2).

**Under 2.0.0.** The readings were rechecked against the 2.0.0 wording, and every score below stands. Under the 2.0.0 class scope (section 2), CAL-2 (phoneL640, 200 % text) decides no score at M2: it would be reported for FR-011a, and at M6 it feeds D8. Its D1 to D6 readings stay here as tests of whether each property can be applied to a capture, not as scores. One reasoning changed: D4 CAL-2, because D4 5(g) is now the SC-004 size factor (see that row). The D8 pair reading applies the M6 scope, in which phoneL640 is scored; its outcome is the same under the 2.0.0 whole-class reading of D8 1(a).

| Dimension | CAL-1 | CAL-2 | Deciding property and reasoning |
|---|---|---|---|
| D1 `silhouettes` | **2** | **1** | CAL-1: the teal domed smelter and the upright miner are distinct, but press and assembler share a low striped slab, and the assembler's protruding part does not separate it at this scale. 3(b) fails; 1(a) does not hold, because the four types can still be named with effort. CAL-2, at n = 1 (about 593 px of body): apart from the smelter, the bodies cannot be told apart by contour in grayscale, so 1(a) holds. D1 is scored on phone portrait. The CAL-2 reading feeds D8. |
| D2 `materials` | **2** | **1** | CAL-1: copper reads by hue; steel, concrete and iron differ only by small value steps, one tone per face, with no surface response. 3(a) fails; faces differ in value, so 1(b) does not hold. CAL-2: at n = 1, steel, concrete and iron collapse into the same greys, so 1(a) holds. |
| D3 `environmentCoherence` | **1** | **2** | CAL-1: the deck is an isolated object over the key-colour void, with hard cut edges top, bottom and right, so 1(a) holds. CAL-2: the deck runs into the HUD at the sides, but bands of void remain at the top and bottom, so 3(a) fails. Props share projection and light (3(b) holds). |
| D4 `composition` | **1** | **3** | CAL-1: `deadAreaShare` 0.4236 > 0.30, and the world covers about 47 % of the screen height, so 1(a) and 1(b) hold. CAL-2: 0.0436 ≤ 0.20, the Mine button overlaps only the deck corner, and the depot anchors the right-hand margin, so anchor 3 holds. 5(g) fails: types cannot be named without zoom. (2.0.0: 5(g) is the SC-004 factor on emuP and tabL, which CAL-2 does not show, so 5(g) does not hold on this capture by the section 2 rule for missing evidence; for F006 itself the factor is 1.0 in any case. The reading stays 3.) The low dead share comes from UI occupancy (audit PROB-10), which the metric counts as non-dead by design. This is why anchor 5 adds the size property (g). |
| D5 `densityAndClutter` | **2** | **2** | CAL-1: no badge covers a body, and the depot overhang is intended, so 1(a) does not hold. The checker floor beside the lattice and between the lattice and the wall is a uniform area larger than four cells, so 3(c) fails. CAL-2: the white lock glyphs and numbers on four locked plates are as salient as the machines, so 3(b) fails, and the floor below the lattice fails 3(c). |
| D6 `stateReadability` | **2** | **2** | CAL-1: the glyph shapes differ (down arrow, list, pause) and are not colour-only, and the derived 26.2 pt clears 24 pt. But the upgrade chevron is below 3:1 against several tones beneath it (1.55 to 2.8 in the audit record), so 3(c) fails. CAL-2: the derived cue is 22.95 pt at n = 1 with no named deviation for this class (audit §1.1a), so 3(b) fails. No anchor-1 property holds on either capture. On CAL-1 the pause glyph identifies the stopped machine, so 1(d) does not hold and 3(e) holds. |
| D7 `animation` | **not scored** | **not scored** | Frozen, reduced-motion stills cannot show any D7 property. See section 5.3. |
| D8 `consistencyAcrossClasses` | **2** (pair, provisional) | (same) | D8 is one reading per look, not per capture. On this pair, the identity drop in D1 and D2 from CAL-1 to CAL-2 makes 3(a) fail, and the 22.95 pt cue has no named deviation. No class loses all state readability, the style is the same integer-scaled pixel art at n = 3 and n = 1, and no artefact is visible, so no anchor-1 property holds. A real D8 score needs all class variants. |

### 5.2 What the calibration changed in the anchors

Calibration ran against a first draft. These revisions are already in section 3 and are part of version 1.0.0. The 2.0.0 changes are listed in section 9; they replace note 3 (D6 is now judged on emuP, the other classes in D8 3(a)) and refine note 2 (D4 5(g) is now the SC-004 size factor; type naming per class moved to D8).

1. **D2 1(a)** gained "when prompted with a region". Without it, a material that merely looks similar at a glance would have met a severe-failure anchor.
2. **D4** keeps `deadAreaShare` as the anchor-1 and anchor-3 measure. Anchor 5 adds (g), naming the types without zoom, because CAL-2 showed that UI occupancy can bring the dead share down while the world itself is small.
3. **D6 3(b)** is checked "on the class shown". The all-class check moved to D8 3(a), so that one small class does not decide D6 twice.
4. **D1** states its primary evidence (phone portrait). Smaller-class readings feed D8, as CAL-2 showed they should.
5. **D5 1(a)** excludes the intended overhang of the front-most machine, so an approved overhang (FR-005, FR-026) is not scored as clutter.

### 5.3 Evidence source for D7 `animation`

The comparison captures are frozen (`timeScale=0`, `reducedMotion=on`, per the sidecar `notes`), so D7 cannot be calibrated on them or scored from them. D7 uses the motion evidence set defined in section 3.7: a 10 s clip or a ≥ 30 fps frame sequence from the same capture rig, fixture and commit, with reduced motion off, plus the SC-010 reduced-motion capture. The owner's hands-on play (O-1) is owner evidence, not rubric evidence. The D7 anchors are calibrated at the start of T631, on the first motion set (section 6, step 1).

## 6. Scoring procedure and disagreement rule (AD-5)

1. **Pre-scoring calibration per reviewer.** Before scoring any look, each T631 reviewer scores CAL-1 and CAL-2 (D1 to D6), and D7 on the first motion set, in their own session. If a reviewer's reading differs from the section 5.1 reading by more than 1 point on any dimension, the parent records it. If the cause is ambiguous anchor wording, scoring stops until the Art Director revises the anchor, bumps `anchorsVersion` and the owner re-approves. If the cause is a judgment difference, it is recorded and scoring continues.
2. **Scoring.** Each reviewer, in a fresh session that authored no A, B or C brief or asset (section 4, item 5), scores every look on all eight dimensions, following section 2 and section 4, and writes one JSON file per look (section 7).
3. **Disagreement rule.** For each look and dimension, spread = highest score − lowest score among the reviewers. A spread of **more than 1** point is discussed and recorded:
   - the parent relays the justifications between the reviewers; no one changes a score before the discussion is recorded;
   - the record goes to `reviews/rubric/disagreements.md` (created by T631): look, dimension, the scores, each justification, a summary of the discussion, and the outcome, either "kept" or "revised", with the reason;
   - a revised score is a new commit of that reviewer's JSON file, made by that reviewer, and the earlier value stays in Git history;
   - a spread of exactly 1 needs no discussion.
4. **Result.** The rubric result per look and dimension is the mean of the reviewers' final scores. The SC-002 threshold applies unchanged: for the approved direction's prototype and for the final build, every dimension averages at least 4 and none is below 3. The owner may override a pass. A failure blocks unless the owner records an exception (SC-002).
5. **Versioning.** Changing an anchor after owner approval creates a new `anchorsVersion` (MAJOR when a score could change, MINOR for wording-only changes) and needs owner re-approval. Scores taken under different MAJOR versions are not averaged together.

## 7. Score file schema: `reviews/rubric/*.json`

One file per reviewer and look, named `<reviewer-role>-<look>.json` (T631). The top-level fields are exactly the data-model RubricScore fields: `reviewer` (role, session, date), `look`, `captureSet`, `scores`, `anchorsVersion`. `scores` holds the **eight** SC-002 dimensions. `data-model.md` still says "10 FR-037 dimensions"; the R18 amendment and SC-002 reduce that to eight (see section 10). `captureSet` is not detailed in the data model, so this schema defines it: what the reviewer was shown, from which commit, and in what order.

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://github.com/fjure/idle-factory-game/specs/007-stylized-industrial-visual-reboot/reviews/rubric/rubric-score.schema.json",
  "title": "F007 RubricScore",
  "type": "object",
  "additionalProperties": false,
  "required": ["reviewer", "look", "captureSet", "scores", "anchorsVersion"],
  "properties": {
    "reviewer": {
      "type": "object",
      "additionalProperties": false,
      "required": ["role", "session", "date"],
      "properties": {
        "role": {
          "type": "string",
          "enum": ["Art Director", "UI/UX Reviewer", "World Designer"]
        },
        "session": { "type": "string", "minLength": 1 },
        "date": { "type": "string", "format": "date", "pattern": "^\\d{4}-\\d{2}-\\d{2}$" }
      }
    },
    "look": {
      "type": "string",
      "enum": ["F006", "F007-A", "F007-B", "F007-C", "F007"]
    },
    "captureSet": {
      "type": "object",
      "additionalProperties": false,
      "required": ["commit", "captures", "presentationOrder"],
      "properties": {
        "commit": { "type": "string", "pattern": "^[0-9a-f]{7,40}$" },
        "captures": {
          "type": "array",
          "minItems": 1,
          "uniqueItems": true,
          "items": { "type": "string", "pattern": "^reviews/comparison/.+\\.png$" }
        },
        "motionEvidence": {
          "type": "array",
          "uniqueItems": true,
          "items": { "type": "string", "minLength": 1 }
        },
        "presentationOrder": {
          "type": "object",
          "additionalProperties": false,
          "required": ["seed", "order"],
          "properties": {
            "seed": { "type": "integer" },
            "order": {
              "type": "array",
              "minItems": 1,
              "uniqueItems": true,
              "items": { "type": "string", "enum": ["F006", "F007-A", "F007-B", "F007-C", "F007"] }
            }
          }
        }
      }
    },
    "scores": {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "silhouettes",
        "materials",
        "environmentCoherence",
        "composition",
        "densityAndClutter",
        "stateReadability",
        "animation",
        "consistencyAcrossClasses"
      ],
      "properties": {
        "silhouettes": { "$ref": "#/$defs/dimensionScore" },
        "materials": { "$ref": "#/$defs/dimensionScore" },
        "environmentCoherence": { "$ref": "#/$defs/dimensionScore" },
        "composition": { "$ref": "#/$defs/dimensionScore" },
        "densityAndClutter": { "$ref": "#/$defs/dimensionScore" },
        "stateReadability": { "$ref": "#/$defs/dimensionScore" },
        "animation": { "$ref": "#/$defs/dimensionScore" },
        "consistencyAcrossClasses": { "$ref": "#/$defs/dimensionScore" }
      }
    },
    "anchorsVersion": {
      "type": "string",
      "pattern": "^\\d+\\.\\d+\\.\\d+$"
    }
  },
  "$defs": {
    "dimensionScore": {
      "type": "object",
      "additionalProperties": false,
      "required": ["score", "justification"],
      "properties": {
        "score": { "type": "integer", "minimum": 1, "maximum": 5 },
        "justification": {
          "type": "string",
          "minLength": 1,
          "maxLength": 300,
          "pattern": "^[^\\n]+$"
        }
      }
    }
  }
}
```

Notes:

- `justification` is one line (no line break, at most 300 characters). It names the deciding anchor property, for example "3(c) fails", and the weakest capture.
- The schema allows no extra field. Evidence a reviewer cites (capture file names, measured values, "by eye", "not run") goes into the justification, by file name without its directory where space is short. Anything longer, and the phoneL640 report at M2 (section 2), goes into the reviewer's session return to the parent, not into the score file.
- `motionEvidence` is optional in the schema, because the evidence paths for D7 are not yet fixed (section 10, question 2). A D7 score without motion evidence is invalid by procedure (section 3.7), even though the schema cannot check that.
- `captureSet.captures` holds repository-relative paths under `specs/007-stylized-industrial-visual-reboot/`.
- The `$id` is an identifier, not a published URL. T631 may store the schema as a file next to the scores, without changing it.

**Example** (illustrative: invented values in the shape a T631 file takes; not a score):

```json
{
  "reviewer": {
    "role": "UI/UX Reviewer",
    "session": "t631-uiux-01",
    "date": "2026-12-10"
  },
  "look": "F007-B",
  "captureSet": {
    "commit": "0123456789abcdef0123456789abcdef01234567",
    "captures": [
      "reviews/comparison/F007-B/F007-B-same-emuP-t100-dense.png",
      "reviews/comparison/F007-B/F007-B-proposed-emuP-t100-dense.png"
    ],
    "motionEvidence": [
      "reviews/comparison/F007-B/motion/F007-B-proposed-emuP-dense-10s.mp4"
    ],
    "presentationOrder": {
      "seed": 4711,
      "order": ["F007-C", "F006", "F007-B", "F007-A"]
    }
  },
  "scores": {
    "silhouettes": { "score": 4, "justification": "3(a)-(d) hold; 5(e) fails: press and assembler need interior detail in black fill (emuP dense)." },
    "materials": { "score": 3, "justification": "Anchor 3 holds; 5(f) fails: edge wear turns to noise on emuP dense." },
    "environmentCoherence": { "score": 4, "justification": "Anchor 3 holds; 5(h) not yet run; layers and mood consistent." },
    "composition": { "score": 3, "justification": "deadAreaShare 0.14 on tabL; 5(e) fails on tabL." },
    "densityAndClutter": { "score": 4, "justification": "Anchor 3 holds; 5(g) fails: two press outlines merge in grayscale (emuP dense)." },
    "stateReadability": { "score": 4, "justification": "Anchor 3 holds; 5(i) trials not yet run." },
    "animation": { "score": 3, "justification": "Anchor 3 holds; 5(h) fails: miners move in lockstep (motion clip)." },
    "consistencyAcrossClasses": { "score": 3, "justification": "Anchor 3 holds; 5(e) fails: material read drops at phoneP-card t100." }
  },
  "anchorsVersion": "2.0.0"
}
```

Validation (T608 self-check): the example validates against the schema with `jsonschema` (Draft 2020-12 validator, format checking on). The command is in the T608 return report.

## 8. Traceability

| ID | Requirement or finding | Section |
|---|---|---|
| SC-002 | Eight visual dimensions, 1–5, anchors 1/3/5 from reference criteria, calibration on two captures, owner approval before scoring, disagreement rule, threshold | 1, 2, 3, 5, 6, 9 |
| FR-037 | The visual acceptance process evaluates the ten items; eight are rubric dimensions, performance and before/after are routed elsewhere | 1 |
| AD-4 | Anchor 1 is not "F006-like"; F006 is scored, not an anchor | 1, 2, 3 (no look named in any anchor), 5 (calibration is not a verdict) |
| AD-5 | Eight visual dimensions; non-visual dimensions handled separately; disagreement rule; calibration | 1, 5, 6 |
| AD-6 | Blinding is impossible; matched framing and shuffled order | 4, 7 (`presentationOrder`) |
| PO-4 | Rubric dimensions settled with AD-5 | 1 |
| OD7-11 | Owner approval of the anchors before any score | 9 |
| data-model RubricScore | Score file fields `reviewer`, `look`, `captureSet`, `scores`, `anchorsVersion` | 7 |
| UX-2 | Static reduced-motion naming, glyph as the normative carrier | 3.6 (1(d), 3(e)), 3.7 |
| SC-003, SC-004, SC-005, SC-006, SC-007, SC-008, SC-009, SC-010 | Measured or trial results used as anchor evidence where they exist | 3.1, 3.4, 3.2, 3.4, 3.3, 3.6, 3.6, 3.7 |

## 9. Owner approval (OD7-11)

**Status: 2.0.0 APPROVED by the owner on 2026-12-08.** Version 1.0.0 was approved on 2026-11-29; that record follows unchanged.

### 1.0.0 approval record

The owner approves anchors version `1.0.0` (section 3), the scoring rule (section 2), the calibration (section 5), the blinding mitigation (section 4), the procedure and disagreement rule (section 6), and the score schema (section 7) before T631 takes any score. The parent records the decision here: date, the owner's words, and any change requested. A requested change produces a new `anchorsVersion` before approval.

| Field | Value |
|---|---|
| Decision | APPROVED |
| Date | 2026-11-29 |
| Approved by | The owner, in chat, recorded by the parent session |
| Owner's words | "Approve" (anchors as in commit `626950ca`) |
| Changes requested | None to the anchors. Q5 tightened the reviewer rule (section 4, item 5; section 6, step 2). |

### 2.0.0 revision 2026-12-08

**Trigger.** During T631 pre-scoring calibration and scoring, both reviewers independently reported ambiguous anchor wording (section 6, step 1). Owner decision 2026-12-08: "Clarify, then re-check". The anchors are revised and the version is bumped per section 6, step 5. The bump is MAJOR because scores can change. Written by a fresh Art Director session, with the UI/UX Reviewer lens, that scored no look and read no score file. The reviewers re-check their scores under 2.0.0 after owner re-approval. Scores under 1.0.0 and 2.0.0 are not averaged together. Sections 4 and 6 are unchanged. Section 5.1 scores are unchanged; one reasoning (D4 CAL-2) is annotated.

| # | Anchor | Change | Reason |
|---|---|---|---|
| 1 | §2 class scope; D8 judged-on | New class-scope table: at M2, emuP, emuL, tabL and phoneP-card (100 % and 200 %) are scored; phoneL640 is reported, not scored, and decides no property; at M6 it is scored. The phoneL640 report goes to the parent, not into the score file. | FR-011a: the 640 × 360 check is reported at M3 and required at M6. "Reduced at M2" had two readings. |
| 2 | §2 primary evidence; D1, D2, D6 judged-on; D6 3(b) | Each dimension names its primary classes: D1 emuP; D2 emuP and tabL; D3, D4, D5 every scored class at 100 % text; D6 emuP; 200 % text only in D8. D6 3(b) "on the class shown" becomes "on emuP". | Phone portrait and "the class shown" were not tied to a capture class. One class's defect should be scored once. |
| 3 | §2 default framing; D4 judged-on | Default framing is the shipped run camera's fit-all rule for the class (sidecar `framingRect`), with no pan or zoom. phoneP-card's card-open capture is its default framing, and the card counts as UI in the metric. | It was unclear whether the card-open view and the real run camera counted. |
| 4 | §2 "UI, cues and covering"; D4 1(c), 3(d) | UI is HUD, buttons, panels, card and readouts; cues are not UI. Camera cropping (viewport edge) and drawing under any HUD element count as covering, scored in D4. | Reviewers asked whether cropping counts as "UI covers". |
| 5 | §2 "One defect, one dimension"; D3 3(d); D5 1(a); D6 1(c); D8 3(c), 5(f) | Single-owner table. UI or edge covering goes to D4 at 100 % text and to D8 at 200 %; world-element covering of bodies goes to D5; covering of cues goes to D6; markers go to D3; shimmer goes to D7. D3 3(d) keeps only markers. D5 1(a) names world elements and bodies only. D6 1(c) drops UI and adds decorations. D8 3(c) and 5(f) are withdrawn and count as holding, because they repeated D4 per class. | The same framing or covering defect could fail D3, D4, D5, D6 and D8 at once. §5.2 note 3 only covered glyph size. |
| 6 | D5 terms (1(b), 3(c)) | Defines world area, uniform repeated-tile area (a flat fill, a checker or an identical panel grid counts; varied panels do not; plates, props and machines are excluded; cells of the geometry shown), and connected region (3(c)) versus summed area (1(b)). | Reviewers asked whether riveted grids, flat fills and connected regions count. |
| 7 | D5 1(a); D6 3(d) | A machine's own cue or chevron over its own body does not hide that machine, and a cue may overlap its own body. | It was unclear whether an own badge counted as "an element hides part of a machine". |
| 8 | D6 terms; D6 3(c) | The chevron is a cue. Boundary = plate, else continuous outline, else glyph edge. The glyph needs 3:1 against its plate or outline; the boundary needs 3:1 against every tone it touches. An unplated chevron is checked against every body tone. | "Against every tone beneath it" did not say what to do for unplated glyphs. |
| 9 | D2 terms; D2 3(c) | "Cue colours" means chromatic cue colours only; HSV saturation of the dominant surface colour; if there is no chromatic cue, 3(c) holds. | The white pause cue has zero saturation, so "the cue colours" had no usable minimum. |
| 10 | D7 terms (1(a), 3(a)) | A glow counts as a work loop only on a job part that varies with the cycle. A status-lamp pulse or blink is not a work loop. A type whose only running motion is a lamp pulse meets 1(a). | Reviewers asked whether a lamp pulse counts as a "glowing part". |
| 11 | D7 terms (3(d)); D5 5(h) | Without pan or zoom footage, D7 3(d) is judged on the fixed-camera clips and holds unless they show shimmer. D5 5(h) is withdrawn (counts as holding); shimmer is scored only in D7. D8 1(d) drops "shimmer" (stills). | Shimmer during pan or zoom cannot be seen in fixed-camera clips. It was also scored twice. |
| 12 | §2 "Properties the evidence cannot show"; D1 3(d), 5(h) | Conditional properties: at anchor 3, an unmet condition means the property holds; at anchor 5, it does not hold (cap at 4). Unconditional properties with missing evidence: anchor 1 needs to be seen, anchor 3 holds unless shown failing, anchor 5 does not hold. "Shown" means present in the dimension's captures; D1 5(h) covers stage 1 (partial) and the latest stage (dense) on emuP. | D1 5(h), D3 5(h) and D6 5(i) could be read as holding, failing or capping. This matches the 1.0.0 §7 example ("5(i) not run" scores 4). |
| 13 | D1 terms (3(b)); D1 3(d) | Defines the shared body envelope and "sticks out" (the part changes the black-fill outline). Without a supplied IoU, 3(d) holds and IoU is not estimated. | "Shared body envelope" was undefined, and IoU values were not supplied. |
| 14 | D8 1(a), 3(a) | 1(a) is a whole-class loss: no type can be named, or no states can be told apart. A partial loss fails 3(a). 3(a) covers D1 3(a), D6 3(a) to (d) and D6 1(c) on the classes D1 and D6 do not judge. | The singular "a machine type" conflicted with the whole-class reading in §5.1 (D8 pair = 2). |
| 15 | D4 5(g) | Becomes the SC-004 area factor from the sidecars (median body area at least 1.5 times F006, same class and state) on emuP and tabL. Type naming per class moves to D1 and D8. | It repeated D8 3(a), and "where measured" was unclear although the sidecars carry the value. |
| 16 | D2 5(d), 5(f) | "Phone-portrait fit-all" becomes emuP default framing. 5(f) is judged on emuP and tabL; the smallest class goes to D8 5(e), shimmer to D7. | 5(f) duplicated D8 5(e). |
| 17 | §7 notes and example | Evidence paths and values go into the justification (300 characters at most); longer evidence and the phoneL640 report go into the session return. The example uses `2.0.0`, and lines that cited phoneL640 or D5 5(h) are updated. | The schema forbids extra fields (`additionalProperties: false`). |

| Field | Value |
|---|---|
| Decision | APPROVED |
| Date | 2026-12-08 |
| Approved by | the owner |
| Owner's words | "Approve 2.0.0" |
| Changes requested | None. |

## 10. Questions for the owner approval, with the owner's answers (2026-11-29)

1. **Dimension count in the data model.** `data-model.md` RubricScore still says "10 FR-037 dimensions"; SC-002 and the R18 amendment say eight. This file and the schema use eight. Should the data-model line be corrected in a follow-up docs task (this assignment may not edit it)? **Answer:** yes. The parent fixes `data-model.md` line 122 ("10" to 8) at the batch closeout.
2. **Who produces the D7 motion evidence?** No task names the motion clip or frame sequence of section 3.7 (reduced motion off, same rig, fixture and commit). Should T629 (capture) or T632 add it before T631, and is a frame sequence from the Play Mode rig acceptable instead of a device recording? **Answer:** the D7 motion evidence (a 10 s clip or a frame sequence at ≥ 30 fps, same rig, fixture and commit, reduced motion off) is added to the T629 capture matrix. The parent adds it to `tasks.md` at the batch closeout.
3. **Strictness of the scoring rule.** Any single anchor-1 property yields 1 (section 2). On the calibration captures this put composition and environment at 1 for a single severe property. Does the owner accept this "worst property decides" rule, or prefer an alternative, such as two anchor-1 properties needed for a 1? **Answer:** accepted as proposed: a single anchor-1 property gives a score of 1.
4. **Neutral aliases.** Section 4 item 3 hides look names in the reviewer packets where practical. Does the owner want it mandatory, or optional as written? **Answer:** neutral aliases stay optional.
5. **Art Director as scorer after writing the briefs.** The bias is acknowledged in section 4. Is the owner content that brief authorship does not count as producing a look under constitution IX, given that SC-002 names the Art Director as a scorer? **Answer:** only fresh sessions score. A T631 scoring session must not have authored any A, B or C brief or asset (constitution IX, strict reading). Recorded in section 4, item 5, and section 6, step 2.
6. **Audit wording.** `audit-f007.md` §1.1a says no badge is drawn in the comparison captures, but the PNGs show the state badges (section 5). This is noted for a later audit correction; it does not affect the anchors. **Answer:** the parent records the audit §1.1a badge correction as a follow-up.
