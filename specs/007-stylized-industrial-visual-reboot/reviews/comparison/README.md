# F007 look comparison captures (T629, Issue #825)

All captures use the **real run camera** (`bootstrap.FactoryCamera` with the shipped `RunCameraFraming`), the T603/T615 method (custom rendering resolution per screen class, `ApplyDeviceProfile`, `ApplyTextScale`, forced slot visuals, frozen clock, key-colour background for stills) and the driver `Assets/IdleFactory/Tests/PlayMode/F007/F007BaselineCapturePlayerTests.cs`.

## Commit

One capture commit for everything: `e0c7b02377b32646d170696882718f0374413646` (on main d63369fd, which has T650 look C lighting and T651 look C key check). The matrix, 640x360 checks, strips, motion, SC-010 captures and the three whole-site context frames all record it in their sidecars. Build kind: `editor-playmode` (Unity 6000.6.0f1, editor Play Mode, batch mode). Looks other than F006 need the `IDLEFACTORY_DEV` define, supplied by a temporary, uncommitted `Assets/csc.rsp`.

## Files

| Path | What |
|---|---|
| `<look>-<geometry>-<class>-t<text>-<state>.png/.json` | 70 matrix cells (5 class variants x 2 states x 7 look/geometry columns) with sidecar. Looks A, B, C here; the F006 row is the frozen baseline under `F006/`. |
| `<cell>-bodymask.png`, `<cell>-layout.json` | Machine body render on the key colour and layout measurements per cell. |
| `F006/` | Frozen F006 baseline (commit 83812cac, T615). A re-capture at the capture commit is byte-identical in all 30 files (10 cells x png, bodymask, layout). |
| `*phoneL640*` cells | 640x360 reduced check: dense state, 100 % and 200 % text, proposed geometry, per direction. |
| `motion/*-strip.apng` | One APNG strip per direction (proposed geometry, emuP, 60 frames). |
| `motion/*-dense-motion.apng` | Rubric D7 motion evidence per look (F006, A, B, C), emuP and phoneP-card, same geometry, 300 frames at 30 fps (10 s), reduced motion OFF. |
| `motion/*-dense-reduced.png`, `*-reduced-onestopped.png` | SC-010 reduced-motion captures (frames at 0, 5 and 10 s, identical up to GPU dither of at most one level on at most 16 pixels, recorded in the sidecar). `-reduced` is the dense fixture, `-reduced-onestopped` has one stopped machine among running machines. |
| `motion/*.json` | Motion sidecars: fps, frame count, clock timing error, APNG stats, hashes. |
| `context/*-whole-site-context-stage2-dense.png/.json` | Supplement, not cells: one whole-site frame per direction (stage 2, dense) from the per-direction rigs `F007AWorldCaptureTests`, `F007BWorldCaptureTests`, `F007CWorldCaptureTests`. Sidecar `rig: "whole-site-context"`, `isMatrixCell: false`; `make_sheets.py` skips them. |
| `sheets/` | 12 comparison sheets from `make_sheets.py` (76/76 cells, 0 missing). |
| `fixtures.json` | Fixture definition (not a sidecar). |

## Decisions and notes

- Real run camera for everything. Under it, look C "proposed" geometry at phoneP-card is cropped (known, C.md section 19.5). The whole-site context frames show the unlimited view.
- Look C is fully shipped: its key light and flat ambient come from `MeshLookLighting` (T650) and the development switch to C passes the N2 content-key check through `LookPresentationKeyResolver` (T651). The driver injects nothing and clears nothing; for C captures it asserts exactly one `MeshLookLighting.KeyLightName` light and `RenderSettings.ambientLight == DuskKeyLight.AmbientColour`. The earlier interim captures that injected the light and cleared the check were pixel-identical to these (same sha256 of the context frames, same masked-machine mean luminance 108.89 over 247,672 body pixels in `C-same-emuP-t100-dense`).
- The DevTools overlay ("IdleFactory DevTools") appears in dev-define builds and is hidden by the driver for all captures; without this the F006 re-capture differed from the baseline in that band.
- Looks B and C draw machines with layered or mesh renderers; the body mask and layout use those renderers.
- Motion: `Time.captureFramerate` does not fix the unscaled animation clock, so frames are sampled by the animation clock at 30 fps. Every clip is within 25 ms of its slot on the schedule (clips with editor hitches from host load were re-captured until they were). Visuals are re-forced each frame so the live session does not overwrite the fixture. APNG: shared 256-colour palette, 216 px wide. Full-resolution frames are not committed.
- Motion clips use the dense fixture unchanged (several stopped machines); the SC-010 pair also has a one-stopped variant.

## Re-capture identity

Captured twice in the same run, sha256 identical:
- `A-proposed-emuP-t100-dense.png`: `048dc7f39baec9ecc1c86fa0bfddcb6444a172f2e53fd5b792d1b412bb03bdb5` both times.
- `C-same-phoneP-card-t200-partial.png`: `e2b6b49d32c1349a18a5647b055d636d4fbf2a5915c9cc554272b941a2264a64` both times.

## Reproduce

Run from `tools/art-pipeline` through `uv run --frozen --offline --project .`; Unity runs through `scripts/test-unity.ps1 -TestFile Assets/IdleFactory/Tests/PlayMode/F007/F007BaselineCapturePlayerTests.cs` with `IDLEFACTORY_CAPTURE_SPEC` (a plan from `python -m metrics.capture_plan`, `--matrix --commit <sha>` and `--motion --commit <sha>`) and `IDLEFACTORY_CAPTURE_OUT` set.

```
python -m metrics.finalize_captures <scratch> <this dir> fixtures.json --matrix
python -m comparison.motion motion <scratch> <this dir>/motion fixtures.json --width 216
python -m comparison.motion context <png> <this dir>/context --look X --commit <sha> --source <test> --captured-at <utc>
python -m comparison.make_sheets <this dir> sheets --fixtures fixtures.json --commit <capture commit> --extra F006
```
