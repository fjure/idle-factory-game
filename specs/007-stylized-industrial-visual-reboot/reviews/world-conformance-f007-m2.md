# F007 M2 World Bible v0.3 conformance and trace test (T634, World Designer part; Issue #830)

Role: World Designer (read-only review, Medium). Separate session. Not read: `reviews/uiux-f007-m2.md`, `reviews/po-f007-m2.md`, T631 rubric scores. This record does not choose a direction (T635 and the owner do).

Reviewed against `docs/world/world-bible-v0.3.md` (`F006-WB v0.3`, approved 2026-11-29, frozen for M2) on repository main `7d55b639`. Normative sections: 1-6 (setting, text, ground), 9 (mood anchors), 10 (infrastructure and trace test), 11 (background), 12 (grouping), 13 (stage legibility). Spec: FR-007a, FR-023, FR-024, FR-025, FR-026, SC-007, A-6, A-7.

## 1. Evidence and limits

All paths are under `specs/007-stylized-industrial-visual-reboot/reviews/`.

| Key | Evidence |
|---|---|
| CTX-A / CTX-B / CTX-C | `comparison/context/{A,B,C}-whole-site-context-stage2-dense.png` (whole-site rig, stage 2, dense; supplement, not a cell, commit `e0c7b023`) |
| CELL | `comparison/<look>-proposed-emuL-t100-partial.png` (stage 1, partial), `...-emuP-t100-dense.png`, `sheets/sheet-emuP-t100-dense.png`, `comparison/F006/F006-same-emuL-t100-partial.png`, `F006-same-emuP-t100-dense.png` (key-colour green is the capture background, not world) |
| PT | `playtest-f007-m2/{F006-5,A-1,B-1,C-1}-*.png` (real game, real run camera, emulator 1080x2400) and `playtest-f007-m2.md` |
| BR | `directions/A.md`, `B.md`, `C.md` (purpose lists, stage tables, review sections) |

Limits that bind every rating below:

1. **No mood checker exists.** `tools/art-pipeline/metrics/mood_anchors.py` (WB section 14) is not in the repo. No capture has a masked mood report. Every number below is my own unmasked pixel sample of the final sRGB frame (Y per WB section 9 formula) from the context frames. They are indicative, not the binding measurement. A binding "pass" on a numeric anchor needs the checker.
2. **Stage coverage.** The committed set contains stage 1 (Walled yard, partial fixture) and stage 2 (Gantry line, dense fixture) only. There is **no committed stage 0 (Open deck) capture** for any look, so WB section 13 row 1 is untestable. Stage numbering follows the briefs: 0 open deck, 1 walled yard, 2 gantry line.
3. **The real run camera crops the site** (`RunCameraFraming` frames `layout.Bounds`, about 41 % of site height; `C.md` 19.5, `A.md` 9). Sky, gantry, front kerb and most of the background are outside the game frame for every look. Section 11 and 13 items are therefore judged on the context frames (whole site) and separately on PT (what the player gets). Both are reported.
4. The F006 baseline predates v0.3. Its "fail" results against v0.3 sections 3, 9 and 11 are expected and are listed for the migration record, not as defects of F006 under v0.2.
5. No Unity, emulator, GPU or tests were used. I did not run anything in the repository except read-only image sampling (a git-ignored `tools/art-pipeline/.venv` was created by `uv run`; nothing is tracked).

Rating key: **P** pass, **F** fail, **Pt** partial, **n/a** not applicable or not visible, **U** untestable on the committed evidence.

## 2. Conformance matrix, WB v0.3 rule by rule

