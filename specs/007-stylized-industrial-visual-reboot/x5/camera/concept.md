# F007-X5 V02 – Adaptive portrait camera: concept, targets and plan

Status: concept for owner review (no implementation). Brief: `x5/brief-x5-integrated-production-experience.md` §6 (binding), §10 (dock keeps the selected machine visible), §16. Portrait only (FR-011b, T700). Paths below are relative to the worktree root; `w/t700` is the T700 production tree, `w/slice` the X3.1 slice spike.

## Decision 2026-12-18 (binding, owner)

Source: `x5/owner-feedback-interim-2026-12-18.md`, "Camera decision". Variant C is chosen: close, production-focused framing with an optional factory overview. Machine readability and animation visibility come first. Required: pinch zoom, pan, accessible alternative controls, selection-aware framing, restoration of the previous view after contextual controls close, the player's camera preference preserved across restarts where the factory structure permits, no unsolicited movement, validation on the complete 12-machine factory with maximum-size machine variants and the final UI, portrait only. Consequences in this document: §2 and §3 use the C parameters; §4 (persistence replaces the session-only default); §5 (exact restore); §5a (controls); §5b (movement triggers); §9 (work packages); §9a (12-machine validation); §10 (defaults). Short record: `decision.md`.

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

## 4. Keeping the player's view, in a session and across restarts

State: `UserFramed` (set by any player pan/zoom/overview use; cleared by "reset view" and by invalidation below). Existing `sheetTouchedByPlayer` (`CameraScaleModel.cs:210`) generalises into this.

| Event | `UserFramed = false` (follow mode) | `UserFramed = true` |
|---|---|---|
| Build-out changes the machine area (new machine) | eased re-frame to the new default | no move; pan range grows; if the new machine is outside the view, an edge marker only |
| Panel/card opens (selection) | selection-aware framing (§5), no zoom-out unless the machine itself cannot fit | same |
| Panel closes | previous view returns exactly (§5) | previous view returns unless the player moved meanwhile |
| Tap, timer, income tick, notification, achievement banner | no move | no move |
| Text size or safe-area change | re-fit default (instant) | keep zoom and anchor, re-clamp |
| "Reset view" | eased move to default | same, clears `UserFramed`, clears stored preference |

### 4.1 Persistence across restarts (replaces the former session-only default)

- **What is stored** (view preference, not world pixels): `zoomLevel`, a signed normalised level in [-1, 1] relative to the current layout (0 = default zoom, +1 = the capped maximum, -1 = overview zoom), and a **focus anchor relative to the machine layout**: `anchorSlot` (slot index) plus `anchorOffset` (x,y as fractions of one cell, within ±1 cell), or `anchorCentre` = true for "centred on the machine area". Plus `layoutKey` (below). No screen size, no pixels, no world coordinates, so it survives other devices, text size and safe areas because the model re-derives zoom and position from the current rect.
- **Where**: display/presentation preferences, never the gameplay save. Follow the existing store: `w/t700/Assets/IdleFactory/Unity/Persistence/DisplayPreferencesStore.cs` (wiki `f004-display-preferences-store.md`). It writes under `<root>/IdleFactory/Preferences/` (`:189-193`), has a strict closed-schema reader that rejects unknown members, a 4096 byte cap (`:160-166`, `:177`), atomic temp write + `File.Replace` (`:296-303`) and a bounded retry (`:187`). Because the display-v2 reader rejects unknown members, the camera preference is a **separate file `camera-v1.json`** in the same directory, written through the same `IDisplayPreferencesFileSystem` and atomic path (`:75-139`), with the same strict parse, size cap and "invalid -> defaults + once-per-session diagnostic" behaviour. The save format and the Core state are untouched.
- **Written when**: after a pan/zoom gesture or overview toggle has been idle for 1 s, and on app focus loss; never every frame; never while a card is open (the selection-aware framing is not a player preference).
- **Read when**: at the first fit of a layout. The stored preference applies only if valid (below); the result is clamped into the current legal range.
- **Invalidated (deleted) when**: the layout grew or shrank (`layoutKey` differs: slot count, hall level or `FactoryWorldLayout.LayoutId` changed in a way that moves the machine area); a prestige or new-run reset; the anchor slot no longer exists; "Reset view"; a parse failure. Growth by build-out within the same `layoutKey` family while following the stored view keeps it (the pan range grows).
- **Fallback**: the default framing of §2 (also the behaviour with no file). A failed write shows nothing to the player and never blocks play (camera preferences are optional); the diagnostic is logged once.
- Tests: Edit Mode on a fake file system (round trip, tampered file, unknown member, oversized file, layout grown, shrunk, prestige, missing slot, concurrent replace failure) and a guard that the save DTO and display-v2 are byte-identical before and after camera movement.

