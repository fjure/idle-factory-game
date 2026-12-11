# Direction C brief: Hybrid 2.5D (T624)

**Status**: Draft brief for owner checkpoint 1 (T639). It governs the C prototype; nothing here ships (FR-016). It changes only on the owner's explicit word.
**Author**: Art Director (World Designer lens), Medium tier. **Independent review**: required before T639; the author does not review this document.
**Look id**: `F007-C` (data-model `LookProfile.id`). **World Bible**: OD7-10 (`F006-WB v0.3`) was approved by the owner on 2026-11-29; sections 9, 10, 13 and 14 below cite the approved text.
**Source of intent**: research R06 and its plan-review amendments (ARCH-2, ARCH-3, AD-1, PERF-6, OPS-5); spec FR-007, FR-008, FR-010, FR-020, FR-021, US2; [World Bible v0.3](../../../../docs/world/world-bible-v0.3.md) sections 9, 10, 13, 14; [audit](../audit-f007.md) section 5 (C column) and 5.9; [look-profile contract](../../contracts/look-profile.md) rules 7 and 9; [art-pipeline-v2 contract](../../contracts/art-pipeline-v2.md) (`mesh-export`).
**No gameplay numbers.** Every figure below is a presentation target. Labels: **E-def** (defined in a source), **E-meas** (measured in a record), **H** (hypothesis, measured in the C1 spike or in M2).

## 1. What C is

C is a **hybrid**: a calm, flat, painted 2D floor and environment, with the four machines and the depot as **real-time lit 3D meshes** that sit on it. The camera is the existing orthographic 2:1 isometric view. The machines carry real shading, a real moving-part animation and real depth, and the floor keeps the quiet, readable ground the dusk mood needs. The UI Toolkit interface is unchanged.

C answers one question for the owner: does real-time machinery add enough life and flexibility (lit surfaces that respond to lamps, parts that move in true depth, no per-frame sprite memory, later freedom to zoom and rotate) to justify a second renderer path?

