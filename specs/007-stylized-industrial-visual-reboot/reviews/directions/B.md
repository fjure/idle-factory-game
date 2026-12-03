# Direction B brief: Stylized 3D-to-2D (T620)

**Status**: draft for Art Director independent review and owner checkpoint 1 (T639). **Version**: `B-brief 0.1`.
**Authors**: Art Director (author), World Designer lens. **Reviewer**: another Art Director session, independent; the author never reviews this brief.
**Nature of this document**: a governing prototype brief for the F007 M2 prototype of Direction B, not an Art Bible. Nothing here ships. Production art is governed only by `F007-AB v2.0` or later (R22). Provenance of every prototype asset made from this brief carries `artBibleVersion: "none (prototype brief)"`.
**Scope of this file**: Direction B described on its own terms, at its best. It states B's rules, numbers and open questions; it does not rank B against other directions (the comparison is M2 evidence and the owner's call at T639).
**World Bible**: v0.3 draft; OD7-10 (World Bible v0.3) was approved by the owner on 2026-11-29. Section references below are to v0.3.
**Binding inputs** (read once, cited by section): research R05 and its amendments, R10, R12, R13, R14; spec FR-007, FR-008, FR-020 to FR-025, US2; `reviews/plan-reviews.md` (AD-9, AD-10, TA-1 to TA-8); `reviews/audit-f007.md` section 5 (B column) and 5.9; `reviews/page-cap-astc.md` (T614); `contracts/art-pipeline-v2.md`; `contracts/look-profile.md`; `docs/world/world-bible-v0.3.md` sections 9, 10, 13, 14; `tools/art-pipeline/README-v2.md`; F004 Art Bible v1 (baseline only).
**Evidence tags used below**: `E-def` is a definition, a derived arithmetic or a recorded decision; `E-meas` is measured in a record; `H` is a hypothesis to be measured in M2.

---

## 1. Intent

Direction B renders **detailed stylized 3D machine models offline into high-resolution sprites** and plays them inside the existing sprite presentation architecture (URP 2D renderer, `PresentationAnimationClock`, the F006 world views). Material depth, ambient occlusion, edge wear and layered lighting are paid for once, in Blender, and cost nothing at runtime beyond texture memory and a few extra sprite renderers. The projection (orthographic 2:1 isometric), the camera and the sprite sorting are unchanged, so the machines read exactly where the F006 machines sat, only richer.

What B offers at its best:

- **Material honesty.** Cast steel, painted plate, copper, concrete and grating each read as their material from their own value structure: a bevel highlight, a painted-edge wear pattern and an occlusion crease, not from a single flat tone per face (spec problem 4).
- **Visible process.** Every machine has one moving assembly that explains its job, rendered as its own overlay sprite so the loop stays cheap (section 7).
- **Soft, believable grounding.** A separate soft shadow sprite blends across neighbouring locations, so a dense factory reads as one site rather than twelve stickers (section 5).
- **Light that belongs to the machine.** Lamps and furnace glow are an emissive mask driven by state: a stopped machine's lights are off without re-rendering the body (section 6, FR-027).

Parity (FR-008): B delivers a detailed Miner, Smelter, Press, Assembler and Depot; a coherent floor and surroundings; infrastructure that organises the site; recognisable production states; at least one animated process; one selected machine with its existing UI; and its own lighting, shading and atmosphere. Sections 9 to 12 cover these.

---

## 2. Rig, renderer and lighting (R05 Rig, Renderer; AD-9; TA-6)

| Item | Brief B rule | Basis |
|---|---|---|
| Rig | `tools/art-pipeline/blender/rig-v3.blend`, derived from `rig-v2.blend` with the **same camera**; projection unchanged. The sha256 of the rig is recorded in every provenance file. | E-def: R05, contracts/art-pipeline-v2.md; the rig exists from T613 |
| Renderer | Blender 5.2.1 LTS, Cycles on the CPU, fixed seed, no animated seed, adaptive sampling off. Ambient occlusion and contact shadows come from the path tracer, not from a post effect. | E-def: README-v2 pinned values (TA-6) |
| Denoiser | Off by default. The sample count per asset is raised above the README default of 16 until the noise metric of T621 passes; the value is recorded per asset. | H: 16 spp is too noisy without a denoiser for soft AO and shadows; the figure is set at T621 |
| View transform | **Standard** for every pass. No Filmic, AgX or ACES in shipped renders (section 6.3 for the one-asset AgX comparison). | E-def: R05, AD-9, WB v0.3 section 14 (B condition) |
| Light set | A **neutral-cool key** from the **upper left** (the F004 key direction, kept so every machine and prop is lit from the same side), a cool fill, and a neutral-cool rim for silhouette separation. **No warm directional light**: warm hue comes only from lamps and the emissive mask (WB v0.3 section 9). The three lights are parented to the camera as in `rig-v3`. | E-def: R05; direction stated here because R05 does not state it (audit 5.1, "Light direction") |
| Light retune for the shared mood | The README values (warm key (1.0, 0.72, 0.45), energy 2.2; fill 0.5; rim 1.0; world strength 0.25) are assumptions to retune after World Bible v0.3, and the warm key and warm rim are **replaced** by neutral-cool lights of the same direction. The retune follows section 8, whose measured condition is the acceptance test. | E-def: README-v2 "Assumptions (to retune after T607)"; WB v0.3 section 9 |

**Lighting conformance.** `rig-v3` departs from Art Bible v1 lighting rule B (single key, hard terminator) on purpose. It becomes authoritative only through Art Bible v2 and T639. Until then no asset rendered with it is a production asset (README-v2 N2).

---

## 3. Resolution, canvas and filtering (R05 Resolution, Canvas; TA-2)

- **128 px per world unit** at 1x. One world unit equals 24 F006 art px, so the scale from the F006 art grid is 128 / 24 = 5.33. E-def: R05.
- **Canvas**: the F006 machine canvas of 80 x 64 art px becomes **about 427 x 341 px** per frame (426.7 x 341.3, derived). One frame is 145,607 px. The manifest records the true canvas per machine; the figure is the planning size, not a cap, and a taller body may enlarge its own canvas (FR-022).
- **On the reference phone** the F006 location plate is about 210 device px wide. A machine at the denser pitch covers roughly 260 to 320 device px, so a 128 px per unit frame is displayed near 1:1, and mildly upscaled on a tablet or when zoomed in. H: R05 derivation; M2 compares 128 against 192 on the phone (section 14).
- **Filtering**: bilinear. Mipmaps are decided by measurement (section 13, lever L6): the M2 import default is mips off (README-v2 N4), with at most one or two limited mip levels if shimmer appears at the phone fit-all scale. Edges are dilated or premultiplied; atlas padding is at least 2^(mip levels) px (TA-7); sprite meshes are **tight**, and overdraw is measured.
- **Pivot and alignment** (TA-4): beauty, shadow and emissive passes are trimmed to the **union bounding box** with **one shared pivot**. The pivot is a fraction of the canvas (origin bottom-left, as the importer reads it). Where a pass is stored at a lower texture resolution (sections 5 and 6), it keeps the same canvas rectangle and the same pivot, and only its pixels per unit differ.
- **Position of the tallest feature.** A taller body overhangs its footprint (FR-022). Selection resolves by depth, front row first, on the layout-owned body envelope, not on art pixels (look-profile rule 7); the registered hit shapes stay disjoint and at least 44 pt. Art may exceed the cell; the selection frame, the indicator and the markers stay fully visible.

---

## 4. Materials (R05 Materials; WB v0.3 section 9)

**Stylized PBR**, deliberately not photoreal: a small authored material set per machine, with value structure that survives minification.

| Layer | Content |
|---|---|
| Base colour | Albedo anchors come from the F004 palette ids by hue and value family: `steel_0` to `steel_3` for structure, `copper_0` to `copper_2` for pipework and bearings, `teal_0` and `teal_1` for the Assembler body, `dim_0` and `dim_1` for crevice tones. The render is **not** palette-quantised (no palette cap check for B, contracts/art-pipeline-v2.md), but no hue is introduced that has no family here. |
| Roughness | Three bands only: polished wear surfaces, painted plate, cast or concrete. A larger roughness variation reads as noise at phone size. |
| Edge wear | A **curvature mask** lifts edges to bare metal and dims crevices. Wear sits where hands, tools and moving parts touch, not uniformly. |
| Ambient occlusion | Cycles AO, baked into the beauty render. Occlusion darkens crevices and the gap between a machine and its plate; it never darkens a whole face to black. |
| Hand-painted accents | Authored decals and paint breaks (stencilled bands, bolt rows, panel seams) placed by hand. They stay within the machine's hue family and carry no text, no logo and no signage. |
| Procedural or generated tileables | Procedural in Blender by default. ComfyUI (Z-Image-Turbo, Apache-2.0) may produce tileable material textures under R14, with prompt and seed logged and the Art Director correcting or approving each (section 16). |

