# Feature Specification: Visual Direction Reboot — Stylized Industrial 2.5D

**Feature Branch**: `feat/007-stylized-industrial-visual-reboot`

**Created**: 2026-11-27

**Status**: Draft

**Input**: Owner brief "Feature 007 – Visual Direction Reboot: Stylized Industrial 2.5D" (2026-11-27). In short, the current game looks like a basic pixel-art prototype, not a polished, atmospheric industrial factory game. The owner asks for three directions to be compared in real Unity rendering: A Enhanced Pixel Art, B Stylized 3D-to-2D (the preferred candidate), and C Hybrid 2.5D. The owner then approves one direction. Only after that approval do the art rules and the pipeline get revised and the production assets replace the current ones incrementally. Gameplay, economy, saves and the 12-location model are unchanged.

## Context and authority

- **Source of truth**: `main` at `ac49f6c8` (2026-11-27). Feature numbering checked: `specs/` holds 001–006, and no `007` branch or folder exists locally or on `origin`.
- **Governing documents**:
  - `.specify/memory/constitution.md` v1.0.0;
  - `Core-Idea.md`;
  - Art Bible `F004-PAB v1.1.2` (`docs/art/F004-art-bible-v1.md`);
  - World Bible `F006-WB v0.2` (`docs/world/world-bible-v0.2.md`);
  - Feature 004 (`specs/004-visual-identity/`);
  - Feature 006 (`specs/006-world-first-factory-experience/`).
- **What this feature is**: a visual direction and presentation overhaul, with visual appearance treated as a first-class product requirement. It is not a gameplay change. It is also explicitly not a polish pass on the current D24 pixel-art style. The owner asks whether that style suits the product at all.

### Feature 006 status (verified 2026-11-27)

> **Update (merge with `main` `60d3bfea`, 2026-11-27):** F006 is now closed on `main`. T546 (`reviews/readability-f006.md`), the owner's T549 visual acceptance, T550 and T551 are done. The FR-002 gate for M5 merges (the T549 verdict) is therefore met, and T641 is expected to be unnecessary. The status below records the state at specification time.

Feature 006 is **not complete** on `main`. Its review and test tasks T531–T545, T547, T548 and T560–T563 are merged; the `tasks.md` checkboxes are not yet mirrored. In `reviews/final-acceptance.md`, all ten lenses return ACCEPT WITH CONDITIONS with no blocker. These parent and owner steps are still open:

- **T530 / T546**: the SC-004, SC-005 and SC-006 readability trials. `reviews/readability-f006.md` does not exist yet.
- **T549**: the owner's visual acceptance per surface and screen class.
- **T550**: checkbox mirroring, wiki ingest, learn review and wiki lint.
- **T551**: the hook gate, `$speckit-converge` and the stale-worktree report.
- **Post-P4 carries** recorded for later Issues:
  - C-68 deep profile and a physical-device measurement;
  - AD-1 world upgrade marker;
  - AD-4 deck edge and black void;
  - AD-7 store-full marker cap.

The owner decided (Q1, 2026-11-27) that F006 closes in parallel with the F007 audit and prototype. T549 judges the F006 look as an interim state. AD-1, AD-4 and AD-7 move to F007, PERF-9 is closed by F007's M1 device baseline, and C-68 stays with F006 (FR-002).

### Current visual state (repository evidence)

Evidence:

- the F006 final captures `specs/006-world-first-factory-experience/reviews/uiux-f006-final/` (`f01-grid12-p100.png` emulator portrait, `j-tablet-G12.png` tablet);
- `reviews/final-acceptance.md`;
- Art Bible `F004-PAB v1.1.2`.

Problems found:

1. **Large unused screen areas.** The phone portrait capture shows a black band of about 22 % of the screen height above the deck and about 18 % below it. The tablet shows a black band above the deck and an unused right margin. The deck ends in a hard edge against the void (F006 carry AD-4).
2. **Machines read as small icons.** Each machine is drawn on an 80 × 64 art-pixel canvas, with a body inside a 68 × 30 footprint box (Art Bible §3.2). Every machine shares the same plate, the same height band (bodies start at canvas row 34) and the same three-tone ramp. At fit-all, a machine covers roughly 2–3 % of the portrait screen.
3. **A row-and-column grid of plates, not a facility.** Twelve identical diamond plates sit in a rectangular lattice. Straight dashed trunks run to one depot. Props are few and far between. Nothing gives the site structure, height or depth.
4. **Flat materials and flat light.** Lighting B gives each face one flat tone: top lightest, left mid, right darkest. The rules allow no gradients, no dithering, no baked ambient occlusion and no cast shadows. They allow at most 10 machine colours per sprite from a palette capped at 48 colours. The result is that steel, copper and concrete barely differ.
5. **Indicators outweigh machinery.** On the 12-machine capture, the white upgrade chevrons above each location are the highest-contrast shapes on screen (F006 carry AD-1). The red badges dominated the F004 captures in the same way.
6. **Little sense of process.** Machine loops are 6 frames at 8 fps inside the body silhouette. No machine part moves in a way that explains its job.

### What exists and is reused

- **Unchanged**: the authoritative simulation and read models, which give machine phase, blocker, cycle progress, completed cycles, rates, supply coverage, the upgrade preview and the development stage.
- **Reused presentation architecture**:
  - the layout seam (`FactoryWorldLayout`, `DeckPlan`, `LatticeLayoutBuilder`, building location ids, which are not tied to 12);
  - the machine presentation model;
  - the effect pool on the shared animation clock;
  - attention markers;
  - the depot and link models;
  - development stages;
  - the single camera writer and panel-aware framing;
  - the UI Toolkit shell, the machine card and the hub;
  - the display-preferences store with reduced motion.
- **Reused production tooling**:
  - Blender 5.2.1 with `rig-v2.blend` (orthographic, true isometric 2:1);
  - ComfyUI with Z-Image-Turbo;
  - the `tools/art-pipeline` checks;
  - provenance records;
  - the manifest-driven Unity importer;
  - the atlas page cap tests;
  - the emulator journey and capture rigs;
  - the readability trial tooling.
- **Current rendering foundation**: URP 17.6.0 with the 2D Renderer, an Unlit default sprite material and Gamma colour space. HDR, post-processing and 2D lights are off. Integer camera scaling uses `n_min`. Atlas pages are at most 512 × 512 RGBA32, uncompressed and point-filtered.

### Wiki recovery

`$speckit-wiki-query` ran on 2026-11-27, and coverage is **partial**.

**Covered:**

- the F004 visual decisions and Art Bible history ([visual-identity-art-direction](../../wiki/pages/visual-identity-art-direction.md));
- the pipeline routes and the pixel pass ([art-production-pipeline](../../wiki/pages/art-production-pipeline.md));
- the URP 2D parity settings, including the warning that 2D lights need `m_Strip2DUnusedVariants` = 0 and push shader variants above the frozen 490 ([urp-rendering-foundation](../../wiki/pages/urp-rendering-foundation.md));
- the integer camera scale and the points-versus-pixels gotcha ([pixel-camera-scale](../../wiki/pages/pixel-camera-scale.md));
- the F006 direction decision OD-9b and the dead band above the lattice already observed at P0 ([f006-p0-direction-decision](../../wiki/pages/f006-p0-direction-decision.md));
- the Android load hang caused by a 2 MiB atlas page, which led to the empirical 1 MiB page cap ([f006-android-load-hang-atlas-page-cap](../../wiki/pages/f006-android-load-hang-atlas-page-cap.md));
- the frozen B2 budgets ([f004-b2-frozen-budgets](../../wiki/pages/f004-b2-frozen-budgets.md));
- the F006 world census and effect pool ([f006-batch-5-world-and-effects](../../wiki/pages/f006-batch-5-world-and-effects.md)).

**Coverage gaps the plan's research must close:**

- high-resolution or non-pixel sprite rendering and its import settings (filtering, compression formats such as ASTC or ETC2, mipmaps, texture memory on Android);
- lit sprites, normal or mask maps, and 2D light cost on the target devices;
- real-time 3D meshes alongside the 2D renderer, including sorting and camera interplay;
- baked AO and shadow workflows in the Blender rig;
- whether the 1 MiB atlas page hang also applies to compressed textures;
- the F006 final-acceptance outcomes, which are not yet ingested because T550 is open.

## Clarifications

### Session 2026-11-27

- Q1 (F006 closeout versus F007): May the F007 audit and prototype run while F006 closes in parallel, with T549 judging the current look as an interim state? → **Answer: Yes (option A).** F006 closes in parallel. Its T549 owner acceptance judges the F006 look as an interim state that F007 is expected to replace. The F006 visual carries AD-1 (world upgrade marker), AD-4 (deck edge and black void) and AD-7 (store-full marker scale and cap) move to F007 and are not built separately in F006. PERF-9 (no physical-device data) is closed by F007's M1 audit, which measures the F006 look on the physical device (Q3). C-68 (deep profile of the unattributed steady-state allocations) stays an F006 post-P4 Issue.
- Q2 (prototype fidelity per direction): Must Directions A, B and C each be built to full prototype parity? → **Answer: Yes (option A).** All three directions are built to full parity: four machines, the depot, environment, infrastructure, states, animation, the selected-machine UI and lighting (FR-008). There is no early elimination by reduced-fidelity screening.
- Q3 (performance evidence hardware): Is a physical device available? → **Answer: Yes (option A).** A physical Android phone is available, and optionally a tablet. Prototype and final performance evidence include measurements on it, in addition to the emulator and the Windows player. The plan records the device model, OS version, GPU and screen class, and the device-use rules (exclusive use and a lease, as for the emulator).
- Q: Which lighting mood do all three directions share in the prototype? → A: **One shared new mood (option B).** It is dusk or late afternoon: warm work lights on a cool, mid-value surrounding, with no black void. It applies equally to A, B and C, so the comparison judges style and not lighting. The mood change needs World Bible `F006-WB v0.3`, approved by the owner before the M2 captures are scored (FR-007a).
- Q: Should players see the new look while only some asset families are replaced? → A: **Yes, truly incremental (option A).** The game has no live players yet. Each approved family goes into the regular build as soon as it merges, and a temporary mix of old and new styles is accepted (FR-035a).
- Q: Should machine upgrades show permanently in a machine's look, or only as a short effect at the moment of upgrade? → A: **A short effect plus 2–3 visible build-out stages per machine type (option B).** The stages are tied to existing machine-level thresholds (FR-027a).
- Q: How visible should problem indicators stay in the new look? → A: **A small, persistent indicator built into the machine (option B).** It is a status lamp or beacon carrying a shape glyph, plus machine behaviour (stopped motion, lights off). The full cause appears in the machine card on selection (FR-027b).