| # | WB v0.3 rule | F006 | A | B | C | Evidence and note |
|---|---|---|---|---|---|---|
| 1 | s1 Neutral starter platform: flat working deck, machines at locations, one central Depot, no company, planet, people, history | P | P | P | P | CTX-x, CELL. No narrative element in any look. B and C add a boundary wall, tank and gantry (stage content), still anonymous. |
| 2 | s1 Machines send output to the depot along **trunks** (visible, static lanes, one machine per trunk, OD-2) | Pt | **F** | **F** | **F** | F006 cell: dashed lanes per row plus a vertical spine into the depot. A, B, C draw **no trunk anywhere** (CTX, CELL, PT). `A.md` 9: "Trunk lanes are not drawn at the dense pitch (known gap, owner question for M3)". `B.md` 20.7: "trunks omitted in the capture rigs" (WD4 accepted). `C.md` 6 says "the existing trunk lane look" but no C capture shows it. See finding W-01. F006 is Pt because its lanes are shared per row (see row 22). |
| 3 | s1 Ore vein = scenery plus mining feedback, not an input | P | P | P | P | Vein at the left of the deck in every look (ore heap in a frame in A, dark rock heap with ore flecks in B and C). |
| 4 | s1 Depot holds the Store; depot shows full when Store is full | P | P | Pt | P | A: hopper with orange collar and lamp (CELL emuL). B: fill window; the B depot body (pale box with an oven-door opening and lamp mast) shares tone and form language with the machines (CTX-B bottom right) and reads as a machine at a glance (finding W-09). C: open bin with a heap, reads as a depot. |
| 5 | s2 Site name and tagline unchanged; tagline never in the world | P | P | P | P | No lettering in any world art. |
| 6 | s3 Mood: quiet, methodical, steady, industrious, warm-lit; dusk, not a black night, not dim or gloomy | **F** | P | Pt | Pt | F006: black surround, dim (CELL, PT F006-5). A: dusk sky, warm amber lamps, cool mid-value ground. B and C: dusk sky and cool mid-value, but warm lights are few; gantry lamps are unlit fixtures (finding W-05). |
| 7 | s4 Tone and copy: plain, short, sentence case; **no signage or text in the world** | P | P | P | P | World art carries no letters or logos in any frame. World-facing text is limited to the HUD and lock glyphs (level number), unchanged from F006. The DevTools overlay ("F007-A", "Showcase") is dev-only and not world text. |
| 8 | s4 Naming rules 1-6 (singular concrete nouns; mechanic names unchanged; Depot = structure, Store = capacity; stage names by look; banner rule; "Plate" only an item word) | P | P | P | P | No string is changed in any direction (PT shows "Store", "Cash", "Office", "Overdrive", "Mine", "Details", "Upgrade"). Rule 6: "slot plate" is an art/asset term in B and C briefs, never a player string. |
| 9 | s4 Forbidden in world art: pylons, power lines, cooling towers, grid hardware | P | Pt | P | P | A's gantry uprights are two X-braced lattice masts with a horizontal truss and hanging lamps (CTX-A); a lattice mast pair can read as a transmission portal. It is the stage-3 gantry by brief, so I rate it a judgement call (finding W-08). B and C gantry uprights are plain posts with a truss; no cooling towers or power lines in any look. |
| 10 | s4 Forbidden: roads, gates, exits, vehicles, people, landmarks | P | P | P | P | None seen. A's wall pilaster and B/C's wall pillar are capped posts, not gate frames (A.md T619 S2 resolved). |
| 11 | s5 Ground family `starter-platform`, cool mid-value dusk surface; `floor_2` as field | P* | P | Pt | Pt | *F006 field is `floor_0`/`floor_1` (retired by s5 as a field tone). A deck field Y 0.070, hue 221 (exactly `floor_2`). B empty deck Y 0.107, hue 223 (edge of the 0.045-0.115 band). C empty deck Y 0.149, hue 224 (**above** the band, see W-04). Outer ground: A 0.049, B 0.062, C 0.059 (all in band, hue 222-224). |
| 12 | s6 Deposits are scenery; vein dressing varies by stage only | P | P | P | P | No new deposit kinds. |
| 13 | s9 Ground band Y 0.045-0.115, hue 215-225 | **F** | P | Pt | Pt | Ground outside the deck: A/B/C in band. Playable deck field: A 0.070 P, B 0.107 P (edge), C 0.149 F. F006: field near `floor_0` Y 0.028 or below; surround about Y 0.004. |
| 14 | s9 Sky zenith / horizon haze: Y at most 0.30; haze hue 300-340, S at most 0.15; no sun, moon, stars | **F** | P | P | P | F006 has no sky. A: haze row (160,138,152) Y 0.279, hue 322, S 0.10 (exactly `dusk_sky_1`); top row Y 0.175. B: haze (157,136,150) Y 0.270, hue 320, S 0.10; zenith (86,103,133) Y 0.134, hue 218. C: zenith (79,100,131) Y 0.124, hue 216; haze (158,137,151) Y 0.274, hue 320. No sun, moon or stars in any look. A's sky is stepped, B and C are smooth. |
| 15 | s9 Background silhouette `dusk_far_0` Y 0.04-0.09 | **F** | P | P | P | A (58,67,88) Y 0.056 hue 222; B same; C same plus a darker foot (50,58,77) Y 0.042, in band. F006 has no background. |
| 16 | s9 Lamp (key) `lit_0` hue 42 +/- 12; lamp core at least 6:1 over ground field | n/a | P | **U** | **U** | A: lamp core (255,211,107) Y 0.689, hue 42 and (255,240,176) hue 49; against the A deck field 6.2:1 (matches the WB figure). B: the machine lamp is a small cream unit; the two gantry lamp fixtures are near black (8,10,21) Y 0.003, i.e. unlit in the frame. C: gantry fixtures unlit; the only warm sources are the Smelter glow and small amber machine lamps. No lamp-core mean could be taken cleanly without masks. |
| 17 | s9 Key hue (30-54) only from lamps; fill hue 206-230 | n/a | P | Pt | Pt | A's warm parts are exact palette `lit_*`. B Smelter body (185,131,94) hue 24 and C Smelter glow (255,152,79) hue 25 are **outside 30-54** (single-pixel samples; needs the masked checker). Fill hue in all three: ground 221-224, sky zenith 216-218 (in 206-230). |
| 18 | s9 Void floor: at least 99.5 % of ground, boundary, background and sky pixels at Y 0.028 or more | **F** | P | P | P | CTX frames, outside-deck ground samples: fraction below 0.028 is 0.001 (A, sample region), 0.000 (B), 0.000 (C). F006: the world camera clears to about #090C0E outside the deck (Y 0.004; PT F006-5 shows a black band above and below the deck; PROB-01/PROB-08). Not measured with the real mask; contact shadows and ink are exempt. |
| 19 | s9 Shared-mood rules: warm lights few and local; no mean Y above 0.30 in ground, sky, haze, boundary, background; no bloom as mood device | n/a | P | P | P | No region mean above 0.30 in the samples. No bloom seen. A shows lit amber lamps plus a diamond-shaped sparkle on the lamp sprite (pixel-art flare, not bloom). |
| 20 | s10 Two vocabularies: cosmetic runs thin, own tone, no flow marks, arrows or motion; wall or frame mounted | n/a | P | P | P | A: wall conduit and rail on the wall face (CTX-A). B and C: wall pipe bundle and cable tray on the wall (CTX-B, CTX-C). No arrow, chevron or flow mark on any cosmetic run. **Distinctness from trunks is untestable** because no trunk is drawn (W-01). |
| 21 | s10 rule 1: only trunks end at the depot | n/a | Pt | Pt | Pt | No cosmetic run touches the depot. Each look has a flat deck pad beside the depot (finish-tier patch, W-07). |
| 22 | s10 rule 2: a cosmetic run never connects two machines | P | P | P | P | No pipe, conduit or cable crosses the deck in A, B or C. F006's trunks are functional, not cosmetic, but see W-02. |
| 23 | s10 rule 3: no motion or flow on cosmetic runs | P | P | P | P | Static in the stills; motion evidence not reviewed here (UI/UX and Art own it). |
| 24 | s10 rule 4: cosmetic runs wall or frame mounted, never flat between locations | P | P | P | P | A: drainage channel and guard rail run along the deck edge, not between locations. B and C: same. |
| 25 | s10 rule 5: nothing parallel to a trunk; overhead crossings clearly higher | n/a | n/a | n/a | n/a | Vacuous: no trunk is drawn in A, B, C. F006: nothing else is drawn on the deck near the lanes. |
| 26 | s10 rule 6: one purpose line per decorative element; no element covers a machine, cue, marker or hit area | U | Pt | Pt | Pt | All three briefs carry a purpose table (A: 12 items, B and C: I1-I12). Lines exist and are plausible. Some purpose lines are not what the frame shows (W-06, W-07). No element covers a machine or cue in the CTX frames. PT B-1: top-row indicators overlap neighbouring pads, a UI cue issue, not a decoration issue. F006 props (crates, lamp posts, crate with cross marks) carry no purpose lines (v0.2 did not require them). |
| 27 | s10 rule 7: trace test "Can this be traced from machine X to machine Y?" must be **no** for every pair | **Pt** | P | P | P | See section 3. A, B, C pass, but for the weak reason that **no machine link of any kind is drawn**. F006: a "maybe" (W-02). |
| 28 | s11 Background: anonymous, silhouette only, unlit; no signage, power hardware, vehicles, people, roads, gates; sky a mood band only; never covers a machine or cue | **F** | Pt | P | P | F006: no authored background. A: tall stepped blocks with gabled roofs read as a city skyline (recognisable buildings ban, carried WD finding, accepted by the Art Director, owner may ask for flatter sheds; W-06). B and C: low sawtooth shed rows with small stub stacks: generic industrial mass, unlit, no windows. |
| 29 | s11 Ground beyond the deck is the same `starter-platform` family | P | P | P | P | Outer ground is a darker, flat variant of the deck tone in A, B and C. B and C show vertical tile banding in the outer ground (CTX-B, CTX-C), cosmetic only. |
| 30 | s12 Grouping never follows the production chain; neutral logic only; slab carries no line | P | P | P | P | All three keep the F006 lattice (even distribution). Machine placement in the dense fixture is the pinned seed, not a feed order. No shared slab is drawn. B and C draw separate slot plates, no lines between them. |
| 31 | s13 Stage 1 Open deck legible in dusk | U | U | U | U | No stage-0 capture committed. Briefs derive 1.96:1 (deck over ground) for B and C. My samples: A deck 0.070 over ground 0.049 (1.2:1 by `(Y+0.05)`), B 0.107 over 0.062 (1.4:1), C 0.149 over 0.059 (1.8:1). |
| 32 | s13 Stage 2 Walled yard: wall reads apart from ground and sky at at least 1.3:1 | Pt | P | P | Pt | CELL partial: A wall visible at top and right; B wall panels are mid-value and the wall is almost outside the emuL partial frame; C right-side wall reads, back wall mostly cropped. In the real game (PT): A-1 shows the wall at the top edge; **B-1 and C-1 show no wall** (cropped). Whole-site: all three read as walls. C's own record: wall over ground 1.25 (accepted deviation F3, below the 1.3 target). |
| 33 | s13 Stage 3 Gantry line reads above the yard, against the sky band, not merging with the silhouette | n/a | P | P | P | CTX only: A lit-edge truss against the sky; B and C dark truss with lit top edge. **Outside the real game frame in every look** (PT, run camera). |