**Cast iron.** Cast iron in B reads through value and surface, not a hue: a matte, slightly rough, dark-mid grey-blue body (steel family `steel_0` to `steel_1`) with a soft bevel highlight, few bolt heads and a faint casting-skin texture. It is drawn heavier and darker than painted plate and without paint wear, so it sits beside steel (lighter, painted, edge-worn), copper (warm, smooth pipework) and concrete (cool light grey, pitted, panel seams) as four distinct material reads.

**Noise limits (Art Director).** At the phone fit-all scale the four machines must read as four silhouettes first and as materials second. A surface detail whose contrast against its neighbour is below roughly 1.1:1 is cut at that scale; edge wear lives on edges and does not cover faces. Decals stay at one visual weight (no decal competes with the indicator housing).

**Shape language.** Chamfered and bevelled blocks, plate-and-bolt construction, honest structural members; rounded forms only where the process needs them (a crucible, a hood, a drill head). No cartoon exaggeration, no photoreal grime.

---

## 5. Shadows (R05 Shadows; TA-5)

- **A separate soft-alpha shadow sprite per machine**, so shadows from neighbouring locations can blend instead of clipping at a cell edge.
- **Render**: the shadow pass uses the key light only, world off, a shadow-catcher plane and the subject as a holdout (README-v2). The shadow is a low-frequency image, so it is rendered and stored at **half resolution** (64 px per world unit) and upscaled bilinearly at runtime.
- **Format**: **R8 (or A8)**, uncompressed, or ASTC 4x4. ASTC 6x6 is not used for shadows because it bands soft gradients (TA-5).
- **Blend**: a **multiply** blend on its own sorting layer **under** the neighbouring bodies. The multiply colour is a cool shadow tint (hue about 218, the fill hue), a material constant, so shadows never warm the ground. The R8 value only supplies strength.
- **Strength cap**: shadow strength is capped so a shadow on the ground field (`floor_2`, Y 0.070) stays at Y 0.032 or more (about 0.30 maximum strength in a gamma multiply, derived: 0.070 x 0.7^2.2). Deeper tones inside a contact shadow are exempt from the void-floor rule (WB v0.3 section 9), and the cap keeps the shadow readable as shadow, not as a hole. H: measured in M2 with the mood-anchor checker.
- **Change against the bible.** Art Bible v1 sections 6.2, 6.3 and 7 forbid a baked cast shadow (audit 5.1, row "Shadows, normal maps, volumetrics", coded X for B). B relaxes it deliberately; the shadow sprite is a separate asset, never part of the body.
- **Exclusions**: the shadow sprite is excluded from the silhouette IoU input and from the indicator contrast measurement, like badges (audit 5.5, "Uniqueness").
- **Cost** (TA-5): the multiply material and the extra renderer enter the SetPass and renderer-count estimate, not only the memory estimate (section 13.5).

---

## 6. Emissive light and view transform (R05 State light; AD-9; FR-027)

### 6.1 Emissive mask, no bloom

- One **emissive mask sprite per machine** (lamps, furnace mouth, status lamp housing glow). **Additive blend**, own sorting layer above the body.
- The beauty render shows every lamp **unlit** (dark glass, cold furnace mouth). All light comes from the mask, so there is no double counting and "lights off" is the true beauty image.
- **Colour**: the mask holds only the palette emissive ramp `lit_0` #ffd36b (Y 0.689, hue 42) to `lit_1` #fff0b0 (Y 0.867, lamp core), at an intensity at or below 1.0, so additive blending over a body cannot push the hue out of the key band (30 to 54 degrees) or clip a lamp to white. Runtime state tint: running 1.0, paused dimmed, stopped 0 (R10).
- **Glow without bloom.** Any halo is **in the mask itself**: a short soft falloff baked around the lamp, no larger than the lamp housing plus one half cell. There is no post-processing bloom, no lens flare and no Blender glare node (WB v0.3 section 9: no bloom as a mood device).
- **Static vs animated mask.** Lamps sit on non-moving parts, so the mask is mostly **one still per machine**; breathing of a furnace glow is a smooth runtime intensity change on the shared clock with an amplitude small enough to satisfy the flash rule. Only the Smelter may carry a short emissive strip (pour glow). Section 13 counts them.
- **Flash**: the composite of body plus emissive is measured by the flash check, at most 3 per second (FR-020 photosensitivity rule carried by the constitution). No flicker.
- **Reduced motion**: frame 0 and a static mask state; stopped lights off is a secondary carrier only, the indicator glyph is the normative carrier (UX-2, FR-027b).

### 6.2 Standard view transform

Standard is kept so colours stay predictable across families and so that `lit_0` keeps its Y and hue (WB v0.3 section 14, B condition). Light reaches the screen only through the emissive mask, not through a tone curve. WB v0.3 measures Y and hue on the final frame in sRGB, after the view transform and any grade.

### 6.3 One-asset AgX comparison (AD-9)

- **Asset**: one machine, frame 0 beauty only (the Miner of T621), rendered twice with identical parameters except `viewTransform: Standard` and `viewTransform: AgX`. README-v2 allows `AgX` on the `beauty` pass only, as the recorded comparison.
- **Record**: Y and hue of the lamp core and of a mid-grey plate patch, share of channels clipped above 0.98, and a side-by-side image, in `art-source/f007/prototype/B/comparison/`.
- **Effect**: none on the route. The comparison is a recorded parameter; Standard stays; the AgX render is never imported into Unity and never shipped. Provenance records both transforms.

---

## 7. Animation (R05 Animation; R12; FR-021)

- **12 to 16 frames per loop**, planned at **14**, played on the shared `PresentationAnimationClock` (frame = floor(t x fps) mod n). The loop is one machine process cycle.
- **fps** per machine stays within the F006 per-family pace cap (Assembler at 8 fps or below); the flash check covers body plus emissive.
- **Moving parts as overlay sprites.** The body is rendered once as a **static base**; the moving assembly (drill head with its boom, ladle and hatch, press ram, assembler arm) is rendered as its own overlay strip on a **small canvas**. A loop then costs one full still plus 14 small frames instead of 14 full frames (section 13, lever L3).
- **Occluders.** Where a moving part passes behind a fixed element (a drill head behind the front plate, a ram behind a frame post), a small static **front occluder** sprite is drawn above the overlay. It is one still per machine, counted in section 13.
- **Reduced motion**: every machine holds **frame 0**, chosen as the pose that best reads the machine's job (section 9). **Frame 0 is authored on purpose**, not whatever the loop starts on.
- **Effects** (dust, sparks, steam) use the existing `EffectPool` on the shared clock and are not baked into frames.
- **Stage and finish layers** are part layers on the base loop where feasible (section 12, section 13.6).

---

## 8. Dusk mood in B (WB v0.3 section 9; AD-2)

B bakes the shared dusk mood: quiet, methodical, steady, industrious, warm-lit; a cool, mid-value surrounding with a few warm work lights. The anchors apply to every M2 capture, measured in sRGB on the final frame (checker named in WB v0.3 section 14).

| Anchor | B's rule |
|---|---|
| Ground band | Ground pixels (not plates, machines or shadows) have mean Y 0.045 to 0.115, hue 215 to 225. The key is neutral-cool for ground and machines alike (section 2). **Measured condition**: on every M2 capture, ground mean hue 215 to 225 (never outside 206 to 230) and mean Y within the band, and **outside lamp glow no region has mean hue in the key band 30 to 54** (warm light is few and local: lamps only). H: if one light set cannot hold both ground hue and machine-face value, **light linking** (key linked per collection) or a **ground-only light set** from a second parameter file is used; decided in M2 by this measurement. |
| Key hue | The warm amber key hue (42, tolerance 12) comes from **lamps** and the emissive mask only, not from a directional light. A directional key must not push ground hue outside 206 to 230. |
| Fill hue | Cool steel blue, 218 plus or minus 12, carries ground, sky zenith and ambient. |
| Lamp separation | Lamp core over ground field at least 6:1 measured outside the glow radius (`lit_0` over `floor_2` is 6.2 flat; the baked halo must not raise the ground reading used for the ratio). |
| Void floor | At least 99.5 % of ground, boundary, background and sky pixels at Y 0.028 or more. **Ambient fill keeps ground at or above Y 0.028 outside contact shadows** (WB v0.3 section 14, B condition). Shadows follow section 5. |
| Sky and background | Boundary art follows WB v0.3 section 11 (flat silhouettes at `dusk_far_0`, no lit windows, no lamps, no power lines, no signage); the sky is a cool zenith to a muted warm haze, never brighter than Y 0.30. |
| No bloom | See section 6. |

