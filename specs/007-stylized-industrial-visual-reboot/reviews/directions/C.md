# Direction C brief: Hybrid 2.5D (T624)

**Status**: Draft brief for owner checkpoint 1 (T639). It governs the C prototype; nothing here ships (FR-016). It changes only on the owner's explicit word.
**Author**: Art Director (World Designer lens), Medium tier. **Independent review**: required before T639; the author does not review this document.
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
| No post | No bloom, lens flare or grade as a mood device (AD-9). Emissive glow comes from the emissive texture and the lamp light, not from post. |

## 3. Shading: the C shader

A single custom ramp (toon) shader for all meshes, SRP-Batcher compatible (H: confirmed in the spike), Forward, no depth or opaque texture dependency.

**Three bands.** The diffuse term (N dot L from the key, plus the capped lamp lights) is quantised into three steps looked up in a small ramp texture shared by every mesh:
- **light band**: surfaces facing the key and lamps; the machine's base colour at full value;
- **mid band**: the broad body of every form; base colour stepped down in value, nudged cool;
- **shade band**: undersides and the side turned away from the key; base colour stepped further down in value and pushed toward cool fill, never to black. Its floor is set so the mesh stays distinguishable from the ground behind it (a measured value step, set in the spike capture; H).

Band edges sit at fixed N dot L thresholds (starting values 0.15 and 0.55, H, tuned by the Art Director on the first machine). Edges are hard but anti-aliased with a narrow smoothstep so they hold at the phone's fit-all scale without shimmer. The point-light contribution passes through the same ramp, so lamp light reads as a band shift, not as a smooth gradient that breaks the style.

**Rim.** A thin cool rim (fresnel term, hue 218 +/- 12, hue per WB fill) on the silhouette edge facing away from the key. Its job is to separate a machine's outline from the floor and from neighbours at fit-all scale. Rim width is capped so it never reads as an outline policy or a halo (H: width set in the first machine; at most about 2 device px at fit-all on the reference phone). The rim is not a state cue and never changes with state.

**Material read.** Matte painted steel, edge wear in the albedo, one hand-painted accent per machine. Roughness is not simulated; no specular highlight. Emissive: one emissive mask texture per machine (lamps, furnace mouth). State drives its intensity (lights off when stopped, dimmed when paused, FR-027); it must keep SRP Batcher compatibility (a per-material instance or a child emissive mesh instead of a property block that breaks batching; the spike chooses).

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

**Key light.** One directional light in the dusk direction: low, from the upper left behind the scene (azimuth about 215 degrees, elevation about 25 degrees, H), colour **neutral to cool**, hue held in 206 to 230 so it never warms the ground (WB §9, §14). Constant intensity, no animation, no day cycle. Ambient: a baked cool gradient (flat ambient colour, no probes in the prototype unless the spike shows a need). Real-time shadows off by default.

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
| Hand review | The URP and quality-settings diff is reviewed by hand (OPS-5): `check-settings-noise.ps1` does not cover them |
| Pixel gate (hypothesis thresholds) | Frame p95 at most 16.7 ms and GPU time at most 8 ms at 60 Hz. For orientation, the F006 baseline GPU is 1.73 ms mean and 2.5 to 2.6 ms p95 (audit 1.2); the spike also reports a frame time within 2x the F006 baseline (R06). Variant and SetPass deltas reported |

If the spike fails any item, the owner is told before the full C prototype is built. **The owner gate T643 decides continue, adjust or stop C**; this brief takes no part in that decision and the first C machine (T626) waits for it. Per Q2, C is built to full parity unless the owner decides otherwise.

## 6. Floor and environment (2D, shared stylized look)

The floor and environment are 2D sprites in the shared stylized material language: soft painted metal and concrete, edge wear, gentle ambient occlusion baked into the art, at lower detail than the machines because the meshes carry the detail (H: about 64 to 96 px per world unit, set in M2; the meshes, not the floor, supply sharpness).