## 3. Trace test (SC-007), element by element

Question per element: "Can this be traced from machine X to machine Y?" Answer must be no, on every pair. Method: I examined every visible world element in CTX frames, CELLs and PT frames for a continuous path, pipe, lane, cable or run between two machines, or between a machine and the depot other than a trunk. A look passes an element only if no path exists.

**Headline: no cosmetic element in A, B or C can be traced from machine to machine. The result holds trivially in part, because none of the three draws a trunk or any other machine-to-depot link, so no line exists on the deck at all.**

### 3.1 F006 (baseline, v0.2)

| Visible element | WB origin | Trace result |
|---|---|---|
| Deck of diamond plates (field, pads, lock pads, empty pads) | s1, s5 | No |
| Trunk lanes: one dashed lane per row, one stub per machine, a vertical spine to the depot | s1, OD-2, s10 trunk column | **Maybe** (W-02): each lane passes under several machines, so machine X in a row can be followed along the lane to machine Y in the same row. The WB wording is "one machine per trunk". |
| Depot (platform with crate) | s1, rule 3 | No |
| Ore vein | s1 | No |
| Front fence / low wall (stage 1) | s13 | No |
| Lamp posts at the left edge and crates (top and left) | none in WB v0.2 or v0.3 (no purpose line) | No, but untraceable to a WB rule: props have no recorded purpose (W-10) |
| Black surround | none (the void s9 retires) | No |