---

## 9. Machines: purpose sketches (FR-020, FR-021, FR-008)

Each machine communicates its purpose by what it **does**, per the spec's artistic guidance (Miner extracts, Smelter applies heat, Press presses with a moving assembly, Assembler builds with tooling or arms). These are art directions, **not mechanics**; they add no input, output, timing or link. Heights are given in units of the Miner's body height `H` (a relative scale, not a gameplay number).

### 9.1 Sketch table

| | Miner | Smelter | Press | Assembler |
|---|---|---|---|---|
| **Purpose (FR-021)** | Extracts: a rock-drill rig biting into the ore vein at its front | Applies heat: a furnace that is charged and tapped | Presses with a moving assembly: a ram descends on a bed plate | Builds with tooling: a jointed arm works a workpiece on a turntable |
| **Silhouette** | **Wedge**: a long, low ramp-shaped body rising toward the rear with a slanted boom and a drill head angled forward-down; reads as a diagonal | **Block and chimney**: a wide squat furnace mass with one tall **off-centre stack** at the rear; reads as a plateau with a single spike | **Portal**: two tall posts and a crown over a narrow open throat; reads as an upright frame with a **hole** through it | **Platform and arm**: a wide, low toothed turntable base with a jointed arm folding over it; reads as a flat base with an angular reach |
| **Height profile** | Ramp, about 0.35 H at the front rising to 1.0 H at the boom mast; no tall vertical | Plateau at about 0.8 H, one stack to about 1.6 H | Two verticals at about 1.5 H joined by a crown; lower bed plate | Low base at about 0.5 H; arm peaks at about 1.2 H on one side only |
| **Proportion** | Long and narrow along one isometric axis | Square and heavy, near-equal width and depth | Narrow and tall | Wide and low, spread sideways by the arm |
| **Moving part (overlay)** | Drill head with its feed boom plunging and retracting | Hatch shutter plus a ladle arm tilting over the mould | Ram and its stem descending | Arm with tool tip sweeping over the workpiece |
| **Animation beat (14 frames, planned)** | Feed down 7, dwell 2, retract 5: a slow bite, fast release | Charge (hatch lifts) 3, heat dwell 5 (glow swells, body still), tap (ladle swings and pours) 4, rest 2 | Lift and anticipate 2, strike 2, dwell 2, return 6, pause 2: slow up, fast down | Reach 5, work 4, return 5: smooth arc out, short touch, arc back |
| **Frame 0 (reduced motion)** | Drill lowered at the vein | Ladle over the mould, mouth lit when running | Ram raised over the bed plate | Arm over the workpiece |
| **Overlay canvas (planned)** | 192 x 208 px | 128 x 176 px | 176 x 192 px | 240 x 208 px |
| **Colour (secondary only)** | Steel with copper-oxide accents | Dark steel with copper furnace body, warm mouth glow | Light steel with a copper cylinder | Teal body with steel arm |
| **Surroundings** | Loose rock apron and a low kerb at the front | Scorched deck decal and a heat-shield panel | Bed-plate pad and a guard rail | Service stand and at most one work lamp |

### 9.2 Distinctness (FR-020)

Four similar boxes with different colours do not meet FR-020. B meets it through four **different silhouette types** (wedge, plateau with spike, portal with hole, flat base with reach), four **height profiles** and four **animation rhythms** (slow bite, swelling heat, slow lift with a fast strike, smooth arc). The checks:

1. **Silhouette IoU**, bodies only (shadow, emissive, indicator and effects excluded), at the phone fit-all scale, **at most 0.70 for every pair and every stage** (Art Bible 6.5 owner decision; measured against the new bodies, H). Prototype aim: 0.60 or less.
2. **Grayscale squint test** by the Art Director: the four are named from silhouette alone with colour removed.
3. **Animation distinctness**: the four loops are told apart from motion alone, frame-count and beat differing; the flash check passes for each.

### 9.3 Indicators (look-independent, R10)

The state glyph is drawn at each machine's **indicator anchor**: a fixed position on the **non-moving** body, inside the silhouette and the hit area, outside every overlay sweep. The glyph is the normative carrier of state; the glyph set is the T611 set and is not a B decision. Floors that B does not relax (audit 5.9): 44 pt touch targets and disjoint hit shapes; 24 pt glyph floor at `n_min` on every class; 3:1 glyph-to-plate contrast; no colour-only state; reduced motion names every state in a static frame. The indicator stays **look-independent** (T611 glyph set and R10 plate); B adds no indicator carrier. The machine geometry only leaves a flat, unobstructed area at the anchor, and the 3:1 contrast of the plated glyph over its own machine is checked per R14.

---

## 10. Depot (FR-008)

A squat bunker with an open receiving hopper facing the trunks, a lamp mast and a **fill window**. The four fill states **EMPTY, LOW, HIGH, FULL** are four small overlay stills inside the window (the heap level), not four full depot renders. The **store-full marker is drawn once, at the depot** (R10, F006-AD-7). The depot is the only target of trunks (OD-2). Its emissive mask (mast lamp, hopper lamp) follows the same state-driven rule as machines.

---

## 11. Environment and infrastructure (FR-023, FR-024, FR-025, A-6; WB v0.3 sections 10 to 12)

### 11.1 Rules honoured

- Floor, foundations, supports, pipes and conduits, tanks and containers, railings and walkways, beams and frames, machine-specific surroundings and an intentional boundary replace the black void.
- **Two vocabularies, never mixed.** Trunks are flush, recessed, deck-colour lanes set into the floor, ending only at the depot, one machine per trunk. Cosmetic runs are **thinner, a different material and tone, wall- or frame-mounted, never lying flat between locations**, with no arrows, flow marks, chevrons or animation.
- Cosmetic elements end only at ground, wall, support, tank, boundary or depot housing as a support; none enters or implies an input of the depot; none connects two machines.
- **Grouping** never follows the production chain: the neutral logic stated here is "even distribution on the lattice, in unlock order, with shared structural frames only along the deck rim". A shared slab or frame carries no line.
- Visual hierarchy (FR-025): interactive machinery, the depot, state cues, markers, the selection frame and hit areas stay above and unobscured by decoration. Decoration sits at lower value contrast and lower detail density than the machines.

### 11.2 Purpose list and trace test (SC-007, WB v0.3 section 10 rule 6 and 7)

Every element carries one purpose line. An element without one is cut. The trace test asks "Can this be traced from machine X to machine Y?"; the answer is no for every element.

| # | Element (B rendering) | Purpose line | Ends at | Mount | Trace test |
|---|---|---|---|---|---|
| I1 | Walkway support posts with cross-bracing | Hold the walkway above the yard | Deck | Deck rim | No |
| I2 | Handrail and kick plate along the rim | Keep crew off the deck edge | Posts | Deck rim | No |
| I3 | Process-water tank with a ladder | Stores process water for the whole site | Ground | Free-standing at the boundary | No |
| I4 | Wall-mounted pipe bundle (thin, copper-oxide tone) | Feeds the tank and the yard from the ground main | Tank and ground | Boundary wall, never on the deck | No |
| I5 | Wall bracing buttresses | Brace the boundary wall | Ground | Boundary wall | No |
| I6 | Conduit with junction boxes | Supplies the yard lamps | Wall lamp and ground | Wall or frame | No |
| I7 | One or two yard lamp masts (cool-white housing, warm lamp) | Light the walkway and deck at dusk | Ground | Frame or wall | No |
| I8 | Drainage channel and grate at the deck edge | Drains surface water to the boundary | Ground | Deck edge | No |
| I9 | Gantry frame (stage 3) | Carries one or two lamps and a walkway above the yard | Ground posts | Frame | No |
| I10 | Depot housing detail (vent, hatch, lamp mast) | Houses the depot's lamps and access | Depot | Depot body | No |
| I11 | Machine surroundings (section 9.1, last row) | Floor wear, a guard or a stand beside one machine | The same machine or ground | Machine-local | No |
| I12 | Boundary silhouette plant and yard shapes | Anonymous distant mass for the world edge | Horizon | Background | No |

Pipes and conduits are never routed between machines; the wall bundle I4 sits **behind** the deck on the boundary and touches no machine. Nothing runs parallel to a trunk; a crossing exists only as a clearly higher overhead member (the walkway I1) with visible clearance. Nothing in the background is lit, signed, vehicular, a pylon, a cooling tower, a gate or a road (WB v0.3 section 11).

---

## 12. Stage legibility at dusk (WB v0.3 section 13; R11, OD7-16)

B states how it renders each of the three development stages so that none is lost in the dusk mood. Contrast figures are WCAG ratios, (L1 + 0.05) / (L2 + 0.05), derived from the WB swatches; M2 measures them on captures.

