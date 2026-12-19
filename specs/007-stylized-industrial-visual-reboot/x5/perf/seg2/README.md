# X5 rendering-cost isolation, Pixel segment 2 (2026-12-19)

## Setup
- **Device:** Pixel 11 Pro (`grizzly`, Android 17, PowerVR, 1080×2410), GLES3, connected over WiFi adb at `192.168.2.181:32959`.
- **Build:** dev APK `F007-x4slice-dev-gles3.apk`, `76,219,081` bytes, SHA-256 `406115657D1FE49733BDF4EAD3D2B1615FE2D69423ABBA3F0328C0A77691F54E`, built from `claude/f007-x4-art` at `958833ec` (GLES3, IL2CPP ARM64, development, profiler autoconnect `False`).
- **Runner:** `scripts/f007-x4/x4iso-phone-run.ps1` with PS 5.1 handle fix (`dbfafab0` on `claude/f007-x4-art`), `-Matrix x4iso-seg2.tsv -Repeats 2 -CooldownSeconds 30 -ExpectedApk <apk>`.
- **Runs:** 25 configurations × 2 ABAB cycles = **50 runs**, all completed with `driver_result_seen=True`. Each run had 20 s warm-up, 45 s capture, 30 s cool-down.
- **Device protocol:** PERF-7 settings, stay-on, restored semantically identically afterwards (all 7 key-value pairs match between `phone-settings-original.txt` and `phone-settings-restored.txt`; line order differs).
- **Conditions:** charging (`ac=true`, battery 50 → 80 %), `thermal_status=0` throughout all 50 runs, SoC ~34.3–41.9 °C (ended at 35.0 °C), fixed 60 Hz (`60.000004`).
- **Leases:** `unity,emulator,gpu` held by `gemini-x5-seg2` during the run and released afterwards.
- **GPU metric:** Perfetto `power/gpu_work_period`, decoded with `scripts/f007-t604/pftrace-gpu.py`, as GPU ms per 16.67 ms bin.
- **Evidence:**
  - `matrix-results.tsv`, `protocol.txt`, `phone-settings-original.txt`, `phone-settings-restored.txt`, `x4iso-seg2.tsv`;
  - `raw/` holds all 301 per-run driver logs, config echoes, GPU JSONs, Perfetto configs/errs, and TimeStats;
  - `img/` holds the 11 key configurations (3 views each: device screenshot, `still-phone`, `still-close`);
  - all 50 full `.pftrace` binaries and all remaining screenshots remain locally in `w/slice/test-results/x5-iso/seg2/` (not committed, to avoid bloating git history).

## Reproduce
```powershell
powershell -NoProfile -File scripts/f007-x4/x4iso-phone-run.ps1 `
  -Serial 192.168.2.181:<port> `
  -OutDir test-results/x5-iso/seg2 `
  -Matrix scripts/f007-x4/x4iso-seg2.tsv `
  -Repeats 2 -CooldownSeconds 30 `
  -ExpectedApk "<path>\Builds\apk\F007-x4slice-dev-gles3.apk"
