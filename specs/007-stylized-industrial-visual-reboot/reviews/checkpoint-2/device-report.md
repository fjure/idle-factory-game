# T642 checkpoint 2: Pixel device report (2026-12-01)

- **Device**: Pixel 11 Pro (`grizzly`), adb WiFi `192.168.2.181:38561`, portrait 1080x2410, battery (not charging) 68 % at the start and 64 % at the end. Thermal status 0 throughout; skin temperature 25.8–30.8 °C.
- **APK**: `F007FirstMachines-ABC-dev-gles3.apk`, sha256 `7ed2a40693a05ae3572ad6daf9cef79d2195babc4f1d39c9f9991d8694ed85fd`, installed with `install -r` (same versionCode, no downgrade).
- **Leases**: `unity,emulator,gpu`, owner `t642-checkpoint2`, released afterwards.
  - The host ran no Unity editor and no emulator.
  - Host input was adb only (`input tap`, `screencap`); there was no host mouse or keyboard injection.
- **Phone restored**:
  - `stay_on_while_plugged_in` is back to 0 (it was 0 before).
  - `/sdcard` is unchanged (diffed before and after).
  - The options file was removed.
  - The adb server was killed from the main checkout.
  - Brightness was on auto (mode 1) and was not touched.
  - The display ran at 60 Hz during the runs.

## Visual captures (capture plan shots 1–7, C1–C6)

Files are named `cp2-<dir>-*.png` (local evidence, see below). Contact sheets: `sheet-A.png`, `sheet-B.png`, `sheet-C.png` and `sheet-C-clay-off-vs-on.png`.

All eleven buttons registered on first tap in A, B and C. The panel sits clear of the gesture bar and no labels are clipped.

| Direction | Fit-all scale | Six states | Glyph | Reduced motion | Note |
|---|---|---|---|---|---|
| A | 6x, point filtering | all five indicators correct; Running shows none | correct | frame 0 | 7x and 8x stay crisp |
| B | 2x, bilinear filtering | correct | correct | overlay 0/14 | fit-all leaves the machine at about 45 % of the width; 3x still fits; 4x crops |
| C | 3x, Universal renderer | correct; lamp 1.0 when Running, 0.4 when Paused, 0 when stopped | correct | carriage lowered, spin 0 | no visible lamp-pool seam |

**Findings for the owner (judge, do not tune):**

1. **The C clay frame is a flat, unshaded grey silhouette** (one value, 127,127,127), both on the Pixel and in the workstation `dirC-clay.png`.
   - T626's fix made the clay draw at all, and its pixel test checks coverage only, not shading.
   - Because the clay frame has no shading, the check-6 model-versus-render tag (Q10) cannot be judged.
   - This needs a follow-up: a lit clay material plus a test that the clay frame has shading.
2. **The run loops keep moving in the stopped states.** In Waiting, Missing input, Storage full, Paused and Inactive:
   - A and B advance their frames;
   - C's rail and spin keep moving, although its lamp correctly goes off.
   - The capture plan expects the C lamp off in the stopped states but says nothing about motion. If stopped machines should be still, that is a showcase or view behaviour for T622/T623.
3. **The A upgrade glyph covers the boom** at its cue anchor, and the B glyph sits off the body. B's case is a known gap (note 7).

## Lit-floor whole-world cost (G2, capture plan steps 1a–3a)

**Setup**
- Synthetic fixture: 12 C Miners, 4 pool lamps, 32 floor chunks.
- Protocol: a 120 s screen-off cool-down with the app stopped before every run, then 30 s warm-up and a 58 s sample.
- Runner: `scripts/f007-c1/c1-spike-run.ps1`, adapted for the game package and for opening the showcase by adb taps. The adapted copy is in the session scratchpad and is not committed.
- The GPU clock was 460 MHz in every run.

**Valid runs**
- Round 1: `litfloor/run01-A`, `run03-C`, `run04-D`.
- Round 2: `run06-B`, `run07-C`, `run08-D`.
- Re-runs: `litfloor-rerun/run01-B` and `run02-A`.

**Deviations**
- **run02-B is invalid.** The game's "Welcome back" offline dialog blocked the Showcase tap, so that run measured the game scene.
- **run05-A is invalid.** A phone call was active during the run (status bar shows it).
- Both were re-run once after round 2. A third re-run attempt was discarded: the variant list was passed wrongly, so it ran an invalid variant.

| Variant | Runs | GPU mean ms | GPU p95 ms | Present p95 ms | Floor chunks reading lamps | Reached share |
|---|---|---|---|---|---|---|
| A 2D control (no mesh) | 2 | 1.69 (1.68, 1.70) | 1.94 | 16 | 0 | 0 |
| B key-only floor | 2 | 2.08 (2.09, 2.06) | 2.49 | 16 | 0 | 0 |
| C naive lit floor | 2 | 2.40 (2.42, 2.39) | 2.91 | 16 | 32 | 1.00 |
| D chunked lit floor | 2 | 2.39 (2.36, 2.43) | 2.92 | 16 | 8 | 0.50 |

**Differences (GPU mean / p95, ms)**
- D minus B: +0.31 / +0.43. This is what the lamp loop costs over a key-only floor.
- C minus B: +0.32 / +0.42.
- C minus D: about 0.0. The chunking saves nothing measurable at this load.
- D minus A: +0.70 / +0.98.

**Other results**
- Every run had 0 dropped frames and about 62.5 fps.
- PSS was 399–415 MB in every variant.
- SetPass calls: A 26, B 28, C 28, D 29.

**Verdict against the hypothesis thresholds: PASS.**
- Present-interval p95 is 16 ms, within the 16.7 ms limit.
- GPU p95 is at most 2.93 ms, far below the 8 ms limit.
- Against the F006 baseline from T625 (mean 1.73, p95 2.5–2.6), D is 1.38x on the mean and about 1.15x on p95, within the 2x limit.
- The lit floor over the whole synthetic world costs about +0.3 ms GPU, below the earlier unmeasured estimate of +1.6 ms. None of the levers L1–L6 is needed.
- Caveat: the fixture is synthetic (no simulation, no real floor art), so T622/T623 re-measure the real world.

## Owner verdict

"Go for A, B, C" (2026-12-01), recorded in [owner-checkpoints.md](../owner-checkpoints.md#checkpoint-2-t642-the-first-machine-of-each-direction-on-the-pixel).

## Evidence location

The screenshots, contact sheets, timestats, Perfetto traces, meminfo and `[F007C]` log lines are kept locally under `test-results/checkpoint-2/pixel/` (with `litfloor/` and `litfloor-rerun/`) in the coordination worktree. `test-results/` is not committed. The traces were decoded with `scripts/f007-t604/summarize-timestats.py` and `scripts/f007-t604/pftrace-gpu.py --uid 10358`.

## Addendum T628: lit floor on the real C world (workstation, 2026-12-03)

The synthetic-fixture caveat of the G2 section above is closed on the workstation: the real C world (site view, lit floor chunks, mesh machines, depot, lamp pool) was measured against the unlit floor in `F007CWorldMeshTests` (details in `reviews/directions/C.md` section 19.2, items c and d). CPU render mean over twelve Miners: 1.572 ms with the lit floor, 1.588 ms with the unlit floor (difference within the noise of the harness). One Smelter instance adds 2 SetPass calls over the world without machines, and twelve Smelters add 2 as well (shared toon material). The GPU cost on the Pixel is not re-measured; the Pixel protocol for the owner is in section 19.2 item d (not run by T628).
