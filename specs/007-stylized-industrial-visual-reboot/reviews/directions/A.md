# Direction A brief: Enhanced Pixel Art (T616)

**Status**: Draft brief for owner checkpoint 1 (T639). It is a governing prototype document, not an Art Bible. Nothing in it ships.
**Author lens**: Art Director (author), World Designer lens. The Art Director reviews independently in another session; the author does not review this brief.
**Task**: T616, Issue #812. **Covers**: FR-007, FR-008, FR-020, FR-021; AD-3, TA-9 (`reviews/plan-reviews.md`).
**Governing inputs**: research R04 and its amendment, R13, R10; `reviews/audit-f007.md` section 5 (dispositions for A, including 5.9); `docs/world/world-bible-v0.3.md` (WB) sections 9 to 14; `contracts/art-pipeline-v2.md`; `contracts/look-profile.md`; `docs/art/F004-art-bible-v1.md` (F004 AB).
**World Bible state**: WB v0.3 was approved by the owner on 2026-11-29 (OD7-10, recorded in the batch closeout). This brief is written against its text.
**Provenance**: when assets are produced later, `artBibleVersion: "none (prototype brief)"`, `look: F007-A`, `artDirectionBrief: specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md`. Assets go only to `art-source/f007/prototype/A/` and `Assets/IdleFactory/Art/F007/Prototype/A/`.
**Not in scope here**: the state indicators. Indicator glyphs, anchors and the plated-glyph carrier are look-independent (R10, `contracts/look-profile.md`, T611) and are not redesigned by this brief. A only has to leave their keep-out clear (section 9).

## 1. Intent

Direction A answers the owner's question "is pixel art salvageable?" at a fair level of effort. It keeps a recognizable pixel identity and removes the constraints that the audit names as causes of flat, thin art: 24 art px per cell, 48 colours, one tone per face, a uniform black outline and no light on the machinery.

What the player should see at its best: small, solid machines with a clear job, built from chunky readable parts that carry a real material (steel, copper, brick, teal enamel, concrete), standing on a cool mid-value deck at dusk, with a few warm lamps that are on while the machine works. The image stays crisp: whole art pixels, whole-number zoom, no blur.

## 2. Parameters (the R04 decision, restated as rules)

| Item | Rule for A | Basis |
|---|---|---|
| Density | **D48**: 48 art px per cell (one cell = one world unit), twice D24. Integer scaling only. | R04 |
| Integer zoom | On the emulator class `n_min = ceil(24 x 2.625 / 48 - 0.01) = 2` (derived). It is 1 at the smaller classes. Whether integer zoom levels fit every screen class is a hypothesis, verified in M2. | R04, TA-9 |
| Machine canvas | **160 x 128 art px**, even sizes, whole-pixel pivot (the D48 equivalent of the F006 80 x 64). Footprint and lattice pitch come from layout data (R09, T610); this brief does not fix a pitch. | R04, R09, audit 5.2 |
| Palette | Up to **96 colours** in one prototype palette (section 3). | R04 |
| Shading | Per-material **ramps of 5 to 6 tones**. Highlights and ambient occlusion are hand-placed or render-derived and then quantised to the palette. Light direction stays upper left: lightest on top, mid on left faces, darkest on right and front faces. | R04, F004 AB section 2 |
| Dither | **Ordered dither, limited**: see section 4. | R04 |
| Outline | **Selective outlines**, not a uniform `ink_0` line: see section 4. | R04 |
| Light | The **L2 Light2D** envelope, capped at 12 per screen, palette ramp first and the additive accent second: see section 5. | R04, AD-3 |
| Pipeline | The Blender rig plus the existing pixel pass, re-parameterised for density and palette. A modelled low-poly source with real geometry detail is rendered through the 2:1 orthographic camera at D48, then passes through the pixel pass with the 96-colour palette, the selective-outline pass and the dither pass. Hand touch-up of highlights is allowed and recorded in provenance. Final pixels come only from the headless batch; the Blender MCP is for iteration only after a verified tool call. | R04, R14 |
| Smallest feature | Planning value: 2 art px (hypothesis). A 1 px feature is allowed only for a rim highlight, a spark or a rivet row. The F004 "1 art px at D24" smallest feature becomes 0.5 px of D24 at D48, so the rule is restated here and ratified only if A is taken forward. | audit 5.4 |
| Frame counts | Run loop: **8 frames at 8 fps** (1.0 s loop, one visible beat per loop). A 9th still per machine holds the lamps-off body (section 7). The count is a brief proposal; F004's 6 frames at 8 fps is a baseline limit (spec problem 6) and A's count was not fixed in R04. | R04 (open), audit 5.1 |

## 3. Palette plan (at most 96 colours)

The prototype palette keeps all 48 `F004-palette` 1.0.0 ids unchanged and adds ramp tones. Ids and hex values are provisional; `F007-AB v2.0` would assign them only if A is chosen (WB sections 9 and 14).