### Session 2026-11-27 (plan review owner decisions)

- Q: Should the owner play each direction hands-on on the Pixel before the M3 decision? → A: **Yes (O-1).** Each direction is played on a profiler-free development APK with the look switch (FR-016a).
- Q: Should M2 have owner checkpoints? → A: **Yes (O-2).** There are three go/adjust checkpoints, not eliminations, so OD7-2 full parity stands (FR-016a):
  1. after the three briefs and World Bible v0.3;
  2. after one machine per direction in-engine;
  3. at the C1 feasibility result (continue, adjust or stop C).
- Q: Should build-out stages follow the level milestones 10/25/50 and drop back on prestige? → A: **Hybrid (O-3).** Levels change the look through the build-out stages, which follow the current level and drop back on prestige. Prestige also changes the look through a persistent **facility finish tier**, derived from the existing persisted prestige count, which survives resets (FR-027a, FR-027c).
- Q: Where should the space come from to make machines at least 1.5 times larger while keeping all 12 locations? → A: **Locations move visually closer together and may be rearranged (option A).** The owner approves this in principle now, and the default view still shows all 12. The concrete geometry is decided at M3 from the prototype (FR-005).

### Session 2026-11-29 (build-out stages follow the speed milestones)

- Q: How should the build-out stages match the speed milestones, now that the milestones compound (level 10 ×2, 25 ×4, 50 ×12, 100 ×60 cumulative speed; `MachineDef` multiplies every reached milestone)? → A: **Four looks, one per reachable speed milestone (option 1).** Stage 0 is the base look; stages 1, 2 and 3 start at levels 10, 25 and 50. Stage 3 is designed as the **fully built** machine (complete housings, paint, lamps, plaque). Level 100 gets no look of its own in F007, because no machine reaches it before a prestige with the current balance (the single level-100 step of the Miner costs more than the highest prestige threshold). The earlier T646 proposal (second threshold 25 → 50) is withdrawn; its rationale had overlooked that the milestones compound.
- Q: What happens when a later feature raises what players can reach, for example by making level 100 reachable? → A: **Every reachable speed milestone gets a visual build-out stage (standing owner rule).** Machines visibly change when a newly reachable level arrives, as buildings do in games that unlock higher levels with each update. The feature that makes a new milestone reachable MUST add the matching build-out stage for every machine type in the same feature, with its art, the extra threshold and tests. A stage look that only shows a level the machine already has is presentation, not a new reward system (FR-027a).

### Session 2026-12-11 (R1 mockup pick, T654)

- Q: Which of the three R1 mockups (V1 closest to A, V2 saturated, V3 calm) should R1 be built towards? → A: "V2 aber die Lichter von v1" ("V2, but with V1's lights"). **The approved R1 mockup is `mockups/r1/R1-chosen-phoneP.png` and `mockups/r1/R1-chosen-640x360.png`.** It takes V2's colours for the machines, floor, pads and ground, and V1's light: key light, lamp glow and the dusk sky. T655 to T661 build R1 towards it, and the UI/UX and Art reviews measure against it.

### Agent-decided defaults (R1 in engine, Issue #903, 2026-12-11)

The parent decided these expert questions with the recommended default (AGENTS.md "Questions to the owner"). The owner may veto any line; specialist reviews of #903 still check them.

| Default | Reason |
|---|---|
| The cosmetic machine loops run 1.4× longer (Miner 2450 ms, Smelter 2800 ms, Press 2100 ms, Assembler 3360 ms), still on the shared clock | The owner asked for "somewhat slower"; 1.4× keeps every cycle near 3 s so it still reads as working. The owner judges the pace on the Pixel (T665). |
| The directional key light is warmed (hue 40, low saturation) as in the approved mockup's V1 light; the fill stays cool (hue 218) | The owner picked "V1's lights". This departs from WB §10 / `directions/C.md` §5 (warmth from lamps only); it is recorded in `directions/C.md` §20 for the Art Director and World Designer reviews and for the World Bible v0.4 clarifications (T668). |
| V2's warm floor, pads, outer ground and walls and V1's dusk sky are built as the owner picked them (deck measured Y 0.167, warm; machine-to-pad separation 1.74), which leaves the World Bible ground band (Y 0.045–0.115, hue 215–225) and reads the lamp 6:1 rule against the outer ground | The owner's pick names V2's floor, pads and ground and V1's sky; the first build kept the WB band and the Art Director and World Designer review asked for the pick. The deviation is recorded in `directions/C.md` §20 and goes into World Bible v0.4 and Art Bible v2 (T667, T668). |
| At 640 × 360 with 200 % text the default view keeps the whole loop and lets the location hit height fall to about 39 pt (computed 39.3 pt; 49.6 pt at 100 % text, 44.9 pt on phoneP-card); the player can zoom in to reach 44 pt, and the camera logs `presentation.scale.belowFloor` | Both cannot hold there (about 440 pt of width needed, 375 pt available). Decision condition 6 (whole loop) is the owner's explicit choice; the 44 pt floor holds on every other class and at 100 % text. The hit height is the 90 × 45 art-px hit diamond, not the 70 × 35 plate rect that the capture sidecars call `cell`; `ContinuousCameraEnginePlayTests` measures it on the real camera. |
| On that one class the fixed 24 pt indicator plate may slightly exceed its 26 art px cue box | It follows from the row above; the plate keeps its fixed screen size, which is the owner's "small, calm" request. |

The 640 × 360 / 200 % row above is no longer only an agent default: the owner approved it as an explicit exception at T665 (taste question 4, option A, below). **Superseded 2026-12-17 (portrait only, see "Session 2026-12-17").** The 640 × 360 class is a landscape class and is removed; the two rows above about it no longer apply.

### Session 2026-12-16 (R1 verdict, T665)

- Q: Confirm, adjust or reject R1 after the evaluation (rubric T662, trials T663, Pixel T664, `reviews/owner-r1-decision/index.html`)? → A: **Adjust (option 2), "R1 anpassen".** R1 stays the design basis; final approval only after R1.1 and a re-evaluation (T698, T699). All improvement items a–g are accepted, plus the owner's R1.1 sections 1–5 (composition and camera, materials and surfaces, visual hierarchy, liveliness, technical quality). Verbatim in `reviews/owner-checkpoints.md`, section "R1 verdict (T665)".
- Q1 (half build-out in portrait shows machines at 1.67× instead of 2.0×): → **B.** The half-built factory is shown larger; the machine-area factor ≥ 2.0 against F006 applies at half build-out too (FR-005, SC-004).
- Q2 (the cable bundle reads as 4–5 lines): → **B.** 2–3 visible main runs, muted matte copper, never brighter than a problem plate (FR-024, FR-029).
- Q3 (the beige 2×2 loading area above the depot): → **B.** Visually reduced and replaced by subtle industrial floor markings.
- Q4 (640 × 360 with 200 % text: about 39 pt hit height, whole factory visible): **Superseded 2026-12-17 (portrait only, see "Session 2026-12-17").** → **A.** The whole factory stays visible in the default view; zoom still reaches ≥ 44 pt. **Explicit, owner-approved exception to the 44 pt default-view floor on this one class and text scale**, verified by a test (T693).
- **R1.1 acceptance bar** (owner, verbatim list in the checkpoint record): ≥ 4 of 5 in all eight SC-002 dimensions; SC-003 40/40 kept; SC-005 ≥ 8/10 materials; upgrade opportunities recognised in an independent blind test; warnings understood without explanation; deliberate composition at every build-out stage; every supported class and text scale; Pixel targets of 60 FPS, GPU ≤ 3.5 ms in the W007-D scenario, at most one relevant hitch (≥ 50 ms) in 10 minutes, no thermal throttling, no unnecessary memory increase, no usability regression; mechanics and saves stay compatible.
- **Next owner step**: pick one of three R1.1 mockup variants (A refined R1, B living industrial world, C high-quality industrial miniature world) on `mockups/r1-1/index.html` (T690) before any R1.1 build. The owner's further ideas R1.2+ A–G are proposals only ("Future feature candidates" below).

### Agent-decided defaults (build-out stages of the 3D machines, 2026-12-22)

The owner approved the look (`mockups/m5-stages/stufen-D.jpg`, "Ja, so bauen"). The rest was decided with the recommended default; the owner may veto any line.