### 3.2 A

| Visible element | WB trace | Trace result |
|---|---|---|
| Deck plating, seams, kerb (items 1, 2) | s1, s5, s9 ground; s10 rule 6 | No (seams are short dashes; field seams at 1.15:1 at most) |
| Wall conduit bundle, wall buttress, wall-side walkway and rail (3, 4, 6) | s10 allowed purposes, rule 4 | No: wall-mounted |
| Water tank (5) | s10 tank and container storage | No: boxy grey hopper-shaped unit on legs at the wall; one drop pipe into ground. Shape reads as a hopper more than a tank (minor). |
| Guard rail along the front (7), drainage channel with grate (8) | s10 | No |
| Gantry uprights, truss, two lit lamps (9, 10) | s13 stage 3, s10 | No |
| Depot housing vents and ladder rail (11) | s10, s1 | No |
| Container stack (12), left of the deck, on outer ground | s10 container storage | No |
| Sky, far silhouette | s9, s11 | No |
| Machines, vein | s1 | No |

### 3.3 B

| Visible element | WB trace | Trace result |
|---|---|---|
| Plated deck, slot plates (dark rectangles), slab lip | s1, s5, s9 | No |
| Walkway support posts, handrail, wall pipe bundle, conduit with junction boxes, buttresses (I1, I2, I4, I5, I6) | s10 allowed purposes | No: wall and frame mounted |
| Process-water tank with ladder (I3) | s10 | No |
| Drainage channel (I8), depot detail (I10), machine surroundings (I11) | s10 | No |
| Gantry (I9), two lamp fixtures | s13 | No |
| Boundary silhouette (I12) | s11 | No |
| Finish-tier pad beside the depot | none stated beyond the brief's depot approach line | No for X to Y; see W-07 for the depot-input reading |

