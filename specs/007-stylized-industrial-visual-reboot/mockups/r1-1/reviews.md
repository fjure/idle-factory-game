# R1.1 critical visual analysis: role reviews (T689)

Date 2026-12-16. Three independent, read-only reviewers. Each was a fresh subagent with an explicit model; none produced or edited any file. Their reports are condensed below, keeping every finding and target value. The parent's synthesis and the decisions it took follow at the end.

**Inputs every reviewer had**: the approved R1 mockup (`mockups/r1/R1-chosen-*.png`, README), the R1 evaluation page `reviews/owner-r1-decision/index.html` with its images, the R1 engine captures in `reviews/comparison-r1/` (emuP partial and dense, phoneP-card partial and dense, phoneL640 at 100 % and 200 %, tabL, emuL) with their layout sidecars, `reviews/rubric-r1/`, `reviews/trials-r1.md`, `reviews/performance-r1.md` §7 and §9, and the owner's T665 decision and R1.1 sections 1–5.

| Role | Model | Verdict |
|---|---|---|
| Art Director | Opus (High) | R1 keeps the right direction; flat materials, saturated trunk bundle and the empty lower third block the rubric. Preference among the variants: **B ≥ A > C**. |
| UI/UX | Sonnet (Medium) | **PASS WITH NOTES** on R1's state cues; the cables, the upgrade cue and the framing need fixing. |
| Game Designer / Product | Sonnet (Medium) | Recommends **A now as the committed R1.1 scope**, with C's cheap presentation-only pieces; B's machine evolution is already FR-027a. |

## 1. Art Director

**R1 against the mockup**
- Colour carries on three things: orange miners, teal assemblers, trunks. The trunks are the problem: up to 8 parallel orange lines at S 0.78–0.79, more saturated and more continuous than the red cue plate (S 0.75).
- The lit deck (Y 0.167) and the press's light-grey crown are almost the same value; the press reads only because of its dark pad.
- Materials: flat ramp steps, no surface response or edge wear. Teal reads as "other paint", not steel (trials 1/4). Iron reads only on the dark smelter stacks. Copper machines and copper trunks share one hue. No concrete anywhere.
- Lighting: keep the warm dusk sky and the backdrop (gantry, skyline, water tower, brick). Machines float: no contact shadow or base occlusion, faint lamp pools, little shading change across a machine.
- Composition: half build-out fills about 30 % of the height; a smelter chimney overlaps the build-here mark above it. Full build-out leaves y 1680–2260 of 2400 empty. Card open: about 160 px of sky and wall above the group against about 60 px below. 640 × 360 at 200 %: the whole factory stays (keep it), materials vanish, cues are the strongest element (right), trunks still compete. tabL: repeated floor rows and the trunk bundle are the weakest frame.
- **Keep**: the large distinct silhouettes (40/40), the dusk backdrop, the plated cues (SC-008 1.0), the dashed build-here pads, the dark pads.