| Default | Reason |
|---|---|
| The Press and the Assembler follow the same pattern as the approved Miner and Smelter (`stufen-D-2.jpg`): add-ons from level 10, a new main body from level 25, a deck or tower from level 50 | The approved picture shows only the Miner and the Smelter |
| The Press grows mainly through taller cylinders; the Assembler keeps its round arch, doubled from level 25, with a cabin and a jib crane from level 50 | In the first in-game picture closed tops hid the work area of the machine in the row behind, and a square frame made the Assembler look like the Press |
| The silhouette check (SC-003, at most 70 % overlap) compares the machines without the shared ground plate and shadow; with the plate the shipped stage-0 pairs reach 77 % | The plate is identical under every machine, so it says nothing about the type |
| From level 25 the Smelter has a hot-blast stove instead of the hand bellows | The new main body in the approved picture shows the stove; the bellows would stand inside it |
| Each stage is one model with one 1024 texture pair, at most 20,000 triangles and a 40 % far model | The budget of the shipped R1 machines |
| The stage switch is immediate; it has no build-up animation of its own | The upgrade effect already plays at that moment |
| Warning signs, upgrade glyphs, lock labels, selection frames, attention markers and effects lie in front of every 3D machine | The machines write depth, so a sorting order alone let a machine hide its own warning sign |
| A tap on the body of a machine selects that machine, not the one behind it (`depthSelectsOverlap`); every location keeps one full row as its tap height | The player taps what they see; the 44 pt rule still holds |
| While the build card is open, occupied 3D machines are dimmed like the 2D ones were | C-44, FR-032 |

### Session 2026-12-22 (owner, finalisation brief)

- **Row spacing**: variant C of `mockups/m5-stages/reihenabstand.jpg`, tested value 3.6 world units between rows. The machine size stays.
- **Look**: "Mischung aus B und C" (`mockups/m5-stages/stufen-D.jpg`, `stufen-D-2.jpg`) is binding: machines slightly three-quarter, lighter turquoise green, more neutral cream, copper, brass and metal told apart, lighter shadows, a floor slightly warmer and quieter.
- **Stays in F007**: the 3D depot in the production scene, the bundled copper production lines, animation phase offsets and a full stop on standstill, all four stages of all four machine types.
- **Moved out of F007**: see "Deferred from F007 (owner, 2026-12-22)" below. FR-027c is deferred with it; every other binding requirement stays.
- The final visual acceptance, the human ratings, the Pixel measurement and the merge stay with the owner.
- **Additions of 2026-12-23** (owner: "Inklusive deiner noch sinnvollen Ergänzungen", `reviews/owner-checkpoints.md`): Press signs clear of its parts (T707), space between two warnings (T708), the moment of a new stage (T709), sparing steam and glow of the Smelter (T710), goods on the loading bay and at the depot by fill step (T711). They change no rule, no number and no save. Each can be rejected alone. Taking one out is a small change with its own tests, not always a bare revert: T707 and T708 share a commit, and the moment of a new stage draws its dust and light with the mesh of the steam.

### Agent-decided defaults (finalisation, 2026-12-22)

| Default | Reason |
|---|---|
| Every location carries the 3D ground pad, also without a machine; the build-here mark lies on it | Flat plates between 3D pads looked like two games, and low levels looked empty |
| The store reads "<1%" while it holds something but less than one percent, and its bar shows a sliver; the spoken name says "less than 1 percent used" | The owner asked for it on 2026-12-23: the bay shows crates from the first unit on, and "0%" beside them is a contradiction |
| At 150 % text and more the "+N" of the shortage field stands under its number. Known limit: "FULL" beside a shortage at 200 % text still moves the gear to a second row on a phone of 411 pt; making room needs a new header, which is F008 | "<1%" is wider than "0%" and pushed the gear down; every store figure of two digits did so before. No text is left out |
| The ground is not drawn under the opaque floor, the floor wear uses a cheap wave instead of six sines, and the machine shader has no realtime-shadow variants | Measured on the phone (T685): the GPU limit was exceeded by hidden and wasted work, not by steam or glow. The picture stays the same |
| Machines and pads turn 152° and tilt 38° | The angle of the approved picture: the front corner of the pad left of the middle, the fire door and the ladle at the front right. An earlier 208° was its mirror image (art review, 2026-12-22) |
| The Assembler stands a quarter turn on its pad | At the plain angle its arch shared 75 % of its outline with the Press; SC-003 allows 70 %. All 16 combinations of turns were computed; this one leaves the other three types exactly as in the approved picture |
| Problem sign and upgrade chevron stand on the right rim of the pad, both 24 pt, and grow upward from a fixed lower edge; with both at once the chevron takes the left rim. The Smelter pours on its right rim, so its signs stand on the left, the chevron on top (owner 2026-12-22). A Press has parts on both front corners from level 10 on, so its signs stand on the left too, higher, before the column of its frame (T707). Signs of different machines keep at least 10 pt (6 pt on the smallest phone, 360 pt wide). The chevron plate has a thin muted rim, only its arrow is bright. A tap on a sign opens its machine | On the machine they hid the fire door and the ladle; lower down they covered the machine of the next row. The full 24 pt for the chevron is the R1.1 target of T692, after two reviews failed the 0.78 size. It is larger than the "small, calm" mark of the earlier owner note, so the owner sees it in the final acceptance |
| A problem sign stays 1 second after its problem ended | A machine that waits for a moment in every cycle must not make its sign blink. Motion and lamps still follow the machine at once |
| On a tall phone the group stands closer to the middle of the picture and the yard in front is a third of a row deep | The first framing left a wide empty floor below the machines (UX review, D4) |
| Steam and glow only on the Smelter, and only while it works: four thin puffs per chimney, a soft light at the fire door and the ladle | It is the machine with a fire; steam on every machine would make the site restless and cost fill rate |
| Steam, glow and the dust of a new stage are one mesh with one small shader and no texture; at most 128 soft quads | One draw for the whole site and no texture memory, because the GPU time of the phone is the open risk |
| A new stage: the machine swells by at most 9 % and settles, light dust and a warm light, 0.9 seconds; nothing on load, on a new factory or under reduced motion | Long enough to be seen, short enough not to disturb several upgrades in a row |
| Crates in muted wood with brass bands, two pallets that always lie on the bay; the painted stripes inside the bay are gone | The bay looked like an empty marking; the wood is duller than the copper lines, so the lines stay the strongest warm colour |
| The deck has no joints or grid lines | The approved picture has none, and an upright grid ran against the turned pads (UX review) |
| A tap may wander 8 points (platform touch slop) before it counts as a drag | 12 pixels are under 5 points on a 420 dpi phone, so real taps turned into drags |
| The ground carries a drain, one closed, worn loading bay before the depot and wide soft wear | A plain repeated tile looked empty in front of the machines (art review) |
| Baked textures ship as ASTC 6x6, colour 1024, masks 512 | Masks carry no detail a phone shows; computed world-art memory falls from about 21 MB to about 13 MB |
| One main per two rows, three thin pipes per main, one branch per machine, all ending at the depot; a shallow channel under them | "2-3 visible main runs, muted matte copper" (T665 Q2). A branch exists only for a built machine, so no line runs from machine to machine; the shared main is the owner's order of 2026-12-22 (FR-024 as amended) |
| The baked colours are regraded on import (green lighter and more turquoise, cream more neutral, bright steel cooler and lighter, forged iron warmer, the dark beds and base plates blue-black); the source files stay | Reversible, and one place for all 16 machine textures |
| A tap is tested against the drawn outline of each machine (a small baked grid), front machines first; free floor falls back to the location cell | Chimneys and wheels rise above their own cell. The rule is measured on the rendered picture for all 12 locations |
| Identical machines start 7.69 s of clock apart per location; the offset survives a stage change | Stable per location, needs no saved data; a test shows no two of the 12 locations in step |
| A stopped machine runs out in 0.6 s, holds its pose and switches lamps and glow off; reduced motion does this at once and pins the rest pose | "Clean transitions"; FR-030 |
| The build card shows the chosen machine as a blue model on the chosen pad | FR-032 of F006 and C-44, now in 3D |
| The depot shows its fill as one to three groups of crates, not as separate models | The old depot had the same four fill states; crates are the smallest change that keeps the information |
| The camera frames the factory above the zoom buttons at full width when that is larger | The button column pushed the factory off centre and made it 5 % smaller |

### Agent-decided defaults (R1.1 mockup round, T689, 2026-12-16)

