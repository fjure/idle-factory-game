# F007-X5 V02 – Adaptive portrait camera: concept, targets and plan

Status: concept for owner review (no implementation). Brief: `x5/brief-x5-integrated-production-experience.md` §6 (binding), §10 (dock keeps the selected machine visible), §16. Portrait only (FR-011b, T700). Paths below are relative to the worktree root; `w/t700` is the T700 production tree, `w/slice` the X3.1 slice spike.

## 1. Findings in the code (what exists)

| Fact | Where |
|---|---|
| Production camera = pure arithmetic `CameraScaleModel` + sole writer `FactoryCameraController`; "Every change is instant at rest; nothing is saved". | `w/t700/Assets/IdleFactory/Unity/Presentation/CameraScaleModel.cs:166`, `FactoryCameraController.cs:7-14` |
| The controller forces an **orthographic** camera. | `FactoryCameraController.cs:70` |
| Continuous ("mesh look") policy: the default view is always the **whole loop** (`ViewBounds`: machines, depot, vein) and the minimum zoom is that fit; max zoom is a capped constant. This is the cause of the owner finding (small factory framed like a big one, much ground, heavy neighbours). | `CameraScaleModel.cs:492-502`, `ContinuousZoomSettings` `:43-69` |
| Re-fit only when a fit-all view stops fitting; a zoomed view keeps its zoom. | `CameraScaleModel.cs:410-455` |
| Card/sheet open: pan slot into the band, step zoom down only if needed, else top-align; close restores prior view unless the player moved (`sheetTouchedByPlayer`). Side-agnostic: takes any `bandRect`. | `CameraScaleModel.cs:728-800`, `:803-867` |
| Pan clamp to `panExtent` + margin, snapped to the device pixel grid. | `CameraScaleModel.cs:551-569` |
| Zoom: wheel/button step factor, pinch preview that settles on gesture end, anchor held. | `CameraScaleModel.cs:602-707`; `FactoryCameraController.cs:155-194, 278` |
| No eased move, no inertia exist today. T693 requires a ~350 ms eased move cancelled by input and no move on tap/timer. | `w/t700/specs/007-stylized-industrial-visual-reboot/tasks.md:798-806` |
| #910 regression (card open, phoneP-card 200 % text, loop clipped, `BelowFloor` not flagged). | tasks.md:804; `Tests/DevTools/ContinuousCameraEnginePlayTests.cs:54-55, 199` |
| Play Mode device cases still contain landscape `phoneL640` until T700 lands. | `ContinuousCameraEnginePlayTests.cs:52-53` |
| Spike camera `X3SliceCamera`: perspective plate camera with a fixed pose; zoom = focal length, scroll = lens shift (pure image-plane transforms, so camera-locked plates stay registered). `MaxZoom 3.2`, `MinZoom` = plate covers the screen, `Calibrate()` measures lens-shift convention, `PanPixels`, `ZoomAbout`, `Place`, `Clamp`, `ScreenRect`. | `w/slice/Assets/IdleFactory/DevTools/SpikeX3/X3SliceCamera.cs:77, 105-113, 116-126, 138-156, 159-164, 167-180, 183-196` |
| Spike dock placement: side away from the selection, auto-scroll via `PanPixels`, dock max 50 % of height, min 140 pt, shrinks before the camera runs out of room. | `X3SliceDriver.cs:592-630, 633-636`; `X3SliceRules.cs:168-187` (`X3DockPlacement`) |

Image evidence (plates are image-plane crops of one fixed camera, so a crop IS what zoom + scroll would show): `x5/camera/img/early-today.jpg`, `mid-today.jpg`, `adv-today.jpg` are montages (hero captures pasted at the measured offset into the empty-hall plates, see index.html). The owner finding is visible in `early-today.jpg`: the early hall occupies about 22 % of the screen height.

## 2. Concept: one rule, three feels

Framing follows the **machine area** (built machine pads plus one lookahead slot, not the whole loop), not a stage label. Stages are just what that rule produces. The machine area is a new `OccupiedBounds` next to the existing `Bounds`/`FitBounds`/`ViewBounds` (`CameraScaleModel.cs:116-131`); `ViewBounds` stays the pan range, so the depot and the vein stay reachable (P1-F2) but stop dictating the default zoom.

```
defaultZoom = clamp( fitZoom(OccupiedBounds + margin, unobstructedRect),
                     zoomFor(bodyShareMin, bodyPtMin),      // never smaller than this: machines stay readable, factory scrolls instead
                     zoomFor(bodyShareCap, bodyPtCap) )      // never closer than this: no giant machines on a tiny factory
overviewZoom = fitZoom(ViewBounds + margin)                   // the whole site; never below the 44 pt hit floor without BelowFloor being flagged
```