- **Ground and deck**: `floor_*` and `plate_*` tones from the WB §9 anchor band; plate tops read against the field (`plate_1` Y 0.185 on `floor_2` Y 0.070). Same `starter-platform` ground family (WB §5).
- **Lighting of floor sprites**: unlit by default (Sprite-Unlit), cool ambient painted in, so the mood anchors are measurable on the ground and the floor is never lit by lamps (L-5 preserved). If the spike prefers a lit floor, the ramp's darkest ground step stays at or above Y 0.045.
- **Boundary and background**: flat unlit silhouettes at `dusk_far_0`, sky band `dusk_sky_0` to `dusk_sky_1`; no text, power lines, pylons, cooling towers, vehicles, roads, lit windows or lamps (WB §11).
- **Trunks**: the existing trunk lane look, static; machines link only to the depot.
- **Grouping**: neutral site logic only (an even distribution on the layout lattice); never by production chain (WB §12). A shared slab carries no line between machines.

## 7. Model reuse and the flaw-attribution rule (AD-1)

**Reuse.** C uses the same stylized machine models as Direction B's `rig-v3` source models where practical: same silhouette, proportion and part layout, so the three machine sketches in section 10 describe one set of forms. C adapts them for real time, and only for real-time reasons: triangle budget, a shared ramp UV layout instead of baked lighting, an emissive mask, a footprint blob. These adaptations belong to C.

**The rule: telling a model flaw from a rendering flaw.** A weak shared model must not count against C's rendering, and a weak C renderer must not hide behind the model. Every defect found in a C capture is tagged by an observable test, not by opinion:

1. **Clay frame.** For each machine, produce one reference render of the exact exported mesh in the **same pose, camera and scale**, with a neutral grey unlit-clay shader: one flat colour, no ramp, no rim, no emissive, no lamps, no shadow. This is the **model reference**. It is rendered in the Unity C scene (same renderer), and stored with the capture's evidence.
2. **Disappears-under-clay test.** Put the defect next to the clay frame.
   - **Model flaw (tag M)**: the defect is **also visible** in the clay frame. Examples: a wrong or muddy silhouette, a missing part, bad proportion, overlapping forms that read as one lump, stretched or broken geometry, a feature too thin at fit-all scale.
   - **Rendering flaw (tag R)**: the defect is **absent** in the clay frame and appears only under the C shader and lights. Examples: banding that eats a form, a rim that halos or does not separate the outline, wrong band edges, a lamp pool that washes a face, a blob shadow that is too dark or too large, a ground-hue shift from the key, emissive that vanishes, shimmer or crawl on a band edge.
3. **Adaptation flaw (tag R)**: a defect present in C's adapted mesh but absent from the shared source model's own clay render (decimation artefact, bad ramp UV, wrong pivot) counts as R.
4. **Scoring.** M findings are logged against the model line and are shared by every direction that uses that model; they are not scored in C's rendering dimensions. R findings are scored in C's rendering dimensions (materials, lighting, shadow, depth and readability, mood). A finding that cannot be placed by step 2 is recorded as **undetermined** and goes to the Art Director with both frames; it is not scored until resolved.
5. **Evidence per finding**: capture id, machine, the clay frame id, the C frame id, tag (M, R or undetermined), one line why.

This test is symmetric: a flaw the clay frame shows is the model's whatever the renderer, and a flaw the clay frame does not show is the renderer's whatever the model.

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

Written sketches only; the models come from B's set and C renders them. The four types must read as four different things at fit-all scale on the reference phone, by silhouette alone, before colour. Heights are ratios of the plate width (H, set by the models). The descriptions are artistic guidance and create no mechanics (FR-021).

