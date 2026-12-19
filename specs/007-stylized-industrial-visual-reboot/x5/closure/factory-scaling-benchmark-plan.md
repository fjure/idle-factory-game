# WP-D / WP-E / WP-F: Bounded Optimization, Scaling Matrix & Sustained Plan

Date: 2026-12-19  
Status: **Ready for execution (requires owner Pixel OK & time window for device runs)**

## 1. WP-D – Bounded GPU Optimization (max. 2 targeted iterations)
**Verified baseline (Pixel Segment 2, 12 machines):**
- `R1-m12` (no shadows, no pools, no blobs): **3.86 ms** (vs. **3.50 ms** budget → **+0.36 ms** gap)
- `R3-blob-m12`: **3.99 ms** (+0.49 ms)
- `R3-blob-m12-lod1`: **3.84 ms** (+0.34 ms)
- `R3-no-top`: **3.95 ms** (−0.04 ms vs blob)
- `R3-pools8` vs `R3-blob-m12`: +0.10 ms for 5 extra active decals (`poolDecalsActive=11` vs `6`, `pools=8` vs `3`)

**Why the gap is NOT shadows or lights:**
Removing all shadows, pools, blobs and top-lights still leaves **3.86 ms** at 12 machines. The remaining cost is base fragment shading, overdraw, and/or SRP Batcher / pass inefficiency across the floor, walls, and 12 machines.

**Bounded Iteration Plan (do NOT exceed 2 iterations):**
1. **Iteration 1 — Draw/Pass & Overdraw Audit + Half-Res/Packed Cleanup:**
   - Capture RenderDoc/Frame Debugger or Unity profiler counters on `R3-blob-m12-lod1` (fix missing `drawCalls`/`batches` recorder readout first).
   - Hypothesis: removing redundant shader instructions / unused keywords in `X4Baked.shader`, trimming floor/wall overdraw behind opaque machinery, and verifying SRP Batcher compatibility saves **0.25–0.45 ms**.
   - Gate: side-by-side visual check + ABAB Pixel measurement.
2. **Iteration 2 — Conditional (only if > 3.5 ms after Iteration 1):**
   - Test a single targeted lever: tighter camera-fit culling or slight shader simplification on background hall geometry (`floor`/`wall` unlit-baked variant vs full `X4Baked` shader).
   - Gate: side-by-side visual check + ABAB Pixel measurement.
3. **If still > 3.5 ms after Iteration 2:**
   - Stop optimizing. Present measured final value, root cause, device-class impact, and an explicit owner decision brief (**accept ~3.7–3.85 ms exception for 12+ visible machines** vs. further scope cut). Never relax the budget silently.

## 2. WP-E – Factory Scaling Benchmark Matrix (not yet run on device)
| Scenario | Total Machines | Visible Machines (default zoom) | Simulated Active | Animated | Purpose |
|---|---:|---:|---:|---:|---|
| Early Game | 2 | 2 | 2 | 2 | Opening impression |
| Early Factory | 12 | 12 | 12 | 12 | Current F003/F005 full grid |
| Mid Game | 25 | ~12–16 | 25 | Visible only | First viewport culling check |
| Advanced Factory | 50 | ~12–20 | 50 | Visible only | Mixed machine types + offscreen sim |
| Late Game | 100 | ~12–24 | 100 | Visible only | Large complex + pan/zoom |
| Stress Test | 200 | ~12–30 | 200 | Visible only | Architecture ceiling |

**Required metrics per scenario (Pixel 11 Pro; note missing weaker physical device class as gap):**
- GPU frame time (mean, p50, p95, p99, max)
- CPU Main Thread & Render Thread time
- Draw Calls, SetPass Calls, Triangles (total & rendered)
- Memory (PSS / managed heap) & GC B/frame (separate call-stack run for the 49 B/frame)
- Animation CPU cost (via `AnimCpuProbe`, separate from GPU runs)
- Overdraw & frustum culling effectiveness (offscreen machines must not render or animate)
- Thermal status & SoC temperature
- Pan/zoom gesture stress (no hitches ≥ 50 ms)

## 3. WP-F – Pixel Segment 3 (Sustained) & Animation CPU Probe (pending owner Pixel OK)
- **Sustained:** `scripts/f007-x4/x4iso-sustained.tsv` — 3 × **10 minutes** (2, 6, 12 machines) on the chosen R-candidate (`R3-blob-m12-lod1` or post-WP-D winner). Record start vs. end GPU ms, SoC temp, thermal status, battery, meminfo delta, and spikes ≥ 33/50 ms.
- **Animation CPU Probe:** `scripts/f007-x4/x4iso-animcpu.tsv` (and X3.1 comparison) with `-SchedTrace`. Verify against **p99 ≤ 0.25 ms** and **0 B/frame recurring allocations**.
