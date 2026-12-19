# X4 rendering-cost isolation, Pixel segment 1 (2026-12-18/19)

## Setup
- **Device:** Pixel 11 Pro (`grizzly`, Android 17, PowerVR, 1080×2410), GLES3, connected over WiFi adb at 192.168.2.181:36703.
- **Build:** dev APK `F007-x4slice-dev-gles3.apk`, sha256 71E1D4BD…BE19, built from `claude/f007-x4-art` 4c1342c0, with the runner and matrix from 8e06e997.
- **Runner:** `scripts/f007-x4/x4iso-phone-run.ps1 -Matrix x4iso-seg1.tsv -Repeats 2 -CooldownSeconds 30`.
- **Runs:** 25 configurations × 2 ABAB cycles = 50 runs. Each run had a 20 s warm-up, a 45 s capture and a 30 s cool-down.
- **Device protocol:** PERF-7 settings, stay-on, settings restored identically afterwards (`phone-settings-*.txt`).
- **Conditions:** charging (AC, battery 77 → 80 %), thermal status 0 throughout, SoC 35.7–40.7 °C, 60 Hz fixed. All 50 warm-up markers were seen.
- **Host:** the `unity,emulator,gpu` leases were held by `x5-pixel-seg1`; no Unity process ran.
- **GPU metric:** Perfetto `power/gpu_work_period`, decoded with `scripts/f007-t604/pftrace-gpu.py`, as GPU ms per 16.67 ms bin. FrameTimingManager GPU is listed but not used.
- **Evidence:**
  - `matrix-results.tsv`, `protocol.txt`;
  - `raw/` holds the per-run driver log, config echo, GPU JSON and command file, plus the traces of A-bare, B-asmeasured and C-m12 (cycle 1);
  - all 50 traces, screenshots and meminfo stay in `w/slice/test-results/x5-iso/seg1/`, which is not committed.

**Comparability.** B-asmeasured measured 6.31 and 6.39 ms here. The 2026-12-18 X4 soft run gave 6.09 ms, on battery at 29 % with an older APK. The A/B pairs in this segment agree within 1–2 %, except A-mat-unlit (2.37 / 2.03).

## Results: GPU ms per frame (mean, cycle 1 / cycle 2), budget 3.5

| Config | What changes | GPU mean | p95 max | Δ vs anchor |
|---|---|---|---|---|
| **A-bare** | X4 geometry, soft shader, no shadows, no extra lights | 3.78 / 3.81 | 4.43 | anchor A |
| **B-asmeasured** | the 2026-12-18 setting: soft shadows 2048 / 56 m, 3 point lights | 6.31 / 6.39 | 7.29 | anchor B (+2.56 vs A) |
| A-sh-hard | hard main-light shadows | 4.71 / 4.68 | 5.43 | +0.90 |
| A-sh-soft | soft main-light shadows | 4.70 / 4.61 | 5.60 | +0.86 |
| A-sh-soft-res1024 | soft shadows at 1024 | 4.38 / 4.38 | 5.11 | +0.58 |
| A-sh-soft-castm | soft shadows, machine casters only | 4.58 / 4.60 | 5.41 | +0.79 |
| A-lights1 | 1 per-pixel point light | 4.32 / 4.29 | 5.03 | +0.51 |
| A-lights3 | 3 per-pixel point lights | 5.56 / 5.56 | 6.38 | +1.77 |
| A-sh-hard-L3 | hard shadows + 3 lights | 6.30 / 6.27 | 7.14 | +2.49 (≈ 0.90 + 1.77 − 0.2) |
| A-lod0 | LOD0 forced | 3.90 / 3.83 | 4.64 | +0.07 |
| A-lod1 | LOD1 forced | 3.54 / 3.55 | 4.19 | −0.25 |
| A-mat-simple | cheap lit shader (one albedo fetch, wrap light) | 2.52 / 2.51 | 2.90 | −1.28 |
| A-mat-unlit | unlit albedo | 2.37 / 2.03 | 2.73 | −1.6 |
| A-nonormal | no normal-map fetch | 3.29 / 3.26 | 3.79 | −0.52 |
| A-noorm | no ORM fetch | 3.40 / 3.44 | 4.07 | −0.38 |
| B-lod1 | B with LOD1 | 5.92 / 5.97 | 6.90 | −0.41 vs B |
| B-mat-simple | B with the cheap lit shader | 3.93 / 3.95 | 4.63 | −2.41 vs B |
| A-m12 | 12 machines, bare | 4.94 / 4.97 | 5.85 | +1.17 vs A |
| B-m6 | 6 machines, as measured | 6.66 / 6.68 | 7.70 | +0.32 vs B |
| B-m12 | 12 machines, as measured | 6.61 / 6.49 | 7.85 | +0.21 vs B |
| B-m12-lod1 | 12 machines, as measured, LOD1 | 6.33 / 6.32 | 7.33 | −0.24 vs B-m12 |
| C-m2 | candidate C: hard 1024, machine casters, 1 light | 4.60 / 4.54 | 5.43 | — |
| C-m6 | candidate C, 6 machines | 5.56 / 5.43 | 6.48 | — |
| C-m12 | candidate C, 12 machines | 5.56 / 5.51 | 6.50 | — |
| C-m12-lod1 | candidate C, 12 machines, LOD1 | 5.47 / 5.38 | 6.31 | — |

Frame pacing averaged 60 FPS (frame p99 16.7–16.95 ms). Five of 135,225 Unity samples crossed 33 ms. None exceeded 50 ms.