| Group | Tones | Note |
|---|---|---|
| Existing F004 ids kept | 48 | ink 2, machine 14, floor 6, resources 8, ui 5, state_cues 6, cvd_safe 7. State-cue and cvd_safe fills are never used in a material ramp; no hazard-yellow or alert-red material may be introduced, because it would read as a state cue. |
| Steel | +2 (6 in the ramp) | `steel_0` to `steel_3` plus two mid tones |
| Copper | +3 (6) | `copper_0` to `copper_2` plus three |
| Teal enamel (Assembler) | +3 (5) | `teal_0`, `teal_1` plus three |
| Brick and furnace liner (Smelter) | +6 (6, new) | Desaturated brown-red, low value. Must stay clearly apart from `warn_0` and `cue_alert`. |
| Concrete (walls, tanks, boundary structure, coping) | +5 (5, new) | Top tone about Y 0.40 for the wall coping (section 10). |
| Ground and plate ramp | +2 (6) | `floor_0` to `floor_2`, `plate_0` to `plate_2` plus two, inside the WB section 9 ground band. `floor_0` is a seam and shadow tone only (WB section 5). |
| Amber lamp falloff | +3 | Baked glow steps between `lit_1`/`lit_0` and `copper_2`, hue 42 +/- 12 (WB key hue). |
| Sky steps | +4 | Between `dusk_sky_0` (zenith) and `dusk_sky_1` (horizon), so the band is a 6-tone ramp. |
| Mood swatches | +3 | `dusk_sky_0` #4f6483, `dusk_sky_1` #a08a98, `dusk_far_0` #3a4358 (WB section 9). They count toward the 96. |
| **Total planned** | **79** | **17 colours in reserve** for M2 tuning. |

Per-sprite budget (planning value, hypothesis): at most 28 colours per machine sprite including outline tones. The palette, alpha 0/255 and outline checks are on for A and are direction-specific in the v2 pipeline (R14). Machine tones sit close to the ground in value (`steel_0` Y 0.055 against `floor_2` Y 0.070), so machines keep their seat from the brighter plates (`plate_1` Y 0.185) and from lit-edge ramp tones, not from outline alone (section 4).

## 4. Shading, selective outline and dither

**Shading.** Each material shades in 5 or 6 hard-edged tones. The top face takes the lightest tones, left faces the middle, right and front faces the darkest. Ambient occlusion is a one-tone step in the nearest darker ramp tone in creases, under overhangs and where parts meet the foundation. Highlights are 1 to 2 px runs on upper-left edges. All of it is quantised to the palette with the deterministic CIELAB tie-break and no error diffusion.

**Selective outline.** The uniform 1 px `ink_0` line of F004 is replaced by these rules:
- Outer silhouette edges on the **shadow side** (right and bottom) carry `ink_0`.
- Outer silhouette edges on the **lit side** (top and left) carry no ink. They are defined by a value step: the edge pixel takes the material's lit rim tone, so the edge differs from what lies behind it by at least the WB stage-legibility step of **1.3:1** (the Art Director's provisional value, WB section 13).
- Interior part separation is by ramp step. Ink lines appear inside a body only where two parts of near-equal value overlap and the step would be less than 1.3:1.
- Moving parts keep ink on all sides while they move, so the part is not lost against the body.

**Dither.** Ordered dither, a fixed 2 x 2 Bayer pattern in sprite space (so it does not swim under pan or zoom), only where all of the following hold:
- the surface is a large flat area of at least 24 x 24 art px (half a cell), such as deck plating, wall faces, tank bodies and the sky band;
- it blends only **adjacent** tones of one ramp;
- it is static: no dither on any frame that animates, so no shimmer between loop frames;
- it is never on a silhouette edge, never within the indicator keep-out, and never on a machine's detail area.

The noise limit is: no more than one dithered transition per surface, and dithered area at most a quarter of a machine's visible body. Decoration is dithered less than machinery (FR-025).

## 5. Light: L2 Light2D, ramp first and then the additive accent (AD-3)

**Order of operations.**
1. **Palette ramp first.** The lamp and its glow are baked into the sprite as palette pixels: `lit_1` lamp core, `lit_0` lamp body, the three amber falloff tones around it. The sprite is complete and correct with no light object present.
2. **Additive Light2D accent second.** One Point Light2D sits on each running machine's lamp and adds a soft warm lift on the machine layer. If it is removed, the look degrades gracefully to step 1, which is why step 1 is not optional.

**Cap and envelope.** At most **12 Point Light2D per screen**, one per running machine (12 locations); no Spot, Freeform or Sprite lights, and one Global Light2D at 1.0 (next paragraph). Exactly one Additive blend style, no Multiply. Shadows, normal maps and volumetrics off. Outer radius at most 1.0 world unit. Intensity at most 1.0, constant, no flicker or pulse (flash rule). Colour `lit_0` or `lit_1` only. Target sorting layer: the machine layer only; floor, plates and the overlay layer (indicators, markers, labels, selection frame) are never lit (F004 AB L-5). One light render texture at the existing scale 0.5. Depot and frame lamps are **baked only** and carry no Light2D, so the 12 stay reserved for machine lamps.

**Mood constraints (WB sections 9 and 14).** Ground, sky, silhouette and boundary sprites are unlit palette sprites in Gamma. Global Light2D stays at 1.0, so unlit tones are unchanged and every contrast figure stays valid. The ground hue stays 206 to 230 because no light touches the ground. Lamp separation (at least 6:1 over `floor_2`; `lit_0` is 6.2 flat) is measured on the final frame outside the glow radius.

