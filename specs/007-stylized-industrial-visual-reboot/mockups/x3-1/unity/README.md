# F007-X3.1 — Unity vertical slice (S3/S4)

Dev-only spike on branch `claude/f007-x3-slice`. It is not production code and not an art-direction approval (X3.1 plan, brief §6). The slice is the playable check of the X3.1 direction: real Core economy, X3.1 plates, D2-animated machines, a UI Toolkit dock, portrait only.

- Scene: `Assets/IdleFactory/DevTools/SpikeX3/F007X3Slice.unity`, written only by the batch builder `D2SpikeBuilder.BuildX3Slice` (`SpikeX3/Editor/X3SliceBuilder.cs`). Never hand-edited.
- Runtime: `SpikeX3/X3SliceDriver.cs` (MonoBehaviour), `X3SliceGame.cs` (Core wrapper), `X3SliceRules.cs` (pure rules), `X3SliceCamera.cs`, `X3SliceRig.cs`, `X3SliceAnimator.cs`, `X3SliceUi.cs`.
- Inputs: the X3.1 plates `SpikeX3/Environment/plate-L{1,5}-E{0..3}.jpg` and `meta-E{0..3}.json`, from S1 (`mockups/x3-1/tools/x31_blender.py`), plus the D2 study meshes and `motion.json` (`DevTools/SpikeD2/`).

## What the slice shows

| Axis | Slice behaviour |
|---|---|
| Factory size | The plate follows the hall level: L1 has its own plate, L2–L5 use the L5 plate (no L2–L4 renders exist). Unbuilt slots show a free bay or a padlock and never a machine. |
| Build stage | Machine geometry changes at Lv 10 / 25 / 50 / 100 (four D2 stage variants). A built machine always shows its real stage. |
| Prestige era | Material set plus an era add-on, `era = min(prestige, 3)`. Prestige stays unlimited, and from cycle 3 on the look is capped at Präzision. |
| Presets | **small**: hall 1, 3 machines, 1 free slot, era 0 (Mechanisch, brick floor). **dense**: hall 5, 12 slots, mixed stages, era 2 (Automatisiert, tiled concrete floor). The coordinator decided the era split on 2026-12-18, so the two states also show two looks of the era axis. |
| Economy | Every purchase, build, hall expansion and sale goes through `IdleFactory.Core` (`RunSession`, `RunCommands`, `RunSnapshots`). There is no parallel economy. Machine states come from the simulation: missing input stops a machine, full storage shows full, and both recover automatically. |
| Camera | Portrait perspective, 46° / 11°, focal 83.21 mm (telephoto), camera-locked plate. Pan uses `lensShift` and zoom uses the focal length, so the plate stays registered. The default framing puts the median machine at 220 px on a 1080 px wide screen: zoom 1.273 dense, 1.539 small. |
| Motion | Full / Reduced / Off with the D2 proposal semantics. Off stops all decorative and machine motion and keeps static state cues (FR-030). Emissive and era changes swap shared materials from a 72-material bank, with no `MaterialPropertyBlock` and no `OnGUI`. |
| Dock | Opens on the side away from the selection and auto-pans the world so the selected machine stays clear. Every control is at least 44 pt. Machine hit areas are enlarged invisibly, and overlaps go to the nearest centre. Hold-to-buy repeats the chosen step, release ends it, and leaving the button or pressing Esc cancels without buying. Enter or Space buys one step. At 200 % text, labels wrap and the dock scrolls inside itself. Nothing uses `display:none`, and Details is a fold-out. |

## Commands

The project's runners are the only way to run anything. Lease first (`scripts/resource-lease.ps1 -Acquire -Resource unity,emulator -Owner <name> ...`).

```powershell
# build the scene (and the generated meshes/materials/panel settings)
powershell -NoProfile -File scripts/f007-x3slice/x3slice-unity.ps1 -Method BuildX3Slice
# tests (category X3Slice: rules, Core presets, Play Mode smoke + dock/portrait checks)
powershell -NoProfile -File scripts/test-unity.ps1 -DevTools -Category X3Slice
# tests + evidence capture (screenshots and MP4 clips into editor/)
$env:X3_CAPTURE = '1'; powershell -NoProfile -File scripts/test-unity.ps1 -DevTools -Category "X3Slice;X3Capture"
# Android dev APK (GLES3, IL2CPP ARM64, development build) -> Builds/apk/F007-x3slice-dev-gles3.apk
powershell -NoProfile -File scripts/f007-x3slice/x3slice-unity.ps1 -Method BuildX3SliceAndroid
# Pixel measurement (lease unity,emulator,gpu; serial from adb mdns services, never guessed)
powershell -NoProfile -File scripts/f007-x3slice/x3slice-phone-run.ps1 -Serial <ip:port> [-Clips]
```