### 3.4 C

| Visible element | WB trace | Trace result |
|---|---|---|
| Lit blue deck, slot plates, kerbs | s1, s5, s9 | No |
| I1-I12 as B (walkway posts, rail, tank, wall bundle, buttresses, cable tray, lamps, drain, gantry, depot detail, machine surroundings, silhouette) | s10, s11, s13 | No |
| Finish-tier pad ("steel-rimmed pad laid on the deck grid", `C.md` 19.5 S3) | none beyond the purpose line | No for X to Y; see W-07 |

### 3.5 World-facing text, per look

| Text | WB rule | All looks |
|---|---|---|
| HUD pills (Cash, Store, percent), "Office", "Overdrive Ready/Locked", "Mine", bars | s4 naming rule 2, 3 | Pass, unchanged. Depot = structure, Store = capacity: "Store" is used only for the capacity. |
| Lock glyph with factory level number | s4 rule 5 (banner states level) | Pass, unchanged. |
| Wall, tank, crates, depot, machines | s4 forbidden "signage" | Pass: no lettering drawn in any look. |

## 4. Per-look conformance summary

Approximate tally of the 33 matrix rows in section 2 (rounded by hand from the table, so treat it as a reading aid; the table and section 5 are authoritative). F006 column rows rated "P*" count as P.

| Look | P | Pt | F | U or n/a | Reading |
|---|---|---|---|---|---|
| F006 | 12 | 4 | 6 | 11 | Conforms to v0.2 as shipped. Fails v0.3 mood, void floor, ground band and background by design: it is the migration baseline. Its trunks pass OD-2 only on a lenient reading. |
| A | 22 | 3 | 1 | 7 | Best measured mood match (palette-exact lamps, haze and ground). One fail: no trunk. Partials: skyline reads as buildings, lattice mast read, depot-approach pad. |
| B | 19 | 5 | 1 | 8 | One fail: no trunk. Partials: warm lamps unlit, Smelter hue, depot reads like a machine, deck field at the band edge, no wall in the real game frame. |
| C | 18 | 6 | 1 | 8 | One fail: no trunk. Partials: deck field above the ground band (0.149), warm lamps unlit, Smelter hue, wall 1.25 (accepted), no wall in the real game frame. |

All three directions satisfy the binding SC-007 text taken literally: every decoration has a stated industrial purpose, no element implies machine-to-machine transport, no decoration covers a machine, cue, marker or hit area in the reviewed frames. They satisfy it with a caveat (W-01): the test is also met by drawing nothing between machines.

## 5. Conflicts and gaps

Severity: **Major** = a WB rule or FR in force is not met or not testable for a direction and needs an owner or Art Director decision; **Moderate** = a rule is met only in part or on weak evidence; **Minor** = a judgement call or polish point.

