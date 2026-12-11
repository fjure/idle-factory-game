# F007 R1 re-capture after the review round (T661, Issue #903)

R1 = the shipped look C (profile F007-C) with T655 (warm V2 floor, pads, ground, walls, V1 dusk sky), T656 (no F006 upgrade marker under plated indicators), T658 (fanned trunks) and T659 (continuous zoom fixes) against the frozen F006 look. Columns: F006 (same geometry) and C (same and proposed geometry); looks A and B are not re-captured.

## Commit and method

- Capture commit: `59808bd219a44b8c219504f7d007aaa8c95b4b2d` (branch maqa/issue-903-r1-in-engine; product code of 08f6fd39 plus the harness commit, which changes test code and tools only). Recorded in every sidecar and in `fixtures.json` (`captureCommit`).
- Driver and plans: the T615/T629 driver `F007BaselineCapturePlayerTests` with plans from `python -m metrics.capture_plan --matrix --looks F006,C --repeat all`, `--extra-states` and `--motion` (the motion plan filtered to F006 and C, strip for C only). Route, key colour, frozen clocks and `buildKind: editor-playmode` as in `../comparison/README.md`; Unity 6000.6.0f1 batch mode through `scripts/test-unity.ps1 -TestFile ...` with a temporary, uncommitted `Assets/csc.rsp` (IDLEFACTORY_DEV), deleted afterwards. Finalized with `metrics.finalize_captures --matrix --repeat-tolerance-px 500`, `comparison.motion`, `comparison.hit_heights` and `make_sheets` restricted to the rows F006 and C. Nothing was captured on an emulator or an Android build.
- Harness changes (test code and tools only): the driver renders the fixture once more in the capture frame and logs `CAPTURE_CUES` (the upgradable slots and the state of the legacy upgrade marker) before the screenshot; `fixtures.py` and `capture_plan.py` add the supplement states; `sidecar.py` accepts the states `empty` and `waiting`; `finalize_captures.py` records the pixel difference of a repeat and can accept a documented tolerance; `comparison/hit_heights.py` adds the engine hit height to the sidecars.

## Cells

- 32 matrix cells, 0 missing, 0 rejected (`sheets/index.json`, 12 sheets): F006 same 10, C same 10, C proposed 10 (emuP, emuL, tabL, phoneP-card at 100 % and 200 % text; partial and dense).
- 640x360 reduced check: `C-proposed-phoneL640-t100-dense` and `-t200-dense`.
- Supplement cells (outside the 32; listed as `extra` by the sheet generator): states `empty` (first stage, 4 locations unlocked, no machine) and `waiting` (dense factory with 3 waiting and 3 inactive machines among running ones, no upgrade cue), F006 same and C proposed, emuP and phoneP-card at 100 % text: 8 cells.
- Strip `motion/C-proposed-emuP-t100-dense-strip.apng`; D7 clips `motion/{F006,C}-same-{emuP,phoneP-card}-t100-dense-motion.apng` (10 s, 300 frames, 30 fps, every clip within 25 ms of its slot; clips with host hitches were re-captured); SC-010 `motion/{F006,C}-same-{emuP,phoneP-card}-t100-dense-reduced.png` and `-reduced-onestopped.png` (frames at 0, 5 and 10 s identical, 0 differing pixels).
- `early-look/` is the earlier slice and was kept unchanged.

## Repeats (determinism)

Every matrix cell and two supplement cells (`F006-same-emuP-t100-empty`, `C-proposed-emuP-t100-waiting`) were captured twice: 34 repeat pairs.
- 12 pairs are byte-identical in PNG, body mask and layout: all 10 F006 matrix cells, `F006-same-emuP-t100-empty` and `C-proposed-phoneL640-t200-dense`.
- 22 pairs (all other C cells, including `C-proposed-emuP-t100-waiting`) have an identical body mask and layout and a PNG that differs in 42 to 477 pixels (max channel difference 154 to 216 of 255; at most 0.02 % of the frame). They are accepted under a documented tolerance of 500 pixels (`repeat-checks/determinism.json` has every pair with its numbers and difference box).
- Cause, from the difference boxes: isolated spots of about 6 x 6 px at the ends and corners of the orange trunk lines, not the upgrade cue. `CAPTURE_CUES` shows the same cue state in both captures of a pair: legacy marker off, one plated chevron per upgradable slot. The trunk renderers all share `SiteEnvironmentView.TrunkOrder`, so overlapping segments tie on the sorting order; this is a product-side ordering tie, not a harness refresh (the suspected late presenter re-render did not occur: the F006 cells with the legacy marker are identical). Suggested fix for the parent: a distinct sorting order or depth per trunk segment.

## Measurements

SC-004 (median machine body area, C over F006; threshold 1.5; same and proposed geometry gave identical values):

| class | partial | dense |
|---|---|---|
| emuP | 1.67 | 2.73 |
| emuL | 2.26 | 2.47 |
| tabL | 2.45 | 2.68 |
| phoneP-card, 100 % and 200 % | 1.67 | 2.69 |

SC-006: `deadAreaShare` is 0.0 in all C cells (F006: emuP 0.424, phoneP-card 0.153 and 0.117 at 100 % and 200 %, emuL 0.14, tabL 0.144). The metric counts the ground and backdrop as world; on emuP the factory fills only the upper two thirds of the world and the lower part is plain ground, so read the 0.0 together with the art review and FR-025.

Hit height. The layout `cell` rectangle of a capture is the 70 x 35 plate footprint, not the hit shape. Every sidecar now carries `hitHeightPt`, `hitHeightBelowFloor` and `plateFootprintHeightPt` from the engine measurement `hit-heights-t659.txt` (copy of `test-results/f007-t659/hit-heights.txt`, last line per class): phoneL640 49.52 pt at 100 % text and 39.28 pt at 200 % (below the 44 pt floor, by design default), phoneP-card 44.92 pt at both text scales, emuP 51.34 pt, tabL 89.27 pt (the file also holds an earlier tabL line of 110 pt, listed in `hitHeightOtherValues`), emuL not measured (null). Plate footprint height at 640x360: 38.5 pt and 30.6 pt.

640x360 reduced check: body area median 1572 px (100 %) and 977 px (200 %). Plates and machines at 200 %: the plates are small (about 61 x 31 pt), the machines overhang them, and the pads stay readable.

## Visual check (own captures, no approval)

- One upgrade cue per upgradable slot: the F006 marker is gone in C (the plated chevron is the only cue; log `legacyMarker=off`); F006 keeps its marker.
- Trunks: fanned bundles of parallel orange lines with corners converging at the depot. They still read as a dense bus on the right side of the factory on emuP and phoneP; a closer fan would read better.
- Phone portrait: warm tiled floor and the dusk sky with the girder and the water tower are visible on emuP and phoneP-card (sky partly cropped under the open card).
- Empty factory: four dashed empty pads with plus marks, eight padlocked locations, depot at the right. Waiting: grey circle badges (inactive) and hourglass badges (waiting) on the machines.

## Missing

Nothing from the T661 scope. No F006 640x360 cells (not in the matrix). emuL has no engine hit-height line.