| | **Miner** | **Smelter** | **Press** | **Assembler** |
|---|---|---|---|---|
| Purpose read | Extracts | Applies heat | Presses with a moving assembly | Builds with tooling or arms |
| Silhouette | Low wedge: a sloped hood rising from the front corner to the back, with a diagonal drill boom projecting out and down; asymmetric, leaning | Wide furnace block topped by one tall, narrow chimney stack; the only vertical mass in the set | Portal: two uprights, a crown beam and a heavy ram head above a base; symmetric, open in the middle | Broad, low, horizontal body on a work table with two jointed arms folded above it |
| Height profile | Lowest: about 0.6 of plate width, boom reaching about 0.9 | Highest: body about 0.8, stack to about 1.6 | Tall but narrow: about 1.2 | Medium: about 0.7, arms to about 1.0 |
| Proportion | Wide and long, shallow | Square block, one thin tower offset to the rear | Narrow footprint, tall | Widest footprint, shallow |
| Moving part | Drill head on the boom | Stack haze and the furnace-mouth glow (the shutter lifts) | Ram head | Arms pivoting on the table |
| Animation beat | The drill head travels down the boom, turns, and returns in a steady cycle | The mouth glow rises and settles as the shutter lifts; haze lifts from the stack | The ram rises slowly, pauses, then drops with a short hold at the bottom | The two arms swing in alternation between table and tool, with a brief dwell at each point |
| Accent | Wedge stripes, one amber lamp on the hood | Amber furnace mouth, the strongest warm patch | One amber lamp on the crown beam | Teal accent panel (palette carry-over), one lamp on the arm mast |
| Reads when stopped | Boom parked up, lamp off | Mouth dark, no haze | Ram held up, lamp off | Arms folded, lamp off |

**Distinctness (FR-020).** The four are separated on four independent axes: *wedge/lean* (Miner), *tower* (Smelter), *open portal* (Press), *wide and low with arms* (Assembler); on height profile (lowest, highest, tall-narrow, medium-wide); on moving part (rotating boom head, glow and haze, vertical ram, swinging arms); and on beat (continuous cycle, slow rise-and-settle, rise-pause-drop, alternating swing). Evidence: the silhouette IoU on the rendered body masks at phone fit-all scale, at most 0.70 for every pair (Art Bible §7 rule, run through the Unity render step for C), with the shadow blob, indicators and markers excluded.

**Depot.** A broad storage housing with a hopper and a lamp, larger and heavier than any machine, with a readable fill level. When the Store is full the depot shows full (WB §1). It is the only place trunks end.

## 11. Infrastructure (WB §10)

Every element carries one purpose line and passes the trace test (**"Can this be traced from machine X to machine Y?" must be no**). Cosmetic runs are wall or frame mounted, never flat between locations, never parallel to a trunk, no flow marks or motion. Only trunks end at the depot.

| Element | Purpose line | Form in C | Trace test |
|---|---|---|---|
| Walkway support posts | Hold the walkway above the yard | 2D sprite (mesh only if it must interleave with a machine) | No: ends at ground and walkway |
| Process-water tank | Stores process water for the whole site | Mesh if tall enough to overlap machines, else sprite | No: one end at ground; no run to any machine |
| Wall bracing | Braces the yard wall | 2D sprite on the wall | No: wall to ground |
| Gantry frame (stage 3) | Carries the overhead walkway over the yard | Mesh where it interleaves with machines, else sprite | No: rests on boundary supports, touches no machine as input |
| Drainage grate | Carries rain off the deck | 2D floor detail, short and local | No: does not span two locations |
| Site boundary parapet | Marks the edge of the platform | 2D sprite | No |
| Depot housing detail (service ladder, lamp bracket) | Lets crews reach the depot lamp and hopper | Part of the depot mesh | No: a support, never an input |
| Wall-mounted cable tray | Carries site wiring along the wall | 2D sprite, thin, own tone, no arrows or marks | No: one end at the wall, the other at the boundary |

An element with no purpose line is cut. None covers a machine, cue, marker or hit area (FR-026). The trace test is checked by the World Designer in the SC-007 review on every class.

## 12. Stage legibility at dusk (WB §13)

| Stage | How C renders it | Legibility check |
|---|---|---|
| 1 Open deck | Flat working deck, no walls. `plate_1` tops (Y 0.185) read against the ground field (Y 0.070); `plate_2` rim (Y 0.318) permitted. Machines stand on it with blobs | Deck edge and ground tell apart by the ground band, not by outline |
| 2 Walled yard | The deck enclosed by a wall sprite whose top edge and face are authored for separation. The key's cool light is baked into the wall face, so the wall reads as a structure rather than a ground extension | Wall top over sky band and wall face over ground each at least 1.3:1 (WB §13, provisional); measured, not by outline alone |
| 3 Gantry line | A gantry frame above the yard, a mesh where it must pass in depth, carrying its purpose lines; the cool rim lifts its outline against the sky zenith | The frame reads against the sky and does not merge with the `dusk_far_0` silhouette |