| Stage | B's rendering | Dusk legibility measure |
|---|---|---|
| **1 Open deck** | A flat working deck with a chamfered slab lip. Plate tops sit at about `plate_1` (Y 0.185) against the ground field (`floor_2`, Y 0.070); the lip carries a lit top edge near `plate_2` (Y 0.318, permitted) and an AO crease below it, so the deck edge reads without an outline. No walls. | Deck against ground: 0.235 / 0.120 = 1.96:1 (derived) |
| **2 Walled yard** | A parapet wall of bolted steel and concrete panels with buttresses. **Face** at about Y 0.12 (lit by the cool fill), **top cap** at about Y 0.19 (rim-lit), mid-value between the sky zenith (Y 0.124) and the horizon haze (Y 0.279) so the cap reads against either. | Face against ground field 1.42:1; cap against zenith 1.38:1 and against haze 1.37:1 (derived); the requirement is at least 1.3:1 each |
| **3 Gantry line** | A steel gantry frame over the yard: dark members with a rim-lit top edge. Members read against the cool zenith band and are separated from the background silhouette (`dusk_far_0`, Y 0.056) by the lit edge. It carries one or two lamps and a walkway, with purpose lines I1, I6, I7, I9. | Lit edge against `dusk_far_0`: about 2.3:1 (derived); members against zenith at least 1.3:1 |

All three keep a **fixed base silhouette** per machine and add parts, so the hit area and indicator anchor are stable across the four machine build-out stages 0 to 3 (R11). The World Designer checks stage legibility against the stage names, not an element count.

---

## 13. Memory plan (R05 Memory and Levers; R13; TA-1, TA-2, PERF-3; T614; FR-032)

### 13.1 Facts and the gap

- ASTC stores 128 bits per block: 0.444 B/px at 6x6, 1.0 B/px at 4x4, 0.25 B/px at 8x8 (TA-1, corrected). One 427 x 341 frame at 6x6 is 64,714 B.
- **R05 derived stage 0 for four machines at 14 frames**: beauty 3.62 MB (8.15 M px at 6x6), a **full-resolution emissive mask 3.62 MB**, R8 shadow stills 0.58 MB, total with mips (+33 %) **about 10.4 MB** (RGBA32 about 88 MB). That is the gap: it is over the **8 MB** world-art budget and takes about 11 pages of at most 1 MiB. M2 plus depot and environment was estimated at 13 to 16 MB and M5 with stages at 25 to 30 MB (derived, hypotheses).
- **Page rule in force** (T614, `reviews/page-cap-astc.md`): the ASTC sweep passed on both devices (phone max 2.72 s at 1448 x 1448 and 2.71 s at 2048 x 2048), but the probe has **no positive control** (the RGBA32 2 MiB hang size also loaded), so it is **not hang-sensitive** and the cap is **not relaxed**. `AtlasPageBudgetTests` stays at **1 MiB** per page for every look. The probe excluded mips; ASTC 6x6 at 1448 x 1448 is 0.894 MiB without mips and about 1.19 MiB with a full chain, so a page that carries mips is smaller: a 1280 x 1280 page is 732,736 B plus a third, about 0.93 MiB.

The brief closes the gap with six levers. Each is a hypothesis measured in the M2 build report; the figures below are derived arithmetic, not measurements (`H`).

### 13.2 Levers

| # | Lever | Mechanism | Saved, stage 0 (derived) | Risk | M2 measurement |
|---|---|---|---|---|---|
| L1 | Emissive at half resolution, ASTC 6x6 | Lamps and glow are soft; half resolution is invisible after bilinear upscale. (At ASTC 4x4, 1 B/px, a half-resolution 56-frame strip would be 2.04 MB; L1 is meant only together with L2.) | 3.62 to 0.91 MB | Glow edge softness | Side-by-side at phone scale |
| L2 | Emissive as **stills**, not a strip | Lamps are on fixed parts and state-driven; one still per machine plus 4 extra frames (Smelter pour glow). 8 half-resolution frames, 0.29 M px, at ASTC 4x4 (1 B/px), which avoids the banding of 6x6 on soft glow | 0.91 to 0.29 MB | Glow on moving parts; section 13.7 alignment check | Emissive subset of beauty alpha (TA-4) |
| L3 | **Moving parts as overlay sprites** | One full static base per machine, a small overlay strip per moving assembly, one front occluder still per machine. 2.79 M px instead of 8.15 M px | 3.62 to 1.24 MB | Overlap and occlusion seams | Seam check and silhouette IoU on composite |
| L4 | Half-resolution soft shadow, R8 | Shadows are low-frequency. 4 stills at 64 px per unit | 0.58 to 0.15 MB | Banding | Gradient inspection at 8-bit |
| L5 | ASTC 8x8 on large, calm surfaces | Floor, plates, boundary and wall faces carry little detail. 0.25 B/px against 0.444 | Environment, about 0.45 MB at M5 | Blocking on fine edges | Edge inspection per atlas |
| L6 | Mips only if needed, limited | Default off for M2 (README-v2 N4). If shimmer appears at phone fit-all, at most one or two levels with padding of 2^levels. One level is +25 %, a full chain +33 % | Avoids +33 % by default | Shimmer when minified | Shimmer under pan at fit-all |
| L7 | Tight sprite meshes | Cuts overdraw of the largely transparent 427 x 341 canvas; no texture saving | Fill-rate, not bytes | Mesh vertex cost | Overdraw measured |

### 13.3 Stage 0, four machines (derived)

| Layer | Pixels (planned) | Format | MB, no mips | MB, 1 mip level (+25 %) | MB, full chain (+33 %) |
|---|---|---|---|---|---|
| R05 beauty, 56 full frames | 8.15 M | ASTC 6x6 | 3.62 | | |
| R05 emissive, 56 full frames | 8.15 M | ASTC 6x6 | 3.62 | | |
| R05 shadow, 4 stills full resolution | 0.58 M | R8 | 0.58 | | |
| **R05 total** | | | **7.83** | | **10.44** |
| B beauty: 4 base stills (0.58 M), overlay strips 14 frames x 146,176 px (2.05 M), 4 occluders (0.16 M) | 2.79 M | ASTC 6x6 | 1.24 | 1.55 | 1.65 |
| B emissive: 8 half-resolution frames | 0.29 M | ASTC 4x4 | 0.29 | 0.36 | 0.39 |
| B shadow: 4 half-resolution stills | 0.15 M | R8 | 0.15 | 0.18 | 0.19 |
| **B total, levers L1 to L4** | | | **1.68** | **2.10** | **2.24** |

Sum of the overlay canvases: 39,936 + 22,528 + 33,792 + 49,920 = 146,176 px (section 9.1). Page plan, stage 0: about **4 pages** of at most 1 MiB (beauty 2, emissive 1, shadow 1; 80 % packing, derived) against about **11** pages in R05.

**M2 page count (H).** Beauty 2, emissive 1, shadow 1, environment with selection frame and effects 3, stage-1 loop 1: about **8 pages**, each at most 1 MiB. The **1 MiB page cap holds** (T614, section 13.1).

### 13.4 Does it fit? (derived scenarios, MB)

The environment line is a planning estimate and the weakest figure: floor 6 variants at 384 x 192, plates 4, 24 infrastructure sprites averaging 80,000 px, 3 boundary panels at 1024 x 384, and the depot, in total 4.15 M px (1.84 MB at 6x6) for M2; wall segments, gantry parts and 8 more props add 1.77 M px (0.79 MB) at M5.

| Scenario | No mips | One mip level | Full chain | Against 8 MB |
|---|---|---|---|---|
| R05 stage 0 only (no levers) | 7.83 | 9.79 | **10.44** | over |
| Levers L1 to L4, stage 0 only | 1.68 | 2.10 | 2.24 | fits |
| **M2** with levers, full scope of 13.4a (stage 0, depot, environment, stage-1 loop 0.23, finish tier 1 0.06, selection 0.07, effects 0.29) | **4.17** | 5.21 | 5.56 | fits |
| M2 if **L3 is rejected** (full frames; stage-1 loop full, 0.91): L1, L2, L4 only, same scope | 7.23 | 9.04 | **9.64** | over with mips |
| **M5 part-layer model** (stages 1 to 3 as static part layers 0.39, finish tiers 0.19, environment 2.63, selection and effects 0.36) | **5.25** | 6.56 | 6.99 | fits |
| **M5 new overlay loop per stage** (3 x 0.91 per stage set, finish 0.19, environment 2.63, selection and effects 0.36) | 7.59 | 9.48 | **10.11** | over; 8x8 (L5) saves 0.45, still over with mips |