| Default | Reason |
|---|---|
| The R1.1 mockups are paint-overs and composites of committed R1 engine captures (`reviews/comparison-r1/` emuP partial and dense, phoneP-card partial and dense), made with a Pillow script; no generative model, no `gpu` lease | The owner asked for hours, not days; the T653 method is proven, reproducible and licence-free, and keeps the three variants comparable on identical game situations. |
| Half build-out = the `partial` capture state (6 machines, 3 build-here marks, 3 locked); full build-out = `dense` (12 machines); card open = `phoneP-card` (720 × 1280) at both states | These are the capture states the rubric and trials used, so before/after compares like with like. |
| T691–T697 form one story Issue (WU67) created by hand after T690, because the picked variant sets its exact scope; T698 and T699 are their own units | Slim MAQA rule (one Issue per story, IDs in the title); creating it before the pick would fix a scope the owner has not chosen yet. |
| R1.1 keeps the 4 build-out stages of FR-027a as planned for M5; it does not pull idea B (machine evolution) forward | FR-027a already covers stage looks; R1.1 is a fix round on the existing look, not new content. |
| The hitch fix (T696) is a pure engineering task with no owner question | The owner already set the targets; root cause and method are expert questions. |
| The new ledger units WU65–WU69 are appended at the end of the ledger, not renumbered into execution order | Open Issues #905–#909 cite WU56–WU62 by number; renumbering would desync them. The T699 gate before WU56 and WU57 is in tasks.md "Dependencies and execution order". |
| Variant D (owner request 2026-12-16) is offered on `mockups/r1-1/variant-d.html` as part of the T690 decision, not as a new task. If picked, the T690 pick reads "A plus the D site base": T692 turns the cables into a covered channel with one spine to the depot and T694 builds D's slab, bays, edge walkway and calm lower terrace as sprites; stages, finish tiers, crates, pipe bridge and masts stay in M5 (T667, T675–T680) under D's rules | Avoids duplicate work: `Prototype/C` content is redone at T673, and the stage/tier families already own that scope. Details in `mockups/r1-1/D-concept.md`. |
| D2 round (owner 2026-12-16: D accepted as direction, visuals not yet approved, machine shapes may change): concepts are procedural Blender models rendered with the game's projection (orthographic, 30° elevation, machines at 45°, one toon ramp), not paint-overs; HUD, plates and markers come from the real captures | Owner asked for spatial concepts from the Blender pipeline instead of paint-overs; one camera language answers the "inconsistent perspective" criticism. `mockups/d2/`. |
| D2 proposes a row pitch of 1.8 × the column pitch (82 pt cells and rows on emuP) and the environment as pre-rendered sprites from the same camera | Room for stage-3 plants without covering the row behind; pre-rendered sprites give 3D-quality environment at sprite cost. Both need the camera tests (T693/T697) and spike S2 before they bind. |
| Gate A (2026-12-17): the bay tap target is the whole bay cell (or plinth plus machine body), not the plinth alone | The plinth is only 39–46 pt high in every studied framing; the cell is at least 80 pt (`mockups/d2/unity-spike/gate-a/README.md` §3). Lands in T693. |
| Gate A: keep ROW 3.6; ROW 3.2 is dropped | At ROW 3.2 coverage drops (49.8 % vs 53.8 %) and the S3 overlap into the row behind gets worse (Gate A §3). |
| Gate A: the portrait coverage target of about 65 % is treated as exploratory; a width-fit framing reaches about 54 % | The factory is about square and the HUD-free portrait area is 1 : 1.81; going beyond about 55 % needs a crop or a layout change, which goes to the owner (`mockups/d2/gate-a.html`, question 3). |
| Portrait only (2026-12-17): the screen orientation is locked to portrait; upside-down portrait is off | The owner made portrait binding. A single orientation removes rotation handling; upside-down adds a rotation path with no player benefit on phones. Lands in T700. |
| Portrait only: the capture and test classes become emuP (1080 × 2400), tabP (tablet portrait, 1600 × 2560, the F006 tablet class rotated) and phoneP-card (720 × 1280, card open); the reduced minimum-size check (100 % and 200 % text) moves from 640 × 360 to phoneP-card | These are the remaining portrait classes from the F006 matrix. phoneP-card is the smallest portrait class and takes over the role of the minimum-size check. |
| Portrait only: Art Bible v1 (`docs/art/F004-art-bible-v1.md`) stays unedited as a frozen version; its landscape rules are dropped in Art Bible v2 (T667) | The repository rule freezes a versioned Art Bible; a change needs a new version. |
| B's goods wagon and C's lit skyline windows are excluded from any pick | World Bible v0.3 §4 (no vehicles or off-site routes) and §11 (unlit background); found by the Art Director review of the D round. |
| Stage, tier, crate and depot-fill swaps toggle pre-built children; never `MeshMachineView.Configure`, runtime `Instantiate` or `new Material` | The depot rebuild on every fill change is the leading suspect for the R1 hitch (T696); D must not add more of it. |
| The target values in `mockups/r1-1/reviews.md` (material HSV bands, cable S ≤ 0.45 / V ≤ 0.55, upgrade plate 24 pt with a light rim, contact shadow about 0.4, phase spread ≥ 0.25 cycle, camera ease about 350 ms on state changes only) are the starting values for T691–T695 | They come from the Art Director and UI/UX reviews; the implementers may tune them, but the re-evaluation (T698) measures the outcome, not the numbers. |

### Session 2026-12-17 (owner, brief F007-X3 §2: portrait only)

- Owner decision (brief "F007-X3 – Premium Industrial Art Direction & Portrait-Only Player Experience", §2 and §13, relayed by the X3 session; record in `reviews/owner-checkpoints.md`): **the game is portrait only, and this is binding.** Tablets stay supported as a wider portrait class. There is no landscape anywhere in the player experience. The Unity editor, desktop and the Windows test player may stay flexible. Landscape-specific requirements, tasks, tests and acceptance criteria are removed, not carried forward, and the superseded requirements are listed explicitly (FR-011b and "Superseded requirements" below).

## User Scenarios & Testing *(mandatory)*

The "user" of the decision stories (US1–US3, US7) is the owner, who decides the product's look. The "user" of the production stories (US4–US6, US8) is the player.

### User Story 1 — An honest current-state visual audit (Priority: P1)

Before anything is designed, the team records what the game actually looks like on `main` and why. The audit covers screenshots on every screen class, rendering settings, scene composition, the asset inventory, Art Bible constraints and the presentation architecture. It ends with a ranked problem list and a disposition of every F004 art constraint: preserve, relax, replace or remove, each with a reason.

**Why this priority**: Every later choice is judged against this baseline. Without it, the comparison and the "clearly different" success criterion cannot be measured.

**Independent Test**: Review the audit record. It contains:

- current captures from real builds for each required screen class and factory state;
- the ranked problem list with evidence links;
- a constraint table that covers D24 density, the 48-colour palette, no gradients, no dithering, hard outlines, flat shading, integer scaling, canvas and silhouette rules, Lighting B, the frame rules and the atlas and filter rules.

**Acceptance Scenarios**:

1. **Given** `main` at the audit commit, **When** the audit runs, **Then** captures of the current F006 look exist for each screen class in FR-011, in both factory states (FR-012), taken from real builds.
2. **Given** the F004 constraint list, **When** the audit is complete, **Then** each constraint has a disposition (preserve, relax, replace or remove) per direction A, B and C, with the reason and the evidence or hypothesis behind it.
3. **Given** the F006 carries moved to F007 (AD-1, AD-4, AD-7), **When** the audit is complete, **Then** each one appears in the ranked problem list. The F006 look's frame rate, pacing and memory on the physical phone are recorded as the device baseline (PERF-9).

---

### User Story 2 — Three directions compared side by side in the real game (Priority: P1)

The owner sees the current look and the three candidate directions side by side, in actual Unity rendering. Every look shows the same factory state, layout, camera framing and screen size. Each direction shows a detailed Miner, Smelter, Press, Assembler and Depot. It also shows a coherent industrial floor and surroundings, infrastructure that organizes the site, recognizable production states, at least one animated production process, and one selected machine with its contextual UI. A comparison of strengths, weaknesses, mobile performance, memory, production effort, maintainability and fit with future free building accompanies the screenshots.

**Why this priority**: The owner requires real in-engine evidence before deciding, and rejects concept art as a substitute. This is the first implementation milestone.

**Independent Test**: Open the comparison record. For each required screen class and both factory states, it holds four captures (current, A, B, C) made from real Unity builds at equal framing and resolution. It also holds the comparison table and the measured or estimated performance and memory figures, each labelled measured or estimated.

**Acceptance Scenarios**:

1. **Given** the prototype build, **When** captures are taken, **Then** all four looks render the same seeded game state with equal camera framing and screen dimensions, on every required screen class and in both factory states.
2. **Given** any direction, **When** its machines are viewed, **Then** the four machine types differ clearly in silhouette, height profile, proportion and animation (FR-020), and each communicates its industrial purpose (FR-021).
3. **Given** the prototype, **When** a machine is selected, **Then** its existing contextual card opens, and the machine stays visible and readable beside it on the compact mobile layout.
4. **Given** the prototype, **When** the factory runs, **Then** the simulation results, the save data and the state transitions are identical to the unmodified game for the same inputs (FR-001).
5. **Given** the prototype build, **When** a player-facing build is produced, **Then** no prototype direction is visible to players unless it is selected in a development build.

---

### User Story 3 — The owner chooses the direction, with a real alternative to "none" (Priority: P1)

The owner receives a decision brief. It holds the real screenshots, performance estimates and measurements, strengths and weaknesses, a recommended direction, and the proposed changes to the Art Bible and World Bible. The owner approves one direction, or asks for a revision. No large-scale asset production starts before the approval.

**Why this priority**: Visual quality is subjective, and the owner is the final authority (constitution VII). Producing assets before the decision would waste the most expensive work in the feature.

**Independent Test**: The decision record names the approved direction, the date and the owner. It lists any conditions, and it links the captures the owner saw. No production-family asset task is dispatched before that record exists.

**Acceptance Scenarios**:

1. **Given** the comparison record, **When** the owner decides, **Then** the decision, the conditions and the rejected alternatives with their reasons are recorded.
2. **Given** that no candidate meets the desired quality, **When** the owner says so, **Then** the design is revised and re-prototyped. The technically easiest candidate is not selected by default.
3. **Given** a direction that needs a modified projection, **When** it is proposed, **Then** the trade-offs are documented, and the change needs separate explicit owner approval.

---

### User Story 4 — Distinctive, convincing industrial machines (Priority: P1)

In the shipped game, the player recognizes each machine at a glance by what it does:

- the Miner visibly drills or cuts into the ground;
- the Smelter is a furnace with vents, exhaust and heat light;
- the Press has a heavy pressing assembly that moves;
- the Assembler has tooling, arms or a conveyor-like mechanism.

The machines are larger on screen, more detailed and made of recognizable materials (steel, copper, concrete, iron). They differ in silhouette, height and footprint artwork.