## 5. Selected machine and the dock (brief §10)

**Exact restore (owner decision).** On card/dock open the model stores the view it had (zoom and position, in layout-relative terms, not the persisted preference). On close that view returns exactly: the selection-aware framing is undone as one eased move (instant under Reduced/Off motion), **unless the player moved the camera while the card was open** (`sheetTouchedByPlayer`, existing `CloseSheet` logic `:803-867`), in which case the player's view stays. Opening a second card without closing keeps the first stored view; switching selection never stacks views. If the layout changes while the card is open (build-out), restore targets the new default instead of stale coordinates.

- The dock/card band is any rect (side-agnostic `OpenSheet(bandRect, slotRect)`, `CameraScaleModel.cs:728`). Port `X3DockPlacement.SideFor` (`X3SliceRules.cs:168`) as a pure helper that chooses top or bottom away from the selection and produces the band.
- Rule (T693): after open, the selected machine and neighbours sit inside the band with top and bottom margins within one cell of each other and ≥ 12 pt from the card edge; the camera does not zoom out.
- 200 % text: the dock grows, capped at 50 % of the height (spike `DockMaxShare`, `X3SliceDriver.cs:633`), min 140 pt. A shorter band only changes the band rect, so the same pan logic applies. Below the readable floor the dock content scrolls first, the camera never leaves the 44 pt hit floor silently: `BelowFloor` is flagged (this is the #910 fix path: make room in the card layout first, flag if not).
- Early stage default already keeps the machine area in the upper two thirds, so the first card opens with no camera move at all in most cases.

## 5a. Controls and accessible alternatives

All controls are presentation-only intents through `NavigationIntent` into the one controller.

| Action | Touch | Accessible alternative | Keyboard / pointer |
|---|---|---|---|
| Zoom | two-finger pinch (anchor held) | `+` and `-` buttons (existing `ZoomFromVisibleControl`, `FactoryCameraController.cs:278`; honour `showZoomButtons`, `DisplayPreferencesStore.cs:227`) | wheel, `+`/`-` keys, `Ctrl`+wheel |
| Pan | one-finger drag with 8 pt slop, inertia | two-finger drag is not required; arrow-pad is **not** added by default; scrolling is reachable by the overview + focus-tap path | drag with mouse, arrow keys (pan by one cell), `PageUp/PageDown` (by one screen) |
| Overview | overview button (toggle: second press returns to the previous view) | same button, labelled, announces state | `O` |
| Reset | "Reset view" button/menu entry (clears the stored preference) | same | `Home` / `0` |
| Quick zoom | **one-finger double-tap on empty ground**: toggles default <-> closer; it is shortcut only, never the sole way | `+` button | double-click |
| Focus | tap a machine in overview (focus-tap) | same | `Enter` on the focused machine |

Rules: every touch control ≥ 44 pt (hit area, not glyph), placed outside the free rect's machine area and inside safe areas; at 200 % text they stay ≥ 44 pt and do not overlap the dock; double-tap never fires on a machine (tap selects; a double-tap delay of 250 ms applies only on empty ground so machine taps stay immediate). No control relies on animation or colour alone.

## 5b. No unsolicited camera movement

The camera may move only for these triggers, and every move except the first four is cancelled by any new input:
1. Player gesture or control (pan, pinch, wheel, buttons, overview, reset, double-tap, keyboard).
2. Card/dock open (selection-aware framing) and close (exact restore), only when the player opened or closed it.
3. First fit of a layout at launch or after a new run/prestige (default or restored preference).
4. Safe-area, text-size or window-metric change (instant re-fit or re-clamp, no animation).
5. Build-out change of the machine area, only in follow mode (`UserFramed = false`), eased 350 ms.
6. Inertia after the player's own drag (it is the player's input continuing).