`fitZoom` is the existing `FittingZoom` (`CameraScaleModel.cs:348`) fed a different extent. `zoomFor(share, pt)` = the zoom at which a machine body is `share` of the unobstructed width, floored at `pt`. Share-based limits make the rule aspect-independent (phone and tablet look alike); the pt floors keep it readable.

| Stage (machines) | What the player sees | Default | Overview button |
|---|---|---|---|
| Early (1-4) | close, intimate, machine-focused; one lookahead slot visible | capped at `bodyShareCap` | hidden (overview ≈ default) |
| Intermediate (5-8) | gradually widening, whole machine area visible, hall edge and first neighbours as context | `fitZoom` of the machine area (width-limited on phones) | shown when overviewZoom < 0.8 x defaultZoom |
| Advanced (9+, grows with no fixed slot count; `NoFixedSlotCountGuardTests`) | explorable complex: default floors at `bodyShareMin`, so extra rows are reached by scroll and zoom | floor-limited, top row anchored below the HUD | shown |
| Overview | whole site (machines, depot, vein) | `overviewZoom`; taps focus instead of select when the hit height is under 44 pt | is the toggle |

## 3. Measurable targets

Reference class: 1080x2400 @ 420 dpi = 411 x 914 pt; machine body ≈ 150 plate px (X3.1 captures, `mockups/x3-1/img/plate-*.jpg`, 1440x3040); 1 plate px = 0.2854 pt x zoom. Numbers marked (est.) come from the captures and must be re-measured in the Unity build (WP8). Free height = screen minus HUD, bottom bar and safe areas (≈ 79 % on the reference; the real value comes from `unobstructedRect`).

| Metric | Early | Intermediate | Advanced | Overview |
|---|---|---|---|---|
| Machine body width, default zoom (pt, phone ref.) | 80-100 (A) / ≤ 70 (B) | 65-80 | ≥ 56 (A: ≥ 70) | ≥ 32 (est.) |
| Body as share of unobstructed width | 18-25 % | 15-20 % | ≥ 14 % | free |
| Min animation-readable body | 56 pt (moving parts ≥ 8 pt); below it animation falls back to status light and no fine motion (also saves GPU) | same | same | fallback active |
| Machine area fills the screen | one axis ≥ 75 %, other ≥ 40 % | one axis ≥ 75 %, other ≥ 55 % | width ≥ 75 % or scrolling | n/a |
| Touch target (hit height) | ≥ 44 pt always: enlarged hit box (spike X3-03) and `FootprintPoints` check (`CameraScaleModel.cs:373-385`) | same | same | if < 44 pt: tap = focus (eased zoom), second tap = select; `BelowFloor` logged |
| Ground not belonging to the factory in the free rect | ≤ 35 % of area (est. today 70 %+) | ≤ 30 % | ≤ 25 % | n/a |

Today (plate zoom 1.0, early hall): body 43 pt, hall 22 % of height. Required factor early >= 2.0 (T693 machine-area factor).

Zoom limits: min = `overviewZoom` (existing lower bound, `:492-502`), max = body 140 pt or `bodyShareCap` x 1.4, whichever is smaller. The spike's fixed `MaxZoom 3.2` is dropped (it was relative to plate 1.0). Step factor stays `ContinuousZoomSettings.StepFactor` (1.3).

Scroll bounds: `panExtent` = `ViewBounds` plus `EffectiveMargin` (existing, `:551-569`); never more than one cell of empty ground beyond the site. No pan on an axis that fits.

Inertia (new, presentation layer only): after a drag release, velocity decays exponentially (time constant 0.4 s), stops below 8 pt/s, clamps hard at the pan limits (no bounce), is cancelled by any new touch, and is off under Reduced/Off motion. Drag slop 8 pt so taps do not pan.

Eased move (new, T693): ~350 ms, ease-out cubic (no overshoot), zoom interpolated in log space and position in world space; no pixel snap while moving, snap at rest; any pointer-down, wheel or zoom button cancels and adopts the current interpolated view as the player's view. Under Reduced/Off motion the move is instant.

## 4. When the camera moves and when it keeps the player's view

State: `UserFramed` (set by any player pan/zoom/overview use; cleared by "reset view" and by a new run/prestige). Existing `sheetTouchedByPlayer` (`CameraScaleModel.cs:210`) generalises into this.

| Event | `UserFramed = false` (follow mode) | `UserFramed = true` |
|---|---|---|
| Build-out changes the machine area (new machine) | eased re-frame to the new default | no move; pan range grows; if the new machine would be outside the view, show an edge marker only |
| Panel/card opens (selection) | pan selected machine into the free band (no zoom-out unless the machine itself cannot fit: top-align, flagged) | same |
| Panel closes | return to prior view | return to prior view unless the player moved meanwhile (existing `:803-867`) |
| Tap, timer, income tick, notification | no move | no move |
| Text size or safe-area change | re-fit the default (instant, no animation) | keep zoom, re-clamp |
| App start / new run / prestige | default | default |
| "Reset view" button | eased move to default | same, clears `UserFramed` |