**Why this priority**: Machine appearance is the owner's primary priority, and it is the most visible gap.

**Independent Test**: Grayscale silhouette captures of the four machines in the shipped look, shown without labels to an independent reviewer, are named correctly (SC-003). The owner's comparison against the F006 captures records a clear improvement (SC-001).

**Acceptance Scenarios**:

1. **Given** the shipped machines, **When** they are shown as silhouettes only, **Then** an independent reviewer names each type correctly (SC-003).
2. **Given** any machine at the default fit-all framing on phone portrait, **When** it is measured, **Then** its on-screen area is larger than its F006 baseline by the factor agreed at the direction decision (SC-004).
3. **Given** the machine art, **When** it is reviewed, **Then** steel, copper, concrete and iron are recognizably different materials (SC-005).

---

### User Story 5 — A coherent industrial site instead of isolated platforms (Priority: P1)

The factory reads as one built place. It has concrete and metal floors, foundations and structural supports, pipes and conduits, tanks and containers, railings and walkways, beams and frames, and machine-specific surroundings. Every decorative element has a plausible industrial purpose. The site fills the screen with intent: no large black void and no hard edge into nothing. Important machinery is never hidden.

**Why this priority**: The owner calls the "twelve objects on isolated platforms" impression one of the core failures.

**Independent Test**: At fit-all on each required screen class, measure the share of the safe area that is neither world nor UI (SC-006), and run the environment-coherence review (SC-007). Confirm that no decoration covers a machine, cue, marker or hit area (FR-026).

**Acceptance Scenarios**:

1. **Given** fit-all on any required screen class, **When** the screen is measured, **Then** unused non-world, non-UI area stays within SC-006.
2. **Given** decorative infrastructure, **When** it is reviewed, **Then** each element has a stated industrial purpose. None implies item transport between machines that the simulation does not perform, and cosmetic infrastructure is visually distinct from functional depot trunks (FR-024).
3. **Given** a partially developed and a dense established factory, **When** both are captured, **Then** the site reads as one facility at both densities, and growth is visible between them.

---

### User Story 6 — Machines feel alive, and their state is readable without noise (Priority: P2)

Machines show active production, completion, paused, missing input, full output, construction and upgrade. The primary carriers are the machinery's own behaviour (moving parts, heat, exhaust, lights). Restrained indicators back them up. Problem machines stay identifiable without relying on colour. Reduced motion stops all non-essential motion, and every effect follows the authoritative simulation.

**Why this priority**: It adds life and clarity. It depends on the machine and environment art (US4, US5), so it follows them.

**Independent Test**: Repeat the F004/F006 readability trials on the new look. These are blind naming in grayscale and three colour-vision filters, and the owner's timed trial (SC-008, SC-009). Run the reduced-motion and simulation-sync tests (SC-010).

**Acceptance Scenarios**:

1. **Given** a machine in each state, **When** it is viewed in grayscale and under the three colour-vision filters, **Then** its state is named correctly (SC-008).
2. **Given** a factory with several problem machines, **When** the screen is viewed, **Then** state indicators do not outweigh the machinery visually (FR-029). The Art Director's salience review records this.
3. **Given** reduced motion on, **When** the factory runs, **Then** no decorative or machine animation plays, and state stays readable from static cues.
4. **Given** a paused, offline-returned or blocked machine, **When** it is shown, **Then** no animation suggests production that the simulation did not perform.

---

### User Story 7 — Revised, versioned art rules and a reproducible pipeline (Priority: P2)

After the decision, the approved visual rules are written down as a new, owner-approved Art Bible version. The World Bible gets a new version if the site concept changes. A reproducible pipeline produces every asset family. The pipeline covers:

- source models and materials;
- the lighting rig and the camera and projection;
- animation and sprite export;
- Unity import settings and atlas generation;
- manifests and provenance;
- automated validation and visual review.

**Why this priority**: The production assets in US4–US6 need it. Without written rules, the new look drifts across families.

**Independent Test**: Regenerate one approved asset from its committed source and record. The output matches within the tolerance the new Art Bible defines. Its provenance record is complete, and the automated checks pass.

**Acceptance Scenarios**:

1. **Given** the approved direction, **When** the Art Bible is revised, **Then** every changed rule is marked, versioned (expected to be a major version, FR-033) and approved by the owner, with a migration decision for existing assets.
2. **Given** an asset produced by the new pipeline, **When** its record is checked, **Then** it states source, licence, tools and versions, parameters, transformations, the brief, and an independent reviewer.
3. **Given** generative AI used in an asset, **When** the asset is reviewed, **Then** it has artistic review and correction before shipping, and its licence permits commercial use.

---

### User Story 8 — Incremental replacement with final owner acceptance (Priority: P1)

The approved assets replace the current ones one family at a time. Every family has its own regression checks and screenshot validation, so the game is always shippable between families. The feature ends with owner visual acceptance per surface and screen class, with before/after sheets and mobile performance within the agreed budgets.

**Why this priority**: This is the outcome the owner pays for. Incremental delivery keeps risk small and evidence reviewable.

**Independent Test**: For each replaced family, a before/after sheet, the regression suites and the screenshot checks exist on the merge commit. The final acceptance record carries an owner verdict per surface and screen class.

**Acceptance Scenarios**:

1. **Given** a family replaced, **When** it merges, **Then** all suites pass and before/after captures for the affected surfaces are recorded.
2. **Given** the completed presentation, **When** final acceptance runs, **Then** the owner records accept or reject per surface and screen class, and the success criteria are reported.

---

### Edge Cases

- **Mixed families mid-production.** Some families are in the new look and some in the old (US8). A temporary style mix in the regular build is accepted (FR-035a). It must still stay readable and functional: state cues, selection, hit areas and the readability floors hold at every merge.
- **Panel open on small layouts.** With the machine card open on the compact phone layout at 200 % text, the selected machine must stay fully visible. Larger machine art must not push it under the panel.
- **Overhang.** Taller machine artwork may overhang neighbouring locations. Hit areas and cue anchors must stay unambiguous: a tap selects the machine whose location was tapped, and a cue reads as belonging to its own machine (F004 A-03).
- **Locations not shown as machines.** Empty and locked locations must stay distinguishable from occupied ones and from decoration, by shape and value and not by colour alone.
- **Offline return, Overdrive, prestige reset, stage changes.** Visuals must reflect the authoritative state immediately after each of these. There must be no catch-up animation that implies production that did not happen.
- **Low-memory or slow devices.** Loading the higher-resolution art must not hang or crash. The F006 Android load hang on a 2 MiB atlas page is a known precedent. Higher-resolution textures must be tested on the Android emulator before any family merges.
- **Layout counts other than 12.** Test layouts must keep working (F006 SC-011). This covers smaller, larger and non-rectangular arrangements.
- **Reduced motion while an effect is in flight.** The effect stops or goes static at once, and the state stays readable.
- **Owner rejects all candidates.** US3 scenario 2 applies, and the feature loops back to US2 with a revised brief.

## Requirements *(mandatory)*

### Gates and scope

- **FR-001**: The feature MUST NOT change production, economy, balancing, content definitions, research, prestige, unlock rules, offline progress, deterministic simulation results or the save format. It MUST NOT add recipes, resource types, logistics mechanics, free-form building, regions or progression systems. Every visual MUST derive from existing authoritative state, without changing it.
- **FR-002**: F007 M1 and M2 MAY run while F006 closes (Q1). F007 MUST own the F006 carries AD-1, AD-4 and AD-7: the world upgrade marker, the deck edge and void, and the store-full marker scale and cap. The F006 closeout MUST NOT build them separately. F007 M1 MUST record the physical-device baseline of the F006 look, which closes PERF-9. C-68 stays with F006. F007 work MUST NOT write F006 artifacts, and F007 M5 production MUST NOT merge before F006 T549 has recorded its interim verdict. That keeps the F006 acceptance evidence tied to the F006 look.
- **FR-003**: The feature MUST proceed through gated milestones in this order:
  - M1, the audit (US1);
  - M2, the direction exploration and in-engine prototype (US2);
  - M3, the owner direction decision (US3);
  - M4, the Art Bible, World Bible and pipeline revision (US7);
  - M5, incremental production and integration (US4, US5, US6, US8);
  - M6, final visual acceptance (US8).

  No asset-family production task for M5 may be dispatched before the M3 decision record exists. No M5 family may merge before the M4 rules it depends on are approved.
- **FR-004**: The tasks for M4–M6 depend on the chosen direction. They MUST be generated or regenerated after the M3 decision, and `$speckit-analyze` re-run, before they are dispatched.
- **FR-005**: The owner approves in principle (clarification 2026-11-27) that building locations MAY move visually closer together, and MAY be rearranged on screen, so that machines can be larger and grouped into one connected plant. The prototype directions MAY each propose a denser arrangement. The concrete on-screen geometry for production is fixed in the M3 decision record. These things stay unchanged:
  - the 12-location model;
  - location identity, unlock order and the one-machine-per-location rule;
  - selection by location;
  - layout independence from 12 (F006 SC-011).

  Any change beyond the approved principle needs a new owner decision: a different location count, overlapping hit areas, placement behaviour, or any persisted position. Artwork MAY differ in visual footprint and height per machine type, within the overlap rules of FR-026.

### Audit and comparison (M1, M2)

- **FR-006**: The audit MUST record:
  - the current captures (FR-011, FR-012);
  - the rendering settings;
  - the scene composition;
  - the asset inventory with per-family texture memory;
  - the presentation architecture seams that a new look can reuse;
  - a ranked problem list with evidence;
  - a per-direction disposition (preserve, relax, replace, remove) of each F004 art constraint, with reasons.