**Reading.** With L1 to L4, the R05 gap (10.4 MB against 8 MB) closes at stage 0 and at M2, and at M5 when stages are part layers on a shared animated base (Art Director direction, 2026-11-29). It does **not** close at M5 if every stage re-renders every moving assembly, nor at M2 if the overlay lever fails and mips are needed. The brief therefore records the condition: **B holds within 8 MB only while stage growth is mostly static part layers**. The M2 build report is authoritative.

#### 13.4a Memory table, M2 scope (shared format; all figures derived, H)

Scope: 4 machines at stage 0, the depot, the environment, one stage-1 machine, finish tier 1, selection and effects. Selection frame: 2 stills at 384 x 192 px. Effects: 5 effects x 8 frames at 128 x 128 px (completion plus one process effect per machine type). Finish tier 1: a trim still per machine at about a quarter canvas.

| Layer | Format | Mip policy | Unlevered, MB (R05 basis) | Levered, MB (L1 to L4) |
|---|---|---|---|---|
| Machine beauty, stage 0 | ASTC 6x6 | none; one level or full only if shimmer | 3.62 | 1.24 |
| Emissive | ASTC 6x6 (unlevered), 4x4 (levered) | none | 3.62 | 0.29 |
| Shadow | R8 | none | 0.58 | 0.15 |
| Depot and environment (planning estimate) | ASTC 6x6 (8x8 on calm surfaces, L5, not counted) | none | 1.84 | 1.84 |
| Stage-1 loop, one machine | ASTC 6x6 | none | 0.91 (full frames) | 0.23 (overlay strip) |
| Finish tier 1 | ASTC 6x6 | none | 0.06 | 0.06 |
| Selection frame and build ghost | ASTC 6x6 | none | 0.07 | 0.07 |
| Effects | ASTC 6x6 | none | 0.29 | 0.29 |
| **Total, no mips** | | | **11.00** | **4.17** |
| With one mip level (+25 %) | | | 13.75 | 5.21 |
| With a full chain (+33 %) | | | 14.67 | 5.56 |

The **1 MiB page cap holds** for every look, including B (T614: the probe is not hang-sensitive, so no relaxation). The comparison figure is the 8 MB world-art budget of the audit.

**Decision rule for T639 and M3.** If the M2 build report for the 13.4a scope is 8 MB or less, B needs no new budget at M2. If the M5 projection from measured stage costs exceeds 8 MB, the budget decision (a budget v2, or fewer overlay-replacing stages) goes to the owner with the measured figure; the brief does not set the number.

### 13.5 Pages, SetPass and renderers (TA-5)

- Pages stay at **at most 1 MiB**, no relaxation (T614). With mips, a 6x6 page is at most about 1280 x 1280; without mips, at most 1448 x 1448.
- Each machine adds up to **six renderers**: base, overlay, shadow, emissive, indicator and, shown on selection, the frame (a front occluder only where needed). Across 12 locations this can exceed the worst-case renderer count of 61 in the performance budget (audit 5.1, coded X for B); the **shadow and emissive materials add SetPass batches**. M2 measures both, against the budget set in R17, not by assumption. An open question below records the renderer ceiling.
- Per-asset SetPass delta and the texture-memory estimate per family enter the pipeline check (contracts/art-pipeline-v2.md).

### 13.6 Stages and finish tiers

Stages 0 to 3 (levels 10, 25, 50) are **part layers** on the one animated base loop: bolted-on frames, hoods, second stacks, guard rails. A stage that must change the moving assembly (a bigger drill head) is the exception and re-renders only that overlay strip. Finish tiers from `PrestigeCount` act through material tint and trim stills, not full re-renders per stage and tier combination (R11, hypothesis). The base silhouette stays fixed, so the hit area and indicator anchor do not move.

### 13.7 Alignment of low-resolution passes

The half-resolution shadow and emissive passes keep the canvas rectangle and the pivot of the beauty pass. The pass-alignment check of the contract (union bbox, one pivot, emissive subset of beauty alpha) was written for equal-size passes. **Open question for T613 and T621**: the check must compare in canvas space after upsampling and, for an emissive **still**, test the subset against the union of the beauty overlay frames rather than a single frame.

---

## 14. The one-machine 192 px test (R05 Consequence)

- **Subject**: one machine only, the Miner of T621, because the model already exists in T621 and the test changes only a render parameter.
- **What changes**: 192 px per world unit (scale 8), canvas about 640 x 512 px (327,680 px, **2.25 times the texels**), everything else identical.
- **Memory**: one beauty frame 145.6 KB at 6x6 (against 64.7 KB). The Miner's 14-frame loop would be 2.04 MB in full frames at 192 against 0.91 MB at 128 (derived); with the overlay lever it is the base plus the overlay strip, a proportional 2.25 times.
- **Method**: both versions on the Pixel 11 Pro, the authoritative device (T614, TA-3), at the phone fit-all scale and zoomed in; record whether the minification of 192 needs mips; blind side-by-side with the owner; sharpness metric on the same capture; memory and load time from the build report.
- **Outcome**: a recorded comparison for checkpoint 3. 192 px **does not ship** and is not applied to any other machine in M2 (R05). The decision between 128 and 192 stays the owner's.

---

## 15. Pipeline, checks, reproducibility and review (R14; TA-4 to TA-8)

- **Route**: `render-hd`; `look: F007-B`; `pipeline: v2-prototype`. Provenance fields (contracts/art-pipeline-v2.md): `look`, `pipeline`, `route`, `renderPasses[]`, `rigVersion` with sha256, `textureFormat` per platform (ASTC 6x6 or 4x4 Android; BC7 or DXT5 Windows), `generatedTextures[]` (model, licence, prompt, seed, workflow hash), `artDirectionBrief` (`reviews/directions/B.md`, this version), `artBibleVersion: "none (prototype brief)"`, `reviewedBy` in its own commit after review.
- **Asset locations**: source only in `art-source/f007/prototype/B/`; Unity assets only in `Assets/IdleFactory/Art/F007/Prototype/B/`. The brief governs; nothing ships.
- **Checks on B** (a failing check blocks the manifest): canvas, pivot, frames; flash at most 3 per second on body plus emissive composite; silhouette IoU at the phone fit-all scale for every stage; indicator anchor inside the body and the hit area; indicator contrast over its own machine at least 3:1; texture-memory estimate per family; pass alignment; key-colour absence; reproducibility; prompt lint. The palette, alpha 0 or 255 and outline checks are **off** for B.
- **Reproducibility** (TA-6): per-pixel delta E of at most 2 on at least 99 % of opaque pixels plus an SSIM threshold set in M2 from a two-render test; CPU, fixed seed, denoiser off, Blender 5.2.1 pinned.
- **Interactive versus final**: modelling and look development iterate in the Blender MCP and, for textures, the ComfyUI MCP, **only after a verified tool call in the target session** and under the resource leases. **Final pixels come only from the headless batch.**
- **Independent review**: the Art Director review of every B asset is made by an agent other than the producer, in its own commit. QA re-runs `powershell -NoProfile -File scripts/test-art-pipeline.ps1`; exit 3 is a blocker, never a pass.

---

## 16. References and concept prompts (FR-007, AD-10)

### 16.1 Reference criteria (text only; no images are produced or attached by this task)

References inform **principles only**. No screenshot of any game is stored, attached or used as an image input. Reference subjects are real industrial types, described and not copied.

| Topic | Principle to take | Real subject to study |
|---|---|---|
| Silhouette | Each machine named from outline alone; one dominant feature | Rock-drill rig, casthouse furnace and stack, forging press frame, robotic assembly cell |
| Visible process | The moving assembly explains the job at a glance | Drill feed, ladle tap, press stroke, arm sweep |
| Industrial layering | Base slab, structure, fittings, lamp, in that read order | Plant decks, yard walkways, gantry frames |
| Material | Value structure per material, wear on edges, occlusion in crevices | Painted steel, cast iron, concrete, copper, grating |
| Dusk lighting | Cool ambient, few warm local lamps, soft contact shadows | Yards and plants at the end of a shift |
| Restraint | Detail density lower on environment than on machines | Plain walls, repeated modules |

**Originality checklist** (Art Director review, FR-007): no recognisable element of any existing game; no copied layout, machine design, UI form or colour scheme; no name, logo or signage; every generated input has a logged prompt and seed and no reference image input (img2img, ControlNet or IP-Adapter).

### 16.2 Concept prompts (for a later, separately approved generation)

Nothing is generated by T620. The prompts below are drafts for ComfyUI (Z-Image-Turbo, Apache-2.0) under R14, to be approved by the owner and the Art Director before any run; GPU lease and owner approval of the model and cost are prerequisites. Every concept image is labelled **CONCEPT — not in-engine evidence** (FR-007, FR-013) and carries that label in its file name and metadata. Seeds are planned values, logged again on generation.