```

## Results: GPU ms per frame (ABAB, budget ≤ 3.5 ms)

| Config | Cycle 1 | Cycle 2 | **Mean** | p95 max | ≥33 ms / ≥50 ms | Budget (≤ 3.5 ms) |
|---|---:|---:|---:|---:|---:|---|
| `A-bare` (2M, ref) | 3.849 | 3.802 | **3.83** | 4.642 | 0 / 0 | ❌ |
| `B-asmeasured` (2M, ref) | 6.113 | 6.323 | **6.22** | 7.214 | 1 / 1 | ❌ |
| `R1` (2M, baked) | 2.928 | 3.032 | **2.98** | 3.585 | 0 / 0 | ✅ |
| `R1-B` (2M, baked + full lights/shadows) | 4.611 | 4.583 | **4.60** | 5.434 | 0 / 0 | ❌ |
| `R1-toon` (2M) | 3.058 | 3.083 | **3.07** | 3.792 | 1 / 1 | ✅ |
| `R1-R2` (2M, baked + 6 pools) | 3.188 | 3.169 | **3.18** | 3.806 | 0 / 0 | ✅ |
| `R3-shadow-m2` (2M, hard 1024 fit) | 3.552 | 3.395 | **3.47** | 4.341 | 2 / 0 | ✅ (borderline) |
| `R3-shadow-m6` (6M) | 4.388 | 4.468 | **4.43** | 5.261 | 0 / 0 | ❌ |
| `R3-shadow-m12` (12M) | 4.341 | 4.360 | **4.35** | 5.169 | 0 / 0 | ❌ |
| `R3-shadow-m12-lod1` (12M, LOD1) | 4.262 | 4.276 | **4.27** | 5.132 | 0 / 0 | ❌ |
| `R3-blob-m2` (2M, blob) | 3.229 | 3.201 | **3.22** | 3.890 | 0 / 0 | ✅ |
| `R3-blob-m6` (6M, blob) | 4.047 | 4.055 | **4.05** | 4.803 | 0 / 0 | ❌ |
| `R3-blob-m12` (12M, blob) | 4.007 | 3.966 | **3.99** | 4.771 | 0 / 0 | ❌ |
| `R3-blob-m12-lod1` (12M, blob, LOD1) | 3.870 | 3.818 | **3.84** | 4.644 | 0 / 0 | ❌ (+0.34 ms) |
| `B-msaa4` (2M) | 8.088 | 8.216 | **8.15** | 9.252 | 0 / 0 | ❌ |
| `B-rs085` (2M) | 6.052 | 6.288 | **6.17** | 7.318 | 1 / 0 | ❌ |
| `R3-reduced` (12M, anim reduced) | 3.990 | 4.002 | **4.00** | 4.740 | 0 / 0 | ❌ |
| `R3-off` (12M, anim off) | 4.046 | 3.952 | **4.00** | 4.738 | 0 / 0 | ❌ |
| `B-m12` (12M, ref) | 6.639 | 6.620 | **6.63** | 7.726 | 0 / 0 | ❌ |
| `R1-m12` (12M, baked bare) | 3.853 | 3.864 | **3.86** | 4.542 | 0 / 0 | ❌ (+0.36 ms) |
| `R2-m12` (12M, baked + 6 pools) | 3.928 | 3.884 | **3.91** | 4.584 | 1 / 0 | ❌ |
| `R3-pools0` (12M, 0 pools) | 4.614* | 3.890 | **4.25** | 5.468 | 0 / 0 | ❌ |
| `R3-pools8` (12M, 8 pools) | 4.116 | 4.059 | **4.09** | 4.841 | 0 / 0 | ❌ |
| `R3-no-top` (12M, no top light) | 3.935 | 3.969 | **3.95** | 4.770 | 0 / 0 | ❌ |
| `R3-toon` (12M, toon) | 4.008 | 4.036 | **4.02** | 4.748 | 0 / 0 | ❌ |

*\*`R3-pools0` cycle 1 was a single outlier (4.614 ms); cycle 2 measured 3.890 ms.*

## Key findings
1. **R1+R2+Blob cuts GPU cost dramatically:** −48 % at 2 machines (`6.22 → 3.22 ms`, **under budget**), −42 % at 12 machines with LOD1 (`6.63 → 3.84 ms`).
2. **Remaining 12-machine gap (+0.34 ms) is base pixel shading / overdraw, not lights or shadows:** even `R1-m12` (no shadows, no pools, no blobs) measures **3.86 ms**.
3. **Blob shadows beat hard shadows** by 0.25–0.43 ms with cleaner pacing at 12 machines.
4. **Animation adds effectively zero GPU cost** (`3.9865` vs `3.9960` vs `3.9990` ms; +0.01 ms within noise). CPU animation cost remains a separate probe item.
5. **LOD1 saves ~0.15 ms at 12 machines** (`3.99 → 3.84 ms`); **MSAA 4× (8.15 ms)** is rejected; **render scale 0.85** saves almost nothing on `B` (`−0.05 ms`).
6. **Frame pacing:** across ~135,000 frames, only 6 frames ≥ 33 ms and 2 frames ≥ 50 ms occurred.
7. **GC counter:** ~49.2–49.3 B/frame persists across every run (whole-frame recorder; source still open for separate stack profiling).