**Variant strip and the route the prototype takes.** The audit found that 2D-light shader variants are stripped from the build (`m_Strip2DUnusedVariants = 1`), so a Light2D glow does not render in a build until the strip is relaxed (F004 AB section 2.1 and WB section 14). Two routes exist:
- **Route 1, Light2D with the strip relaxed.** `m_Strip2DUnusedVariants` is set to 0 in the prototype build. A variant delta against the 356 baseline (cap 490) is reported with a written explanation in `performance-m2.md` (AD-3).
- **Route 2, baked lit accents only.** No Light2D; the accent is a baked `lit_0`/`lit_1` sprite layer as in F004 L1, which adds no variant.

**The prototype takes Route 1.** It is the only route that tests R04's decision that A adopts L2. Route 2 is already inside the sprite as step 1 above, so it is the fallback at no extra art cost: if the variant delta, the SetPass count (at most 0.86 per F004 AB budget 8) or the flash measurement fails in M2, A reports its result with the accent turned off and the baked lamp unchanged. The decision (keep Route 1, or drop to Route 2) is **measured in M2** and recorded in `performance-m2.md`; this brief states no result. Changing the strip is a project setting and, in the production case, a minor-version change of the Art Bible (F004 AB section 16); it is confined to the prototype build here.

## 6. Page plan and texture memory (TA-9, R13)

**Format.** RGBA32, point filtering, no mipmaps (R13). Page cap: **1 MiB**, i.e. 512 x 512 RGBA32 = 1,048,576 B. That cap stays strict until the phone passes the M2 re-measurement (R13, QA-11).

**Frames per page.** A 160 x 128 machine frame with 2 px padding fits **9 per 512 x 512 page**, 3 columns by 3 rows: width 3 x 160 + 4 x 2 = 488 px, height 3 x 128 + 4 x 2 = 392 px. A fourth row needs 4 x 128 + 5 x 2 = 522 px, which exceeds 512 (derived). Page use is 9 x 20,480 = 184,320 px of 262,144, about 70 %.

**Page contents (planned).** One machine per page: 8 run-loop frames plus the lamps-off still in the 9th slot, so a machine and its stopped body load together.

| Group | Pages | Content (derived plan, hypothesis until measured) |
|---|---|---|
| Machines, stage 0 | 4 | Miner, Smelter, Press, Assembler: 8 loop frames + lamps-off still each |
| Stage 1 and finish tier 1 | 2 | Stage-1 Miner and one finish-tier-1 variant (FR-027c), one page each |
| Depot | 1 | Depot at about 224 x 160 px, 6 per page: EMPTY, LOW, HIGH, FULL, plus spare |
| Selection, ghost, effects | 1 | Selection frame, build preview, completion effect and one process effect per machine |
| Environment | 2 | Ground period tile, foundations, infrastructure set, boundary and sky strips |
| **Total** | **10** | **10 MiB at 1 MiB per page** (10.49 MB decimal) |

Indicator glyphs are a separate look-independent asset (T611) and are not counted.

**Memory table (X-2; every figure derived, H until the M2 Android build report).** Scope, shared with B and C: 4 machines at stage 0, the depot, the environment, one stage-1 machine, finish tier 1, selection and effects. Indicator glyphs are excluded (look-independent, T611).

| Item | Value |
|---|---|
| Format | RGBA32 (4 B/px) **by choice**: A keeps the crisp point-filtered 96-colour ramps. B's figure relies on ASTC 6x6 (0.444 B/px), so the two are not the same format. |
| Mip policy | None (point filtering) |
| Page cap | 1 MiB per page holds (512 x 512 RGBA32 = 1,048,576 B) |
| **Unlevered** | **10 pages = 10 MiB** (table above) |
| **Levered, lever 1 only** | **9 pages = 9 MiB**: stage-1 and finish-tier changes carried as overlay part sprites on one shared page instead of two full pages (H) |
| **Levered, lever 1 plus content-sized pages** | **about 6.7 MiB** (H): a 9-frame set fits 488 x 392 px = 0.73 MiB, about 70 % of 1 MiB; machines 4 x 0.73, parts 0.73, depot 0.85 (454 x 488 px), selection and effects 0.73, environment 2 x 0.73. Marked H: whether the Sprite Atlas setup allows non-square, non-power-of-two page sizes is unverified. |

The audit's figures for comparison: about 14 MiB at a uniform 4x texel count and about 7.2 MiB if only the machines scale. The F006 budget is 8 MB. The unlevered and lever-1 figures exceed it. The budget decision for A belongs to the Technical Artist and owner at M2 (FR-032).

The levers, in order of preference. Only lever 1 is a real saving in page count; the others depend on the H items noted:
1. **Overlay part sprites** for stage-1 and finish-tier changes (a part is a fraction of a frame): saves one page (10 to 9).
2. **Content-sized pages**, per the table above (H). A 512 x 256 page holds one row of 160 x 128 frames, so only 3 frames; it suits the depot and part sheets, not a 9-frame machine set.
3. A loop of 6 frames saves no page: 6 loop frames plus the lamps-off still are 7 frames, which still needs one page per machine (9-frame capacity). It is not a lever for page count.
4. Fewer foundation variants (small, inside the environment pages).
5. A format change (for example a palette-indexed or 16-bit page) is **not** taken in the prototype, because it adds a shader or loses the 96-colour ramps; it is listed only as an owner-level option.

