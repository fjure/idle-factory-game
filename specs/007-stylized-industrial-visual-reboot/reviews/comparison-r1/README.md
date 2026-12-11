# F007 R1 re-capture (T661, Issue #903)

R1 = the shipped look C (profile F007-C) after T655, T656, T658, T659 and T660, against the F006 frozen look. Columns: F006 (same geometry) and C (same and proposed geometry); looks A and B are not re-captured.

## Commit and method

- Captured commit: `e3d1825300c5fa7a650716ed6bc1c5e36e5ac018` (branch maqa/issue-903-r1-in-engine; code identical to bd843660, the commits since are docs). Recorded in every sidecar and in `fixtures.json` (`captureCommit` set to this commit; the T629 file pinned the F006 baseline commit).
- Driver and plan: the T615 driver `F007BaselineCapturePlayerTests` with plans from `python -m metrics.capture_plan --matrix --looks F006,C --commit <sha>` and `--motion` (motion plan filtered to F006 and C, C strip only). Method, route and `buildKind: editor-playmode` as in `../comparison/README.md` (real run camera, frozen clocks, key-colour background, temporary uncommitted `Assets/csc.rsp` with IDLEFACTORY_DEV, deleted afterwards). Finalized with `metrics.finalize_captures --matrix`, `comparison.motion motion`, and `make_sheets` restricted to the rows F006 and C.
- Sidecar schema, file naming and layout files are the same as in `../comparison/`.

## Cells (32 of 32, 0 missing, 0 rejected; `sheets/index.json`)

- F006 same: 10 cells (5 class variants x partial/dense).
- C same: 10 cells; C proposed: 10 cells (emuP, emuL, tabL, phoneP-card at 100 % and 200 % text, each partial and dense).
- 640x360 reduced check: `C-proposed-phoneL640-t100-dense`, `C-proposed-phoneL640-t200-dense`. F006 has no 640x360 cells in the matrix; its frozen ones stay in `../comparison/F006/`.
- Strip: `motion/C-proposed-emuP-t100-dense-strip.apng` (60 frames, 30 fps, 216 px wide).
- D7 motion clips (10 s, 300 frames at 30 fps, reduced motion off, dense): `motion/{F006,C}-same-{emuP,phoneP-card}-t100-dense-motion.apng` (max timing error 17 ms).
- SC-010 reduced-motion: `motion/{F006,C}-same-{emuP,phoneP-card}-t100-dense-reduced.png` and `-reduced-onestopped.png` (frames at 0, 5 and 10 s identical: 0 differing pixels in every pair, `identicalOver10s: true`).
- `sheets/`: 12 comparison sheets, F006 and C rows.
- `early-look/`: kept unchanged.

## Re-capture identity

- `F006-same-emuP-t100-dense` and `C-same-phoneP-card-t200-partial`: PNG, body mask and layout sha256 identical on re-capture (finalize: "32 cells, repeat checks: 2, all identical").
- All 10 F006 PNGs are byte-identical to the frozen T629 baseline `../comparison/F006/`.
- **Not identical**: `C-proposed-emuP-t100-dense` repeat. Body mask and layout JSON are identical, the PNG differs in 206 pixels (max channel delta 195) inside x 320..960, y 962..1304, around the upgrade-cue chevron glyphs of the press machine (a cue animation phase that is not frozen). The repeat was taken out of the committed set (finalize rejects a differing repeat); the original capture is the committed cell. Risk: R1 cue glyphs are not fully frozen between sessions; metrics (body mask, layout) are unaffected.

## Measurements

SC-004 (median machine body area, C vs F006 baseline; threshold 1.5, the same and proposed geometry cells gave identical values):

| class | partial | dense |
|---|---|---|
| emuP | 1.67 (11956 / 7164 px) | 2.73 (11218 / 4111.5) |
| emuL | 2.26 | 2.47 |
| tabL | 2.45 | 2.68 |
| phoneP-card, 100 % and 200 % | 1.67 | 2.69 |

SC-006 (non-world, non-UI share): C reports `deadAreaShare` 0.0 in all 22 C cells (F006: emuP 0.424, phoneP-card 0.153 / 0.117 at 100 / 200 %, emuL 0.14, tabL 0.144). Note: C meets the 10 % limit on every class; as SC-006 only counts together with SC-004 and backdrop salience (FR-025), a zero share must be read with the art review.

640x360 reduced check (phoneL640, dense, 1.0022 px per pt): body area median 1572 px at 100 % text and 977 px at 200 %. Hit area (cell rect): 77.2 x 38.6 pt at 100 % and 61.2 x 30.6 pt at 200 %; the body rect is 53.1 x 66.5 pt median at 100 % and 42.1 x 52.8 pt at 200 % (minimum 41.2 x 59.6 and 32.7 x 47.3). The cell height of 38.6 pt (100 %) and 30.6 pt (200 %) is below 44 pt, as expected by the design default.

## Missing / notes

- Nothing missing from the T661 scope. No F006 640x360 re-capture (not in the matrix). No emulator or Android build was used; the run is editor Play Mode like T629.