A stage that cannot be told from another in the captures is a finding.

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

These are drafts for a mood or form check only. **CONCEPT — not in-engine evidence.** They are not generated under this task, and any generation needs the T639 go and the R14 provenance route. No reference image, no img2img. Lint: each passed `art_pipeline.checks_v2.check_prompt_lint` against `tools/art-pipeline/prompt-denylist.json` (run via `uv run`, no problems; seeds logged).

| Id | Seed | Prompt |
|---|---|---|
| C-P1 | 6241 | stylized industrial ore miner machine on a steel plate, low wedge body with a diagonal drill boom, matte painted metal with worn edges, three-tone cel shading with a thin cool rim light, soft blob contact shadow, dusk, warm lamp on a cool blue-grey yard, isometric 2:1 view, plain background |
| C-P2 | 6242 | stylized industrial smelter, wide furnace block with one tall chimney stack, glowing amber furnace mouth, matte painted steel, three-band toon shading, cool rim light, soft contact shadow, dusk, isometric 2:1 view, plain background |
| C-P3 | 6243 | stylized industrial press, symmetric portal frame with a narrow central stem and a heavy ram above a base, matte painted steel, three-band toon shading, thin cool rim, soft blob shadow, dusk, isometric 2:1 view, plain background |
| C-P4 | 6244 | stylized industrial assembler, broad low body with a work table and two articulated arms, teal accents on painted steel, three-band toon shading, cool rim light, soft contact shadow, dusk, isometric 2:1 view, plain background |

## 15. Production route and provenance

- Models: B's `rig-v3` source models, adapted for real time (section 7), exported through the **`mesh-export`** route of `contracts/art-pipeline-v2.md` (FBX or glTF), with `mesh-export` checks: unit and scale, pivot, triangle count, material and variant counts, shadow-caster flag. Silhouette IoU runs through a Unity render step. Flash, indicator-anchor and contrast checks per the contract table.
- Later asset paths: `art-source/f007/prototype/C/` and `Assets/IdleFactory/Art/F007/Prototype/C/`. This task writes none.
- Provenance per `art-pipeline-v2.md`: `look: C`, `pipeline: v2-prototype`, `route: mesh-export`, `artDirectionBrief: specs/007-stylized-industrial-visual-reboot/reviews/directions/C.md` (this version), `artBibleVersion: "none (prototype brief)"`, `reviewedBy` written in its own commit by an independent reviewer. Generated textures need a commercial-use licence and a logged prompt and seed.
- Blender and ComfyUI MCP are used only after a verified tool call; final pixels come only from the headless batch.
- The brief governs; nothing ships. Production waits for T639; the first C machine (T626) also waits for T625 and the owner gate T643.

## 16. Self-check against AD-1

| AD-1 requirement | Where |
|---|---|
| Defined ramp or toon shader, 3 bands and a rim | Section 3 |
| Contact-shadow blob per machine | Section 4 |
| At most 4 warm real-time lamp lights, or emissive plus probes | Section 5 (4 point lights, others emissive only, deterministic allocation) |
| Directional key in the dusk direction | Section 5 |
| Reuses the shared models; rule separating model flaws from rendering flaws | Section 7 (clay-frame test with M, R and undetermined tags) |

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

## 18. Open questions for owner checkpoint 1 (T639)

1. Does the brief's default of **blob shadows only** suit, or should one real shadow cascade be allowed on the selected machine if the spike permits?
2. Lamp allocation: depot, selected machine, then running machines nearest the camera. Is that the right priority, or should the depot lamp share a slot?
3. The gantry frame and tall tanks as meshes only where they must interleave with machines: accept, or keep all environment 2D?
4. Floor sprites **unlit** by default (mood anchors easy to measure): accept, or ask the spike to test a lit floor?
