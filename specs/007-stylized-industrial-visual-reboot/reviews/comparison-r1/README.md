# F007 R1 re-capture after the review round (T661, Issue #903)

R1 = the shipped look C (profile F007-C) with T655 (warm V2 floor, pads, ground, walls, V1 dusk sky), T656 (no F006 upgrade marker under plated indicators), T658 (fanned trunks) and T659 (continuous zoom fixes) against the frozen F006 look. Columns: F006 (same geometry) and C (same and proposed geometry); looks A and B are not re-captured.

## Commit and method

- Capture commit: `1dd9b809c563d807cfac212045091765d0f8bb3e` (branch maqa/issue-903-r1-in-engine; includes T658 distinct trunk sorting orders; the harness commit 59808bd2 changed test code and tools only). Recorded in every sidecar and in `fixtures.json` (`captureCommit`).
- Driver and plans: the T615/T629 driver `F007BaselineCapturePlayerTests` with plans from `python -m metrics.capture_plan --matrix --looks F006,C --repeat all`, `--extra-states` and `--motion` (the motion plan filtered to F006 and C, strip for C only). Route, key colour, frozen clocks and `buildKind: editor-playmode` as in `../comparison/README.md`; Unity 6000.6.0f1 batch mode through `scripts/test-unity.ps1 -TestFile ...` with a temporary, uncommitted `Assets/csc.rsp` (IDLEFACTORY_DEV), deleted afterwards. Finalized with `metrics.finalize_captures --matrix --repeat-tolerance-px 500`, `comparison.motion`, `comparison.hit_heights` and `make_sheets` restricted to the rows F006 and C. Nothing was captured on an emulator or an Android build.
- Harness changes (test code and tools only): the driver renders the fixture once more in the capture frame and logs `CAPTURE_CUES` (the upgradable slots and the state of the legacy upgrade marker) before the screenshot; `fixtures.py` and `capture_plan.py` add the supplement states; `sidecar.py` accepts the states `empty` and `waiting`; `finalize_captures.py` records the pixel difference of a repeat and can accept a documented tolerance; `comparison/hit_heights.py` adds the engine hit height to the sidecars.

## Cells

- 32 matrix cells, 0 missing, 0 rejected (`sheets/index.json`, 12 sheets): F006 same 10, C same 10, C proposed 10 (emuP, emuL, tabL, phoneP-card at 100 % and 200 % text; partial and dense).
- 640x360 reduced check: `C-proposed-phoneL640-t100-dense` and `-t200-dense`.
- Supplement cells (outside the 32; listed as `extra` by the sheet generator): states `empty` (first stage, 4 locations unlocked, no machine) and `waiting` (dense factory with 3 waiting and 3 inactive machines among running ones, no upgrade cue), F006 same and C proposed, emuP and phoneP-card at 100 % text: 8 cells.
- Strip `motion/C-proposed-emuP-t100-dense-strip.apng`; D7 clips `motion/{F006,C}-same-{emuP,phoneP-card}-t100-dense-motion.apng` (10 s, 300 frames, 30 fps, every clip within 25 ms of its slot; clips with host hitches were re-captured); SC-010 `motion/{F006,C}-same-{emuP,phoneP-card}-t100-dense-reduced.png` and `-reduced-onestopped.png` (frames at 0, 5 and 10 s identical, 0 differing pixels).
- `early-look/` is the earlier slice and was kept unchanged.

## Repeats (determinism)

Every matrix cell and the 8 supplement cells were captured twice (`--repeat all`): 40 repeat pairs. **All 40 are byte-identical** in PNG, body mask and layout; the 500 px tolerance of the earlier capture was not needed (`repeat-checks/determinism.json`: `repeatTolerancePx` 0). The 22 pairs that differed by up to 477 px at 59808bd2 (6 x 6 px spots at trunk ends and corners, from equal sorting orders of the trunk segments) are fixed by T658 1dd9b809, which gives every trunk segment its own sorting order. The tolerance mechanism (`finalize_captures --repeat-tolerance-px`) stays in the tool and is unused.

## Measurements

SC-004 (median machine body area, C over F006; threshold 1.5; same and proposed geometry gave identical values):

| class | partial | dense |
|---|---|---|
| emuP | 1.67 | 2.73 |
| emuL | 2.26 | 2.47 |
| tabL | 2.45 | 2.68 |
| phoneP-card, 100 % and 200 % | 1.67 | 2.69 |

SC-006: `deadAreaShare` is 0.0 in all C cells (F006: emuP 0.424, phoneP-card 0.153 and 0.117 at 100 % and 200 %, emuL 0.14, tabL 0.144). The metric counts the ground and backdrop as world; on emuP the factory fills only the upper two thirds of the world and the lower part is plain ground, so read the 0.0 together with the art review and FR-025.

Hit height. The layout `cell` rectangle of a capture is the 70 x 35 plate footprint, not the hit shape. Every sidecar now carries `hitHeightPt`, `hitHeightBelowFloor` and `plateFootprintHeightPt` from the engine measurement `hit-heights-t659.txt` (copy of `test-results/f007-t659/hit-heights.txt`, last line per class): phoneL640 49.52 pt at 100 % text and 39.28 pt at 200 % (below the 44 pt floor, by design default), phoneP-card 44.92 pt at both text scales, emuP 51.34 pt, tabL 89.27 pt (the file also holds an earlier tabL line of 110 pt from before the T659 teardown fix restored the Game view resolution; it is superseded and listed as `hitHeightSupersededValues`), emuL not measured (null). Plate footprint height at 640x360: 38.5 pt and 30.6 pt.

640x360 reduced check: body area median 1572 px (100 %) and 977 px (200 %). Plates and machines at 200 %: the plates are small (about 61 x 31 pt), the machines overhang them, and the pads stay readable.

## Visual check (own captures, no approval)

- One upgrade cue per upgradable slot: the F006 marker is gone in C (the plated chevron is the only cue; log `legacyMarker=off`); F006 keeps its marker.
- Trunks: fanned bundles of parallel orange lines that converge at the depot ports; they still read as a dense bus on the right side on emuP and phoneP. Where they cross the plate kerbs and run along the right wall they now draw above them with clean edges; no clipping, popping or wrong draw order is visible in the emuP and phoneP crops.
- Phone portrait: warm tiled floor and the dusk sky with the girder and the water tower are visible on emuP and phoneP-card (sky partly cropped under the open card).
- Empty factory: four dashed empty pads with plus marks, eight padlocked locations, depot at the right. Waiting: grey circle badges (inactive) and hourglass badges (waiting) on the machines.

## Missing

Nothing from the T661 scope. No F006 640x360 cells (not in the matrix). emuL has no engine hit-height line.
