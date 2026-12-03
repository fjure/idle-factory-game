# F007 look comparison captures (T629, Issue #825)

All captures use the **real run camera** (`bootstrap.FactoryCamera` with the shipped `RunCameraFraming`), the T603/T615 method (custom rendering resolution per screen class, `ApplyDeviceProfile`, `ApplyTextScale`, forced slot visuals, frozen clock, key-colour background for stills) and the driver `Assets/IdleFactory/Tests/PlayMode/F007/F007BaselineCapturePlayerTests.cs`.

## Commits

- Capture commit (matrix, 640x360 checks, strips, motion): `f0b6a091c61cfe2cf02b1a47b5e58abec298477c`. Every `*.json` sidecar of the matrix records it.
- Context frames and sheets were produced at `14515036435fb759d56cb0b7069bbe8f99113dd0`. That commit differs from the capture commit only in post-processing tooling (`tools/art-pipeline/comparison/motion.py` and its test), no scene, driver or gameplay code.
- Build kind: `editor-playmode` (Unity 6000.6.0f1, editor Play Mode, batch mode). Looks other than F006 need the `IDLEFACTORY_DEV` define, supplied by a temporary, uncommitted `Assets/csc.rsp`.

## Files

| Path | What |
|---|---|
| `<look>-<geometry>-<class>-t<text>-<state>.png/.json` | 70 matrix cells (5 class variants x 2 states x 7 look/geometry columns) with sidecar. Looks A, B, C here; the F006 row is under `F006/`. |
| `<cell>-bodymask.png`, `<cell>-layout.json` | Machine body mask and layout measurements per cell. |
| `F006/` | Frozen F006 baseline (commit 83812cac, T615). A re-capture at the capture commit is byte-identical in all 30 files (10 cells x png, bodymask, layout). |
| `*phoneL640*` cells | 640x360 reduced check: dense state, 100 % and 200 % text, proposed geometry, per direction. |
| `motion/*-strip.apng` | One APNG strip per direction (proposed geometry, emuP, 60 frames). |
| `motion/*-dense-motion.apng` | Rubric D7 motion evidence per look (F006, A, B, C), emuP and phoneP-card, same geometry, 300 frames at 30 fps (10 s), reduced motion OFF. |
| `motion/*-dense-reduced.png`, `*-reduced-onestopped.png` | SC-010 reduced-motion captures (frames at 0, 5 and 10 s; they are identical up to GPU dither of at most 1 level on at most 16 pixels, recorded in the sidecar). `-reduced` is the dense fixture, `-reduced-onestopped` has one stopped machine (red badge) among running machines. |
| `motion/*.json` | Motion sidecars: fps, frame count, clock timing error, APNG stats, hashes. |
| `context/*-whole-site-context-stage2-dense.png/.json` | Supplement, not cells: one whole-site frame per direction (stage 2, dense) from the per-direction rigs `F007AWorldCaptureTests`, `F007BWorldCaptureTests`, `F007CWorldCaptureTests`. Sidecar `rig: "whole-site-context"`, `isMatrixCell: false`; `make_sheets.py` skips them. |
| `sheets/` | 12 comparison sheets from `make_sheets.py`. |
| `fixtures.json` | Fixture definition (not a sidecar). |

## Decisions and known deviations

- Real run camera for everything. Under it, look C "proposed" geometry at phoneP-card is cropped (known, C.md section 19.5). The whole-site context frames show the unlimited view.
- The DevTools overlay ("IdleFactory DevTools", time-scale buttons) appears in dev-define builds and is hidden by the driver for all captures. Without this the F006 re-capture differed from the baseline only in that band.
- Look C: the real scene has no key light or ambient for C, so machines render black. The driver adds the dusk key light and flat ambient (0.20, 0.23, 0.30) of the C dev rig, and clears the content-key check (C's sprite catalog has no machine keys). Both are recorded in the C sidecar notes. This is a production gap to settle outside T629.
- Looks B and C draw machines with layered or mesh renderers; the body mask and layout use those renderers (`MachineBodyRenderers`).
- Motion: `Time.captureFramerate` does not fix the unscaled animation clock, so frames are sampled by the animation clock at 30 fps (max timing error 25 ms limit; two clips with editor hitches were re-captured). Visuals are re-forced each frame so the live session does not overwrite the fixture. APNG: shared 256-colour palette, 216 px wide. Full-resolution frames are not committed.
- Motion clips use the dense fixture unchanged (several stopped machines).

## Re-capture evidence

`A-proposed-emuP-t100-dense.png` captured twice: sha256 `048dc7f39baec9ecc1c86fa0bfddcb6444a172f2e53fd5b792d1b412bb03bdb5` for both (also `C-same-phoneP-card-t200-partial` repeat identical).

## Reproduce

```
IDLEFACTORY_CAPTURE_SPEC=<plan.json> IDLEFACTORY_CAPTURE_OUT=<scratch> scripts/test-unity.ps1 -TestFile Assets/IdleFactory/Tests/PlayMode/F007/F007BaselineCapturePlayerTests.cs
python -m metrics.capture_plan ... [--motion]
python -m metrics.finalize_captures <scratch> <this dir> fixtures.json --matrix
python -m comparison.motion motion <scratch> <this dir>/motion fixtures.json --width 216
python -m comparison.motion context <png> <this dir>/context --look X --commit <sha> --source <test> --captured-at <utc>
python -m comparison.make_sheets <this dir> sheets --fixtures fixtures.json --commit <capture commit> --extra F006
```
(run from `tools/art-pipeline` through `uv run --frozen --offline --project .`)