- **FR-007**: Exploration MUST produce, for each of Directions A, B and C, a style brief with material, lighting and colour references. Concept images MAY support the briefs, but MUST NOT be presented as in-engine evidence. Reference games inform principles only. Assets, art styles and recognizable elements of Factorio, Satisfactory, Captain of Industry or any other game MUST NOT be copied, and every direction MUST keep an original visual identity.
- **FR-007a**: Directions A, B and C MUST share one lighting mood in the prototype: dusk or late afternoon, with warm work lights on a cool, mid-value surrounding and no black void. The World Designer MUST author World Bible `F006-WB v0.3` with this mood (replacing "dim-lit night shift" and the dark base). The owner approves it before the M2 captures are scored. Per World Bible §5 and §7, the version records a migration decision for the existing ground family.
- **FR-008**: The in-engine prototype MUST show, for each of Directions A, B and C, all at full parity (Q2):
  - a detailed Miner, Smelter, Press, Assembler and Depot;
  - a coherent floor and surroundings;
  - visible infrastructure that organizes the site;
  - recognizable production states;
  - at least one animated production process;
  - one selected machine with its existing contextual UI;
  - the direction's lighting, shading and atmosphere.
- **FR-009**: The prototype MUST reuse the existing presentation architecture wherever possible, and MUST NOT change simulation code paths. In a development build, the prototype directions MUST be selectable without affecting saves. They MUST NOT be visible to players in a release build.
- **FR-010**: Direction C MUST be evaluated as a hybrid: 2D floor and environment, detailed pre-rendered or real-time 3D machinery, controlled depth and lighting, and the existing UI Toolkit interface. The evaluation MUST state which machinery is real-time 3D, if any, and what that costs.
- **FR-011**: Comparison captures MUST cover these screen classes, each at equal framing and resolution across all four looks:
  - mobile portrait (emulator 1080 × 2400);
  - ~~mobile landscape (2400 × 1080)~~ (superseded 2026-12-17, portrait only);
  - tablet in portrait (the F006 tablet class rotated, 1600 × 2560);
  - a compact mobile layout with the machine card open (the 720 × 1280 class at `n_min` or its successor).
- **FR-011a** **Superseded 2026-12-17 (portrait only, see "Session 2026-12-17").** Replaced by FR-011b. Former text: In addition, each direction MUST be checked on the 640 × 360 phone landscape class (the F006 minimum-height class): dense factory state, 100 % and 200 % text, proposed geometry only. This reduced check is reported in the M3 brief. The 640 × 360 class is a required class for M6 acceptance (plan review UX-5).
- **FR-011b**: The player experience MUST be portrait only on phones and tablets: the Android build locks the screen orientation to portrait, and no player-facing layout, camera, HUD or panel has a landscape branch. Tablets are a wider portrait class. The Unity editor, desktop and the Windows test player may keep a flexible aspect ratio for development and tests. The reduced minimum-size check (dense state, 100 % and 200 % text) runs on phoneP-card (720 × 1280).
- **FR-012**: Comparison captures MUST show the same seeded game state per factory state. There are two factory states: a partially developed factory (fewer than half the locations occupied, an early development stage) and a dense established factory (all locations occupied, mixed states, the latest stage).
- **FR-013**: Every comparison and acceptance capture MUST come from actual Unity rendering of a real build or Play Mode capture rig. Concept art MUST NOT substitute for in-engine evidence.
- **FR-014**: The comparison MUST report, per direction, labelled as measured or estimated:
  - frame rate and frame pacing on the physical phone (Q3), and on the reference emulator class for comparison with the F004/F006 records;
  - texture and atlas memory;
  - APK size impact;
  - draw-call and pass cost;
  - asset production effort per machine family;
  - maintainability;
  - compatibility with future free factory building, real conveyors and further regions.
- **FR-015**: The projection MUST stay isometric unless the owner approves a change after a documented trade-off analysis (US3 scenario 3).

### Decision and rules (M3, M4)

- **FR-016a**: Before the M3 decision, the owner MUST be able to play every direction hands-on on the Pixel, through a profiler-free development APK with the look switch (O-1). M2 MUST include three owner go/adjust checkpoints (O-2):
  1. after the three briefs and World Bible v0.3;
  2. after one machine per direction in-engine;
  3. at the C1 feasibility result.

  A checkpoint may adjust a direction's brief or stop C only on the owner's explicit word. It never ranks the directions.
- **FR-016**: The M3 decision brief MUST follow constitution VII. It contains context, constraints, two to four realistic options, trade-offs, a recommendation, labelled assumptions, and the smallest set of questions needed. The owner's decision and its conditions MUST be recorded in the feature's reviews, with a matching wiki ingest.
- **FR-017**: Changes to Art Bible `F004-PAB` and World Bible `F006-WB` MUST be proposed as new versions under their semver rules, marked rule by rule, and approved by the owner. They MUST NOT be bypassed silently. Until the new versions are approved, the current ones govern shipped assets.
- **FR-018**: The revised Art Bible MUST define, at least:
  - the projection and camera, density or resolution, and the scaling and filtering policy;
  - the material, lighting and shadow model;
  - the colour policy;
  - the outline policy;
  - the silhouette differentiation rule;
  - the animation frame rules and the flash limit;
  - the state-cue and indicator salience rule;
  - the canvas, pivot and sorting conventions;
  - atlas, compression and memory budgets;
  - a checker or named review for every rule.

  An F004 rule may be removed only with an explicit replacement or a recorded reason.
- **FR-019**: The revised pipeline MUST define a reproducible workflow for:
  - source models and materials;
  - the lighting rig and the camera and projection;
  - animation and sprite export;
  - Unity import settings, atlas generation and asset manifests;
  - provenance;
  - automated validation;
  - visual review.

  It MUST state the regeneration tolerance. It MUST reuse the existing Blender, ComfyUI, `tools/art-pipeline` and importer tooling where practical, and record why anything is replaced.

### Machines, environment, feedback (M5)

- **FR-020**: Within each direction, the four machine types MUST have clearly different silhouettes, height profiles, proportions and animation characteristics. Four similar boxes with different colours or minor decoration do not meet this requirement.
- **FR-021**: Each machine MUST visually communicate its industrial purpose, per the brief: the Miner extracts, the Smelter applies heat, the Press presses with a moving assembly, and the Assembler builds with tooling or arms. These descriptions are artistic guidance and MUST NOT create new mechanics.
- **FR-022**: Machines MUST be larger and more prominent on screen than in F006, by the factor approved at M3 (SC-004), on every screen class. All existing touch-target, readability and fit rules still apply.
- **FR-023**: The environment MUST present one coherent industrial site. It covers:
  - floors;
  - foundations and supports;
  - pipes and conduits;
  - tanks and containers;
  - railings and walkways;
  - beams and frames;
  - machine-specific surroundings;
  - an intentional world boundary and background that replace the current black void.

  Decorative elements MUST have a plausible industrial purpose and MUST NOT be scattered randomly.
- **FR-024**: Decorative infrastructure MUST NOT imply physical transport between machines that the simulation does not perform. The current rule stays: machines link only to the depot (World Bible OD-2, F006 FR-013). Cosmetic infrastructure MUST be visually distinguishable from the functional depot trunks. Any change to the no-machine-to-machine-link rule requires a World Bible version and an owner decision. The conformance test for each element is the question "Can this be traced from machine X to machine Y?", and the answer MUST be no. Amended 2026-12-22 for the bundled production lines the owner ordered ("2–3 bundled copper lines"): machines may share a main run that ends at the depot. A branch joins one machine to the main, never two machines to each other, and nothing on the line shows a flow or a direction. The question is then asked of the branches and of every other element; World Bible v0.4 carries the wording for the owner's sign-off (T669); until then this amendment is **pending**, although the lines are built. Location grouping never follows the production chain (plan review WD-4).
- **FR-025**: Visual hierarchy MUST keep interactive machinery, the depot, state cues, markers, the selection frame and hit areas above, and unobscured by, decoration. The camera's fit and focus rules MUST keep the selected machine fully visible with panels open.
- **FR-026**: Machine artwork that overhangs neighbouring locations MUST NOT change which machine a tap selects. It MUST NOT cover another machine's cue or marker, or make a cue read as belonging to another machine.
- **FR-027**: Machines MUST communicate each of these states: active production, production completion, paused, missing input, full output storage, construction and upgrade. Each state is carried first by the machinery's own behaviour and lighting, and backed by a restrained indicator. The existing badge precedence stays the single source of state, and no second precedence rule is allowed.
- **FR-027a**: Each machine type MUST have 4 visible build-out stages (0–3), as well as the short upgrade effect. The thresholds are the existing speed-milestone levels 10, 25 and 50, one stage per speed milestone a player can reach (owner decision 2026-11-29). Stage 3 is the **fully built** look. Whenever a feature makes a further speed milestone reachable (for example level 100), that feature MUST add a matching stage for every machine type (standing owner rule 2026-11-29). The thresholds are confirmed by the Game Systems review. The stage follows the **current** level, so it drops back after a prestige, together with the levels (O-3). Stage changes add or enlarge parts, for example extra housings, stacks or tooling. The stage is derived in presentation only from the machine's existing level, through thresholds named in authored presentation data. It MUST NOT change any level, cost, rate, unlock or save value, and MUST NOT act as a new reward or progression system. Every stage keeps the machine's silhouette identity (SC-003) and its hit area. The M2 prototype MUST show at least two stages of one machine type. The full stage set for every machine type is M5 production scope.
- **FR-027c**: The site and all machines MUST also show a **facility finish tier**, derived only from the existing persisted prestige count. Examples are refined materials and paint, extra trim and structure on machines, and a more built-out site and depot. The tier is a pure presentation function with 2–4 steps, whose thresholds live in authored presentation data and are reviewed by Game Systems. It survives prestige resets, so every prestige leaves a visible mark. It MUST NOT change any value, cost, rate or save field. It MUST NOT add a reward, currency or unlock, and MUST stay within the World Bible rules (no lore, signage or new world elements). Build-out stage (level) and finish tier (prestige) combine independently. The M2 prototype MUST show two finish tiers on one machine and a patch of site; the full set is M5 scope.
- **FR-027b**: Every non-running machine MUST show a persistent in-world indicator, integrated into the machine artwork. It is a status lamp or beacon carrying a per-state shape glyph, anchored to its own machine. Together with the machine's behaviour (stopped motion, work lights off), it replaces the current free-standing 23-art-pixel badge. The **glyph** is the normative state carrier; lights and motion are secondary carriers only (plan review UX-2). The glyph MUST:
  - keep the F004 floor of at least 24 pt at `n_min` on every required screen class;
  - sit on a small plate or carry an outline, with a luminance contrast of at least 3:1 against that plate (UX-1, UX-3).

  The lamp housing MUST be visibly lower in salience than the F006 badge (FR-029), yet the indicator still passes SC-008 and SC-009. Running machines show no problem indicator. The full cause and corrective actions stay in the machine card on selection. The existing badge precedence stays the single source of which state is shown (FR-027).