`X3_CAPTURE_ONLY=<prefix,...>` limits a capture run to some captures. The capture test writes PNGs. For the commit they were converted to WebP at quality 92 with the ffmpeg bundled in `imageio_ffmpeg`, and the text-200 world-only shots were dropped because the world layer is identical at both text sizes.

## Results

### Editor tests

`scripts/test-unity.ps1 -DevTools -Category "X3Slice;X3Capture"` with `X3_CAPTURE=1` (Unity 6000.6.0f1, Play Mode platform, Windows editor), 2026-12-18: **41/41 passed** (`UNITY_TEST_PASS suite=PlayMode tests=41`). The art-pipeline pytest chained by the runner passed first.

- `X3SliceRuleTests` (pure rules): hit targets, dock side and scroll-to-clear (including a tall 200 % top bar), hold-to-buy, step sizes, era cap and unlimited prestige, preset eras, stage milestones, stage × era variant, slot look, state precedence.
- `X3SliceGameTests` (Core, no scene): the small and dense presets, purchase at the Core price, Max, build on the free slot, missing input and full storage stop and recover, determinism.
- `X3SlicePlayTests` (scene):
  - `Smoke_LoadBuyOnceBuildOnce` loads, buys once and builds once.
  - `Dense_VisualsFollowStagesAndEra`.
  - `Dock_HitTargetsAndTextScale_OnEveryPortraitClass` covers 750×1334, 1080×1920, 1080×2340 and 1440×3200, slots 0/4/10, text 100/200 %:
    - every slot hit target is at least 44 pt, and every dock control is at least 44 pt;
    - the dock stays on screen and never covers the selection;
    - no text is clipped;
    - at 100 % the dock fits without scrolling, and at 200 % every dock control becomes fully visible after scrolling inside the dock.
- `X3SliceCapture` (`X3Capture`, runs only with `X3_CAPTURE=1`): writes the evidence below.

Coordinator early-look notes (2026-12-18), resolved:
1. The Details button was cut off at 100 %. The dock read back its own clamped height, so its size froze at the first 260 pt guess. It now measures its content, gives way when the camera cannot pan (the whole hall already fits), and its rows never shrink. The portrait test pins all of this.
2. The brick floor is the era-0 plate. The dense preset now shows era 2 (concrete) and small stays in era 0.

Also fixed: the slice no longer depends on Unity's generated default runtime theme. Like the game's own panel settings it uses no theme and styles every element inline, so a fresh checkout looks the same.

### Editor evidence (`editor/`)

- `{small,dense}-{full,reduced,off}-text{100,200}-dock.webp`: UI plus world at 1080 × 2280, dock open on a machine.
- `{small,dense}-{full,reduced,off}-text100-world.webp`: world only at the default camera.
- `small-free-build-dock.webp`: the free slot's build choice.
- `era{0..3}-dense-world.webp`: the dense hall in every prestige era. Era 0 is brick (Mechanisch), eras 1–3 are tiled concrete.
- `clip-dense-full.mp4` (10 s), `clip-small-full.mp4` (8 s), `clip-dense-reduced.mp4` (6 s): default camera, 540 × 1140, 30 fps.
- `clip-small-buy-build.mp4` (10 s): select, buy one step, select the free slot, build. The machine appears with the construct puff.

### Pixel 11 Pro

Pixel 11 Pro (`grizzly`, Android 17, 1080 × 2410) over WiFi adb, 2026-12-18. APK `Builds/apk/F007-x3slice-dev-gles3.apk`: GLES3, IL2CPP ARM64, development build, profiler autoconnect off, sha256 `177222c0dd364fa9…`, verified on the device.

Protocol: the same as the D2 study (PERF-7), so the numbers compare.
- Device settings: 60 Hz fixed, brightness 128, battery saver off, stay-on.
- Per run: 60 s screen-on cool-down, 20 s warm-up, 60 s capture.
- Order: dense Full, Off, Full, Off, Reduced (all era 2), then small Full (era 0).
- Thermal status 0 throughout, SoC 31–36 °C.
- Deviation: runs 1–4 ran on battery (16 → 15 %), runs 5–6 on the charger.