Memory is reported from the build report per family, by the audit's method.

## 7. Machine purpose sketches (FR-020, FR-021)

These are written sketches of artistic intent. They create no mechanic (FR-021). The four machines differ in silhouette, height profile, proportion, moving part and animation beat; four boxes with different colours do not meet FR-020. Target: silhouette IoU at most 0.70 for every pair and stage, measured at the phone fit-all scale (T618). Heights are approximate art px above the footprint centre line within the 160 x 128 canvas, and must leave the indicator keep-out clear (section 9).

| | **Miner** (extracts) | **Smelter** (applies heat) | **Press** (presses) | **Assembler** (builds with tooling) |
|---|---|---|---|---|
| Silhouette | Low wedge hull sloping up to the rear, with an articulated boom and a spiral drill head projecting forward-left | Wide stepped furnace block with a single tall stack set to one side | A portal: two columns joined by a crossbeam, with a visible gap and a platen hanging in it (the only hollow silhouette) | Compact enclosed cell with a jointed two-segment arm reaching out over a work table and a gear wheel on one flank |
| Height profile | Ascending ramp, front low and rear about 56 px; boom tip about 72 px | Wide low base about 48 px, one stack to about 112 px (the tallest feature of the four) | Symmetric, constant about 96 px at both columns | Low box about 52 px; arm lifts to about 84 px at its peak |
| Proportion | Wide, about 4:3 | Widest, near the full 160 px canvas width, about 3:2 | Narrowest and tallest, about 3:4 | About square, 1:1 |
| Ramps | Steel with copper boom and drill | Brick and furnace liner with steel stack, amber mouth | Steel with copper platen face | Teal enamel with steel arm |
| Moving part | Drill bit (spiral flutes advance) and boom | Furnace-mouth glow and the stack plume | Platen (vertical ram) | Arm (shoulder and elbow), tool tip and gear wheel |
| Animation beat (8 frames, 1 s loop) | The boom lunges forward on frames 2 to 3 and the bit bites; it withdraws on 5 to 6; the flutes advance on every frame | A slow glow swell, one amber ramp step per frame at most; the glow ramp step is small enough to stay under the flash threshold, checked in the composite; the plume rises 6 px per frame and resets | The platen holds at the top (frames 0 to 1), drops (2 to 3), strikes on 4 with a 2-frame dust puff, and rises (5 to 7) | The arm sweeps to the table (frames 0 to 3), the tool tip sparks on 4 and 5, and returns (6 to 7); the gear turns one tooth per frame |
| Purpose it conveys | A drill cutting into ground | A furnace with heat and a flue | A ram pressing into a bed | Tooling placing work on a table |

Rules for all four:
- The lamp stays on and constant in every run-loop frame. The 9th still is the lamps-off body, used for a stopped machine; a paused machine uses the lamps-on frame 0 with the Light2D accent off. Lamps-off is a secondary carrier only: the indicator glyph is the normative carrier (audit 5.1, FR-027b), and the distinction is checked in M2.
- Frame 0 is the lamps-on still and is the reduced-motion form (FR-020, audit 5.9).
- At most 3 light changes per second in the body and accent composite (photosensitivity rule). One strike or spark beat per loop at 8 fps satisfies it, and the figure is checked on the composite including the Light2D accent.
- Sparks and dust are 1 to 2 px runs of `lit_*`/`steel_3` and stay inside the canvas.

## 8. Infrastructure purpose list (FR-023, FR-024, WB section 10)

Every element has one purpose line, is mounted to ground, wall, frame, tank or boundary, and is cut if it has none. Cosmetic runs use their own vocabulary: thinner than the trunk, a different material and tone family from the trunk (the trunk lane is `steel_1` in F006; the exact pairing is confirmed against the T619 trunk art), and no arrows, flow marks, chevrons or motion. Only trunks end at the depot lane. Nothing runs parallel to a trunk; a crossing is allowed only as a clearly higher overhead run with visible clearance. Cosmetic elements carry no lit tones (so they never read as a cue) and are dithered less than machinery (FR-025). They never cover a machine, indicator, marker, selection frame or hit area (FR-026).

**Trace test (SC-007): "Can this be traced from machine X to machine Y?"** The answer must be **no** for every pair.

| # | Element | Purpose line | Mounting and ends | Trace test |
|---|---|---|---|---|
| 1 | Deck-edge kerb | Marks the edge of the working deck and holds the plating | Along the deck rim; no ends at machines | No: runs along the boundary only |
| 2 | Deck-plate seams | Let the plating expand; keep plates from buckling | Short broken dashes, offset, at most 1.15:1 against the field; never a continuous line through a cell centre | No: broken, ends at plate edges; the floor period equals the lattice pitch, so seams stay dashed to avoid reading as lines between locations |
| 3 | Wall conduit bundle | Carries site utilities along the yard wall | Brackets on the wall face; one end at ground, one at the wall top or a tank; thin | No: wall-mounted, never meets two machines |
| 4 | Wall buttress | Braces the yard wall | Against the wall, at intervals | No: part of the wall |
| 5 | Process-water tank on a stand | Stores process water for the whole site | At the boundary, stand on ground; one drop pipe into ground | No: ends at ground |
| 6 | Wall-side walkway and rail | Gives the crew access along the yard wall | Fixed to the wall, above the deck edge; never between locations | No: mounted on the wall |
| 7 | Deck-edge guard rail | Keeps the crew off the edge | Posts on the deck rim; no gates, no exit | No: boundary only |
| 8 | Drainage channel | Takes rain and wash-down water off the deck | In the ground along the boundary, ending at a grate; never between locations | No: runs along the edge |
| 9 | Gantry uprights and truss (stage 3) | Carries the overhead frame above the yard | Uprights stand on the boundary ground; truss spans between uprights | No: frame structure; no run touches a machine except as a support above the yard |
| 10 | Gantry crossbeam lamp (baked) | Lights the yard for the evening shift | On the gantry truss; baked ramp only, no Light2D (section 5) | No: a lamp is not a run |
| 11 | Depot housing vents and a ladder rail | Vents the housing and gives access to its roof | On the depot housing | No: part of the depot; a support, not an input |
| 12 | Container stack | Stores site spares | At the boundary, on ground; shapes clearly unlike the Ore, Bar, Plate and Gear item sprites | No: sits on the ground at the boundary |