- **FR-028**: Problem machines MUST stay identifiable without colour: by shape, motion state, or indicator glyph. They MUST pass the grayscale and colour-vision trials (SC-008).
- **FR-029**: State and upgrade indicators MUST NOT be the dominant shapes of the composition with all locations occupied. The Art Director's salience review MUST confirm this on the dense factory captures.
- **FR-030**: Reduced motion MUST stop all decorative and machine animation and leave readable static state cues. When reduced motion is off, motion MUST stay within the revised Art Bible's flash and motion limits.
- **FR-031**: Every visual effect MUST stay synchronized with the authoritative simulation. Effects for offline arrivals and prestige resets MUST follow the existing F006 rules: no catch-up production animation.

### Quality, performance and process

- **FR-032**: Mobile performance budgets MUST be agreed before M5 starts: a revision of the F004 frozen budgets, owner-approved and recorded in the Art Bible. They cover frame rate and pacing, steady-state allocations, texture and atlas memory with the page-size rule, APK size, draw passes and shader variants. Higher-resolution art MUST NOT ship on an assumption that the 1 MiB page cap no longer applies. The cap is re-measured for the chosen texture format, or it stays.
- **FR-033**: A change of density, palette cap, gradient, dither, outline or shading rules is expected to be a **major** Art Bible version, under F004-PAB §16. It MUST come with a migration decision for every existing asset family: replaced in F007, kept, or retired.
- **FR-034**: Every new or changed visual asset MUST follow the revised pipeline: a brief, provenance, deterministic or tolerance-bounded checks, independent Art Director and Technical Art review, and the rule that producers never review their own output. Generated content MUST have a licence that permits commercial use, and MUST be artistically reviewed and corrected before it ships.
- **FR-035**: Every asset family replacement MUST merge with:
  - passing Edit Mode, Play Mode and Windows test-player suites;
  - a successful emulator journey;
  - before/after screenshots of the affected surfaces;
  - a budget check against FR-032.
- **FR-035a**: An approved family replacement MUST go live in the regular build when it merges. It is not held behind the development-build selection, which serves only the M2 prototype directions. A temporary mix of old and new styles is accepted while the game has no live players. The plan SHOULD still order families so that the most visible mismatches (machines on the old floor, for example) are short-lived. Every merge MUST keep the mixed state readable and functional (FR-035, FR-036).
- **FR-036**: The feature MUST keep the F006 interaction functionality: selection, card, detail view, building, hub, offline summary, 100–200 % text, 44 pt touch targets, keyboard and pointer input, and layout independence from 12. Responsive and accessibility tests MUST pass on the new look.
- **FR-037**: The visual acceptance process MUST evaluate:
  - machine silhouette differentiation;
  - industrial material readability;
  - environmental coherence;
  - camera composition;
  - visual density and clutter;
  - state readability;
  - animation quality;
  - consistency across screen classes;
  - performance on mobile hardware;
  - the before/after comparison.

  The method is the rubric in SC-002, with independent reviewers and the owner verdict.
- **FR-038**: Role gates. Mandatory for every non-trivial M1–M6 deliverable, as applicable:
  - Game Designer/Product Owner, Software Architect and Test/QA;
  - Art Director (all visual assets and the Art Bible);
  - Technical Art (assets, import, atlases, shaders, rendering settings);
  - UI/UX (player-visible interaction and cue salience);
  - World Designer (site composition, infrastructure purpose, World Bible);
  - Performance (render, memory and APK budgets).

  DevOps is mandatory for rendering-pipeline settings changes. Game Systems/Economy runs a light review (Low tier) of the build-out stage and finish-tier thresholds (FR-027a, FR-027c). It confirms that the thresholds come from existing level data and change no pacing. Security/Privacy is expected to be omitted, because no trust boundary or persisted data changes. The plan records the omission and its reason. Play-Tester runs once on the M2 prototype and once per M5 batch that changes the player-visible core loop. Its report goes to the owner.
- **FR-039**: Meaningful decisions MUST be ingested into the wiki: the constraint dispositions, the direction decision, the new budgets, the pipeline changes and the import settings. The mandatory `after_implement` hooks MUST run per batch.

### Key Entities

- **Visual direction**: a candidate look (A, B, C, or a revised one). It has a style brief, constraint dispositions, prototype assets, captures, measured and estimated costs, and a status: explored, prototyped, rejected or approved.
- **Comparison capture set**: captures of the four looks for one screen class and one factory state. Each capture carries the build commit, the seed, the framing, the resolution and its provenance.
- **Constraint disposition**: one F004 art rule, its per-direction verdict (preserve, relax, replace or remove), the reason, and the evidence or hypothesis.
- **Direction decision record**: the owner's choice, its conditions, the rejected alternatives with reasons, the date, and links to the evidence seen.
- **Art Bible version and World Bible version**: the versioned rule sets that govern shipped assets, with change markers and a migration decision.
- **Build-out stage**: one of the 4 visual stages (0–3) of a machine type, one per reachable speed milestone; stage 3 is the fully built look. It has a level threshold taken from existing level data, and its own artwork. It is presentation-only, never persisted, and drops back with prestige (FR-027a).
- **Facility finish tier**: a site-wide and per-machine visual tier derived from the persisted prestige count. It survives resets, is presentation-only, and adds no reward (FR-027c).
- **Asset family**: the unit of incremental replacement. Examples are machines, depot, floor and foundations, infrastructure, effects and indicators. Each family has a brief, a manifest, provenance, checks, review records and before/after captures.
- **Performance budget set**: the agreed limits for the new look, with their measurement method and workload.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001 — Clearly different and clearly better** *(binding)*. In the owner's final before/after review, the owner sees the F006 baseline and the final captures side by side, with matched states, framing and screen classes. The owner records that the new look is substantially improved on every required screen class. A result that looks essentially like the F006 game fails this criterion, whatever its technical success.
- **SC-002 — Visual quality rubric** *(binding)*. The Art Director and at least one other independent reviewer score the looks on the **eight visual FR-037 dimensions**: silhouettes, materials, environment coherence, composition, density and clutter, state readability, animation, and consistency across classes. They score on a 1–5 scale, in separate sessions. Performance is covered by SC-011, and the before/after comparison by SC-001.

  Rubric rules:
  - **Anchors.** The anchors for 1, 3 and 5 are written per dimension from reference criteria, calibrated on two sample captures, and approved by the owner before M2 scores are taken. The F006 baseline is scored with the same rubric; it is not an anchor.
  - **Disagreement.** A spread of more than 1 point between reviewers is discussed and recorded.
  - **Threshold.** For the approved direction's prototype and for the final build, every dimension averages at least 4, and no dimension is below 3.
  - **Owner authority.** The owner may override a rubric pass. A rubric failure blocks acceptance unless the owner records an exception.