| ID | Sev | Looks | Finding | Evidence | Owner or action |
|---|---|---|---|---|---|
| W-01 | **Major** | A, B, C | **No functional trunk is drawn.** WB s1 and OD-2 say machines send output to the depot along visible trunks, one machine per trunk. A, B and C show nothing between any machine and the depot (CTX, CELL, PT). Consequences: (a) the player cannot see where output goes; (b) the SC-007 trace test and FR-024 "cosmetic visually distinct from trunks" cannot be tested, only vacuously passed; (c) s10 rule 5 (nothing parallel to a trunk) has nothing to bind to. A states it as a known gap with an M3 owner question; B calls it a rig omission; C says it keeps the trunk look but no capture shows it. | `A.md` 9 ("Trunk lanes are not drawn at the dense pitch"), `B.md` 20.7 (WD4), `C.md` 6; CTX-A/B/C | Owner decision at M2 or T639: how trunks are drawn per direction at the dense pitch, and re-run the trace test and the distinctness check on captures that include them. Not a choice between directions: it applies to all three. |
| W-02 | Moderate | F006 | F006 trunks are drawn as one lane per row with a stub per machine, then a spine to the depot. A viewer can follow the lane from one machine to the next in the same row. WB says "one machine per trunk". Reads as a "maybe" on the trace test. Baseline only (shipped under v0.2). Relevant because the replacement must not copy it, and because it shows the trunk form that A, B, C would need to avoid. | CELL `F006-same-emuL-t100-partial.png`, `F006-same-emuP-t100-dense.png` | Informational. Brief writers for the trunk work in W-01 must draw one trunk per machine. |
| W-03 | **Major** | A, B, C | **The real run camera shows little of the boundary and stage content.** Sky, gantry (stage 3), front kerb, most of the wall and the background silhouette lie outside the game frame (41 % of site height). In PT: A-1 shows the wall top and a haze strip behind the HUD; B-1 and C-1 show only deck, with no wall, sky or gantry; the tagged stage-3 look of "a gantry above the yard" cannot be seen in play. The FR-023 "intentional boundary and background replacing the black void" is therefore true in the whole-site rig but not in the player's view, except that no black void appears in PT (the deck fills the frame). | `C.md` 19.5/19.6, `A.md` 9, `playtest-f007-m2.md`; PT A-1, B-1, C-1; CTX note in `context/*.json` | Owner decision at M2 and T639 (already carried). Until decided, s11 and s13 stage-3 ratings hold for the whole-site frame only. |
| W-04 | Moderate | C (B at edge) | **C deck field is above the ground band.** Empty deck sample Y 0.149 (RGB 91,106,148, hue 224) against band 0.045-0.115 (s9), and clearly brighter and more saturated than the outer ground (Y 0.059). B empty deck 0.107, inside the band's upper edge. A 0.070. Whether the deck field counts as "ground" under s9 (the band excludes plates, machines and shadows) is not settled in the WB text; the s5 migration table calls `floor_2` the "field swatch", which suggests the deck field is ground. C's blue key-lit look also reads more saturated than "cool steel blue, mid-value". | CTX-C and `C-proposed-emuL-t100-partial.png` vs CTX-A; own samples | Needs the masked `mood_anchors` checker (WB s14) and a ruling from the World Designer and Art Director on whether the deck field is "ground" for the band. |
| W-05 | Moderate | B, C | **Warm work lights are weak.** In CTX-B and CTX-C the two gantry lamp fixtures are dark housings (B fixture pixel Y 0.003); the only warm accents are the Smelter and small machine lamps. A has two lit amber gantry lamps plus lit machine lamps, and matches `lit_0`/`lit_1` exactly (6.2:1 over field). The "warm-lit" mood word and the "work lights coming on" scene are carried mostly by A in the stills. | CTX-A/B/C; zoomed crops | Art Director to confirm B and C lamp-on states are intended for the stills; if not, mood word s3 is only partly met. |
| W-06 | Moderate | A | **A's skyline reads as a city.** Tall stepped blocks with gabled roof shapes (CTX-A, lamps crop). WB s11 forbids "recognisable buildings"; a generic factory mass is intended. Carried from the T619 World Designer review, accepted by the Art Director as "keep, no windows, no signage, no stacks", owner may request flatter shed blocks at M2. B and C use a low sawtooth shed row with stub stacks, which reads as generic industrial mass. | CTX-A, CTX-B, CTX-C; `A.md` 9 reviews | Owner call at M2 (already open). |
| W-07 | Minor | A, B, C | **Depot-approach pad.** Each look draws a flat framed pad beside the depot (finish-tier patch). Its stated line in C is "Reinforced hardstanding for the depot approach". Read as a route, "approach" and its position between the last machine row and the depot could suggest an input path into the depot, which s10 rule 1 reserves for trunks. It has no ends, no direction, no lines: as drawn it is an area, not a run, and I rate the trace test "no". The brief wording is the risk. | `A-proposed-emuL-t100-partial.png`, `B-...`, `C-...` right of the smelter row | Reword the purpose line (for example "reinforced deck under the finish-tier fittings") in the T639 package. Carried as WD5 / T627 F5. |
| W-08 | Minor | A (and B, C) | A's gantry uprights are two X-braced lattice masts joined by a horizontal truss with hanging lamps; at a glance this can read as a transmission-tower portal (s4 and s11 forbid pylons and power lines). It is the sanctioned stage-3 gantry (s13), and no lines or insulators are drawn. B and C posts are plain, so the risk is smaller. | CTX-A, lamps crop | Art Director to keep the uprights clearly structural; no line or insulator detail. |
| W-09 | Minor | B | **B's depot reads like a machine.** Pale grey box with an oven-door opening and a lamp mast, same tone and material as the machines, and not larger than them (CTX-B). WB rule 3 needs the Depot to be the one central structure; the depot must stay readable as the destination. A's depot is larger and orange-collared; C's is an open bin with a heap. | CTX-B, `B-proposed-emuL-t100-partial.png` | Art Director and UI/UX (hit and recognition); no WB conflict in the strings. |
| W-10 | Minor | F006 | F006 props (supply crates, lamp posts) have no recorded purpose line and cannot be traced to a WB v0.3 rule. They are valid under v0.2. | F006 cells | Informational for the migration record (R22). |
| W-11 | Minor | A | **A's container stack stands outside the left wall on the outer ground, apart from the yard** (CTX-A, left). The purpose line ("stores site spares at the boundary") is plausible. It floats on empty ground and could read as a stray prop or as a second storage point. A depot-sized object off the deck can read as a second depot (s11 "anything that reads as a second depot"). Not near that size, so Minor. | CTX-A | Art Director polish. |
| W-12 | Minor | A, B, C | **Warm key hue of the Smelter.** B body (185,131,94) hue 24 and C glow (255,152,79) hue 25 lie outside the key hue 42 +/- 12. A's Smelter glow uses `lit_0` exactly. One-pixel samples. | CTX-B, CTX-C | Verify with masked checker; Art Director may widen or recolour. |
| W-13 | Minor | all | **Stage 0 (Open deck) has no committed capture**; stage-1 and stage-2 captures exist only as partial (stage 1) and dense (stage 2) fixtures, so stage distinguishability across all three stages cannot be compared side by side. | `comparison/fixtures.json`; briefs reference captures in git-ignored `test-results` | Add a stage-0 capture to the T635 package or accept the stage table as derived. |
| W-14 | Minor | all | **No mood checker.** WB s9 and s14 name `mood_anchors.py`; it does not exist, so every numeric anchor result is a manual sample. | `tools/art-pipeline/metrics/` | The task that builds it must exist before M3 (WB s14 says the Art Director names it). |