| Id | Label | Subject | Seed | Draft prompt |
|---|---|---|---|---|
| P-B1 | CONCEPT — not in-engine evidence | Four machines on one deck at dusk | 70101 | stylized 3D render, orthographic isometric two-to-one view, small industrial work deck at dusk, four distinct machines: a low wedge-shaped rock drill rig, a wide squat furnace block with one tall off-centre stack, a tall twin-post forging press, a wide low assembly platform with a jointed arm, cool steel-blue ground, a few warm amber work lamps, painted metal with worn edges, soft contact shadows, clean readable silhouettes, calm quiet mood, no text, no people, no vehicles |
| P-B2 | CONCEPT — not in-engine evidence | Miner material study | 70102 | stylized 3D render, isometric, rock drill rig with a slanted boom and drill head biting into an ore vein, painted steel with copper oxide accents, worn bare-metal edges, ambient occlusion in the crevices, dusk lighting, cool fill and one warm lamp, matte materials, plain background, no text |
| P-B3 | CONCEPT — not in-engine evidence | Smelter with glow | 70103 | stylized 3D render, isometric, wide squat furnace block with one tall chimney stack, hatch and ladle arm, warm glowing furnace mouth, dark steel and copper, edge wear, soft shadow on the ground, cool dusk ambient, no bloom, no lens flare, no text |
| P-B4 | CONCEPT — not in-engine evidence | Press silhouette | 70104 | stylized 3D render, isometric, tall twin-post forging press with a crown and a descending ram over a bed plate, light steel and a copper cylinder, bolted plate construction, chamfered edges, dusk light, soft contact shadow, plain background, no text |
| P-B5 | CONCEPT — not in-engine evidence | Assembler silhouette | 70105 | stylized 3D render, isometric, wide low toothed turntable base with a jointed robotic arm folded over a workpiece, teal painted body, steel arm, worn edges, dusk light with one warm lamp, soft shadow, plain background, no text |
| P-B6 | CONCEPT — not in-engine evidence | Open deck stage | 70106 | stylized 3D render, isometric, flat industrial working deck with a chamfered slab lip, cool mid-value ground below, one lamp mast, dusk light, soft shadows, no walls, no text |
| P-B7 | CONCEPT — not in-engine evidence | Walled yard stage | 70107 | stylized 3D render, isometric, industrial deck enclosed by a bolted steel and concrete parapet wall with buttresses, cool dusk sky above, rim-lit wall cap, soft shadows, no signage, no text |
| P-B8 | CONCEPT — not in-engine evidence | Gantry line stage | 70108 | stylized 3D render, isometric, steel gantry frame over an industrial yard carrying a walkway and one or two warm lamps, dark members with lit top edges against a cool dusk sky, no cranes, no vehicles, no text |
| P-B9 | INPUT TEXTURE — not a shipped sprite without Art Director correction | Painted steel tileable | 70109 | seamless tileable texture, painted steel plate with bolt rows and worn edges, matte, muted blue-grey, even lighting, no text, no logo |
| P-B10 | INPUT TEXTURE — not a shipped sprite without Art Director correction | Concrete tileable | 70110 | seamless tileable texture, weathered poured concrete with fine pits and panel seams, cool grey, even lighting, no text, no stains of liquid |

### 16.3 Prompt lint (AD-10)

Result recorded in section 19.

---

## 17. Carried constraints from the audit and the World Bible (B column)

| Source | Constraint carried | Section |
|---|---|---|
| audit 5.1 "Shadows, normal maps, volumetrics" (X) | B's baked soft shadow sprite is a change against bible 6.2, 6.3 and 7; excluded from IoU | 5 |
| audit 5.1 "Light direction" (X) | Key direction stated: upper left | 2 |
| audit 5.1 "2.2 6 and 7" (R) | Derived 10.4 MB, R8 shadow and full-resolution emissive about 3.6 MB each; the 1 MiB page cap holds; levers close the gap or state the condition | 13 |
| audit 5.1 renderer count (X) | Shadow, emissive and indicator parts add renderers; M2 measures | 13.5 |
| audit 5.1 "2.1 L-2, L-3" | Stopped lights off by mask is secondary; the glyph is normative | 6.1, 9.3 |
| audit 5.2 | Canvas about 427 x 341; indicator at `indicatorAnchor`; overhang by depth | 3, 9.3 |
| audit 5.3, 5.4 | No palette quantisation, no outline policy; edges by AO and lighting; bilinear | 4 |
| audit 5.5 | Four dominant features carry over as concepts; richer geometry | 9 |
| audit 5.6, 5.9 | Indicator look-independent; 44 pt, 24 pt, 3:1, 12 pt label, reduced motion, no colour-only state | 9.3 |
| audit 5.7 | Shimmer under pan must still be measured; sharpness replaces run-length tests | 13.2 (L6) |
| audit 5.8 | Rig `rig-v3` replaces `rig-v2`; pixel-art LoRA not used; generated inputs under R14 | 2, 16 |
| WB v0.3 section 9, 14 | Emissive without bloom; Standard; lit_0 keeps Y and hue; ground at or above Y 0.028 outside contact shadows | 6, 8 |
| WB v0.3 section 10 | Purpose lines, trace test, two vocabularies | 11 |
| WB v0.3 section 12 | Grouping neutral | 11.1 |
| WB v0.3 section 13 | Three stages legible at dusk | 12 |

---

## 18. Risks and open questions for owner checkpoint 1 (T639)

**Risks** (R05 and new):

1. **Sprite memory.** Mitigated by L1 to L6; remains open until the M2 build report (section 13.4).
2. **Pre-rendered animation only.** Overlay parts and effects give variety but no free-form motion.
3. **Compressed textures on Android** are unverified against the load hang; T614 is not hang-sensitive, so the 1 MiB cap stays.
4. **Overlay seams and occlusion** may show at phone scale; the occluder sprite and a composite IoU check mitigate.
5. **Soft shadow and mood anchors** interact: strength, tint and the void-floor rule are measured in M2.
6. **Noise** without a denoiser at the README sample count.

**Open questions**:

- **OQ-1 Budget.** If the measured M2 stage 0 + environment + stage 1 figure is within 8 MB, is the budget kept unchanged for B? If the M5 projection exceeds 8 MB, which way: budget v2, or fewer stages that re-render the moving assembly?
- **OQ-2 192 px test subject.** The Miner (cheapest, already in T621) or the finest-detail machine (the Assembler)?
- **OQ-3 (closed by review B-1).** The machine key is neutral-cool and warm light comes only from lamps and the emissive mask. Light linking or a ground-only set stays a hypothesis decided by the section 8 measurement; no owner decision is needed unless the measurement fails.
- **OQ-4 Renderer ceiling.** Six renderers per machine across 12 locations exceed the F006 worst-case renderer count of 61 (audit 5.1). Which budget applies to B, or is a per-machine merged shadow/emissive layer wanted?
- **OQ-5 Pass alignment** for half-resolution and still passes (section 13.7), for the contract owner (T613) and T621.
- **OQ-6 Concept images.** Is a ComfyUI concept run wanted, and may the model download and GPU time be approved? (Prompts are ready.)
- **OQ-7 Sample count and denoiser** (section 2): accept a higher fixed sample count at the cost of CPU render time?

**Owner answers at checkpoint 1 (T639, 2026-11-29)**. Recorded verbatim in [owner-checkpoints.md](../owner-checkpoints.md). Verdict: "Adjust", namely "Just apply my answers". These answers now govern this brief.

- **OQ-1**: M2 measures B against **16 MB**, not 8 MB. The levers L1 to L7 stay in the plan, and the levered and unlevered figures are both reported. The production budget and the M5 rule are decided later from the M2 measurements.
- **OQ-2**: the 192 px test uses the **Miner**, inside T621.
- **OQ-4**: there is **no fixed renderer cap** in M2. The renderer count and the Pixel frame time are measured and reported.
- **OQ-6**: a ComfyUI concept run is **approved in principle**. The model, the download, the output path and the `gpu` lease are confirmed with the owner before generation.
- OQ-3, OQ-5 and OQ-7 were not put to the owner (closed, or owned by T613/T621).
- The clay-frame diagnostic tag ("model flaw versus render flaw", C brief §7) also applies to B's decision records. It is diagnostic only and does not affect any score.

---

## 19. Traceability and self-check

### 19.1 R05 items and covered ids to sections