Data: `device/perf-summary.tsv`, plus per run `device/run0N-*-driver.txt` (the driver's result line), `-timestats.txt`, `-meminfo.txt`, `.pftrace` (GPU work periods, decoded with `scripts/f007-t604/pftrace-gpu.py --uid 10358`) and `.webp` (a screenshot at the end of the capture).

| Run | GPU ms/frame mean (p99) | Frame ms p50 / p95 / p99 / max | Animation eval µs p50 (p99) | SetPass | GC B/frame | Slice update B/frame |
|---|---|---|---|---|---|---|
| dense Full 1 | 2.60 (4.29) | 16.65 / 16.77 / 16.95 / 18.8 | 197 (387) | 5.00 | 64.5 | 0 |
| dense Off 1 | 2.59 (4.26) | 16.65 / 16.75 / 16.86 / 33.3 | 8 (371) | 5.00 | 64.5 | 0 |
| dense Full 2 | 2.62 (4.33) | 16.65 / 16.77 / 16.89 / 18.5 | 195 (406) | 5.00 | 64.3 | 0 |
| dense Off 2 | 2.55 (4.02) | 16.64 / 16.72 / 16.85 / 50.0 | 10 (385) | 5.00 | 64.5 | 0 |
| dense Reduced | 2.50 (4.06) | 16.64 / 16.68 / 16.74 / 17.1 | 179 (449) | 5.00 | 64.6 | 0 |
| small Full | 2.07 (3.35) | 16.64 / 16.69 / 16.77 / 33.3 | 93 (221) | 5.00 | 62.0 | 0 |

Compared with D2 (`d2-animation-proposal.md` §6, Full): GPU 2.49 ms, frame p99 16.84 ms, eval 174 µs p50 / 354 µs p99, SetPass 41.2, GC 416.7 B/frame.

- **SetPass 41.2 → 5.0, which is the spike's plate-only baseline.** The jump came from the per-renderer `MaterialPropertyBlock` plus the separate prop materials. The shared 72-material bank (`sharedMaterial` swaps) removes it in every mode.
- **GC 416.7 → about 64 B/frame,** below even the spike baseline of 163.9 B. The slice's own update allocates 0 B (`sliceUpdateBytes`), so the remaining about 64 B/frame lies outside slice code (engine, UI Toolkit panel, recorder sampling). The D2 suspect, the `OnGUI` caption hook, is gone.
- **GPU:** dense Full 2.60–2.62 ms against D2's 2.49. That is +0.1 ms for 12 machines at 1.55× in a larger hall, inside the 3.5 ms budget; GPU p99 is 4.3 ms. Small Full costs 2.07 ms.
- **60 FPS held:** frame p99 ≤ 16.95 ms in every run. The single 33 ms and 50 ms frames were in Off and in small Full; they match the platform hitches the D2 and spike runs already saw (1–2 per minute).
- **Animation CPU:** p50 195 µs in Full, which is about D2's level for 12 bays plus the environment. Off evaluates almost nothing (p50 8–10 µs), but its p99 stays around 380 µs. Those are the stage and state-change events that still re-pose a machine when the simulation flips its state. Production should land those in the T672 budget (≤ 0.25 ms p99 in Full, about 0 in Off), and that is still open.

Device clips (`device/clips/`, `adb screenrecord`, 12 s at the default camera): `clip-dense-full-1-2.mp4` and `clip-small-full-1-0.mp4`, each with a still (`-still.webp`).

## Traceability

| Source | Requirement | Where in the slice | Evidence |
|---|---|---|---|
| Brief §1 | Production first, larger characteristic machines | machines at 1.55×, bays at x = ±2.75, rows 4.4 m apart, staggered right column (`X3Layout`) | `editor/*-world.webp` |
| Brief §2 | K-C view at K-B machine size; adaptive zoom/scroll; portrait only | `X3SliceCamera` (46°/11°, 83 mm, lensShift pan, focal zoom, `FrameDefault`), `Screen.orientation = Portrait` | `Dock_HitTargetsAndTextScale_OnEveryPortraitClass` (750×1334, 1080×1920, 1080×2340, 1440×3200) |
| Brief §3 | Three progression axes independently recognisable; prestige never blocked | `X3Era`, `X3Stage`, `X3SlotRule`; plate per hall level | `era{0..3}-dense-world`, `Era_*`, `Stage_*`, `Dense_VisualsFollowStagesAndEra` |
| Brief §4 | D2 animation carried over, Full/Reduced/Off, performance and accessibility | `X3SliceAnimator` on D2 movers plus `motion.json`; shared-material bank | clips, Pixel table |
| Brief §5 | X3-01..09 fixed | see rows below | |
| Brief §6 | Playable slice, small and dense, screenshots, MP4, tests, Pixel, traceability | this folder | |
| X3-01 | Unlimited prestige, era capped | `X3Era.Of = min(cycle, 3)` | `Era_IsCappedAtTheLastLook`, `Era_UnlimitedPrestigeNeverOverflows` |
| X3-02 | Only built machines visible | `X3SlotRule.Look` per slot instance | `SlotLook_OnlyOccupiedSlotsShowAMachine`, `Build_OnTheFreeSlotCreatesTheMachine`, `Smoke_LoadBuyOnceBuildOnce` |
| X3-03 | Hit areas ≥ 44 pt | `X3HitTargets` (invisible enlargement, nearest centre) | `HitTarget_*`, portrait-class test |
| X3-04 | Dock never covers the selection | `X3DockPlacement.SideFor` / `ScrollToClear` | `Dock_OpensAwayFromTheSelection`, `Dock_ScrollsTheSelectionClearOfTheDock`, portrait-class test |
| X3-05 | One purchase model with cancel and keyboard | `X3BuyHold` | `Hold_*` |
| X3-06 | Everything reachable at 200 % text | wrapping labels, wrapping rows, scrolling dock, Details fold-out | portrait-class test (no clipped text; every dock control fully visible at 100 %, and at 200 % after scrolling inside the dock) |
| X3-07 | Build stage changes the machine | four stage variants per family | `Stage_ChangesAtTheMilestones`, `Stage_VariantFollowsStageAndEra` |
| X3-08 | States follow stock | Core simulation → `X3StateMap` | `States_MissingInputStopsAndRecovers`, `States_StorageFullShowsAndRecovers`, `StateMap_UsesTheGamePrecedence` |
| X3-09 | Research applies fully | Rates come from Core snapshots and prices from `RunModifiers.TryUpgradeCost`, so every Core research effect applies; the slice adds no rate, cost or price rule of its own. The slice has no research screen: buying research is outside its scope. | `Purchase_IsTheCoreUpgradeAtTheCorePrice`, `Purchase_MaxBuysWhatTheCashCovers` |
| A01 | Purposeful machine animation | D2 mover nodes per family | clips |
| A02 | Readable at phone zoom | default camera 220 px per machine | `*-world.webp`, Pixel screenshots |
| A03 | States as pose bindings, no new state | `X3StateMap` over the game's precedence | `StateMap_UsesTheGamePrecedence` |
| A04 | Upgrade, stage, prestige, construction events | stage rebuild, prestige wave, construct puff (Full only) | `clip-small-buy-build.mp4` |
| A05 | Environment movers on a baked plate | fans, steam, beacons, jib (positions approximate) | clips |
| A06 | One animation definition | D2 `motion.json` reused | — |
| A07 | Accessibility and performance | Off/Reduced semantics; MPB-free materials; no IMGUI | Pixel table (SetPass, GC) |
| A08 | Device clips at default zoom first | `x3slice-phone-run.ps1 -Clips` | Pixel section |
| FR-011b | Portrait only | portrait orientation; every test class is portrait | portrait-class test |
| FR-024 | No implied machine-to-machine transport | no conveyors or links between bays; the depot reads from the plate | `*-world.webp` |
| FR-030 | Reduced motion keeps static cues | Off and Reduced captures show state cues without motion | `*-off-*`, `*-reduced-*`, `clip-dense-reduced.mp4` |
| Tasks touched | T695 (animation runtime), T672 (budget: MPB-free, GC), T660 (Off/Reduced), T680 (event tiers), T679 (environment movers), T700 (portrait classes reused, not edited) | | |

## Deviations and known limits

- Hall levels 2–4 reuse the L5 plate, because no renders exist for them. Environment mover positions on the plates are approximate. The key light is the D2 sun.
- The plate registration follows `meta-E*.json` (recopied after the S1 slot-0 fix). Registration is close, not pixel-exact; the brief marks this as nice to have.
- The dense preset settles its stock with a Core `SellAll` after setup, so the storage is not full at the start. This is setup, not a rule change.
- The scene is about 257 k YAML lines, because the builder unpacks 12 slots × 4 families × 4 stages. It is dev-only and regenerated by the builder.
- The development APK is about 1 GB: 66 MB of user assets plus the IL2CPP development payload of the shared D2 build helper.
- Changes outside `SpikeX3`:
  - `scripts/test-unity.ps1` now accepts `-Category` with `-DevTools`, as its own help already said.
  - `IdleFactory.SpikeD2.Editor.asmdef` references `IdleFactory.Core`, which the X3 builder needs; `X3SliceEditor.asmref` joins that assembly.