## 6. What each look gets right (World view, no ranking)

- **A**: the closest numeric match to the swatches (field Y 0.070 hue 221, haze exactly `dusk_sky_1`, lamps exactly `lit_0`/`lit_1`); legible stage differences (wall, gantry); no forbidden hardware.
- **B**: a smooth dusk sky and low factory shed silhouette; wall-mounted pipe bundle, tank, drain; purpose list complete.
- **C**: the same set as B, with a clearly cool-blue lit deck; stage 3 frame strong in the whole-site view.
- All: no string, name or tagline change; no signage; no vehicles, people, roads or gates; grouping on the lattice; no cosmetic run between machines.

## 7. Verdict (conformance only, no direction choice)

- **SC-007 (binding), literal reading:** met by A, B and C on the reviewed frames. Evidence quality is limited by W-01 (no trunk drawn) and W-03 (run camera crops the site).
- **WB v0.3 mood and background (FR-007a, s9, s11):** met in the whole-site frames by A (with W-06 open), B and C (W-04, W-05, W-12 open). **Not met by F006**, as expected for the baseline.
- **Required before M3 scoring is binding:** W-01 (trunk depiction per direction), W-03 (camera), W-14 (checker), W-04 ruling.
- No WB v0.3 text conflict was found that needs a version change. W-04 may need a one-line WB clarification of whether the deck field is "ground" for the s9 band.