| Item | Section |
|---|---|
| R05 Rig (`rig-v3`, same camera, three-light dusk) | 2 |
| R05 Renderer (Cycles, AO, contact shadows, Standard, no Filmic or AgX) | 2, 6.2 |
| R05 Shadows (separate soft-alpha sprite) | 5 |
| R05 Materials (stylized PBR, roughness, curvature edge wear, hand-painted accents, procedural or ComfyUI tileables) | 4, 16 |
| R05 Resolution (128 px per world unit, bilinear, mipmaps, derivation, 128 against 192) | 3, 14 |
| R05 Animation (12 to 16 frames, overlay sprites) | 7, 9.1 |
| R05 State light (emissive mask, driven by state) | 6.1 |
| R05 Canvas, corrected (427 x 341; TA-2) | 3 |
| R05 Memory estimate, corrected (TA-1, TA-2, PERF-3) | 13.1, 13.3 |
| R05 Levers (half-resolution or single-channel emissive; overlays; ASTC 8x8; tight meshes) | 13.2 |
| R05 Consequence (budget v2; one-machine 192 px test) | 13.4, 14 |
| R05 Rationale (reuse of toolchain and architecture) | 1, 2 |
| R05 Risks | 18 |
| R05 AD-9 amendment (Standard, emissive via mask, one-asset AgX) | 6.1 to 6.3 |
| T620 bullet: 128 px and canvas 427 x 341 | 3 |
| T620 bullet: stylized PBR, edge wear, AO | 4 |
| T620 bullet: soft shadows in R8, multiply blend | 5 |
| T620 bullet: emissive without bloom, Standard, AgX | 6 |
| T620 bullet: 12 to 16 frames, overlay sprites | 7 |
| T620 bullet: memory levers | 13 |
| T620 bullet: one-machine 192 px test | 14 |
| T620 bullet: references, purpose sketches, infrastructure list, stage legibility | 16, 9, 11.2, 12 |
| FR-007 (brief, references, concepts labelled, originality) | 16 |
| FR-008 (full parity list) | 1, 9, 10, 11 |
| FR-020 (distinct silhouettes, heights, proportions, animation) | 9.1, 9.2 |
| FR-021 (industrial purpose, no new mechanics) | 9.1 |
| FR-023, FR-024, FR-025 (environment, infrastructure, hierarchy) | 11 |
| TA-1 (ASTC bytes per px) | 13.1 |
| TA-2 (canvas, layers in the estimate) | 3, 13.3 |
| AD-9 (Standard, mask, AgX) | 6 |
| AD-10 (prompt lint, no reference input) | 16 |
| TA-4 to TA-8 (as they bind B) | 3, 5, 15 |
| WB v0.3 sections 9, 10, 13, 14 | 8, 11, 12, 6 |

### 19.2 Self-check

Every R05 bullet (Rig, Renderer, Shadows, Materials, Resolution, Animation, State light, Canvas, Memory estimate, Levers, Consequence, Rationale, Risks, AD-9 amendment) and every T620 bullet maps to a section in 19.1. The memory figures were recomputed with a script from the stated pixel counts (ASTC 6x6 = 16/36 B/px, 4x4 = 1 B/px, 8x8 = 0.25 B/px); the contrast and shadow figures from the WB v0.3 swatches by the WCAG formula. All are derived (`E-def` or `H`), none measured. **UX-7: not run** (research R18); no blind-naming or timed trial has been done for B in this task.

### 19.3 Prompt lint record

Command, run from `tools/art-pipeline` (`PYTHONPATH=.`): `uv run --frozen --offline python <script>`, which calls `art_pipeline.checks_v2.check_prompt_lint({"prompt": ..., "seed": ...})` for each of P-B1 to P-B10 against `tools/art-pipeline/prompt-denylist.json`, and also matches the whole of this file against the same denylist (case-insensitive, word-bounded). Result: **10 of 10 prompts pass, 0 problems; 0 denylist hits in the whole file**. No game, studio or artist name appears in this brief.

---

## 20. T623: the B environment and world integration (2026-12-03)

**Status**: implemented under `F007-B`, awaiting independent Art Director, World Designer and QA review. `reviewedBy` is empty in every provenance file of `art-source/f007/prototype/B/environment/`.

### 20.1 What was built

- **Art (route `render-hd`, 128 PPU, Blender 5.2.1 Cycles, rig-v3, Standard view transform)**: floor, ground, site patch, kerbs, back wall, side wall, buttress, gantry (upright, truss, lamp), conduit, walkway, tank, rail, drain, the three slot plates and the three deposits. **Route `scripted`**: sky zenith, sky band, the far silhouette (low shed profile), the selection frame, the lock labels and the effects (the A effects resampled to 128 PPU with Lanczos on premultiplied alpha; any pure key-colour pixel is moved one step). Sources: `art-source/f007/prototype/B/environment/` (`env_render.py`, `env_draw_b.py`, `env_checks_b.py`, `pipeline_b_environment.py`). All eight families pass their checks (hashes, canvas and pivot, alpha, atlas cap 508 px, mood anchors, void floor, tile seams, warm pixels, purpose lines, determinism for the scripted ones).
- **Pitch**: 72 x 48 F006 art px (3.0 x 2.0 world units; `LayoutPitchSettings.F007B()`, `depthSelectsOverlap`).
- **World wiring**: `SiteArtSet` (A and B sets) drives the one `SiteEnvironmentPlan` and `SiteEnvironmentView`; look B has its own family `f007-b-site` with the same fail-closed ownership rule as A. B machines and the Depot are drawn from layers by `LayeredMachineView` through `SlotGridView` and `DepotLinkView` (`LookProfile.LayeredMachines`, bound in the real bootstrap and in `LookProfileWorldViews.Apply`). Only the prototype B profile references the F007 layer materials, so the release closure is unchanged (`LookProfileIsolationTests`, release check).
- **Importer**: assets under `/Environment/` import with a full-rect mesh, because Unity tiles only full-rect sprites.

### 20.2 Carry-overs

1. **Running state.** `running` is read from the cue row of the read model in `SlotRenderers.ShowLayered`: a machine that is not running holds frame 0 on every layer and its emissive level is 0 (lamps dark); a running machine advances and has level 1. Tested in the real grid path (`F007BSiteWorldTests.AStoppedMachineHoldsFrame0AndDarkLamps...`) and over 120 frames by pixel comparison (`AWorldOfStoppedMachinesIsStillWithMotionAllowed`).
2. **Bootstrap.** `CoreGameFoundationBootstrap` hands the active profile's `LayeredMachines` to the grid and the depot, and its `SiteArt` to the site view, before the first render, like T619 does for A.
3. **Lit floor.** There is no lit floor in B, so there is nothing to re-measure here. The lit floor (`F007CLitFloor.shader`, `F007CLitFloorTests`) belongs to look C only (Universal dev pipeline): `grep F007CLitFloor Assets` lists only `F007CArtIntegration`, `F007CFirstMachineTests`, `LookProfileIsolationTests` and `F007CLitFloorTests`. B is Renderer2D with sprites, and light enters only through the additive emissive and multiply shadow layers of the machines (no per-pixel light on the floor). The real-world lit-floor measurement therefore moves to **T628** (C world).
   - **Pixel device protocol for the owner (not run):** (a) acquire `unity,emulator,gpu`; (b) build the prototype player with the B profile selected and `-noProfilerAutoconnect`; (c) install on the Pixel 11 Pro (`adb -s <serial>`), start the first-run journey with 9 machines at stage 2, reduced motion off; (d) record 60 s with `scripts/android-emulator-journey.ps1 -Serial <phone>` frame timing, then repeat with the slots grid stopped; (e) compare frame time and draw count against the B world budget row of the performance brief. The B world draws about 40 site renderers plus 4 per machine; no lit-floor delta applies.

### 20.3 UX-7 interaction check (B pitch 72 x 48, front, back and edge)

`F007BSiteWorldTests.Ux7TheDepthTapSelectsTheFrontMachine...` (PlayMode, standalone-player category): the centre of the front body and the overlap strip select the front machine; the visible part of the back machine selects the back machine; a point outside every body and a point below the front row select nothing. The site renderers carry no collider and sit on `WorldBase`/`WorldDeck`, below machines, cues and frames. **Status: T623 part passed; the device pass stays with T634.**

### 20.4 Purpose lines against placement (SC-007)

Each infrastructure piece has a purpose line in its manifest and in `SiteArtSet.B`; `F007BEnvironmentTests` checks that every line is non-empty and that no placement reads as a trunk, gate or exit. The tank stands at the back on the ground line, the conduit and walkway are wall-mounted, the rail and the drain run along the front rim only, the buttress is a pilaster above the coping, the lamp lights the back of the yard. Labelled crops: `test-results/t623-shots/sc007-*.png` (gantry and silhouette, tank wall and conduit, deck front rail and kerb, depot and deposit).

### 20.5 Deviations and known gaps