Explicitly **not** triggers: taps on machines when no card change results, timers, income ticks, offline-progress summaries, notifications, milestone banners, goal updates, animation events, machine completion, tutorial text, focus return. A guard test drives each non-trigger with the camera spy and asserts zero camera writes.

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

## 9. Work packages (dependency order, updated 2026-12-18)

| WP | Content | Depends on | Tests |
|---|---|---|---|
| WP0 | Decide writer(s) per look profile; contract note `contracts/camera-framing.md` (C parameters, §4 state machine, §5b trigger list). | T700 (portrait only) | review only |
| WP1 | `FramingPolicy` (pure) + `ScaleLayout.OccupiedBounds` + look-profile parameters set to C (`bodyShareMin/Cap`, `bodyPtMin 56 / Cap 100`, margin 160 plate-px equivalent, lookahead 1, overview threshold 0.8). | WP0 | Edit Mode, table-driven: 4 device classes x 3 text sizes x machine counts 1..12 (12 = maximum, no scroll needed at C bodyMin 56 only if it fits, else scroll): body pt and share within limits, zoom non-increasing with count, no jump > 15 % between adjacent counts, overview >= floor or `BelowFloor` flagged. Extend `Tests/EditMode/F007/ContinuousCameraTests.cs`. |
| WP2 | `UserFramed`, re-frame rules, exact restore on card close, no zoom-out on open, #910 flag. Folds in T693. | WP1 | Edit Mode: keep when touched, re-frame when not; open/close round trip returns identical (zoom, position) bit for bit when not moved, player's view when moved; two selections without close; layout change while card open; non-trigger list produces no move. |
| WP3 | `CameraMotion` (eased move, cancel, inertia, reduced motion), injectable clock. | WP1 | Edit Mode fake time: ~350 ms, monotonic, no overshoot, cancel adopts current view, inertia decay and clamp, Off = instant. |
| WP3b | `CameraPreferenceStore` (`camera-v1.json`, same file-system seam and atomic write as `DisplayPreferencesStore`), `CameraPreference` mapping to/from model state, invalidation rules (§4.1). | WP1, WP2 | Edit Mode on fake file system: round trip, tampered/unknown member/oversize, layout grown/shrunk, prestige, missing slot, replace failure, idle-debounced write, never written with a card open; save DTO and display-v2 unchanged. |
| WP4 | Controller integration, `ProjectionWriter` abstraction, `PerspectiveShiftWriter`; preference read at first fit. | WP2, WP3, WP3b | Play Mode: written values equal model values per frame; both writers register plates and 3D machines within 1 px; sole-writer guard. |
| WP5 | Input and controls of §5a (pinch, drag, double-tap on empty ground, buttons, overview, reset, keyboard and pointer). | WP4 | Play Mode on all device classes: gesture sequences, 44 pt hit areas at 100/200 % text, keyboard equivalents, double-tap never on a machine. |
| WP6 | Dock integration: band policy from `X3DockPlacement`, 200 % text, selected machine visible, exact restore wired to dock close. | WP2, WP5 | Play Mode: card open/close at 100/150/200 % on all classes with 12 machines; margins; `CardCameraTests`, `OverhangTapTests`, `F006/LayoutIndependenceTests` green. |
| WP7 | Retire `X3SliceCamera`, slice driver on the controller; presentation-only, save and no-unsolicited-move guards. | WP4-WP6 | Guard tests, slice scene smoke. |
| WP8 | 12-machine validation (§9a) on the final UI; device evidence on Pixel/emulator; early-look screenshot to the owner. | WP5, WP6, final UI (V08) | §9a |

Review lenses: Gameplay/Presentation (implementer), Software Architect, UI/UX against variant C, Security/Privacy for the new preference file (persisted player data, trust boundary: strict reader), Performance only if overview LOD is added. QA on the final commit.

## 9a. Validation on the full 12-machine factory

Scope: portrait only. Fixture: all 12 slots built, **maximum-size machine variants** (the largest footprint and tallest silhouette of each machine family at the highest tier/era, not the average), final V08 UI: HUD, bottom navigation, dock/card in both side placements, zoom/overview/reset controls, at 100 % and 200 % text.