Not used: pylons, power lines, signage or lettering, roads, gates, vehicles, people, landmarks, flow marks (WB sections 4 and 10). Grouping, if A uses bays on a shared slab (R09), follows neutral site logic: **even distribution on the lattice, one bay per lattice row**, and never what feeds what (WB section 12). A slab carries no line or run between its machines; each location keeps its own foundation, id, unlock order, a hit area of at least 44 pt and an unambiguous indicator anchor.

## 9. Readability, scale and the UX floors

- **Hierarchy (FR-025).** Machines, depot, indicators, markers and the selection frame carry the highest contrast and the most tone range. Decoration stays in the mid values, low saturation, no lit tones.
- **Indicator keep-out.** Machine bodies leave the per-look indicator keep-out clear (R10, audit 5.2). The keep-out is derived for A at D48 when the first machine is built (T617). The indicator anchor must lie inside the silhouette (pipeline check).
- **Cross-cutting floors, not relaxed by A** (audit 5.9): 44 pt touch target and disjoint hit shapes; 24 pt glyph floor at `n_min` on every class (the standing DEV-2 deviation applies; 640 x 360 at n = 1 has no named deviation); 3:1 glyph-to-plate contrast; 12 pt label cap height; 100 to 200 % text without loss of world framing; every state nameable in a static frame with no colour-only state, shape or glyph first; keyboard and pointer input; reduced motion shows frame 0.
- **Scale.** At n = 2 on the emulator class and n = 1 on smaller classes a machine canvas is 160 art px wide at D48. The Art Director checks, at the phone fit-all scale, that the four silhouettes remain distinct and that no detail rests on a single 1 px feature.
- **UX-7 interaction check** (select the front, back and edge machine in the dense state, open the card, confirm no cue or selection frame is covered): recorded here at T619/T634 as pass or fail. **Status: T619 part passed (2026-12-02), T634 part open.** Front, back and edge at the dense pitch 70 x 46 with `depthSelectsOverlap`, through the layout's depth resolver with the site view bound (`F007ASiteWorldTests.Ux7TheDepthTapSelectsTheFrontMachine...`, PlayMode): the centre of the front body and the overlap strip select the front machine; the part of the back machine that the front one does not cover selects the back machine; a point outside every body, and a point below the front row, select nothing. The site renderers carry no collider, so the site never takes a tap and lies below every machine, cue and frame (sorting layers `WorldBase`/`WorldDeck`, covered by `F007AEnvironmentTests`). D2 (marker icon and touch circle tappable at the dense pitch) is covered by `OverhangTapTests.AMarkerIconStillWins...`; the indicator view is not wired by T619 and the markers `F003-MARKER-*` and badges are not drawn under A yet (known gap). Opening the build or upgrade card from the tap is unchanged application code and was not re-run on a device; the device pass stays with T634.

**T619 review remediation, round 1 (2026-12-03).** Deviations and records for the Art Director, the World Designer and the owner:

- **Site boundary (S1).** The front stays open with the guard rail and the drain; stage 1 "Walled yard" encloses the back and the two sides. The side walls are drawn as one piece per lattice row, flush against the kerb and running from the front corner to the back wall (a thin tiled run of the 20 px side wall rendered as a 4 px sliver in the engine). The rail is front-only; it does not double the side kerb.
- **Wall brace (S2).** The grey slab in the back wall is now a pilaster (24 x 78 art px): lit left edge, dark right edge, a projecting cap that stands above the continuous coping, and a plinth. It cannot read as a gate or exit (WB section 11).
- **Gantry lamps (S3).** The gantry stands behind the back wall over the horizon, so its purpose line now says it lights the back of the yard and the wall from above the wall (no light source is simulated; the ramp is baked).
- **Depot (M2).** The A depot (hopper, orange collar, lit depot lamp at hue 42) is drawn by `DepotLinkView` in depot-only mode at `layout.DepotAnchor`, the margin-band cell on the deck at the right end of the front row; it is no longer confused with the spares containers, which stand outside the left wall. **Deviation for the owner:** the A depot art is 224 x 160 art px (4.67 x 3.33 world units), wider than the F006 depot canvas (3.33 x 3.17), so its right edge overhangs the deck kerb by about 0.9 units. The depot has no tap or hit shape in M2 (the layout uses its rectangle only for the camera fit and the keep-out of the site pieces), so no touch target is affected; the camera-fit and depot tests stay green. Trunk lanes are not drawn at the dense pitch (known gap, owner question for M3).
- **Stopped state in a still frame (S5).** The contract assigns the stopped state to the indicator glyphs (T611 and T617: one glyph per non-running state, `MachineIndicatorView` at the per-look anchor). The stopped capture draws them (an hourglass on every waiting machine); the running capture draws none by design (owner decision R8: the running row is intentionally empty). A running machine under reduced motion equals the normal frame by design: reduced motion holds frame 0.
- **Press overlap at 70 x 46 (S6).** The press frame overlaps its neighbour by a few pixels at the dense pitch. Recorded as an accepted overlap for the Art Director and the owner to sign off; it is T618 machine art and the depth rule already makes the front machine win the tap.
- **Finish tiers (S9).** The bootstrap still reads `FacilityFinishTiers.Default` (1, 3, 6). The authored `FacilityFinishTierSettings` asset is not loaded at runtime because that needs a serialized field on the shipped scene (a scene change through Unity tooling). `F007AEnvironmentTests.TheAuthoredFinishTierThresholdsEqualTheDefaults...` pins the asset to the defaults until the injection follow-up is done.
- **Mood anchors measured on the A capture (M1).** Sky and silhouette now render: the horizon sits one lattice row above the back wall, so the band, the zenith block and the `dusk_far_0` silhouette are in the default frame. Measured on `a-normal-stage2.png` (sRGB, masked): haze two pixels above the silhouette (153, 135, 150): Y 0.262 (limit 0.30), hue 309 (band 300 to 340), saturation 0.08 (limit 0.15). Sky rows left of the gantry: mean Y 0.189, hue 240, below 0.30. Silhouette (58, 67, 88): Y 0.056 (band 0.04 to 0.09), hue 222; contrast against the haze 2.9:1 (stage contrast at least 1.3:1). The zenith swatch `#4f6483` (Y 0.124, hue 216) is the top of the band art and lies above the default frame; the in-frame sky top is the band at Y 0.189. Ground is `#363c4a`, Y 0.045.

**Reviews (T619, commit dbe0fe2c).**

- **World Designer: APPROVE_WITH_CONDITIONS.** Earlier findings 1 to 6 are resolved. One WB section 11 point stays open: the far silhouette's tall stepped blocks read like a city skyline next to the "recognisable buildings" ban. Recorded as an Art Director decision: keep it, since there are no lit windows, signage, stacks or pylons. The owner may ask at checkpoint M2 for lower, flatter shed blocks.
- **Art Director (Technical Artist lens): APPROVE_WITH_CONDITIONS.** Recorded as `reviewedBy` in the ten environment `provenance.json` files.
- **Left-side ore deposit.** It is the F006 `DepositView`, a gameplay element drawn by the real world integration. It is in scope and is not environment art.
- **Carried conditions.** Depot touch target and keep-out to T634; the packed-page report against the 1 MiB ASTC cap; the S9 finish-tier settings injection follow-up (the thresholds are pinned by a test until then).
- **Run camera (T628 finding, owner decision at M2 and T639).** The run camera frames only `layout.Bounds`, which is about 41 % of the site height, so the sky, the gantry and the front kerb are cropped in play for every look. This is not specific to this look; see `C.md` section 19.5.

## 10. Stage legibility at dusk (WB section 13)

All three stages stay distinguishable in the dusk look. Contrast ratios below are derived by this brief from the WB and F004 values with `(L1 + 0.05) / (L2 + 0.05)`, and are verified by measurement in M2.

| Stage | A renders it as | Dusk legibility |
|---|---|---|
| 1 Open deck | Deck plating in the field tone `floor_2` (Y 0.070); machines on `plate_1` foundations (Y 0.185); a deck-edge kerb with a lit `plate_2` rim (Y 0.318) on the upper-left edge and ink on the shadow side; ground beyond the deck in the same ground family | The kerb and foundation tops separate from the field by a ramp step, and the field from the boundary by a distinct tone. No walls, no frame. |
| 2 Walled yard | A concrete wall on the outer margin: face in mid-to-light concrete (Y about 0.11 to 0.16), a lit coping rim of about Y 0.40 along the top (a 2 px rim, with a 1 px ink line under it), buttresses (item 4) and a wall-side walkway | Wall face over ground: a face at Y 0.106 or more gives at least 1.3:1 over the field. Wall top over sky and silhouette: a coping at Y about 0.40 gives about 1.37 over the haze (Y 0.279), 2.6 over the zenith (Y 0.124) and 4.2 over `dusk_far_0` (Y 0.056, (0.40 + 0.05) / (0.056 + 0.05)). The rim is thin, so the boundary-region mean stays at or below 0.30 (WB section 9); the Art Director confirms it with the mood checker. |
| 3 Gantry line | A gantry frame above the yard: uprights and a truss in `steel_0` body with a continuous `steel_2`/`steel_3` lit edge on the upper left, carrying purpose lines 9 and 10 | Frame body `steel_0` (Y 0.055) gives about 1.7:1 over the zenith but about 1.0 over `dusk_far_0`, so the **lit edge is continuous** (`steel_2`, Y 0.29, gives about 3.2:1 over `dusk_far_0`) and the frame does not merge with the background silhouette. |