- **Effects** are the A effects resampled (no B-specific effects were drawn); **accent keys** are not provided for B (the layered overlay and emissive carry the process; `SlotRenderers` hides a missing accent).
- **Slot plates** are screen-aligned rectangles (a diamond plate against the rectangular deck floor looked wrong).
- **Depot** draws from layers with a stage-independent body (the same four fill stills for stages 1 to 3).
- **Side walls** are stacked per lattice row and are narrow at the capture scale; the Art Director should judge the corner read.
- The finish tiers still read `FacilityFinishTiers.Default` as under A (S9).
- 48 samples per render, one frame per piece; no denoiser.

### 20.6 T623 remediation round 1 (2026-12-03)

Measured on the engine captures `test-results/t623-shots/b-stage1.png` and `b-stage0.png` (sRGB samples, contrast `(Y1 + 0.05) / (Y2 + 0.05)` as in WB v0.3 section 13). Before the change the outer ground (72, 79, 97) was within about 15 % of the deck (84, 91, 111) and carried the same seam grid.

| Pair (b-stage1 unless noted) | Samples | Ratio | Rule |
|---|---|---|---|
| Deck over outer ground | (84, 92, 111) over (66, 72, 88) | 1.36 | step pinned at 1.25 or more |
| Wall face over ground | (94, 104, 132) over (66, 72, 88) | 1.65 | at least 1.3 |
| Wall top (coping) over sky haze | (92, 100, 125) against (157, 137, 151) | 1.81 | at least 1.3 |
| Wall top over the ground behind it | (92, 100, 125) over (66, 72, 88) | 1.55 | - |
| Skyline body against the haze (stage 0) | (58, 67, 88) against (157, 137, 151) | 3.04 | - |
| Skyline foot under the ground (stage 0) | (40, 47, 61) against (66, 72, 88) | 1.47 | at least 1.3 |

- **M1 (ground against deck).** The outer ground is now a different surface (gravel and concrete: no panel joints, a rougher and darker material, mul 0.76). Art-level means: deck Y 0.1056, ground Y 0.0622 (band 0.045 to 0.115, hue 223.7). `env_checks_b.cross_family_checks` and `test_f007_b_environment.py::test_the_surfaces_keep_their_value_steps` pin deck over ground (1.388 against 1.25), wall face over ground (1.354 against 1.3), wall coping over the sky band (1.938 against 1.3) and skyline foot under the ground (1.461 against 1.3).
- **M2 (skyline foot).** The silhouette carries a base haze: its bottom 18 rows darken to 0.62 of `dusk_far_0`, so the skyline ends in a visible dark foot (Y 0.027) under the haze and above the lighter ground. The foot is a few rows, so the silhouette body stays at Y 0.056 in the band.
- **M3 (finish tier 1 patch).** The patch is a framed pad: a contact shadow, a chamfered steel rim (four bars, the long ones overlapping the corners), four plates on the deck grid with bolts and seams, a gap base. It reads as laid on the deck and cannot read as a hatch or gate. Purpose line: "Reinforced hardstanding for the depot approach: a framed steel-rimmed pad laid on the deck grid" (trace test: no run enters or leaves it), in the manifest row and in the floor provenance (`parameters.purposeLines`). Crop: `sc007-finish-tier1-patch.png`.
- **S1 (side walls).** The side wall canvas grows from 48 to 64 px (0.375 to 0.5 units): a 0.42 body, a 0.50 plinth and a 0.50 coping with a rim. The lattice margin does not allow more without moving the kerb and the gantry uprights. **Remaining limit, owner-visible deviation:** the side wall is still narrow against a 3.0 unit cell and has no separate corner post: the gantry uprights (stage 2) stand at the back corners, and the front corners end at the kerb and the rail, not at a capped post. Crops: `sc007-deck-edge-left-corner-and-ground.png`, `sc007-deck-edge-front-corners.png`.
- **S2 (importer rule).** `F007ImportRules.UsesFullRectMesh` now matches only `/Environment/{Floor,Boundary,Infrastructure,Background}/` (the tiled families); Slots, Marks, Deposits and Effects, and the machine layers, keep the look's mesh type. The rule applies to any look's Environment folder with those names (A and the C folders of T628). `F007BEnvironmentTests.TheEnvironmentPiecesImportFullRect...` covers both sets, including an A path.
- **S3 (F2, deck pitch).** `FactoryDeckView.CellSize` and the `DeckPlan` pitch constants stay F006. F2 is met by the site-owned bypass: a site-owned profile never reaches the F006 deck pitch path. `F007BSiteWorldTests.ASiteOwnedProfileNeverReachesTheF006DeckPitchPath...` proves that the deck at the B pitch is `SiteOwned`, draws no tile and logs no `world.layout.pitch.f006only` error. Migrating the F006 constants stays open for a later look that draws the F006 deck at another pitch.
- **S4 (no silent A).** `SiteEnvironmentView.Configure(catalog, set)` throws `ArgumentNullException` for a null set (`Configure(catalog)` is the explicit A shortcut) and `LookProfileWorldViews.Apply(..., ownsSite: true, siteArt: null, ...)` throws `ArgumentException`. The 3-argument legacy overload names the A set itself when `ownsSite` is true.
- **S5 (key colour).** After the Lanczos resample no pixel of an effect frame lies within distance 1 of (0, 255, 0): such a pixel moves to (2, 252, 2). `env_checks_b` asserts it for every family (`key_colour_distance`), and the repository-wide key colour test passes.
- **S6 (atlas cap).** The check was already asserted (`atlas_page_cap.passed` with `details.cap` 508); the report did not expose the largest canvas. `details.maxCanvas` is now written (the largest is 496), and the test file asserts it is at most 508.
- **S7 (render noise).** The final render uses 96 samples (up from 48) for every piece and no denoiser. The large floor, ground, tank and infrastructure renders were inspected at 100 %: no Monte Carlo noise is visible beyond the intended material grain. The sample count is recorded in `render-info.json` and in `parameters.render` of every render provenance.
- **N1.** The `SetEmissiveLevel` documentation now says that the world sets 1 while a machine runs and 0 otherwise. **N2.** `DepotLinkView.PresentLayeredDepot` documents that the always-lit depot is a look-B choice, not a rule. **N3.** The `size (1.75, 2.34)` of the first wall-side entry in `site-dump.txt` is a stale `SpriteRenderer.size` of a pooled renderer that drew the tank earlier: the renderer is in `Simple` draw mode, which ignores `size`, and its bounds and sprite are correct (the entry's bounds are 0.375 wide and 2.88 high). **N4.** The capture rigs omit the trunks by design, as under A; the trunks are carried to M2 and T634.

Accepted prototype gaps (also in 20.5): rectangular slot plates (F5) and the stage-independent depot body.

### 20.7 Reviews (T623, commit f82af9d8)

All three reviews were on `f82af9d85bbdcfd3e772f6c331a55cba60fc6461` (remediation round 1). QA PASS was on `b0aaefcc`; the final QA follows on the commit that records these reviews.

- **Art Director (Technical Artist lens): APPROVE_WITH_CONDITIONS.** Findings F1, F2, F3, F7, F9 and F10 are resolved. F4 (no corner posts, narrow side walls), F5 (rectangular slot plates) and F6 (the depot is stage-independent; the fx are the A set resampled) are accepted as owner-visible deviations. The one condition: F4 stays recorded in section 20.6 for the owner at T639. The ground banding is optional and stays as is. Recorded as `reviewedBy` in the eight `provenance.json` files under `art-source/f007/prototype/B/environment/`.
- **World Designer: APPROVE_WITH_CONDITIONS.** WD1, WD3 and WD6 are resolved. WD2 (narrow side walls and the corner read), WD4 (trunks omitted in the capture rigs) and WD5 are accepted. WD2 stays an owner-visible deviation at M2 and T639.
- **Software Architect: APPROVE.** Findings 1 to 5 are resolved. Nit, not changed: the A shortcuts (`SiteEnvironmentView.Configure(catalog)` and the 3-argument `Apply`) could be marked test-only.

**Accepted deviations.** Corner posts and side-wall width (F4, WD2); rectangular slot plates (F5); the stage-independent depot body and the resampled A effects (F6); the optional faint ground banding.

**Carried items.**

- The depot touch target and keep-out go to T634.
- Corner posts and side-wall width go to the owner at M2 and T639.
- Native B effects are a follow-up.
- The lit-floor real-world re-measure goes to T628 (look B has no lit floor).

- **Run camera (T628 finding, owner decision at M2 and T639).** The run camera frames only `layout.Bounds`, which is about 41 % of the site height, so the sky, the gantry and the front kerb are cropped in play for every look. This is not specific to this look; see `C.md` section 19.5.
