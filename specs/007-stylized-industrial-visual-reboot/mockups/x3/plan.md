# F007-X3 — plan (2026-12-17)

Owner brief: "F007-X3 – Premium Industrial Art Direction & Portrait-Only Player Experience" (2026-12-17), §1–§14. It was relayed to this session from session "F007-X3 Premium art direction portrait-only" at the owner's request. On 2026-12-17 the owner confirmed in this session to start both the mockup round and the Unity animation. All earlier briefs stay binding for traceability (V01–V08, A01–A08, X2 §2–§14).

## 1. Owner decisions in this brief

| Topic | Decision |
|---|---|
| Orientation | **Portrait only**, binding (§2). Tablets stay supported as a wider portrait class. No landscape in the player experience. Editor, desktop and the Windows test player may stay flexible. |
| Composition | X2 variant **B Hallenschiff** is the functional reference, not the final art. Fundamental changes are allowed. |
| Art quality | X2 is "too symmetrical, flat, simple, sterile". The goal is a premium industrial miniature world, for example an industrial cutaway. Handcrafted or alternative asset approaches are allowed where they are better. |
| Showing the whole factory | No longer required. Scrolling, zoom and adaptive framing are to be evaluated. |
| Prestige eras | Technological identity (mechanical → electrified → automated → precision), not only material. Research **resets** on prestige (F003 FR-016, FR-022). The X2 mockup error was corrected in b858875e. |
| Machine control | Combine K3's function with K2's industrial identity. Portrait and one-handed use. |
| Animation | Start Unity now: Miner first, then Smelter, Press, Assembler and Depot (A01–A08). |

## 2. Workstreams

| # | Workstream | Where | Status |
|---|---|---|---|
| W1 | X3 design round: art direction, portrait cameras, growth, eras, U4 v2 interactive with the X2 findings fixed | this session, branch `claude/f007-x-holistic-exploration` | started |
| W2 | Unity animation slice: Miner, then the other families | session "F007 D2: animation, industrial life & game feel" (has the A01–A08 proposal and spike), its own worktree, `unity` lease | handed over |
| W3 | Portrait-only reconciliation in spec, plan, tasks, tests and settings | R1.1 session owns `spec.md`/`tasks.md`; normal Spec Kit gates | spec/tasks done in 4447a688 on `claude/f007-r1-1-mockups-cc17d3` (FR-011b, superseded table, T700/WU70 for settings, code and tests) |

## 3. Portrait-only impact inventory (for W3; counted 2026-12-17 on `claude/f007-x-holistic-exploration`)

- `ProjectSettings/ProjectSettings.asset`: `defaultScreenOrientation: 4` (auto rotation) with all four autorotate flags on → set portrait, keep upside-down portrait as a decision.
- F007 `spec.md` (R1.1 branch): FR-005 screen list (mobile landscape 2400 × 1080), FR-011a (640 × 360 landscape class), FR-022 side panels, SC-002 70 % landscape coverage, US mockup sets. FR-036 mentions the 640 × 360 landscape class.
- Production code with landscape branches: `ShellDeviceProfile`, `ShellPanelScale`, `FactoryHudDocument`, `RunShellDocument`, `PersistentLayer`, `GoalsLinePanel`, `SettingsPanelPresenter`, `FactoryWorldLayout`, `LatticeLayoutBuilder`, `SlotLattice`, `WorldCompositionSettings` (+ `Art/F006/WorldCompositionSettings.asset`), DevTools and the D2 spike.
- Tests that mention landscape: 66 Edit Mode and Play Mode files, among them `AndroidRuntimeRotationTests`, F006 Deck/Layout/ViewBounds, F007 environment/camera/DenseLayouts, RunShell/RunHudLayout/panel tests. Most need a parameter removed, not their intent.
- Art Bible `docs/art/F004-art-bible-v1.md`: 13 landscape mentions. The constitution has none.
- Superseded findings: every landscape clipping, navigation and layout finding (X reviews B5 landscape part, M7 landscape part; X2 B landscape crop). General responsive-layout and state findings stay.

## 4. W1 method

- **Two layers per image.** (a) A reproducible Blender layout render (camera, scale, occlusion and coverage are true). (b) An art-direction target image ("Zielbild") made from it with the local ComfyUI Z-Image-Turbo model (Apache-2.0, `huggingface.co/Comfy-Org/z_image_turbo`) as image-to-image, so the composition stays and only material, light and detail are explored. Every target image carries its source render, prompt, seed and denoise in `x3/provenance.json`, and the page labels it as a target, not as achievable game output.
- **Camera comparison** (portrait only): K-A today's ortho 30°; K-B steeper ortho with a closer, scrolling frame; K-C a slight perspective "miniature" camera (narrow FOV, tilt-shift-like depth falloff). Measured per camera: machine width, occlusion, visible rows.
- **Growth and eras** each get their own identity, shown on the chosen camera.
- **U4 v2**, portrait only: a terminal-style control dock (K2 look, K3 placement) that moves above or below the selected machine. Fixes from the X2 browser review (§9): state survives re-render, the prestige reset runs, research resets, the upgrade pulse survives the tick, hold-to-buy works, reduced motion is complete, building updates the scene, and growth can be played through.

## 5. Not in W1

No Unity production work, no spec edits (W3), no device evidence. Unity evidence for animation comes from W2.

## 6. Task numbering

T700 is taken by the portrait-only implementation task (WU70, R1.1 session). X2/X3 tasks start at **T701**.