Other counters:
- GC: 30 runs averaged 49.0 B/frame and 20 averaged 49.1, with a peak of 2,713 B. All 50 config echoes record `anim=full`. The previous claim that animation had been excluded was incorrect. The recorder reports whole-frame allocations. A zero-allocation test of Advance/Sample alone cannot locate the source.

### Slow frames, offline follow-up on 2026-12-19

| Run | Setting | Unity max ms | Max GPU ms per 16.67 ms bin | Nearby gap in app GPU work, approx. ms |
|---|---|---:|---:|---:|
| 004 | A-sh-soft | 33.34 | 9.166 | 54 |
| 015 | A-noorm | 33.29 | 7.571 | 27 |
| 035 | A-lod0 | 33.33 | 6.649 | 41 |
| 045 | B-m12 | 49.94 | 10.443 | 35 and 46 |
| 048 | C-m6 | 49.88 | 8.758 | 55 |

Use the local segment traces with the protobuf reader in `scripts/f007-t604/pftrace-gpu.py`. Add the driver slow timestamp minus sampleStart to the warmup marker wall time and align it using the REALTIME/MONOTONIC snapshot. The endpoint check differed by 5–16 ms, so the table identifies neighborhoods only. Across all traces, 18 app GPU work gaps of at least 25 ms occurred in 13 runs. SurfaceFlinger reported nine presentation intervals of at least 33 ms in seven runs, with four of the five Unity runs represented. The gaps suggest delayed work delivery. These data cannot distinguish scheduling, presentation, fences and GC pauses.

For the sustained runs record scheduler events and frame presentation with monotonic anchors. For allocations compare Full and Off with identical rendering, then collect GC.Alloc call stacks separately from scored runs. Keep the zero-recurring-allocation target.
- SetPass reads 2–3; draw calls and batches read 0. The render counters are still incomplete in this build.

## What the numbers say (bottlenecks)
1. **The GPU is limited by pixel shading, not by geometry or machine count.**
   - Forcing LOD1 (−55 % triangles) saves only 0.25–0.4 ms.
   - Going from 2 to 12 machines costs +0.2 ms with full lighting and +1.2 ms bare. The camera zooms out for 12 machines, so each machine covers fewer pixels.
2. **The X4 surface shader alone is already over budget.** A-bare is 3.79 ms, against 2.52 ms for the cheap lit shader on the same geometry. That means ~1.3 ms is fragment work of the full shader: the normal map is ~0.5, ORM ~0.4, and the rest is lighting maths and rim.
3. **Per-pixel point lights are the largest single lighting cost**, ~0.5–0.6 ms each, and they multiply with the shader complexity:
   - full shader: B − A = 2.56 ms;
   - cheap shader: B-mat-simple − A-mat-simple = 1.41 ms.
4. **Main-light shadows cost ~0.9 ms.** Hard and soft cost the same. Resolution 1024 saves ~0.3 ms; machine-only casters save ~0.1 ms.
5. **Candidate C (one light, hard 1024 shadows) is not enough**: 5.5 ms at 12 machines.
6. **Visual check of the screenshots** (`img/compare-2machines.webp`, `img/compare-12machines.webp`):
   - The cheap shader loses the window glow (no emission) and looks flatter, so it is not acceptable as is.
   - Removing shadows and lamps makes the machines float less convincingly: ground contact suffers.
   - Limitation: the 12-machine scene has only one hall wall and a large empty floor. It is denser than the real factory, but not a complete environment.

## Proposed solution directions (to be measured in segment 2, not yet proven)

| Direction | Idea | Expected effect (hypothesis) |
|---|---|---|
| R1 "Baked Soft Industrial" shader | Keep the X4 look, but bake AO, curvature wear and normal detail into albedo and ORM at asset build time. Per pixel: one albedo fetch, a packed mask fetch, main light + SH ambient, emission. | Near A-mat-simple (2.5 ms) with the look kept. Needs an art comparison. |
| R2 No real-time point lights | Warm work-light pools baked into the floor and walls (lightmap or vertex colour), plus emissive lamp heads. At most 1 dynamic light, for a hot machine event only. | −1.5 to −1.8 ms vs B |
| R3 Cheap ground contact | Hard main-light shadows at 1024, machine casters only, a tight shadow frustum (camera-fit distance), or blob/contact shadows plus baked AO under the plinths. | Shadows at +0.4–0.6 ms instead of +0.9 |
| R4 LOD by screen size | LOD1 at default zoom on phones. | −0.25 to −0.4 ms |
| R5 Combination R1+R2+R3 at 2/6/12 machines | Measure against 3.5 ms mean and the percentile budgets, with screenshots side by side with B. | Target ≤ 3.5 ms. If not reached, show the owner the alternatives with images and numbers. |

## Still open (later segments, each needs the owner's OK)
- **Segment 2:** a new build with R1–R3 variants; MSAA and render-scale references; toon/pbr bare; the resolution/distance variants not yet run (512, 40/50 m); reduced and off animation at 12 machines.
- **Segment 3:** 3 × 10 min sustained (2/6/12) on the chosen configuration, then thermal and frame pacing.
- **Animation CPU probe:** X3.1 and X4 matrices from `x5/perf/animation-cpu-investigation.md`. Needs a compile/test pass and a new APK first.
- **Investigation:** the 33–50 ms single frames against the Perfetto traces; the source of the 49 B per frame of GC.