- **SC-003 — Machines are recognizable from shape** *(binding)*. An independent reviewer sees grayscale silhouettes of the four machine types, shuffled and unlabelled, at the phone portrait fit-all scale. The reviewer names each type correctly in at least 9 of 10 trials per type. Any pair of machine silhouettes overlaps by no more than the limit the revised Art Bible sets. That limit is no looser than the F004 limit of 0.70.
- **SC-004 — Machines are more prominent** *(binding)*. At the default framing, which still shows all 12 locations, the median on-screen body area of a machine is at least 1.5 times its F006 baseline on phone portrait and on tablet. The body area excludes the shadow, and overhang beyond the location cell is reported separately. The owner may raise this factor at M3. The required readability and touch-target floors still hold.
- **SC-005 — Materials read** *(guidance)*. On the dense-factory captures, an independent reviewer correctly identifies steel, copper, concrete and iron surfaces when prompted with a region, in at least 8 of 10 prompts.
- **SC-006 — No dead screen** *(binding)*. At fit-all with no panel open, the share of the safe screen area that is neither world artwork nor interface is at most 10 % on every required screen class, in both factory states. It is measured per class and per state. This criterion counts only together with SC-004 on the same captures, and only if backdrop art is lower in salience than the machinery (FR-025). Filling the screen with backdrop alone does not pass. In the F006 phone portrait baseline it is roughly 40 %, measured in M1 by the same method.
- **SC-007 — One coherent site** *(binding)*. The World Designer's conformance review of the final site finds that every decorative element has a stated industrial purpose. It finds no element that implies machine-to-machine transport, and no decoration covering a machine, cue, marker or hit area.
- **SC-008 — State readability does not regress** *(binding)*. Blind naming of every machine state, in grayscale and under three colour-vision filters, on the final look meets or beats the F006 SC-005 results, with no state named below its F006 rate. The naming also runs on static frames with reduced motion on, including one stopped machine among running machines (plan review UX-2). The F006 rates come from F006 `reviews/readability-f006.md`, or from a reproduction with the same tools if that record is not on `main` in time.
- **SC-009 — Problems at a glance** *(guidance)*. In the owner's timed trial on seeded mixed-state captures, the owner names the stopped machines and their problem category within 3.0 s in at least 9 of 10 trials, the same threshold as F006 SC-004.
- **SC-010 — Motion behaves** *(binding)*. With reduced motion on, no frame-to-frame change occurs in decorative or machine art over a 10-second capture of a running factory. With it off, no capture exceeds the revised flash limit. No effect plays for production the simulation did not perform.
- **SC-011 — Performance within agreed budgets** *(binding)*. The final build meets every FR-032 budget on the physical phone (Q3), on the reference emulator classes and on the Windows player, measured with the established ABA method. The phone figures include frame rate, frame pacing and memory, and a sustained-load check over at least 10 minutes for thermal throttling. No physical tablet exists. Tablet performance is therefore not measured on hardware, and the acceptance record states this as a limitation.
- **SC-012 — Nothing else changed** *(binding)*. All existing Edit Mode, Play Mode and Windows test-player suites pass. The determinism and save round-trip tests produce identical results. Saves from `main` load unchanged, and the emulator journey succeeds.
- **SC-013 — Decided before produced** *(binding)*. The M3 decision record predates the dispatch of every M5 asset-family task. Every shipped asset cites an approved Art Bible version and has a complete provenance record.
- **SC-014 — Owner acceptance** *(binding)*. The final acceptance record contains an owner accept verdict for every surface and required screen class. A reject reopens that surface.

## Assumptions

- **A-1 Foundation**: Work starts from `main` `ac49f6c8`. F006's world-layout seam, effect pool, markers, stages, camera framing and shell are reused. F006 closes in parallel (Q1).
- **A-2 Preferred, not presumed**: Direction B is the owner's preferred candidate. The comparison treats all three directions on equal terms, and the recommendation follows the evidence.
- **A-3 Projection**: Isometric stays the starting point for all three directions. The 2:1 ratio and the existing Blender rig camera are the default for B and C.
- **A-4 Rendering pipeline**: URP 17.6.0 and Unity `6000.6.0f1` stay. Settings changes (lighting, colour space, HDR, post-processing, 2D lights, sprite material, compression) are allowed when justified by the prototype and approved through the plan and the budgets. A change of Unity version or render pipeline is out of scope.
- **A-5 12 locations**: The 12-location model and building rules stay authoritative. The on-screen spacing and arrangement of locations may become denser (FR-005, approved in principle). Artwork may vary in visual footprint and height.
- **A-6 Logistics depiction**: Infrastructure that organizes the site — pipes, conduits, walkways, frames, utility runs serving the site — is allowed. It is governed by the World Bible v0.3 infrastructure rules. Machine-to-machine links stay forbidden (FR-024), unless a later owner decision changes World Bible OD-2.
- **A-7 World Bible**: The site concept ("a neutral starter industrial platform"), the site name, the naming rules and the depot/trunk rule stay. The mood changes from "dim-lit night shift on a dark base" to the shared dusk mood of FR-007a through `F006-WB v0.3`. Whether v0.3 is a MINOR or a MAJOR version under §7 is the World Designer's call, recorded in the version.
- **A-8 Prototype isolation**: Prototype directions live in a development-build selection and dedicated asset paths. They are not visible in release builds and do not touch saves. This isolation applies to the M2 prototype only. M5 production families go live as they merge (FR-035a). Rejected prototype assets are removed, or archived as non-shipping, after M3.
- **A-9 Devices** (Q3): Performance evidence uses a physical Android phone (Google Pixel 11 Pro, Android 17; no tablet is available), as well as the Android emulator (1080 × 2400 @ 420 dpi) and the Windows player. The emulator and Windows player stay the capture rigs for the screen-class matrix. The plan records the device identity and how its exclusive use is coordinated.
- **A-14 F006 in parallel** (Q1): F007 does not edit F006 specs, reviews or task records. The F006 closeout does not build the carries moved to F007 (FR-002).
- **A-10 Generative tools**: ComfyUI and other generators may support concept exploration and asset creation, under the existing licence, provenance and cost rules. Models are downloaded only with owner approval. Hosted paid providers need prior owner approval.
- **A-11 Audio**: Sound is not in scope. Audio feedback stays a future candidate.
- **A-12 Task IDs**: F007 reserves a task ID range that collides with no existing Issue title (checked with `gh issue list --label maqa --state all`) before task generation.
- **A-13 Discovery lenses**: Product Owner, UI/UX and Art Director discovery perspectives are folded into this specification from the F006 final reviews and the owner brief. Independent discovery and plan reviews run at the clarify and plan phases before M1 tasks are dispatched.

## Superseded requirements (portrait only, 2026-12-17)

Removed by the owner's portrait-only decision (Session 2026-12-17). They are not carried forward; completed tasks that verified them stay as history.

| Superseded | What it required | Replacement |
|---|---|---|
| FR-011, mobile landscape bullet | Comparison captures at 2400 × 1080 | none; the tablet bullet becomes tablet portrait |
| FR-011a | The 640 × 360 landscape class as a required check and an M6 acceptance class | FR-011b (minimum-size check on phoneP-card) |
| T665 Q4 and its two agent defaults | The 39 pt hit-height exception at 640 × 360 / 200 % text | none; the 44 pt default-view floor applies on every remaining class |
| Landscape parts of FR-005, FR-022, FR-036 and SC-002 ("on every screen class") | Every screen class included landscape | They now mean the portrait classes emuP, tabP and phoneP-card |
| Landscape reviews and findings | Landscape clipping, navigation and layout findings (X reviews B5 and M7 landscape parts, X2 B landscape crop), the Gate A landscape framing F1L | none; general responsive-layout and state findings stay |
| Landscape tests and settings | Auto-rotation in `ProjectSettings` and landscape branches in the shell, HUD, panels, world layout, lattice and composition code and their tests | Removed in T700 |

## Deferred from F007 (owner, 2026-12-22)

Not implemented and not accepted in F007. Each item needs its own feature or an explicit owner decision before work starts.

| Item | Requirement or task it comes from | State |
|---|---|---|
| Finish tiers after prestige (extended cosmetic prestige surfaces) | FR-027c; T676-T679 "finish tier" parts | Deferred. The one-cell site patch of tier 1 from the prototype stays in the game; no further tier art exists |
| Additional purely decorative surroundings | T679 beyond the existing wall, tank, gantry, vein and rail | Deferred |
| Elaborate extra particle effects | T680 beyond the existing completion ring and state cues, and beyond T709 and T710 (owner, 2026-12-23) | Deferred |
| Further optional looks and variants | R1.1 variants A, C, D; owner ideas A, D, G | Deferred |
| Additional purely decorative animation | T680, owner idea F | Deferred |

## Future feature candidates (documented, not in scope)

| Candidate | Why it is separate |
|---|---|
| Free 2D placement and rotation | New placement and occupancy rules and a save schema change. The new art must support it (FR-014), but F007 does not build it |
| Real conveyors and machine-to-machine logistics | A new flow simulation. F007 art must leave room for visible belts later |
| Additional regions and ground families | A new world structure under the World Bible swappable-ground rule |
| Audio feedback and ambience | Not in the brief |
| Day/night or global lighting changes | A presentation feature with readability re-validation; only if the approved direction does not include it |

**Owner ideas for R1.2 and later (T665, 2026-12-16; proposals only, no F007 tasks).** Each needs the owner's approval before any implementation and, where it adds mechanics or save data, its own Spec Kit feature. Short proposals are on `mockups/r1-1/index.html`.

| Idea | Proposal in one line | Likely home |
|---|---|---|
| A. Visible material flow between machines | Cosmetic goods (ore, bars, parts) moving along the 2–3 main runs at a rate derived from the simulation's output, never driving it | Presentation; overlaps "Real conveyors" above if it becomes logistics |
| B. Machine evolution with several visible stages | Already planned as FR-027a (4 stages at levels 0/10/25/50) for M5; R1.2 would make each stage more distinct and add a short build-up moment | F007 M5 (FR-027a) for the stages; extra polish later |
| C. Visible storage fill | Crates and pallets at the depot that fill in 4–5 steps with the store percentage | Presentation over existing storage state |
| D. Surroundings growing with progress | Backdrop and yard props unlock with prestige/finish tier (FR-027c) and milestones | Presentation over existing persisted state; new art family |
| E. Industrial-styled UI matching the world | Riveted metal panels, enamel buttons, brass edges for HUD and card, keeping 44 pt, 200 % text and contrast | The icon-first UI feature after F007 (owner Q3) |
| F. Subtle rewards | One short, non-blinking effect per purchase, upgrade, unlock and milestone (brief light sweep, small puff), off under reduced motion | Presentation; F007 FR-031 effects family or the next feature |
| G. Industrial architecture in the lower screen area | Foreground wall, pipe rack or loading dock below the site, low contrast so it never competes with machines or the Mine button | Environment family (M5) or R1.2 |
