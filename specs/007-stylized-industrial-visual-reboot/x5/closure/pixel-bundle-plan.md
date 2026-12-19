# Bundled Pixel 11 Pro Test Window Plan (R02 / R03 / R04 / WP-D / WP-F)

Date: 2026-12-19  
Goal: One continuous, automated Pixel session without repeated interruptions.

## Estimated Device Time (Realistic)

| Block | Matrix / Script | Runs | Est. Duration |
|---|---|---:|---:|
| 1. Setup, APK install, battery/lock check | `adb install -r` | 1 | **~3 min** |
| 2. R03 Counter & R04 `skipftm` GC A/B check | `x4iso-scaling-realistic.tsv` (active 4 rows × 2) | 8 | **~12 min** |
| 3. Series B Rendering Stress (2–12M baseline) | `x4iso-scaling-stress.tsv` (active 4 rows × 2) | 8 | **~14 min** |
| 4. WP-D Iteration 1 & 2 (targeted ≤ 3.5 ms check) | `x4iso-wpd.tsv` (TBD after Frame Debugger) | 6–8 | **~12 min** |
| 5. Sustained Performance (3 × 10 min) | `x4iso-sustained.tsv` (2M, 6M, 12M) | 3 | **~36 min** |
| 6. Animation CPU Probe (`-SchedTrace`) | `x4iso-animcpu.tsv` | 6 | **~12 min** |
| 7. Restore settings & pull traces | automatic `finally` | — | **~2 min** |
| **Total (with current 2–12M APK)** | — | — | **~90 min** *(budget **105 min** incl. margin)* |

*Note:* Adding **25 / 50 / 100 / 200** machine rows (Series A & B) adds **~20–25 min** once dynamic pool expansion is implemented.

## Safety & Protocol Rules
- Single owner OK covers the entire window (`AC powered`, unlocked, `thermal_status=0` checked at start).
- Leases: `unity,emulator,gpu` held exclusively for the run and released immediately afterwards.
- Original Pixel settings backed up & restored identically in `finally`.
- No PIN entry, no port guessing.