Camera state is not saved (as today: `FactoryCameraController.cs:13`). Session-only persistence is an agent-decided default; the owner may veto.

## 5. Selected machine and the dock (brief §10)

- The dock/card band is any rect (side-agnostic `OpenSheet(bandRect, slotRect)`, `CameraScaleModel.cs:728`). Port `X3DockPlacement.SideFor` (`X3SliceRules.cs:168`) as a pure helper that chooses top or bottom away from the selection and produces the band.
- Rule (T693): after open, the selected machine and neighbours sit inside the band with top and bottom margins within one cell of each other and ≥ 12 pt from the card edge; the camera does not zoom out.
- 200 % text: the dock grows, capped at 50 % of the height (spike `DockMaxShare`, `X3SliceDriver.cs:633`), min 140 pt. A shorter band only changes the band rect, so the same pan logic applies. Below the readable floor the dock content scrolls first, the camera never leaves the 44 pt hit floor silently: `BelowFloor` is flagged (this is the #910 fix path: make room in the card layout first, flag if not).
- Early stage default already keeps the machine area in the upper two thirds, so the first card opens with no camera move at all in most cases.

## 6. Aspect ratios, safe areas, text size

- Rect = screen minus safe-area insets minus HUD/bar/zoom column (`unobstructedRect`, wiki `pixel-camera-scale.md`); the world renders full-bleed behind it.
- Device classes for tests: 720x1280 @ 320 (16:9, `phoneP-card`), 1080x2400 @ 420 (20:9, `emuP`), 1080x2340 @ 420 (19.5:9), 1536x2048 @ 320 (4:3 tablet), each at 100 %, 150 %, 200 % text.
- Phones are width-limited (machine area sets zoom by width), tablets are height-limited or cap-limited; share-based limits keep the early look similar. On the tablet the factory is deliberately not zoomed past the share cap, because the extra width shows context, not empty ground.
- No landscape branch anywhere (T700 first; T693 depends on it).

## 7. Never touches authoritative state

The camera is presentation-only: input -> `NavigationIntent` -> model -> writer. It reads Core snapshots (machine count/positions) and writes only camera transform and view state. Guards:
1. Assembly guard: Presentation camera files reference no Core command/mutation types (extend the existing `git grep` style guard that makes the controller the sole writer).
2. Save guard: a serializer snapshot test proves the save DTO has no camera field; camera movement leaves the Core state hash unchanged.
3. Sole-writer guard: only `FactoryCameraController` sets camera transform, size, focal length or lens shift.

## 8. Unifying spike and production (one camera system)

Decision: **`CameraScaleModel` + `FactoryCameraController` are the one system; `X3SliceCamera` is retired.** The slice driver switches to the controller.

| From `X3SliceCamera` / spike | Fate |
|---|---|
| Fixed-pose, focal + lens-shift zoom/scroll (`:87-100, 128-135`) | Survives as `PerspectiveShiftWriter`, one of two projection writers behind the controller (the other is today's orthographic writer, `FactoryCameraController.cs:70`). Chosen per look profile; the model stays projection-neutral (its world is the reference plane). |
| `Calibrate()` lens-shift measurement (`:116-126`) | Survives inside `PerspectiveShiftWriter`. |
| `PanPixels`, `ZoomAbout`, `Place`, `Clamp`, `MinZoom` (`:105-180`) | Dropped: duplicates of `Pan`, `SetScaleAboutAnchor`, `AlignTop/PanSlotIntoBand`, `Constrain`, `MinZoom` of the model. |
| `ScreenRect(Bounds)` (`:183-196`) | Moves to a shared helper for tests and hit boxes. |
| `X3Layout.PlateCamera` pose math | Stays in DevTools (spike-only layout). |
| `X3DockPlacement` (`X3SliceRules.cs:168`) | Moves to Presentation as pure band policy. |
| Plate-based `Clamp` (screen must stay inside the plate) | Replaced by `panExtent` of the world layout. |
| `MaxZoom 3.2` | Dropped for share/pt-based limit. |

| From `CameraScaleModel` | Fate |
|---|---|
| Everything (fit, clamp, sheet open/close, gestures, hit floor, BelowFloor log) | Survives. |
| Whole-loop default and lower bound (`:492-502`) | Changed: default = `FramingPolicy`; lower bound = overview zoom. |
| Integer policy | Untouched (F006 unchanged); only the continuous branch changes. |

Open item for the parent (not decided by the camera work): X3.1/X4 plates were rendered with a tilted perspective camera, the production controller is orthographic. The writer abstraction makes the choice cheap, but the look profile decides which writer runs. In perspective, lens shift moves the ground plane slightly non-uniformly; with a fixed pose and clamped range this is within the hit-box tolerance (verify in WP4).

## 9. Work packages (dependency order)

| WP | Content | Depends on | Tests |
|---|---|---|---|
| WP0 | Decide writer(s) per look profile; contract note `contracts/camera-framing.md` (parameters, state machine of section 4). | T700 (portrait only), owner choice of variant | review only |
| WP1 | `FramingPolicy` (pure) + `ScaleLayout.OccupiedBounds` + look-profile parameters (`bodyShareMin/Cap`, `bodyPtMin/Cap`, margin, lookahead, overview threshold). | WP0 | Edit Mode, table-driven over 4 device classes x 3 text sizes x machine counts 1..16: body pt and share within limits, zoom non-increasing with machine count, no jump between adjacent counts beyond 15 %, overview ≥ floor or flagged. Extend `Tests/EditMode/F007/ContinuousCameraTests.cs`. |
| WP2 | `UserFramed` and re-frame rules in the model (`OnBuildOutChanged`, `OnLayoutChanged`, `OpenSheet/CloseSheet` adjustments, no zoom-out on open, #910 flag). Folds in T693 bullets. | WP1 | Edit Mode: keep when touched, re-frame when not, panel open/close roundtrip, text-size change, tap/timer never move, card margins within one cell, `BelowFloor` flagged when the loop is clipped (regression for #910 case 3). |
| WP3 | `CameraMotion` (eased move, cancel, inertia, reduced motion) with injectable clock. | WP1 | Edit Mode with fake time: ~350 ms duration, monotonic, no overshoot, cancel adopts current view, inertia decay and clamp, motion Off = instant. |
| WP4 | Controller integration + `ProjectionWriter` abstraction + `PerspectiveShiftWriter` (ported from the spike). | WP2, WP3 | Play Mode real camera: written values equal model values per frame; ortho and perspective writers register plates and 3D machines within 1 px; sole-writer guard. |
| WP5 | Input and controls: drag with slop, pinch/wheel anchored zoom, `+`/`-`, overview and reset buttons (≥ 44 pt), focus-tap in overview. | WP4 | Play Mode on 720x1280, 1080x2400, 1080x2340, tablet 1536x2048: gesture sequences, hit floor, buttons reachable at 200 % text. |
| WP6 | Dock integration: pure band policy from `X3DockPlacement`, 200 % text, selected machine visible. | WP2, WP5 | Play Mode: card open at 100/150/200 % on all classes, early/half/full; machine ≥ 12 pt from card edge; `CardCameraTests`, `OverhangTapTests`, `F006/LayoutIndependenceTests` stay green. |
| WP7 | Retire `X3SliceCamera`, slice driver on the controller; presentation-only and save guards. | WP4-WP6 | Guard tests (sections 7), slice scene smoke Play Mode. |
| WP8 | Device evidence on Pixel/emulator: re-measure all (est.) values, early look screenshot to the owner after the first slice. | WP5 | Lease `unity,emulator,gpu`; B-series frame times unchanged by overview LOD. |

Review lenses: Gameplay/Presentation (implementer), Software Architect, UI/UX (variant vs approved mockup), Performance only for WP4/WP8 if the overview LOD fallback is added. QA: Test/QA on the final commit; Play-Tester once per milestone.

## 10. Agent-decided defaults (owner may veto)

1. Camera state is session-only, never saved.
2. Eased move 350 ms ease-out cubic, no overshoot; instant under Reduced/Off motion.
3. Inertia time constant 0.4 s, hard stop at pan limits, drag slop 8 pt.
4. Overview button shown only when overview zoom < 0.8 x default zoom; tap in overview below 44 pt focuses first.
5. Zoom stays continuous (no integer steps) for the mesh look; integer policy untouched.
6. Machine area uses one lookahead slot (the next buildable slot).

## 11. Risks

- Estimates come from the image plates, not a device; Unity re-measure is WP8.
- Perspective versus orthographic is unresolved at integration level (section 8).
- Montage captures (mid stage) are composed; the final comparison must use real Unity captures.
- Changing the default framing re-baselines `F007` screenshot maps and camera tests (`reviews/rebaseline-map.md`).
- Advanced stage cannot be shown beyond 10 machines with the current captures; scroll behaviour for more rows is specified, not yet visualised.
- T693 overlaps WP2: the parent must decide whether X5 camera work replaces or extends T693 to avoid two competing camera changes.