The background is anonymous flat silhouettes in `dusk_far_0`, unlit, with no lit windows, lamps, signage, power hardware, vehicles, people, landmarks, roads or gates (WB section 11). The sky is a 6-tone band from `dusk_sky_0` to `dusk_sky_1` with ordered dither between steps. There is no sun, moon, stars or bloom. A stage that cannot be told from another in the captures is a finding.

## 11. Mood anchors as A renders them (WB sections 9 and 14)

- Ground: `floor_2` field, band Y 0.045 to 0.115, hue 215 to 225. At least 99.5 % of ground, boundary, background and sky pixels at Y 0.028 or more (`floor_0` is seams and shadows only).
- Warm lights are few and local: machine lamps, the depot lamp and one or two frame lamps; hue 42 +/- 12. Cool fill carries everything else, hue 218 +/- 12.
- Sky zenith and haze per WB section 9; the haze (hue 322) is exempt from the fill tolerance and bounded as the WB says. No mean Y above 0.30 in ground, sky, haze, boundary or background regions.
- Measured on the final frame in sRGB by the planned `mood_anchors` checker. A capture that fails a numeric anchor fails the mood gate for A; the finding is on the render.

## 12. References (FR-007)

**No images are generated by this task.** Reference games and artists inform principles only. Nothing here copies an asset, style or recognizable element of any game, and no game, studio or artist name appears in this brief (AD-10, FR-007). The Art Director's review checklist includes "no recognizable element of a reference game".

### 12.1 Textual reference criteria

| Reference | Criteria |
|---|---|
| Material | Brushed steel plate with bevelled edges and a visible rivet row; cast iron (press columns, drum housings, grating): a heavy matt dark neutral from the steel ramp's `steel_0`/`steel_1` tones, coarse chunky bevels, a mottled 2-tone surface (one dither-free speckle row, no texture noise) and short lit upper-left edge runs, so it reads heavier and rougher than the brighter brushed steel; oxidised copper with a darker patina in recesses; matt furnace brick with joint lines; enamelled teal housings; poured concrete with a pale coping; cast ground plating with broken seams. Each material reads from its 5 to 6 tone ramp alone, with no texture noise. |
| Lighting | Late-afternoon dusk, cool ambient fill from the upper left, warm work lamps few and local; lit sides carry the lightest ramp tones; creases take one darker step. No bloom, no flare, no cast shadows beyond a contact-shadow step in the ramp. |
| Colour | Cool steel-blue ground and fill, hue about 218; warm amber only at lamps and lit mouths, hue about 42; muted brick and copper as the warm materials; teal for one machine; no hazard-yellow or alert-red material. |
| Shape language | Chunky, readable silhouettes; one dominant feature per machine; bevels no smaller than 2 art px; no detail finer than 2 art px. |
| Environment | A neutral working platform: flat deck, anonymous silhouettes, utility runs mounted on walls and frames. No signage, power hardware, vehicles or people. |

### 12.2 Draft concept prompts (not generated)

Each draft is for a later, **separately approved** generation (ComfyUI route R14: owner-approved model, the `gpu` lease, prompts and seeds logged, no reference image). Each resulting image would be labelled **CONCEPT — not in-engine evidence** and approved or corrected by the Art Director before use.

Concept C-A1 (Miner). **CONCEPT — not in-engine evidence**. Seed 7616001.
```text
pixel art, isometric 2:1 orthographic view, a compact industrial ore extractor on a steel deck plate, low wedge hull rising toward the back, an articulated boom with a spiral drill bit at the front, cool steel-blue and muted copper materials, one warm amber work lamp, late afternoon dusk light from the upper left, selective dark outline on the shadow side only, five tone shading ramps, plain blue-grey ground, clean readable silhouette, no lettering
```

Concept C-A2 (Smelter). **CONCEPT — not in-engine evidence**. Seed 7616002.
```text
pixel art, isometric 2:1 orthographic view, a wide stepped industrial furnace block with one tall stack set to one side, desaturated brick and steel materials, a glowing amber furnace mouth, late afternoon dusk light from the upper left, selective dark outline on the shadow side only, five tone shading ramps, plain blue-grey ground, clean readable silhouette, no lettering
```

Concept C-A3 (Press). **CONCEPT — not in-engine evidence**. Seed 7616003.
```text
pixel art, isometric 2:1 orthographic view, an industrial press shaped as a portal with two steel columns and a crossbeam, a copper-faced platen hanging in the gap, one warm amber work lamp, late afternoon dusk light from the upper left, selective dark outline on the shadow side only, five tone shading ramps, plain blue-grey ground, clean readable silhouette, no lettering
```

Concept C-A4 (Assembler). **CONCEPT — not in-engine evidence**. Seed 7616004.
```text
pixel art, isometric 2:1 orthographic view, a compact teal enamelled assembly cell with a jointed two segment steel arm reaching over a work table and a small gear wheel on one flank, one warm amber work lamp, late afternoon dusk light from the upper left, selective dark outline on the shadow side only, five tone shading ramps, plain blue-grey ground, clean readable silhouette, no lettering
```

