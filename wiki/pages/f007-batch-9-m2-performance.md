---
title: F007 batch 9 M2 performance (T632, Pixel and emulator)
type: decision
sources: [S073]
updated: 2026-12-11
---

# F007 M2 performance: F006 control against A, B, C (T632)

All numbers are dev build (IL2CPP, GLES3 via ANGLE on Vulkan), W007-D substitute workload (12-machine W005-L fixture), Pixel 11 Pro; none is an SC-011 release number. Record: `reviews/performance-m2.md`. (S073)

## Pixel results
- **60 Hz held by every look:** 3606 or 3607 of 3607 frames in 60 s, no interval at or above 50 ms in the in-app driver series. (S073)
- **GPU busy mean:** F006 1.9 ms; A +0.6, B +0.4 to +0.95 (noisy pair), C +0.8 ms. C draws about 13 times the triangles (10,780 against 830) with the fewest SetPass calls (16 against 39); A 46, B 42. (S073)
- **Cold load:** playable frame 3.8 to 4.1 s for every look; no direction slower than the F006 control. (S073)
- **PSS:** run-to-run spread (up to 16 MB) exceeds any per-look delta. The dev build keeps every look's art resident, so on-device graphics memory cannot give a per-direction figure; use the build report. (S073)

## Memory and allocation
- **A world-art texture 15.1 MB (177 assets, 15 pages) breaks the frozen 8 MB budget**; B 2.61 MB and C 1.65 MB plus 0.64 MB meshes pass; F006 3.72 MB. (S073)
- **About 5 KB and 79 to 87 allocations per frame in every look including F006, also with camera movement and frame timing off.** Frozen budget is 0; the source is unattributed (needs an editor deep profile or a Profiler capture). Draft v2 gates it only after attribution; interim rule is no direction more than 10 % above F006. (S073)
- Draw and batch counts cannot be read from the player (`ProfilerRecorder` returns 0); only SetPass and triangles work. (S073)

## Overdraw (editor proxy, estimated)
At the fit stop A, B and C overdraw 1.6 to 1.8 times F006 (2.7 to 3.0 against 1.65) because every directional world covers the whole screen; F006 leaves 55 % uncovered. Highest zoom: A 6.71, B 5.33, C 6.59 (draft limit 7.0). (S073)

## Emulator and Windows
- **The emulator paces 45 to 50 FPS (p95 33 to 44 ms) with this workload even for F006**, so the emulator 60 FPS budget is met by no look and ranks nothing; the earlier 61.4 FPS reading used an easier workload on a quieter host. See [emulator profiling](./android-emulator-profiling.md). (S073)
- The Windows control shows no look slower than F006. (S073)

## Open gaps carried to T635 (owner, 2026-12-10, "Ohne Handy abschliessen")
1. The 10-minute sustained Pixel repeat: the first in-app attempt is invalid (screen timeout paused the app 30 to 56 s in alternating minutes); the stay-on fix in `w007d-run.ps1` is untested on a device. The C minute-8 frame gap and C Graphics PSS 147.6 against 138.8 MB (earlier adb series) remain unexplained, so no drift verdict exists. (S073)
2. The release-config spot check for B: `BuildAndroidArm64ReleaseGles3DevTools` is committed but untested. (S073)

## Lessons
- Idle phones sleep: a long run needs the screen held on, or minutes silently vanish (also the T604 caveat in [batch 4](./f007-batch-4-pixel-baseline-and-astc-cap.md)). (S073)
- The machine mix (6 to 12 of 12 running) is not controlled, so SetPass and triangle differences mix look and state. (S073)

See [mobile performance targets](./mobile-performance-targets.md), [batch 9 evidence](./f007-batch-9-m2-evidence.md).