**Ranked R1.1 art fixes with targets**
1. Trunks: matte copper H 20–28°, S 0.30–0.42, V 0.45–0.55; saturation ≤ 0.55 × the red plate, luminance below its fill; dark keyline; 2–3 main lines with short stubs, 3–4 px at phoneP fit. Nothing on the floor more saturated than a cue plate.
2. Materials: steel H 205–215°, S 0.10–0.18, V 0.58–0.70 (≥ 1.3:1 against the deck); iron V 0.25–0.35, S 0.08–0.15, H 15–30°, ±5–8 % value noise; machine copper H 22–28°, S 0.45–0.55, V 0.70–0.80; teal paint S 0.40–0.48 with bare steel at bevels and joints (1–2 px); concrete V 0.55–0.65, 3–5 % noise.
3. Upgrade cue: full 24 pt (`UpgradeSizeRatio` 1.0), light rim about 1.5 pt (≈ #D8DEE8), ≥ 3:1 against pad and steel, slate fill S ≤ 0.25.
4. Grounding: contact blob 0.35–0.45 opacity, offset away from the key light; base AO band about −20 % value; 1 px key-side top-edge highlight +15–20 %.
5. Composition: group ≥ 55 % of the free height in portrait; half build-out ≥ 2.0×; card-open margins within one cell of each other; the lower third needs real content (a loading yard or apron with the depot), not only zoom.
6. Animation phase per slot = hash(slot) × cycle, spread ≥ 0.25 cycle, same-type correlation below 0.5.
7. Beige area → worn hatch at 30–40 % opacity, S ≤ 0.5.
8. Keep smelter chimneys out of the row above, or keep that row's marks clear.
9. Lamp pool +0.03 Y within one cell of a running machine.
10. Deck: 2–3 panel variants and grime at ±4 % value.

**Variants**: all must use the same captures, HUD, cue states and positions, and paint only what the toon ramp, blob shadows, four lamps and sprites can deliver (no bloom, SSAO or PBR). A = fixes 1–10 only (risk: more floor is still empty floor). B = production paths as the 2–3 main runs, a loading yard in the lower third, architecture (risk: clutter, cue competition, goods or steam that cannot be built within budget). C = material targets, depth (foreground framing, haze), warm local light, growth stages, UI in the scene (risk: paints quality the mobile renderer cannot reach; integrated UI can weaken cue contrast). **Preference: A's fixes plus B's lower-third yard and main runs; from C only the haze and contact shadows.**

**Defaults the AD would decide**: cue plates stay the most saturated element (S ≥ 0.70), everything else ≤ 0.55; upgrade plate 24 pt with light rim; steel H 205–215° S ≤ 0.18; iron V ≤ 0.35 without sheen; teal kept as paint with bare edges; contact blob 0.4; phase spread ≥ 0.25 from a slot hash; trunk 3–4 px at fit; deck variants ±4 %; hazard markings 30–40 %; fix the 1 px green seam between ground tiles; fix the card fixture mismatch (card says "Smelter" while an assembler is selected).

## 2. UI/UX

**Per screen** (numbers measured or estimated from the captures and sidecars)
- Full build-out, emuP (2.63 px/pt): red problem plates are the strongest elements (good). Cables: 3–4 parallel saturated orange lines, sharing hue and value with the amber storage-full plates and the miners. About 420 px (160 pt) of empty floor below the platform plus about 250 px of sky; the Mine button floats in the dead zone; about 25 % of the screen height below the factory is world-less. The chevron is about 50 px (19 pt) on a grey plate tonally close to steel, so it reads as scenery, which explains both blind testers missing it.
- Card open, phoneP (2.0 px/pt): framing rect 720 × 745 px; about 115 pt of truss and sky above the group and almost nothing below, so the factory is pushed against the card. The selected machine has only a thin outline while red and amber neighbours stay at full strength; machines about 60 pt wide.
- 640 × 360 at 200 %: world rect 376 × 263 px (1.0 px/pt); the Mine button overlaps the world bottom; the factory about 275 × 160 px; about 100 px of the framing height is empty ground; chevron about 18 px, plates about 24 px; cables touch plates; hit height about 39 pt.

**R1.1 specs**
- Upgrade cue: 24 pt plate like the problem plates, chevron 16 pt with 2 pt stroke; distinct from problem colours; 2 pt rim (dark outer, light inner); ≥ 4.5:1 to the surroundings and ≥ 3:1 to the adjacent machine; one anchor corner per machine that covers no functional detail; at 640 × 360 still 24 pt with ≥ 2 pt clearance between plates.
- Cables: HSV S ≤ 0.45, V ≤ 0.55 (e.g. `#7A5238`), no emissive or specular, luminance ≤ 60 % of the amber or red plates; 2–3 main runs at 2 pt; behind machines and plates. Acceptance: in a luminance-only view no cable pixel is brighter than the darkest problem plate.
- Framing: fit the occupied slots plus the depot into the unobstructed rect, 12 pt margins; move only on build-out change, panel open or close and orientation change, never on a tap or timer; one 350 ms ease-in-out without overshoot, cancelled by player input; after a manual pan or zoom, re-frame only on card open. Card open: fit the selected machine and its neighbours above the card, never zoom out on card open, ≥ 12 pt between the selected machine and the card.
- 640 × 360 exception: document it as an owner decision dated 2026-12-16; test A whole factory visible at 200 % on phoneL640; test B one zoom step gives ≥ 44 pt hit height (layout JSON with `pixelsPerPoint`); test C the zoom cap is reached without a jump or layout break.

**Variants**: A low risk. B: lower-area art can compete with the Mine button and the plates; production paths must not read as a second cable network; lower-area detail ≥ 15 % lower in contrast and saturation than machinery, no warm saturated colour near the Mine button, a solid or scrimmed button background. C is the biggest UI risk: textured panels at 200 % text can overflow, break 44 pt targets and lower text contrast; keep text on flat solid plates at 4.5:1, ornament only on nine-sliced edges, ≥ 44 pt per card row, and show it at 100 %, 200 % and 640 × 360.

**Checks to add to the re-evaluation**: an upgrade-affordance blind test (≥ 6 new participants, "which machines can you improve?", pass ≥ 80 % unprompted, then a tap that succeeds); salience in grayscale and three CVD filters with problem plates ranked first; numeric cable S/V and no cable crossing a plate; camera-jump check including rapid card toggling; card-open framing at 100 % and 200 % for half, full and 640 × 360; SC-006 dead-space re-run; contrast of every plate and of text over lower-area art.

## 3. Game Designer / Product

Wiki cited: `wiki/pages/f007-batch-1-indicators-and-buildout.md`, `f007-plan-overview.md`, `f007-batch-10-m3-direction-decision.md`, `f006-batch-5-world-and-effects.md` (depot fill mapping EMPTY/LOW/HIGH/FULL), `f006-world-presentation-design.md`, `visual-identity-art-direction.md`.

**R1 against the vision**: shapes are distinct, the dusk palette is warm, the world reads as one place (D3 4). It does not satisfy watching yet: a grid of identical pads with machines looping in lockstep (correlation 0.997) reads as a diagram; nothing travels; the cables invite tracing a flow that does not exist. At half build-out (5 machines, 4 build-here pads, 3 locks) growth shows only through the pad count. The empty lower area (35–40 % of the portrait screen) is the largest single cost: it looks unfinished, it is where growth could be shown, and it makes the factory look small.

**R1.1 priority for the player**: 1 composition and camera; 2 state and warning hierarchy (raise the chevron to 24 pt, since the blind test is a gate); 3 liveliness (cheap, highest watch return; stopped-means-still is itself a state cue); 4 technical (a gate, fix before adding visuals); 5 materials (acceptance-critical, polish to the owner; keep teal, add surface response rather than recolouring to pass the test). Cosmetic: the 1 px seam, beige → markings, card-tone details.

**R1.2+ ideas** (effort S/M/L):
- A material flow (L, own feature): the strongest vision lever, but FR-024 forbids implying machine-to-machine transport the simulation does not do; the honest version is machine → depot only. Real chains need the "real conveyors" feature.
- B machine evolution (M, mostly planned): FR-027a already defines 4 stages per machine plus the finish tier (FR-027c); do not open a second B, make the planned stages visibly dramatic.
- C storage fill (S–M, partly F007): F006 already has a depot fill mapping; crates and pallets that grow, tied to the single badge source.
- D growing surroundings (M–L): a scenery ladder from build-out stages and prestige tier; World Bible limits; the first lower-area step belongs to R1.1, the ladder is its own work.
- E industrial UI (L, own feature): the owner already asked for icon-first UI in the next feature; do not mix into F007.
- F subtle rewards (S–M): high value, cheap; a short build-up effect when a stage starts; reduced motion (SC-010).
- G lower-area architecture (M): removes the largest empty zone; overlaps D and R1.1 composition; must stay below the machines and HUD buttons in salience; merge with D.

**Variants**: A lowest risk, matches the acceptance list, contains no R1.2 idea, but stays "a grid with pretty machines". B contains flow (A), F and part of C: most fun to watch, but carries the FR-024 conflict and the largest scope risk. C contains B (existing stages), C, D, G and some E: closest to the owner's words, the only one that answers the empty lower area, highest art volume and review load. **Recommendation: A now, plus C's cheap presentation-only pieces (lower-area content, storage props, rewards); E, the full D ladder and flow later as separate features.**

## 4. Parent synthesis and decisions

1. **All three agree on the R1.1 core**: muted 2–3 main runs, a 24 pt upgrade plate with a light rim, cool steel, dark rough iron, muted copper, teal with bare edges, contact shadows, phase offsets, and a composition that uses the screen. These are variant A and are in every variant. Their target values seed T691–T695 (spec.md, Agent-decided defaults, session 2026-12-16).
2. **The empty lower area is the open question.** A fills it with continued floor and walkway markings, which is honest but still quiet. B puts a loading yard there (AD's preference), C a storage yard, a foreground beam and growth cues (Product's "cheap pieces of C"). This is the owner's choice, and the decision page asks it.
3. **B's belts carry goods only into the depot**, the one transport the simulation really does (FR-024). They replace the cables visually; T692 would keep the cable data and trace test.
4. **C's styled UI is only a hint of idea E** (dark metal and brass on today's HUD). A real E is its own feature (owner Q3, deferred icons).
5. **Findings outside the mockups, logged for the implementers**: the 1 px seam between ground tiles (T691); the card fixture shows "Smelter" while an assembler is selected (capture harness, checked in T697); the smelter chimney overlapping the build-here mark above (T694).
6. **Recommendation on the decision page**: build **A** as R1.1 now and take **B's loading yard** for the lower area, as the one extra the reviewers agree on; keep B's belts with goods and C's growth and UI ideas for R1.2+ after a separate approval.