Device classes (Play Mode, real camera): 720x1280 @ 320 (16:9), 1080x2400 @ 420 (20:9), 1080x2340 @ 420 (19.5:9), 1536x2048 @ 320 (4:3 tablet). Emulator or Pixel for WP8 only under the leases.

Measure and assert, per class and text size:
1. Default framing: body width in pt of the smallest and the largest machine variant (≥ 56 pt smallest, ≤ cap largest); width and height share of the machine area; ground share (§3 targets); whether the whole 12-machine hall fits or scrolling is needed, and how far (screens to scroll).
2. No machine clipped by HUD, bottom bar, safe area or controls at default; extra-large variants do not overlap neighbours' hit boxes after the enlarged hit box rule.
3. Hit heights ≥ 44 pt for all 12 at default; in overview the number below 44 pt, flagged via `BelowFloor` with focus-tap working.
4. Card open for each of the 12 machines (corner and edge slots, tallest variant): selected machine fully visible above/below the card, ≥ 12 pt from the card edge, margins within one cell, no zoom-out; at 200 % text the dock cap (50 % of height) holds; close restores the exact prior view.
5. Overview: all 12 plus depot and vein in the rect, zoom ≥ floor or flagged; toggle round trip exact.
6. Persistence: save a pan/zoom view, restart (new bootstrap), same layout restores within 1 px of the same relative view; after a prestige reset or a smaller layout the stored view is invalidated and the default is used.
7. Animation readability: moving parts ≥ 8 pt at default for every machine family; overview falls back to status light.
8. Frame time unchanged within budget with the new camera writer (B-series, no relaxed budgets).
Evidence: logged table per class (zoom, body pt, shares, scroll distance, hit heights) plus screenshots for the owner (12 machines, card open, 200 % text, overview).

## 10. Agent-decided defaults (owner may veto)

1. Camera preference persisted in a separate `camera-v1.json` next to `display-v2.json` (owner decision: persist; file split is the agent's call because display-v2's reader is closed-schema). Layout-relative anchor, never pixels.
2. Write after 1 s idle and on focus loss, never with a card open.
3. Eased move 350 ms ease-out cubic, no overshoot; instant under Reduced/Off motion.
4. Inertia time constant 0.4 s, hard stop at pan limits, drag slop 8 pt, off under Reduced/Off motion.
5. Overview button shown only when overview zoom < 0.8 x default; second press returns to the previous view; tap in overview under 44 pt focuses first.
6. One-finger double-tap on empty ground toggles default <-> closer; 250 ms double-tap window only on empty ground.
7. Zoom stays continuous; integer policy untouched.
8. Machine area uses one lookahead slot.
9. Variant C numbers: body cap 100 pt, floor 56 pt (min animation-readable), margin 0.5 cell.

## 11. Risks

- Estimates come from the image plates, not a device; Unity re-measure is WP8.
- Perspective versus orthographic is unresolved at integration level (section 8).
- Montage captures (mid stage) are composed; the final comparison must use real Unity captures.
- Changing the default framing re-baselines `F007` screenshot maps and camera tests (`reviews/rebaseline-map.md`).
- Advanced stage cannot be shown beyond 10 machines with the current captures; scroll behaviour for more rows is specified, not yet visualised.
- T693 overlaps WP2: the parent must decide whether X5 camera work replaces or extends T693 to avoid two competing camera changes.
- New (2026-12-18): a persisted camera view can look wrong after a layout change if invalidation misses a case; the `layoutKey` must be derived from the same data the layout uses, and unknown situations fall back to the default.
- New: the extra `camera-v1.json` is persisted player data (Security/Privacy lens); it holds no gameplay values, but its reader must stay strict and size-capped.
- New: double-tap quick zoom and the 250 ms double-tap window can conflict with machine taps and with accessibility touch modes; it is a shortcut only and must be validated with TalkBack-style explore-by-touch and switch access.
- New: with maximum-size machine variants at 12 machines the hall may not fit at the 56 pt floor on 720x1280; scrolling is then required there and the target "whole hall visible" does not hold on every class. §9a measures it.
- New: the "final UI" (V08) is not yet implemented; WP8 cannot close before it exists, so earlier WPs validate with the slice UI and re-run.