Concept C-A5 (Open deck and depot). **CONCEPT — not in-engine evidence**. Seed 7616005.
```text
pixel art, isometric 2:1 orthographic view, a flat industrial working deck of cool blue-grey plating with broken seams, a central depot with a hopper and a copper collar, four small machines on bright foundation plates, a few warm amber work lamps, dusk sky band from blue to muted mauve haze, flat distant silhouettes, ordered dither on the sky and ground, no lettering
```

Concept C-A6 (Walled yard and gantry). **CONCEPT — not in-engine evidence**. Seed 7616006.
```text
pixel art, isometric 2:1 orthographic view, an industrial yard enclosed by a concrete wall with a pale coping and buttresses, a wall-side walkway, a steel gantry frame above the yard with a lit upper-left edge, a water tank on a stand at the boundary, a few warm amber work lamps, dusk sky band from blue to muted mauve haze, flat distant silhouettes, no lettering
```

### 12.3 Prompt lint record (AD-10)

Command, run from `tools/art-pipeline` with the committed `art_pipeline.checks_v2.check_prompt_lint` and `prompt-denylist.json`, on the six prompts above and their seeds:

```text
cd tools/art-pipeline && PYTHONPATH=. uv run python <scratch>/lint_a.py ../../specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md
# for each prompt block: check_prompt_lint({"prompt": <text>, "seed": <int>}) from art_pipeline.checks_v2
```

Result: 6 of 6 prompts PASS (seeds 7616001 to 7616006; no denylist term, prompt and seed logged, no reference-image node). A separate case-insensitive scan of the whole brief for every term in `prompt-denylist.json` finds none.

## 13. Traceability

| Item | Where covered |
|---|---|
| R04 Density D48, `n_min` 2, integer zoom | Section 2 |
| R04 Palette up to 96 colours, ramps of 5 to 6 tones | Sections 2, 3 |
| R04 Shading, highlights and AO quantised, dither on large flat areas only | Sections 2, 4 |
| R04 Selective outlines | Section 4 |
| R04 Light: L2 adopted | Section 5 |
| R04 Pipeline: Blender rig plus pixel pass re-parameterised | Section 2 |
| R04 Known cost: 4x texels, 9 frames per page | Section 6 |
| AD-3: Light2D cap (12), palette ramp first then additive accent, variant delta in `performance-m2.md`, strip route | Section 5 |
| TA-9: 9 frames per 512 page with padding 2, `n_min` text fixed | Sections 2, 6 |
| T616 D48, at most 96 colours, 5 to 6 tone ramps, selective outlines, limited ordered dither | Sections 2, 3, 4 |
| T616 L2 capped at 12, ramp first then additive accent | Section 5 |
| T616 page plan, 9 frames per 512 page | Section 6 |
| T616 material, lighting and colour references; concepts labelled; prompt lint | Section 12 |
| T616 machine purpose sketches | Section 7 |
| T616 infrastructure purpose list and trace test | Section 8 |
| T616 stage legibility | Section 10 |
| FR-007 brief with material, lighting and colour references; concepts not in-engine evidence; no copied elements | Section 12 |
| FR-008 full-parity content (machines, depot, floor and surroundings, infrastructure, states, animation, selection, lighting) | Sections 5 to 10 and the page plan in section 6 |
| FR-020 distinct silhouettes, heights, proportions, animation | Section 7 |
| FR-021 industrial purpose per machine | Section 7 |
| FR-023 to FR-025 environment, infrastructure and hierarchy | Sections 8, 9, 10 |
| Audit 5.9 UX floors; audit finding on stripped 2D-light variants; audit memory figures | Sections 5, 6, 9 |
| WB sections 9, 11, 12, 13, 14 | Sections 3, 5, 8, 10, 11 |
| R13 page cap and A format | Section 6 |
| UX-7 check | Section 9 (not run) |

## 14. Open questions for owner checkpoint 1 (T639)

1. Texture budget for A: the planned 10 pages (about 10 MiB) exceed 8 MB. Should M2 measure against the current budget with the levers of section 6, or against a stated higher figure?
2. Light route: confirm that the prototype build may relax `m_Strip2DUnusedVariants` to 0 (Route 1), with Route 2 as the fallback if M2 measurements fail.
3. The provisional palette ids, the per-sprite maximum of 28 colours and the 8-frame loop are brief proposals, ratified only if A is taken forward.
4. The concept images in 12.2 need a separate generation approval (model, `gpu` lease, output path).

### 14.1 Owner answers at checkpoint 1 (T639, 2026-11-29)

Recorded verbatim in [owner-checkpoints.md](../owner-checkpoints.md). Verdict: "Adjust", namely "Just apply my answers". These answers now govern this brief.

1. Texture budget: M2 measures A against **16 MB**, not 8 MB. Section 6's levers stay in the plan, and the levered and unlevered figures are both reported. The production budget is decided later from the M2 measurements.
2. Light route: **Route 1 is approved** for the A prototype build only. Route 2 is the fallback if the M2 measurements fail.
3. Unchanged: the provisional palette ids, the 28-colour maximum and the 8-frame loop are ratified only if A is taken forward.
4. Concept images: a ComfyUI run of the 12.2 prompts is **approved in principle**. The model, the download, the output path and the `gpu` lease are confirmed with the owner before generation.
5. The clay-frame diagnostic tag ("model flaw versus render flaw", C brief §7) also applies to A's decision records. It is diagnostic only and does not affect any score.