| Layer | How C draws it |
|---|---|
| Floor, ground band, deck plates, trunk lanes, walls, background silhouettes, sky band | 2D sprites in the shared stylized look (section 6) |
| Miner, Smelter, Press, Assembler, Depot | Real-time meshes with the C shader (section 3) |
| Gantry frame (stage 3), tall tanks | Meshes only where they must interleave with machines in depth; otherwise 2D sprites (the spike's sorting decision governs, section 8) |
| Contact shadows | One soft blob per mesh (section 4) |
| Indicators, attention markers, selection frame, effects, labels | Look-independent overlays, drawn above everything (section 9) |
| HUD and cards | Existing UI Toolkit, unchanged |

**FR-010 statement (what is real-time 3D, and what it costs).** Real-time 3D: five mesh families (four machines and the depot), plus the stage-3 gantry frame if the spike's sorting result needs it. Costs, all to be measured in the C1 spike (T625) and M2, not assumed:
- a **second, dev-only URP asset** with a Universal Renderer (Forward); the shipped asset keeps exactly one 2D renderer;
- mesh draw calls and shader variants on top of the sprite draw calls (variant and SetPass deltas reported);
- frame time and GPU time on the Pixel against the spike gate (section 5);
- lower texture memory per machine than a frame-sequence look, because meshes need no per-frame sprites (H: measured in M2 from the build report);
- a sorting model for meshes and sprites that does not exist in the 2D Renderer today (section 8).

**What the prototype shows and what it does not.** C can show real depth: lit faces that turn with moving parts, lamp light that falls across surfaces, parts that pass in front of and behind each other. The prototype keeps the 2:1 camera and the integer camera model (look-profile rule 8). It does **not** show free rotation, tilt or orbit, and it does not claim to. Free rotation and any-zoom are future capabilities that the mesh path would permit; the owner weighs them as potential, not as prototype evidence.

## 2. Setting and mood (shared, from World Bible v0.3)

The site is Meridian Works: a neutral starter industrial platform at a calm dusk hour. Quiet, methodical, steady, industrious, warm-lit (WB §3). C's lighting is built to be measured against the WB §9 anchors on the final frame, in sRGB, after the view transform:

| Anchor | C's rule |
|---|---|
| Ground band | Mean Y 0.045 to 0.115, hue 215 to 225 over ground pixels. **The toon ramp's darkest step on any ground-facing or ground-adjacent surface is at or above Y 0.045** (WB §14). |
| Key hue | Warm amber, hue 42 (30 to 54), **from lamps only**. |
| Fill hue | Cool steel blue, hue 218 (206 to 230): ambient, ground, directional key. |
| Lamp separation | Lamp core over ground field at least 6:1, sampled outside the glow radius. |
| Void floor | At least 99.5 % of ground, boundary, background and sky pixels at Y 0.028 or more. Mesh shading never darkens the floor below this; blob shadows are exempt by WB §9. |
| Mood caps | No mean Y above 0.30 in ground, sky, haze, boundary or background regions. Only lamps and emissives are bright. |
| Separation | The shade band's darkest step (Y 0.045 floor) is **darker than the ground field** (Y 0.070), so a machine's shade side does not separate from the ground by value. Separation there relies on the **rim**: target a rim step of at least **1.3:1** over the ground field behind it (rim about Y 0.12 over 0.070 gives 1.42:1, derived, H), and the blob shadow grounds the base. Measured in the spike capture. |
| No post | No bloom, lens flare or grade as a mood device (AD-9). Emissive glow comes from the emissive texture and the lamp light, not from post. |

## 3. Shading: the C shader

A single custom ramp (toon) shader for all meshes, SRP-Batcher compatible (H: confirmed in the spike), Forward, no depth or opaque texture dependency.

**Three bands.** The diffuse term (N dot L from the key, plus the capped lamp lights) is quantised into three steps looked up in a ramp texture shared by every mesh:
- **light band**: surfaces facing the key and lamps; the material's base value at full;
- **mid band**: the broad body of forms turned partly from the key; value stepped down, nudged cool;
- **shade band**: faces turned away from the key; value stepped further down and pushed toward the cool fill, never to black. Its darkest step is at or above **Y 0.045** (WB §14).

Band thresholds (N dot L): **0.15 and 0.55** (H, tuned by the Art Director on the first machine). With the key geometry of section 5, the top face lands in the light band, the screen-left face in the mid band, and the screen-right face in the shade band, which matches the F004 upper-left-lit convention and the 2D floor. Edges are hard but anti-aliased with a narrow smoothstep so they hold at the phone's fit-all scale without shimmer. The point-light contribution passes through the same ramp, so lamp light reads as a band shift, not as a smooth gradient that breaks the style.

**Rim.** A thin cool rim (fresnel term, hue 218 +/- 12, the WB fill hue) on the silhouette edge away from the key, most visible on the screen-right and back edges where the shade band meets the ground. Its job is to separate a machine's outline from the floor and from neighbours at fit-all scale; it carries the machine-over-ground separation on the shade side (target step in section 2). Rim width is capped so it never reads as an outline policy or a halo (H: set on the first machine, at most about 2 device px at fit-all on the reference phone). The rim is not a state cue and never changes with state.

**Material read: per-material ramp rows (not albedo hue alone).** Materials are separated by their **value structure through the three bands**, so they stay distinguishable in greyscale. The ramp texture holds one row per material; a mesh selects its row by UV region (one texture, one material, one draw, SRP Batcher intact). Step ratios are value ratios between adjacent bands (H, set on the first machine and checked in a greyscale capture):

| Row | Reads as | Band structure through the 3 bands | Rim weight | Edge wear (in the albedo mask, on edges only) |
|---|---|---|---|---|
| Painted steel (`steel_*`) | Painted plate | Even steps, about 1.3:1 between adjacent bands | Normal | Paint chipped to a lighter bare-steel edge, cool in tone, 1 to 2 art px, where hands and parts touch |
| Copper (`copper_*`) | Pipework, bearings, cylinder | **Steep** light-to-mid step (about 1.6:1) and a narrow bright sheen strip inside the light band; the shade band stays warm-dark | Slightly stronger, tinted toward cool | Edges polish brighter; verdigris patches sit in crevices in the mid band only |
| Concrete (`dim_*` and `plate_*` neutrals) | Parapet, foundations, hopper skirt | **Compressed** steps, about 1.12:1, so it reads flat and heavy | Weak | Chipped corners show a lighter fresh face; one stain streak per face at most |
| Cast iron (`steel_0`, `dim_*`) | Furnace shell, press posts and crown, drill head | **Dark, narrow** steps, about 1.15:1, the whole body in the low values; separation from neighbours comes from the rim and one lifted edge in the light band | Strongest of the four | Wear polishes the edge to a lighter, slightly warm grey; no paint chips |

Roughness is not simulated and there is no specular highlight; the sheen strip is a ramp feature, not a light model. One hand-painted accent per machine. **Emissive:** one emissive mask texture per machine (lamps, furnace mouth). State drives its intensity (lights off when stopped, dimmed when paused, FR-027); it must keep SRP Batcher compatibility (a per-material instance or a child emissive mesh instead of a property block that breaks batching; the spike chooses).

**Mesh budget (H, checked by `mesh-export` and reported in the spike).** Machine at most 3,000 triangles; depot at most 6,000; one opaque material per mesh plus the shared ramp; at most 2 shader variants in total for the C asset (variant delta against the 490 baseline reported). Unit: 1 world unit = 24 F006 art px (`ARCH-8`); pivot at the plate centre; shadow-caster flag off (blobs only, unless the spike keeps one cascade).

## 4. Contact-shadow blob

One soft ellipse per mesh, lying in the floor plane at the 2:1 projection:
- size: the footprint plus a small margin; tone: a dark cool tint (not black) with a soft falloff;
- sorted above the floor sprites and below every mesh (section 8);
- neighbouring blobs blend by alpha with a capped combined density, so a dense cluster never forms a black patch;
- baked or authored once per machine type; it never animates, so it is the same in reduced motion;
- excluded from the silhouette IoU input, like badges (audit 5.4, row "7 Uniqueness").

If the spike keeps one shadow cascade, real shadows may replace the blob on at most the selected machine. The brief's default is **blob shadows only**.

## 5. Lighting and the C1 spike

**Key light.** One directional light in the dusk direction, **colour neutral to cool**, hue held in 206 to 230 so it never warms the ground (WB §9, §14). Constant intensity, no animation, no day cycle. All geometry below is **H until the C1 spike measures it**.

- **Azimuth relative to the camera**: measure azimuth from the direction toward the camera (screen-down) as 0 degrees, screen-right as +90 and screen-left as -90. The key comes from **-100 degrees**: from the screen left, slightly behind the scene (the upper-left-lit convention of F004 and the 2D floor).
- **Elevation**: **40 degrees** (sin 40 = 0.643, cos 40 = 0.766).
- **Visible face normals**: the two visible side faces of a box face the camera at **-45 degrees (screen-left face)** and **+45 degrees (screen-right face)**; the top face points up.

| Visible face | N dot L (derived) | Band with thresholds 0.15 / 0.55 |
|---|---|---|
| Top | sin 40 = 0.64 | **Light** |
| Screen-left side | cos 40 x cos 55 = 0.77 x 0.57 = 0.44 | **Mid** |
| Screen-right side | cos 40 x cos 145: negative, clamped to 0 | **Shade** |

Every visible surface lands in a band and none sits at a terminator: top light, left mid, right shade. Shadows fall toward the screen right and front, which is where the blob sits. If the spike capture shows the left face drifting toward a band edge (0.44 is 0.11 below the 0.55 threshold), the Art Director adjusts the elevation within 35 to 45 degrees or the thresholds, and records the change. Ambient: a baked cool gradient (flat ambient colour; no probes in the prototype unless the spike shows a need). Real-time shadows are off by default.

**Lamp lights.** At most **4 warm real-time point lights** (hue 42 +/- 12) in the whole scene (WB §14). Allocation is deterministic so lights never flicker or swap by chance:
1. the depot lamp, always;
2. the selected machine's lamp, if its state has lights on;
3. then the running machines nearest the camera centre by the layout sort key, until 4.

Every other lamp is **emissive only** (emissive mask plus the ramp's light band), with no real light. A lamp that gains or loses its real light crossfades over at most 0.25 s; with reduced motion the change is instant. Intensity is constant: no pulsing, no flicker (flash rule: composite of emissive plus lights at most 3 flashes per second, measured through the `art-pipeline-v2` flash check; a new measurement for C). Radius is about one cell or less (H) so lamp pools stay local ("few and local", WB §9).

**Why this satisfies the dusk key.** The directional key sets a cool, calm base; the four lamps are the only warm sources; emissives cover the rest. That is the WB §9 mood read in real light.

**What C needs from the spike (T625).** C runs only on a **dev-only second URP asset** `F007C_UniversalURP.asset` with a Universal Renderer, assigned by DevTools through `QualitySettings.renderPipeline` before the first frame. The shipped URP asset keeps one 2D renderer. The brief needs the spike to confirm, in one machine plus the 2D floor on the Pixel with W007-D conditions:

| Need | Spike setting or check |
|---|---|
| Renderer | Forward (not Forward+); depth and opaque textures off |
| Cost features off | MSAA off, HDR off, post off |
| Shadows | At most 1 shadow cascade, or blob shadows only (the brief's default) |
| Additional lights | Per-pixel, capped at 4 (matches the lamp cap) |
| Batching | SRP Batcher compatibility of both the sprite shader and the C shader |
| Sorting | Correct order, section 8 (`C1SortingTests`) |
| Hit-testing and cue overlay | Unchanged results (look-profile rule 7 path) |
| Isolation | Release build has no `UniversalRendererData`; variant count stays 490 |
| Silhouette aliasing (H) | With MSAA off, mesh silhouettes alias against the floor. The spike measures an edge stair-step and crawl metric on a still and a 2 s idle capture at fit-all scale on the Pixel, with the shader's smoothstep edge and rim fade as the first remedy (no post). A fail is reported to the owner with the gate (rubric D8 3(b)) |
| Texture sampling policy (H) | Mesh textures: mipmaps on, trilinear, anisotropic filtering 1 (an orthographic 2:1 view has no grazing planes; the spike checks it). 2D floor and environment: bilinear with mipmaps for zoom-out, anisotropy 1. Both policies are reported with the capture |
| Hand review | The URP and quality-settings diff is reviewed by hand (OPS-5): `check-settings-noise.ps1` does not cover them |
| Pixel gate (hypothesis thresholds) | Frame p95 at most 16.7 ms and GPU time at most 8 ms at 60 Hz. For orientation, the F006 baseline GPU is 1.73 ms mean and 2.5 to 2.6 ms p95 (audit 1.2); the spike also reports a frame time within 2x the F006 baseline (R06). Variant and SetPass deltas reported |

If the spike fails any item, the owner is told before the full C prototype is built. **The owner gate T643 decides continue, adjust or stop C**; this brief takes no part in that decision and the first C machine (T626) waits for it. Per Q2, C is built to full parity unless the owner decides otherwise.

## 6. Floor and environment (2D, shared stylized look)

The floor and environment are 2D sprites in the shared stylized material language: soft painted metal and concrete, edge wear, gentle ambient occlusion baked into the art, at lower detail than the machines because the meshes carry the detail (H: about 64 to 96 px per world unit, set in M2; the meshes, not the floor, supply sharpness).

- **Materials**: same materials as B §4 (painted steel, cast iron, concrete, copper, grating), at lower detail and baked into the sprites.
- **Ground and deck**: `floor_*` and `plate_*` tones from the WB §9 anchor band; plate tops read against the field (`plate_1` Y 0.185 on `floor_2` Y 0.070). Same `starter-platform` ground family (WB §5).
- **Lighting of floor sprites**: unlit by default (Sprite-Unlit), cool ambient painted in, so the mood anchors are measurable on the ground and the floor is never lit by lamps (L-5 preserved). If the spike prefers a lit floor, the ramp's darkest ground step stays at or above Y 0.045.
- **Boundary and background**: flat unlit silhouettes at `dusk_far_0`, sky band `dusk_sky_0` to `dusk_sky_1`; no text, power lines, pylons, cooling towers, vehicles, roads, lit windows or lamps (WB §11).
- **Trunks**: the existing trunk lane look, static; machines link only to the depot.
- **Grouping**: neutral site logic only (an even distribution on the layout lattice); never by production chain (WB §12). A shared slab carries no line between machines.

## 6a. Memory table, M2 scope (shared format; all figures derived, H until the M2 build report)

Scope: 4 machines at stage 0, the depot, the environment, one stage-1 machine, finish tier 1, selection and effects. Formats: ASTC 6x6 = 0.444 B/px, ASTC 4x4 = 1.0 B/px (R05 constants). "Unlevered" uses B's R05-style basis (emissive at the albedo format and size, the environment at B's planning figure). "Levered" applies C's two levers: a half-size 4x4 emissive and a lower floor density (64 to 96 px per world unit, shown at 96, the upper bound). Where no lever applies, both columns carry the same figure.

| Layer | Format | Mip policy | Unlevered, MB | Levered, MB |
|---|---|---|---|---|
| Mesh albedo, 5 meshes (four machines, depot) | 512 x 512, ASTC 6x6 (0.12 MB each) | mips on, trilinear | 0.60 | 0.60 (no lever) |
| Emissive masks, 5 meshes | 512 x 512 ASTC 6x6 (unlevered); 256 x 256 ASTC 4x4 (levered, 0.07 MB each) | none | 0.60 | 0.35 |
| Shared ramp texture | a few rows, uncompressed | none | under 0.01 | under 0.01 (no lever) |
| Mesh data (vertex and index buffers) | H basis: at most 3,000 triangles per machine and 6,000 for the depot, so 18,000 triangles; about 0.6 vertices per triangle at 32 B and 2 B per index | none | 0.45 | 0.45 (no lever) |
| Floor and environment (planning estimate) | ASTC 6x6, pages of at most 1 MiB | mips on for zoom-out | 1.84 | 1.03 (0.46 at 64 px) |
| Stage-1 parts, one machine | child meshes on the same prefab, inside the albedo atlas | none | 0.03 | 0.03 (no lever) |
| Finish tier 1 | ramp row or tint and a trim mesh | none | 0.02 | 0.02 (no lever) |
| Selection frame and build ghost | 2D overlay sprites, ASTC 6x6 (same as the shared figure) | none | 0.07 | 0.07 (no lever) |
| Effects | 2D sprites, 5 effects x 8 frames at 128 x 128, ASTC 6x6 | none | 0.29 | 0.29 (no lever) |
| **Total, no mips** | | | **3.90** | **2.84** |
| With one mip level (+25 % on the mip-on rows) | | | 4.66 | 3.34 |
| With a full chain (+33 % on the mip-on rows) | | | 4.90 | 3.49 |

The mip-on rows are the mesh albedo, the emissive masks and the floor and environment. At 64 px per world unit the levered no-mips total is 2.27 MB. There are no per-frame machine sprites. The **2D floor and environment atlas obeys the 1 MiB page cap** (ASTC, pages of at most 1 MiB, `page-cap-astc.md`), so it takes one to two pages; mesh textures are each far below the cap. The figures sit below the 8 MB world-art budget; whether the extra shader variants, SetPass batches and renderers cost more than the memory saves is what the spike and M2 report.

## 7. Model reuse and the flaw tag (AD-1)

**Reuse.** C uses the same stylized machine models as Direction B's `rig-v3` source models where practical: the same silhouette types, proportions and part layout, so section 10 describes one set of forms. C adapts them for real time, and only for real-time reasons: triangle budget, a ramp UV layout instead of baked lighting, an emissive mask, a footprint blob. These adaptations belong to C.

**The flaw tag: a diagnostic for the decision record.** The approved scoring rubric has no model-versus-render split, and fresh scorers rate all eight dimensions on what they see. This tag **does not change any rubric score**. It is a diagnostic note in the decision record, so that a shared model weakness is not misread as a rendering weakness (and the reverse). Every defect noted in a C capture is tagged by an observable test, not by opinion:

1. **Clay frame (kept as evidence).** For each machine, produce one reference render of the exact exported mesh in the **same pose, camera and scale**, with a neutral grey lit-clay shader: one untextured grey albedo, shaded by plain Lambert from the key light plus the scene ambient (both reduced to their luminance, so the clay stays neutral), no ramp, no rim, no emissive, no lamps, no shadow. This is the **model reference**. It is rendered in the Unity C scene (same renderer) and stored with the capture's evidence. *Amendment 2026-12-01 (T648, checkpoint-2 device report finding 1):* this rule first read "unlit-clay shader: one flat colour". A flat clay is one grey value, so it shows the silhouette only and hides forms that read as one lump, a missing part inside the outline or stretched geometry, which step 2 has to judge. The clay is therefore lit, and `FirstMachineShowcaseTests` and `F007CMinerRenderTests` fail on a single-value clay silhouette.
2. **Disappears-under-clay test.** Put the defect next to the clay frame.
   - **Model flaw (tag M)**: the defect is **also visible** in the clay frame. Examples: a muddy silhouette, a missing part, bad proportion, forms that read as one lump, stretched geometry, a feature too thin at fit-all scale.
   - **Rendering flaw (tag R)**: the defect is **absent** in the clay frame and appears only under the C shader and lights. Examples: banding that eats a form, a rim that halos or fails to separate the outline, wrong band edges, a lamp pool that washes a face, a blob that is too dark or too large, a ground-hue shift from the key, vanishing emissive, edge crawl.
3. **Adaptation flaw (tag R)**: a defect in C's adapted mesh but absent from the source model's own clay render (decimation artefact, bad ramp UV, wrong pivot).
4. **Use.** The tag annotates the decision record next to the scores; the scores stay what the scorers gave. A defect that cannot be placed by step 2 is recorded **undetermined** with both frames, for the Art Director.
5. **Evidence per note**: capture id, machine, clay frame id, C frame id, tag (M, R or undetermined), one line why.

The test is symmetric: a flaw the clay frame shows is the model's whatever the renderer, and a flaw it does not show is the renderer's whatever the model. **The owner may extend the same tag to the other directions at checkpoint 1** (open question 5); C does not require it.

## 8. Sorting of meshes and sprites (ARCH-3)

The spike decides between two routes: (a) sprites placed at a depth, meshes in the opaque queue; (b) meshes drawn in the transparent queue with sorting orders. The brief fixes the **required result**, in a test scene with overhang (`C1SortingTests`), bottom to top:

1. floor sprites (deck, ground, trunk lanes);
2. contact-shadow blobs;
3. meshes, ordered by the layout sort key (front row over back row, the same key `WorldTapResolver` and `TryHitByDepth` use; look-profile rule 7), so what looks in front is also what a tap selects;
4. attention markers;
5. effects (steam, sparks) tied to their machine;
6. the selection frame, fully visible, never covered by a neighbour mesh;
7. state indicators and upgrade markers (with overhang, anchored to their own machine, never overlapping a neighbour's indicator, never hidden behind a taller neighbour).

Rules: a taller mesh may overhang its cell and its neighbour's rear sprites; it never hides a marker, indicator or selection frame; taps resolve through the layout envelope (`FactoryWorldLayout.MachineRectOf`), independent of the mesh, and the registered hit shapes stay disjoint and at least 44 pt (rule 7, `DepthSelectsOverlap` flag set for any pitch tighter than the envelope height).

## 9. Indicators and UX floors

The T611 state glyph set and plate family are look-independent (`contracts/look-profile.md`). In C they are 2D overlay sprites above all meshes, unlit, not touched by the ramp, rim or lamp lights. They carry state normatively; lamps, emissive and motion are secondary (R10 UX-2). Anchor: a lamp or beacon position on each mesh, defined in the manifest, inside the body and the hit area; keep-out re-derived for C's taller bodies and tested in a dense cluster (AD-7). Upgrade marker: may sit at the side when the pitch is tight (AD-8).

C meets the audit 5.9 floors without relaxation (C projection is P):
- 44 pt touch target and disjoint hit shapes;
- 24 pt glyph floor at `n_min` on every class;
- 3:1 glyph-to-plate contrast;
- 12 pt cap-height label floor; text at 100 to 200 % without losing the world framing;
- reduced motion: frame 0 / still pose, constant lamps, no light animation; every state nameable in a static frame; **no colour-only state**; shape or glyph first;
- keyboard and pointer input unchanged.

Audit cells for C marked H (lamp radius and intensity, sorting layers, renderer count, mesh frame count and so on) cite the C1 spike (T625) for their evidence; this brief states the values it needs and does not claim they are met.

## 10. Purpose sketches (FR-020, FR-021)

Written sketches only; the models come from the shared stylized set and C renders them. The four types must read as four different things at fit-all scale on the reference phone, by silhouette alone, before colour. Heights are in units of the Miner's body height `H` (a relative scale, not a gameplay number; H until the models exist). The descriptions are artistic guidance and create no mechanics (FR-021).

| | **Miner** | **Smelter** | **Press** | **Assembler** |
|---|---|---|---|---|
| Purpose read | Extracts | Applies heat | Presses with a moving assembly | Builds with tooling or arms |
| Silhouette | **Wedge**: a long, low ramp-shaped body rising toward the rear, a slanted boom with a drill head angled forward and down; reads as a diagonal | **Block and chimney**: a wide squat furnace mass with one tall off-centre stack at the rear; a plateau with a single spike | **Portal**: two tall posts and a crown beam over a narrow open throat. The **ram** (the central stem) descends through the throat onto a bed plate; it is the only central member and the throat stays open around it | **Platform and arm**: a wide, low toothed turntable base with **one** jointed arm folding over it; a flat base with an angular reach |
| Height profile | Ramp, about 0.35 H at the front rising to 1.0 H at the boom mast | Plateau about 0.8 H, one stack to about 1.6 H | Two verticals about 1.5 H joined by the crown; low bed plate | Low base about 0.5 H; arm peaks at about 1.2 H on one side |
| Proportion | Long and narrow along one isometric axis | Square and heavy | Narrow and tall | Wide and low, spread sideways by the arm |
| Moving part | Drill head on its feed boom | Hatch shutter, glow swell, and a ladle arm tilting over the mould | The ram | The single arm with its tool tip over the workpiece |
| Animation beat (continuous on the shared clock, H) | Feed down, short dwell, retract: a slow bite and a fast release | Hatch lifts, the glow swells while the body holds still, the ladle swings and pours, rest | Slow lift with a pause, a fast drop and a short hold at the bottom, return | A smooth arc out, a short touch, an arc back |
| Material rows (section 3) | Painted steel, copper accents, cast iron drill head | Cast iron shell, copper furnace body, warm mouth | Painted steel, cast iron posts and crown, copper cylinder | Teal painted steel body, steel arm |
| Reads when stopped (frame 0, reduced motion) | Drill lowered at the vein, lamp off | Ladle over the mould, mouth dark | Ram raised over the bed plate, lamp off | Arm over the workpiece, lamp off |

**C-owned differences.** None in form. The moving parts are real meshes translating and rotating in true depth rather than a fixed frame strip. Reduced motion shows the frame-0 pose. (The concept prompts C-P3 and C-P4 in section 14 are rough drafts; these sketches govern where they differ.)

**Distinctness (FR-020).** Four silhouette types (wedge, plateau with a spike, portal with a hole, flat base with a reach), four height profiles, four moving parts, four beats. Evidence: silhouette IoU on the rendered body masks at phone fit-all scale, at most 0.70 for every pair and every stage (Art Bible §7 rule, run through the Unity render step for C), with the blob, indicators and markers excluded. Aim: 0.60 or less.

**Stage 1 and finish tiers on a mesh.** Stage parts (hood, second stack, guard rail) are extra child meshes on the same prefab switched on by stage, so the base silhouette, pivot, hit envelope and indicator anchor stay fixed. Finish tiers act through the **ramp row or tint and a trim mesh**, with no new materials and no new frames.

**Depot.** A broad storage housing with a hopper and a lamp, larger and heavier than any machine, with a readable fill level. When the Store is full the depot shows full (WB §1). It is the only place trunks end.

## 11. Infrastructure (WB §10)

Every element carries one purpose line and passes the trace test (**"Can this be traced from machine X to machine Y?" must be no**). Cosmetic runs are wall or frame mounted, never flat between locations, never parallel to a trunk, no flow marks, arrows or motion. Only trunks end at the depot.

| # | Element | Purpose line | Ends at | Mount | Form in C | Trace test |
|---|---|---|---|---|---|---|
| I1 | Walkway support posts with cross-bracing | Hold the walkway above the yard | Deck | Deck rim | 2D sprite (mesh only if it must interleave with a machine) | No |
| I2 | Handrail and kick plate along the rim | Keep crew off the deck edge | Posts | Deck rim | 2D sprite | No |
| I3 | Process-water tank with a ladder | Stores process water for the whole site | Ground | Free-standing at the boundary | Mesh if tall enough to overlap machines, else sprite | No |
| I4 | Wall-mounted pipe bundle (thin, copper tone) | Feeds the tank and the yard from the ground main | Tank and ground | Boundary wall, never on the deck | 2D sprite | No |
| I5 | Wall bracing buttresses | Brace the boundary wall | Ground | Boundary wall | 2D sprite | No |
| I6 | Wall-mounted cable tray with junction boxes | Carries site cabling to the yard lamps along the wall | Wall lamp and ground | Wall or frame | 2D sprite, thin, own tone, no arrows or marks | No |
| I7 | Yard lamp masts (cool housing, warm lamp) | Light the walkway and deck at dusk | Ground | Frame or wall | Emissive only; none counts toward the 4 real lights | No |
| I8 | Drainage channel and grate at the deck edge | Drains surface water to the boundary | Ground | Deck edge | 2D floor detail, short and local | No |
| I9 | Gantry frame (stage 3) | Carries the lamp row and walkway above the yard | Ground posts | Frame | Mesh where it interleaves with machines, else sprite | No |
| I10 | Depot housing detail (service ladder, vent, lamp bracket) | Houses the depot's lamp and access | Depot | Depot body | Part of the depot mesh | No |
| I11 | Machine surroundings (apron, guard rail, work stand) | Floor wear, a guard or a stand beside one machine | The same machine or ground | Machine-local | 2D sprite | No |
| I12 | Boundary silhouette plant and yard shapes | Anonymous distant mass for the world edge | Horizon | Background | Flat unlit silhouette at `dusk_far_0` | No |

Cables and pipes are never routed between machines; I4 and I6 sit behind the deck on the boundary wall. Nothing runs parallel to a trunk; a crossing exists only as a clearly higher overhead member (the walkway I1) with visible clearance. Nothing in the background is lit, signed, vehicular, a pylon, a cooling tower, a gate or a road (WB §11). An element with no purpose line is cut. None covers a machine, cue, marker or hit area (FR-026). The World Designer checks the trace test in the SC-007 review on every class.

## 12. Stage legibility at dusk (WB §13)

Contrast figures are WCAG ratios, (L1 + 0.05) / (L2 + 0.05), derived from the WB swatches; all H until M2 captures measure them. The requirement is at least 1.3:1 for each pair (WB §13, provisional).

| Stage | How C renders it | Dusk legibility measure (derived) |
|---|---|---|
| 1 Open deck | Flat working deck, no walls, a chamfered slab lip with a lit top edge near `plate_2` (Y 0.318, permitted) and a soft occlusion crease below. Plate tops near `plate_1` (Y 0.185) against the ground field (`floor_2`, Y 0.070). Machines stand on it with blobs | Deck against ground: 1.96:1 |
| 2 Walled yard | A parapet wall of bolted steel and concrete panels with buttresses, as 2D sprites in the shared floor style. **Face** about Y 0.12 (cool fill baked in), **top cap** about Y 0.19 (rim-lit), mid-value between the sky zenith (Y 0.124) and the haze (Y 0.279) so the cap reads against either | Face over ground field **1.42:1**; cap over zenith **1.38:1** and over haze **1.37:1** |
| 3 Gantry line | A dark steel gantry frame over the yard, a mesh where it must pass in depth. Members read against the cool zenith; the cool rim lifts a lit top edge so the frame stays apart from the background silhouette. It carries purpose lines I1, I6, I7 and I9 | Lit edge over `dusk_far_0` (Y 0.056) about **2.3:1**; members over zenith at least 1.3:1. **The gantry rim must hold against the dusk silhouette**: if the measured edge falls under 1.3:1 the stage fails, and the rim width and edge value are adjusted before any other change |

The base silhouette, pivot and indicator anchor of each machine stay fixed across stages (section 10). A stage that cannot be told from another in the captures is a finding.

## 13. References (textual criteria)

No game, studio or artist names (AD-10). The references are criteria a reviewer can check on a capture; reference games inform principles only (FR-007).

- **Shape language**: chunky, simplified industrial forms with a clear dominant shape per machine; bevelled edges that catch the rim; no greebling that is not readable at fit-all scale.
- **Shading**: exactly three value steps per form plus a thin cool rim; clean band edges; no smooth gradients on bodies; lamp light is a band shift.
- **Material**: matte painted steel, worn edges, one accent colour per machine; no gloss.
- **Colour**: cool, mid-value surroundings; amber only at lamps, furnace mouth and the depot lamp; the WB §9 swatches.
- **Depth**: shapes overlap clearly; blobs ground each machine; nothing floats.
- **Noise limit**: at most one texture detail per face; no detail finer than the 24 pt glyph floor reads as noise at fit-all.
- **Consistency**: floor and meshes share palette, edge wear and softness, so the two layers look painted by one hand.

## 14. Optional concept prompts

Drafts for a mood or form check only. Each is **CONCEPT — not in-engine evidence**. None is generated under this task; any generation needs the T639 go and the R14 provenance route. No reference image, no img2img. Lint: each passed `art_pipeline.checks_v2.check_prompt_lint` against `tools/art-pipeline/prompt-denylist.json` (run via `uv run` with `PYTHONPATH=.`, no problems; seeds logged).

| Id | Label | Subject | Seed | Prompt |
|---|---|---|---|---|
| C-P1 | CONCEPT — not in-engine evidence | Miner | 6241 | stylized industrial ore miner machine on a steel plate, low wedge body with a diagonal drill boom, matte painted metal with worn edges, three-tone cel shading with a thin cool rim light, soft blob contact shadow, dusk, warm lamp on a cool blue-grey yard, isometric 2:1 view, plain background |
| C-P2 | CONCEPT — not in-engine evidence | Smelter | 6242 | stylized industrial smelter, wide furnace block with one tall chimney stack, glowing amber furnace mouth, matte painted steel, three-band toon shading, cool rim light, soft contact shadow, dusk, isometric 2:1 view, plain background |
| C-P3 | CONCEPT — not in-engine evidence | Press | 6243 | stylized industrial press, symmetric portal frame with a narrow central stem and a heavy ram above a base, matte painted steel, three-band toon shading, thin cool rim, soft blob shadow, dusk, isometric 2:1 view, plain background |
| C-P4 | CONCEPT — not in-engine evidence | Assembler | 6244 | stylized industrial assembler, broad low turntable body with one jointed arm folding over a work table, teal accents on painted steel, three-band toon shading, cool rim light, soft contact shadow, dusk, isometric 2:1 view, plain background |
| C-P5 | CONCEPT — not in-engine evidence | Environment and floor | 6245 | stylized industrial work deck seen from an isometric 2:1 view, flat painted steel plates on a cool blue-grey ground, drainage grate, low kerb, soft ambient occlusion, matte materials, dusk light, no machines, no text, plain background |
| C-P6 | CONCEPT — not in-engine evidence | Stage 1, open deck | 6246 | stylized open industrial deck at dusk, isometric 2:1 view, chamfered slab edge, lit plate tops against cool blue-grey ground, no walls, a few small warm lamps, matte painted steel, no text |
| C-P7 | CONCEPT — not in-engine evidence | Stage 2, walled yard | 6247 | stylized walled industrial yard at dusk, isometric 2:1 view, bolted steel and concrete parapet wall with buttresses, wall face and top cap clearly separate from ground and sky, cool blue-grey light, matte materials, no text |
| C-P8 | CONCEPT — not in-engine evidence | Stage 3, gantry line | 6248 | stylized industrial gantry frame over a work yard at dusk, isometric 2:1 view, dark steel members with a lit top edge against a cool blue sky band, walkway and small warm lamps, matte materials, no text |

## 15. Production route and provenance

- **Machines and depot**: the shared `rig-v3` source models, adapted for real time (section 7), exported through the **`mesh-export`** route of `contracts/art-pipeline-v2.md` (FBX or glTF). Checks: unit and scale, pivot, triangle count, material and variant counts, shadow-caster flag. Silhouette IoU runs through a Unity render step. Flash, indicator-anchor and contrast checks per the contract table.
- **Floor and environment sprites**: the **`render-hd`** route (Blender, headless batch) at the lower C density. Checks from the contract table that apply: canvas, pivot and frames; pass alignment (union bbox, one pivot) where a pass is used; silhouette IoU for stage parts; indicator anchor and keep-out where the floor carries cue anchors; texture-memory estimate against the 1 MiB page cap and the budget (section 6a); key-colour absence; reproducibility (re-render diff within the contract tolerance; CPU, fixed seed, denoiser off, pinned versions); and the prompt lint for any generated texture input. The flash check does not apply to static floor sprites.
- **Later asset paths**: `art-source/f007/prototype/C/` and `Assets/IdleFactory/Art/F007/Prototype/C/`. This task writes none.
- **Provenance** per `art-pipeline-v2.md`: `look: F007-C`, `pipeline: v2-prototype`, `route: mesh-export` or `render-hd`, `artDirectionBrief: specs/007-stylized-industrial-visual-reboot/reviews/directions/C.md` (this version), `artBibleVersion: "none (prototype brief)"`, `reviewedBy` written in its own commit by an independent reviewer. Generated textures need a commercial-use licence and a logged prompt and seed.
- Blender and ComfyUI MCP are used only after a verified tool call; final pixels come only from the headless batch.
- The brief governs; nothing ships. Production waits for T639; the first C machine (T626) also waits for T625 and the owner gate T643.

## 16. Self-check against AD-1

| AD-1 requirement | Where |
|---|---|
| Defined ramp or toon shader, 3 bands and a rim, with per-material rows | Section 3 |
| Key geometry that puts a visible face in every band | Section 5 |
| Contact-shadow blob per machine | Section 4 |
| At most 4 warm real-time lamp lights, or emissive plus probes | Section 5 |
| Directional key in the dusk direction | Section 5 |
| Reuses the shared models; a rule separating model flaws from rendering flaws | Section 7 (clay-frame diagnostic tag; no effect on rubric scores) |
| Memory, floor, infrastructure, stages and prompts at parity with the other briefs | Sections 6a, 10 to 14 |

## 17. Traceability

| Source item | Section |
|---|---|
| R06 decision: floor and environment 2D, B style, lower detail | 1, 6 |
| R06 decision: machines and depot as real-time meshes with a stylized lit shader | 1, 3 |
| R06 decision: B's models reused where practical | 7 |
| R06 decision: directional light plus baked ambient (dusk mood) | 5 |
| R06 decision: UI Toolkit unchanged | 1 |
| R06 renderer constraint and route C1 | 5 |
| R06 rationale: free rotation, dynamic lights, any zoom, no per-frame sprite memory | 1 (stated as potential, not prototype evidence) |
| R06 feasibility gate: sorting, cue overlay and hit-testing, variants, frame time | 5, 8 |
| ARCH-2: dev-only second URP asset, shipped asset keeps one 2D renderer, 490 variants | 5 |
| ARCH-3: sorting of floor, mesh, shadow, marker, effect, selection frame, indicator with overhang | 8 |
| AD-1 (five items) | 3, 4, 5, 7 (table in section 16) |
| PERF-6: absolute Pixel budgets and URP settings list | 5 |
| OPS-5: hand review of URP and quality diff | 5, 15 |
| T624: 2D floor and environment in the B style | 6 |
| T624: references | 13 |
| T624: purpose sketches | 10 |
| T624: infrastructure list | 11 |
| T624: stage legibility | 12 |
| FR-007: brief with material, lighting and colour references; concept images not in-engine evidence; no copying | 3, 5, 13, 14 |
| FR-008: Miner, Smelter, Press, Assembler, Depot; floor; infrastructure; states; animation; selected-machine UI; lighting | 1, 3, 5, 6, 9, 10, 11 |
| FR-010: hybrid; what is real-time 3D and its cost | 1 |
| FR-020: distinct silhouette, height, proportion, animation | 10 |
| FR-021: purpose of each machine | 10 |
| WB §9 mood anchors | 2, 5 |
| WB §10 infrastructure, trace test | 11 |
| WB §13 stage legibility | 12 |
| WB §14 C conditions (ramp floor Y 0.045; at most 4 lamps; cool key) | 2, 3, 5 |
| Audit 5.9 UX floors; C projection P | 9 |
| Audit C cells marked H cite the C1 spike | 5, 9 |
| Look-profile rule 7 (depth selection) | 8 |
| Look-profile rule 9 (renderer) | 5 |
| Art-pipeline-v2 `mesh-export`, provenance | 3, 15 |
| Prompt lint (AD-10) | 14 |
| Independent review C-1 (key geometry) | 5 |
| C-2 (memory table, page cap) | 6a |
| C-3 (stage contrast figures, gantry rim) | 12 |
| C-4, X-4 (per-material ramp rows, iron) | 3 |
| C-5 (sketch alignment, ram) | 10 |
| C-6 (aliasing, texture sampling policy) | 5 |
| C-7 (`render-hd` route) | 15 |
| C-8 (infrastructure parity, prompts, stage and finish policy) | 10, 11, 14 |
| C-9 (site cabling) | 11 |
| C-10 (shade band against ground, rim step) | 2, 3 |
| X-1 (flaw tag, no rubric effect) | 7 |
| X-3 (look id `F007-C`) | header, 15 |
| X-5 (OD7-10 approved 2026-11-29) | header |

## 18. Open questions for owner checkpoint 1 (T639)

1. Does the brief's default of **blob shadows only** suit, or should one real shadow cascade be allowed on the selected machine if the spike permits?
2. Lamp allocation: depot, selected machine, then running machines nearest the camera centre. Is that the right priority, or should the depot lamp share a slot?
3. The gantry frame and tall tanks as meshes only where they must interleave with machines: accept, or keep all environment 2D?
4. Floor sprites **unlit** by default (mood anchors easy to measure): accept, or ask the spike to test a lit floor?
5. Extend the clay-frame diagnostic tag to the other directions' decision records, or keep it for C only?

### 18.1 Owner answers at checkpoint 1 (T639, 2026-11-29)

Recorded verbatim in [owner-checkpoints.md](../owner-checkpoints.md). Verdict: "Adjust", namely "Just apply my answers". These answers now govern this brief.

1. Shadows: **blob contact shadows only**. There is no real-time shadow cascade, not even on the selected machine.
2. Lamp allocation: the priority stands (depot, selected machine, then the running machines nearest the camera centre).
3. Environment: gantry frame and tall tanks are **meshes only where they must interleave with machines**. The C1 spike's sorting result decides which ones.
4. Floor: unlit stays the default, and **the C1 spike (T625) also measures a lit-floor variant**. Its result is reported for T643.
5. Clay-frame tag: it is extended to all directions' decision records (A and B as well as C).

### 18.2 Owner decisions at the C1 gate (T643, 2026-11-30)

Recorded verbatim in [owner-checkpoints.md](../owner-checkpoints.md). These answers now govern this brief and supersede 18.1 where they differ.

1. C continues (decision "Continue"). T626 takes over the "T626 must own" list in [C-spike.md](C-spike.md) §7.
2. Floor: **lit floor** (answer "Lit floor"). This replaces 18.1 item 4. T626 designs the floor chunking and the lamp allocation per chunk within Forward's limit of 4 lights per renderer, and measures the whole-world cost.
3. Multi-row pieces such as the stage-3 gantry are **meshes** with row-consistent depth (answer "Mesh if multi-row (Recommended)"). Single-row pieces stay 2D. This refines 18.1 item 3.


## 19. T628: the C environment and the mesh world integration (2026-12-03)

**Status**: implemented under `F007-C`, awaiting independent Art Director, World Designer and QA review. `reviewedBy` is empty in every provenance file of `art-source/f007/prototype/C/environment/`.

### 19.1 What was built

- **Art (route `render-hd`, 96 PPU, Blender 5.2.1 Cycles, rig-v3, 96 samples, no denoiser)**: floor, ground, site patch, kerbs, back wall, side wall, buttress, **wall corner pilaster**, gantry (upright, truss, lamp), conduit, walkway, tank, rail, drain and the three deposits and slot plates. Raw renders are 1152 x 960; periodic slabs are cropped to 280 x 216 tiles. **Route `scripted`**: sky, skyline silhouette, marks and effects, drawn from the A drawings resampled by 2 (48 to 96 PPU). Generator, route and version are in each family `provenance.json`; the driver is `art-source/f007/prototype/C/environment/pipeline_c_environment.py`.
- **Pitch**: 70 x 54 F006 art px (2.9166667 x 2.25 world units), which is the F006 lattice pitch (`LayoutPitch.HasF006Cell`).
- **Lessons applied** (T623 and T626/T627 reviews): the deck reads over the ground by value (deck over ground 1.438, floor tile has no shared seam grid with the ground), the wall face over the ground (1.534, after remediation round 1), the wall top over the sky band (1.937), the skyline foot against the ground (1.388); the silhouette has a horizon edge at its foot; the stage-3-style corner pilaster closes the wall corners; the finish-tier patch has a rim and a purpose line; no near-key colours remain after the resample (checked); atlas pages stay under the 508 px cap (`details.maxCanvas` is in every report).
- **World wiring (carry-over b)**: `LookProfileWorldViews.Apply(profile, catalog)` builds one `MeshMachineWorld` when the profile draws meshes (after `LookRendererHook` applied the dev renderer; a build without the renderer logs `lookprofile.renderer.unavailable` and draws no meshes), sets the explicit sprite material of the profile (`SpriteMaterialPolicy`, spike finding F1), and gives the grid, the depot, the markers, the effects and the indicators the `SortOrderTable`. The slot view draws a mesh through `MeshMachineView` (the mesh key is the catalog machine key, mapped by `LookProfile.MeshPrefabFor`, fails closed and is logged once as `world.mesh.unmapped`). The depot draws one of the four depot meshes by fill state. The lamp pool reads the real world: every drawn machine registers its lamp level (`MachineLampLevel`), the depot lamp is registered by the depot view, and the lit floor chunks (`LitFloorChunks`, 2 x 2 cell chunks) read the pool.
- **Retired duplicates**: `LookProfile.MeshSet` is derived from `meshMachines` (one store); the DevTools `C1SortTable` now reads `SortOrderTable.ForPrototypeC()`.
- **Importer**: C imports at 96 PPU, bilinear, full-rect for tiled pieces.
- **Depot `IndicatorAnchor`**: already present in the exported depot nodes (`depot-*/*.nodes.json`) and prefabs; the depot shows no indicator, so `MeshMachineSpec.RequiredNodes` for `Motion None` stays `Body` and `LampWork`. Nothing needed to change.

### 19.2 Carry-overs

1. **(a) Running state through the real path.** `SlotRenderers.Advance` passes the cue-row state to `MeshMachineView.Advance(ms, reduced, running)`. A stopped machine holds its still carriage and spin and its lamp level is 0 (`MachineLampLevel`: Running 1, Paused 0.4, others 0). Test: `F007CWorldMeshTests.AStoppedMachineHoldsItsStillPose...` (the real `SlotGridView` over the C profile applied through `LookProfileWorldViews`).
2. **(b) Orders.** Marker, slot overlay, effect, frame and indicator orders come from the C sort table (`SlotRenderers.ApplyOrders`, `EffectPoolView.SetSortOrders`, `AttentionMarkerView.SetSortOrders`, `MachineIndicatorView.SetSortOrders`). Test: `F007CWorldMeshTests.TheOrdersOfTheSlotMesh...`, and `C1SortingTests` on the full scene still passes.
3. **(c) Smelter SetPass in the real world** (workstation, editor Play Mode, the real C world with site, lit floor and 12 slots; `F007CWorldMeshTests.TheSmelterInstanceAndTheLitFloorAreMeasured...`, log `T628-MEASURE`): world without machines 6 SetPass calls; one Smelter instance 8 (+2); one Miner 8 (+2); twelve Smelters 8 (+2); twelve Miners 8. The Smelter shares the toon material of the Miner, so the measured cost is per machine kind and does not grow with the instance count. The batches counter reads 0 in the editor and is not reported. Triangles: 1480 (world only), 2908 (one Smelter), 20174 (twelve Smelters), 47440 (twelve Miners).
4. **(d) Lit floor G2, real world.** The lit floor (key plus lamp variant on 2 x 2 chunks) against the unlit floor (one tiled run) on twelve Miners: CPU render mean 1.572 ms (lit) against 1.588 ms (unlit), a difference of -0.016 ms, so within the noise of the harness and not a measurable CPU cost. SetPass calls: the lit-floor runs read 8 to 12, the unlit run 20 (the unlit tiled run does not batch with the chunk renderers). **Caveat**: this is a workstation CPU-side measure of `Camera.Render`; the GPU fill cost of the lamp loop, which T625 measured on the Pixel (+0.31 ms GPU mean over a key-only floor on the synthetic world), is a device measurement. The existing timing test `F007CLitFloorTests.TheLitFloorCostIsMeasuredOnTheWorkstationAgainstTheUnlitFloor` was not changed. **Pixel protocol for the owner (not run)**: (a) acquire `unity,emulator,gpu`; (b) build the prototype player with the C profile selected and `-noProfilerAutoconnect`; (c) install on the Pixel 11 Pro with `adb -s <serial>`; (d) start the real game (not the Showcase) with nine machines at stage 2; (e) per run: 120 s screen-off cool-down, 30 s warm-up, 58 s sample (the T642 protocol), once with the lit floor and once with `UseLitFloor(null)` (the unlit variant); (f) record GPU mean and p95, present p95, dropped frames, SetPass and PSS; (g) pass if present p95 is at most 16.7 ms and GPU p95 at most 8 ms, as in `reviews/checkpoint-2/device-report.md`.
5. **(e) F2 (`FactoryDeckView.CellSize`).** The site-owned C profile never reaches the F006 deck pitch path: `FactoryDeckView.UseSiteEnvironment(true)` turns the F006 deck off, the deck draws no tile and logs no `world.layout.pitch.f006only` error (`F007CSiteWorldTests.ASiteOwnedProfileNeverReachesTheF006DeckPitchPath...`). In addition the proposed C pitch (70 x 54 art px) is equal to the F006 pitch, so even a read of `FactoryDeckView.CellSize` would give the layout pitch (`F007CEnvironmentTests.ASiteOwnedCProfile...`). No migration is needed for C.
6. **(f) Findings of T626 and T627.** T626 F2 (rim only on bevels): carried, art and owner decision on the device. T626 F4 (faint lamp pool on the floor): carried; the lamps-lit crop `test-results/t628-shots/crop-lamps-lit.png` shows the real pool on the C floor and the owner judges it on the device. T626 F6 (edge wear as geometry): carried, art. T627 F5 (finish tier 1 reads by colour alone): carried to the owner on the device; the finish-tier-1 capture is `c-finish-tier1-stage2.png`. T627 F7 (Press contact sheet phases): done, the captures `c-press-phase-0_0`, `4_5`, `6_0` and `10_5` are in the capture set. T627 F8 (Depot HIGH against FULL by pixel counts): carried to the owner on the device; the world capture shows the HIGH depot.

### 19.3 Tests

`F007CEnvironmentTests` (EditMode): pitch and ownership, the C set against the catalog and the manifests (canvas and pivot, 96 PPU, bilinear), the 508 px atlas cap, purpose lines, stages 0 to 2 with the corner, the finish-tier patch, a null art set throws, a flag and family that disagree fail closed, the mesh set is derived, the depot fill-to-mesh mapping, the F2 proof, import rules. `test_f007_c_environment.py` (pytest): checks per family on the committed pixels, provenance v2, the 96 samples and no denoiser, the value steps (deck over ground at least 1.25, wall face over ground at least 1.3, wall top over sky at least 1.3, skyline foot over ground at least 1.3), `reviewedBy` empty. `F007CSiteWorldTests` (PlayMode, `StandalonePlayer`): zero moving pixels over 120 frames under reduced motion with a control run, a steady frame allocates nothing, stopped machines are static, the F2 bypass. `F007CWorldMeshTests` (editor Play Mode): carry-overs a to d. `F007CWorldCaptureTests`: the capture set, not a gate.

### 19.4 Known gaps

- The ghost preview draws nothing in mesh mode.
- The lit floor GPU cost on the real world is a device measurement (protocol above).
- Corner, side-wall legibility and the figure/ground read at the owner distance are judged by the Art Director and the owner on the captures and on the device.

### 19.5 Remediation round 1 (2026-12-03, after the QA, Architect, Art Director and World Designer reviews of `0e3ef277`)

Status: `reviewedBy` stays empty in every provenance file (the independent Art Director review is its own commit).

**M1, framing (camera finding).** The real game camera frames `layout.Bounds` only (`RunCameraFraming.FrameContent`, FitAll), for A, B and C alike: Bounds is x 0.00..8.75, y 0.00..9.00 world units, and the stage-2 site extent is x -3.52..12.26, y -3.44..18.27. Only 41 % of the site height is inside the real frame, so the sky, the gantry truss and lamps and the front kerb, rail and drain lie outside the game's frame by the existing framing rule of every look. This is not a C regression and is not changed here (the framing is owned by the run camera, not by the look): it is recorded as an owner-visible fact for the device pass. The capture rig, which cropped the site, now frames the whole stage-2 site (sky band and one zenith tile, skyline, truss, lamps, wall, deck, front kerb, rail, drain), with the sky width limited to the deck width. All captures and the SC-007 crops were retaken: the truss, lamps, kerb, rail and drain crops are non-empty (3082, 301, 1671, 1749 and 1040 distinct colours).

**M2, lit-floor chunk seams.** Root cause: a pooled floor chunk renderer kept a stale non-uniform transform scale (measured 1.67 x 0.96 on chunk 11), so a lamp-variant chunk was drawn over its neighbour and the two chunks z-fought by material. `SiteEnvironmentView` now sets the scale to one after the sprite, draw mode and size are set, for the chunk path and the generic path. Test `F007CWorldMeshTests.TheLampLightOnTheFloorHasNoStepAcrossAChunkBoundary` renders the lit world, the same world with every chunk forced to the key variant and the bare floor, differences the luminance, skips pixels a machine covers, and pins the jump across every chunk edge (the cross-edge difference minus the mean same-side slope, 4 px steps) at 3 of 255 at most. Before: 45.9 (raw luminance step at a chunk edge, the stretched chunk). After: 1.64. The crops `crop-lamps-lit.png` and the new `crop-chunk-boundary.png` (a lamp chunk meeting a key chunk) are retaken.

**S1, wall face against the outer ground.** Wall face material 2.65 -> 2.8 (from 2.4 in the first commit) and ground 0.76 -> 0.69. Art measure (cross-family check): wall face over ground 1.36 (first commit) -> 1.534; deck over ground 1.398 -> 1.438; wall coping over sky band 1.937 (unchanged); skyline foot over ground 1.428 -> 1.388. Engine capture, the Art Director's regions (outer ground, wall face, deck of the first cell): ground RGB (63, 68, 83), wall RGB (74, 83, 110), deck RGB (91, 106, 148); Y+0.05 ratios: wall over ground 1.266 (the Art Director sampled about 1.17), deck over ground 1.819; simple RGB-mean wall over ground 1.245. Both measures are in `test-results/t628-shots/site-dump.txt`.

**S2** The skyline foot reads against the ground at 1.388 (art) and the capture shows the silhouette edge against the darker ground in the retaken `crop-skyline.png`. **S3** The finish-tier-1 patch is registered as a lit chunk, so it takes the key, ambient and lamp light of the deck around it; it is one chunk of its own, never split across a lamp boundary. It reads at deck value with its rim and seams in `c-finish-tier1-stage2.png`. Purpose line confirmed in manifest and provenance: "Reinforced hardstanding for the depot approach: a framed steel-rimmed pad laid on the deck grid". **S4** `atlas_page_cap.details.maxCanvas` is written by the checks and asserted at most 508 (`test_f007_c_environment.py`). **S5** `LookProfileWorldViews.Apply` refuses a mesh profile whose renderer hook fails (coded error, no mesh world, site cleared, `SpriteMaterialPolicy.Explicit` null); `[StandalonePlayer]` test `AMeshProfileWithNoRendererHookIsRefusedWithTheCodedErrorAndTheWorldDrawsNothingForIt`. **S6** `MeshMachineWorld.Dispose()` destroys the lamp pool host and runs when the world is replaced; test `AfterAFrameOnlyTheLampPoolOfTheLiveWorldRemains`. **S7** `SpriteMaterialPolicy.Explicit` is reset in every `Apply` overload, in a `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` hook and in the test teardowns. **S8** `PixelProbeTheDrawOrderOnTheRealWorldIsFloorThenMeshThenMarkerAndFrame` probes the draw order on the real `SlotGridView` world, and the sort asserts use the exact table values. **S9** The vacuous `heldSpin` assert is gone and the reduced-motion assert pins carriage and spin for 30 steps.

**Notes.** N1: `SortOrderTable` validation requires a row stride of at least 4 (EditMode test). N2: the front-row plate Y is cached on the layout. N3: F2 (tasks.md:454) closes with the three looks: C is on the F006 lattice, and B and C use the site-owned bypass (`UseSiteEnvironment`). N4: the raw-render guard of the art tests warns with the reason when the raw renders are missing. N5: `c-depot-fill-{0,20,60,100}` and their crops are in the capture set.

**Carried to the owner (device pass).** T626 F2 (rim only on bevels), T626 F4 (faint lamp pool on the floor), T626 F6 (edge wear as geometry), T627 F5 (finish tier 1 reads by colour alone) and T627 F8 (Depot HIGH against FULL). The real game camera does not frame the sky, truss or front rail (M1).

### 19.6 Remediation round 2 (2026-12-03, after the re-reviews of `c1a42f59`)

**F1 camera decision (visible, unchanged).** The run camera frames only `layout.Bounds` (about 41 % of the site height) for A, B and C. Sky, gantry truss and lamps and the front kerb, rail and drain are cropped in play for every look. It is not changed here; it is the owner decision at M2 and T639 (see also `A.md` section 9 and `B.md` section 20).

**R1, sky tile seams.** Cause: the zenith block and the sky band were drawn as tiled runs (`SpriteDrawMode.Tiled`). Every tile of a run samples its edge texel together with the neighbouring texel of the atlas page at each join, which drew a 1 px dark line along every tile join (capture: (51, 65, 89) on a (79, 100, 131) sky at a vertical join, (59, 69, 91) on (94, 107, 135) at a row join; a step of about 40 of 255). The sky art itself is flat to its edge pixels. Fix: `SiteArtSet.StretchesSky` (true for C, whose zenith and band are horizontally uniform) makes `SiteEnvironmentView` draw each sky piece as one `Sliced` quad of the full size, so there is no inner join at all. Test `F007CWorldMeshTests.TheSkyHasNoStepAcrossTheTileJoins` renders 600 x 440 px of the upper sky and pins the largest step between neighbouring pixels at 2 of 255: before about 40 (capture), after 0.00. Looks A and B are unchanged (their sky is still tiled; their band is not guaranteed horizontally uniform and they are outside this task). Captures retaken.

**R2, scale root cause: found.** Unity itself rewrites the transform scale when a `SpriteRenderer` leaves a Tiled or Sliced mode: probed in `TheProbeLogsWhatTheSpriteRendererSettersDoToTheTransformScale` (log `T628-MEASURE renderer setter probe`): a renderer at scale 1 that was Tiled with `size` 5.83 x 4.5 goes to scale (1.999, 2.000) when `drawMode` is set back to Simple, and a later switch to Tiled with another sprite gives (0.457, 1.750). The pooled site renderers switch between Simple, Tiled and (now) Sliced across stage and finish-tier changes, so a reused renderer arrives with a stale non-unit scale that the sprite mesh then multiplies (the stretched chunk of M2). The view resets the scale to one after its setters. Test `EveryPooledSiteRendererHasUnitScaleAfterRefreshesThatSwitchTheDrawMode` pins unit scale for every pooled renderer over seven stage and tier changes that use all three draw modes.

**R3, refusal behaviour.** When `Apply` refuses a mesh profile it now also hides the world: the game objects of the grid, deck, effects, depot link, deposit, marker, indicator and site views are deactivated, so the previous look's machines are never shown without a site. The views keep the previous look's configuration in memory, hidden; the next successful `Apply` (any overload) reconfigures and shows them. The player test checks both directions.

**R4, atlas page cap.** `check-report.json` of every C family already carries `atlas_page_cap.details` with `cap` 508 and `maxCanvas` (largest 378, background; 366 boundary, 280 floor and infra, 272 fx, 240 marks and slots, 192 deposits), asserted at most 508 by the C art tests; the Unity atlas pages are measured separately by the atlas step. Nothing needed to change; the value is not null.

**R1b, sky join (round 2b).** The stretched sky quads still showed a horizontal line at the zenith/band join (column x 100 of `c-normal-stage2`: (78,100,131), (73,93,123), (57,74,100), (79,100,131), a step of about 22 of 255): the edge texels of a quad blend with the empty atlas padding, which is a partial alpha over the clear colour, and the two quads only abutted. Fix: each stretched sky quad runs 0.1 world units below its rect (`SiteEnvironmentView.SkyOverlap`), so its lower edge lies under the quad drawn after it (zenith under band, band under the ground and skyline). Test `TheSkyHasNoLineAtTheTileJoinsAndTheZenithBandJoin` now measures the whole window including the join: max horizontal step 0.00, max vertical kink (pixel against the mean of its neighbours two pixels away) 1.00 of 255, limit 2. The retaken captures show flat (78,100,131) across rows 72 to 75 in c-normal, c-stage0, c-stage1 and c-finish-tier1.

### 19.7 Reviews (T628, commit f5def896)

The final verdicts are on `f5def8963e20cca800d74d488d5f2bfb9eaad832` (remediation rounds 1, 2 and 2b). QA PASS was on `0e3ef277`; the final QA follows on the commit that records these reviews.

- **Art Director (Technical Artist lens): APPROVE.** F1 (capture rig), F2, F4, F5, N1 and F9 are resolved. F3 (wall over ground about 1.25 on the engine capture, short of +10 %), F6 and F7 are accepted, and the run-camera cropping of F1 is accepted as an owner decision (section 19.5). The Art Director did not verify F8, the T626 and T627 items, or F11. Recorded as `reviewedBy` in the eight `provenance.json` files under `art-source/f007/prototype/C/environment/` (the driver has no review-only mode; the field was written directly, no output hash changed).
- **World Designer: APPROVE_WITH_CONDITIONS** (on `c1a42f59`). Both conditions have since been met: the sky seams (R1, R1b) and the run-camera note in `A.md` and `B.md`. WD1, WD2 (rig), WD3 and WD5 to WD7 are resolved or accepted. WD5, the subtle finish-tier-1 patch, stays carried as T627 F5.
- **Software Architect: APPROVE**, no conditions. Nits, not changed: an exception inside `Apply` before `SetWorldVisible(true)` would leave the views hidden; the sky test thresholds are pixel-sensitive across GPUs.

**Accepted deviations.** Wall over ground about 1.25 (F3); F6 and F7; the run camera crops the site (F1).

**Carried items.**

- The run camera crops the site for all looks: owner decision at M2 and T639.
- The lit-floor GPU cost on the Pixel: owner device protocol, section 19.2 (d).
- T626 F2, F4 and F6 and T627 F5 and F8 go to the device and the owner.
- The depot touch target goes to T634.
- The ghost preview draws nothing in mesh mode.
- The mesh path is covered only by editor tests (the player suite covers the site-owned and refusal paths).

## 20. R1 amendment (T655, 2026-12-11): A's colours and a warmer dusk on C's shapes

**Status**: built into the `F007-C` profile by T655 (Issue #903), awaiting independent Art Director, UI/UX and QA review (the worker's own checks are not an approval). The owner picked the R1 mockup variant "V2, but the lights of V1" (`mockups/r1/README.md`, T654): V2's strong, saturated, wide-palette colours with a lighter, warmer floor, and V1's light (key light, lamp glow, dusk sky). Meshes, silhouettes, motion code and renderer are unchanged.

### 20.1 Colour ramps (`art-source/f007/prototype/C/r1/`)

- The 4-column ramp rows (shade, mid, light, sheen) are rebuilt from A's per-material palette ramps by `r1_ramps.py` (pure Python, deterministic, no model). The meshes keep their UV1 rows, so no mesh or provenance hash changed. Four ramp sets: `base` (Press, Depot: steel, copper, concrete), `miner` (the Miner family: steel row = A copper, copper row = one step brighter), `smelter` (concrete row = A brick), `assembler` (steel row = A teal).
- Each band stores `target colour / albedo of the row's reference swatch / gain 2`. The shader reads it through the new `_RampGain` (Range 1..4, 2 in R1), so bright A colours above 1.0 are reachable. A target on the reference swatch shows exactly the A colour in that band.
- A ramps used: steel_0..3, copper_0..3, brick_0..3, teal_0/m0/m2/1, conc_1..4, dim_0/1 (glass), each with a saturation factor (steel 1.10, copper 1.25, brick 1.35, teal 1.15) so the colours read as V2's.
- **Cast iron has its own ramp** (A has none): A's steel scaled to value 0.62 and blended 45 % toward copper_0, so it is warm (red above blue), darker (light-band luminance 79 against steel 146), rougher (narrow steps: the sheen band is 1.06 over the light band, steel 1.36; no polish strip) and carries the strongest rim weight (1.0 against steel 0.55).
- Measured on the ramp targets (display 8 bit, light band): steel 137/147/168, copper 222/134/64, brick 165/107/92, teal 80/178/165, iron 89/76/76.

### 20.2 Light

- **Key**: the directional key moves from the C hue 218-cool-white toward the A dusk: hue 40, saturation 0.16 (about 255/241/214), still from the screen left at 40 degrees (`MeshLookSettings.DuskKeyLight`). **Deviation from section 5 and WB 10** (key hue 42 from lamps only, cool directional): this is the owner's pick of V1's light. The fill stays hue 218 (`AmbientColour` unchanged), so shadows stay cool and the warm/cool split of section 5 is kept in spirit.
- **Lamps**: the lamp lens emissive colour is A's `lit_0` (#ffd36b). A running machine glows it, a stopped one is dark (see 20.5). The cap of four real lamps (`LampAllocator`) is unchanged.
- The shade floor (Y 0.045, cool) and the rim are unchanged.

### 20.3 Deck, pads, ground, walls and sky (owner pick: V2's colours for the floor, pads and ground, V1's dusk sky)

The owner's pick outranks the WB 9 ground band (Y 0.045 to 0.115, hue 215 to 225) and the "lamps only are warm" rule. The first T655 build kept the band; the reviews (Art Director, World Designer) found that it did not deliver the picked floor, pads, ground and sky, and the parent decided that the pick wins. The deviations are recorded here for World Bible v0.4 and Art Bible v2 (T667, T668). Targets are sampled from `mockups/r1/R1-chosen-phoneP.png` (the V2 floor about 118, 112, 113; pad about 42 to 64; wall brown; sky 55, 45, 70 at the top to 241, 153, 105 at the horizon).

| Surface | How | R1 value (measured on the committed art unless marked) | Old value |
|---|---|---|---|
| Deck (lit-floor chunks) | `_DeckGain` (1.17, 1.02, 0.83) on both floor materials, the floor tile art unchanged | warm grey-tan, **predicted** Y 0.16, red above blue (the first build measured the ungained lit deck at 100.8, 110.0, 136.8 in Unity; the target 118, 112, 113 over that gives the gain). The Unity measurement is `F007CR1LookTests` (pending the integration run). The gain no longer clamps the hue, so the warm key and the lamp pools read on the deck | Y 0.0879, hue 221.9 |
| Site patch (tier 1) | graded sprite, class `patch` | Y 0.163, hue 357 (matches the lit deck) | Y 0.100 |
| Slot pads | graded sprite, class `pad`, three plates | empty Y 0.040, occupied 0.039, locked 0.054; near-neutral dark (like the mockup pad 42 to 64) | Y 0.067 to 0.099 |
| Outer ground | graded sprite, class `ground` | warm dark mauve, mean Y 0.038, hue 286, 100 percent of pixels at or above the void floor Y 0.028 | Y 0.059, hue 222 |
| Walls, kerbs, buttress, corner | graded sprite, class `structure` | warm brown, mean Y 0.068 to 0.085; wall face over ground 1.41:1 (needs 1.3) | Y 0.09 to 0.13, cool |
| Gantry, conduit, tank, walkway, rail, drain | graded sprite, class `metal` | darker warm metal, no tone above V 0.65 | cool |
| Sky | zenith (56, 46, 72), band from the zenith through a rose (190, 108, 98) to the horizon (241, 153, 105), drawn in `env_draw_c.py` | band mean Y 0.21 (cap 0.30), horizon Y 0.425, wall coping over the horizon 3.75:1 | blue-grey, mean Y 0.19 |
| Far skyline | flat (50, 36, 52), foot darker | mean Y 0.019, foot Y 0.0115, foot under the ground 1.44:1 (needs 1.3) | Y 0.047 |
| Ore pile | gain on the light band (up to +40 percent above luma 52 to 112) and a small warm shift; the shade band and the amber specks stay | light band about +16 percent at the 90th percentile of luma | Art finding 5: too dark in the light band |

How: `art-source/f007/prototype/C/r1/r1_environment.py` tone-maps the display luma of each committed T628 pixel onto a three-anchor ramp of its class, so the panel seams and bolts stay; the ungraded T628 outputs are the byte copies in `r1/environment-src/` (the Blender raw renders are not committed), and `pipeline_c_environment.py` calls the same function when the raw renders are present. Provenance of the five render families records `r1Grade` and `reviewPending: true`; `reviewedBy` stays empty for the reviewer.

Checks kept: void floor (every ground pixel at or above Y 0.028, all graded ground and sky pixels opaque), mood cap (no region mean above 0.30: sky band 0.21, deck predicted 0.16), pad under machine (the machine-to-pad separation is measured in Unity: the first build measured machine Y 0.152 over pad Y 0.077, the pads are now darker; lit machines 0.15 over a pad 0.04 is 2.1), trunk and build-here readability (trunk keyline 3.8:1 and amber core 2.35:1 over the predicted deck; the build-here dashes over the empty pad at least 3:1, see `test_f007_c_r1_environment.py`). **Lamp separation 6:1** (lamp core over the ground field, sampled outside the glow radius) holds against the outer ground (Y 0.038: lit_0 core about 0.7 gives 8.3:1); it cannot hold against the lighter deck (even pure white would be 5:1 over Y 0.16), so the 6:1 rule is read against the outer ground and the deck is covered by the pool contrast. Recorded for WB v0.4.

**Deviations from WB 9 / WB 10 and C.md section 2** (owner pick, recorded for T667 and T668): (1) the ground band Y 0.045 to 0.115 at hue 215 to 225 is replaced by a warm deck (about Y 0.16) and a warm dark mauve outer ground (Y 0.038, hue 286); the check constants live in `env_checks_c.py` (`R1_GROUND_*`); (2) the directional key and the deck are warm, not only the lamps (20.2); (3) the cosmetic infrastructure may be warm brown (no tone above V 0.65, `INFRA_WARM_V_MAX`); (4) the sky is the orange-to-mauve dusk with a mean Y 0.21, brighter than the old blue sky, below the 0.30 mood cap; (5) the outer ground, the walls and the pads are unlit art and carry their own colour; they do not react to the key light.

### 20.4 Cycle pace (Art Director note)

- Every machine loop is **1.4 times** as long as in T626/T627 (`MeshMotion.PaceFactor`): Miner 1750 to 2450 ms, Smelter 2000 to 2800 ms, Press 1500 to 2100 ms, Assembler 2400 to 3360 ms. Reason: the owner asked for "somewhat slower", and 1.4 is the smallest step at which the 8 fps stepped frames are visibly calmer on the phone while a cycle still finishes within about 3 s, so the machine still reads as working, not idle.
- The loop stays a pure function of the shared clock (`ms`) and the simulation state, so it stays in step with the simulation (FR-031); reduced motion and a stopped machine still hold frame 0 (FR-030, SC-010). Only the loop length changed, not the frame table.

### 20.5 Lamp mechanism

`MachineLampLevel.For(state)` (Running 1, Paused 0.4, others 0) drives `MeshMachineView.SetLampLevel`, which sets `_EmissiveIntensity` on the per-view toon material; `_EmissiveColor` is `lit_0`. The new test `F007CR1LookTests.TheLampLensesGlowLit0WhileTheMachineRunsAndGoDarkWhenItStopsThroughTheRealGridPath` drives it through the real grid path (running, then waiting, then running again) and checks the property values and the lens pixels.

### 20.6 Where the A palette lives

`art-source/f007/prototype/C/r1/palette-f007-a.json` is a byte-equal copy of A's palette (sha256 recorded in `r1/manifest.json`). `r1_ramps.py` reads it, so the cleanup T666 may delete all of `art-source/f007/prototype/A/`. The pytest `test_f007_c_r1_ramps.py` checks the copy against A's original while A exists and the manifest hashes afterwards.

### 20.7 Open for the reviewers

- Whether the warm key and the warm deck (V1's light on V2's floor) read well on the Pixel (T665); the Unity measurement of the deck is pending the integration run.
- Whether the outer ground (Y 0.038) is too dark against the lighter deck at 640 x 360; the lower value keeps the lamp separation and the void floor.
- The ore pile keeps its blue-grey rock and amber specks and only lifts its light band (Art finding 5); a warmer iron ore (the V2 mockup shows a tan pile) is a reviewer or owner call.
- The Blender raw renders are not committed, so a future change of the layout must regenerate them (`env_render_c.py`) and the driver applies the same grade.
