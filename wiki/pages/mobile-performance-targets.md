---
title: Mobile performance targets
type: decision
sources: [S001, S018, S048, S062, S063, S068, S073]
updated: 2026-12-11
---

# Mobile performance targets

The desktop budgets for the plain-Core W001 workload (1,000 machines) are Windows regression targets, not mobile guarantees. Mobile evidence is recorded separately as exploratory emulator evidence, measured as in [Android emulator profiling](./android-emulator-profiling.md). (S001)

## T040 baseline (2026-09-27/28)

The D001 player on the emulator paces at about 30 FPS: a 33 ms median present interval, with 0 dropped or janky frames in three matching runs. At the time no project code set `Application.targetFrameRate` (T065 added it), so this was Unity's implicit Android cap, not a display limit. The fixed D001 checkpoint is output-blocked, and every D001 start blocks within one 5 s cycle. So the capture shows an idle, fully rendered scene: `FactoryRuntimeHost` is disabled and no production tick is measured. (S001)

## Decisions (owner, 2026-09-28)

- **60 FPS development target.** The build targets an average of 60 FPS, set explicitly instead of relying on the implicit cap, and verified against a same-session 30 FPS control. It is not a shipping, physical-device or battery promise, and render frequency must not determine production. T065 reached it on the emulator (61.4–61.5 FPS); see [60 FPS frame-rate target](./frame-rate-target.md). (S001)
- **Standalone profiler.** Emulator profiling uses the Unity Profiler (Standalone Process) (T064), because the in-editor Profiler stalled the player on the shared host (T040-F2). It needs a build without profiler autoconnect; see [Unity standalone profiler on the emulator](./unity-standalone-profiler.md). (S001)
- **No presentation allocation proportional to the machine count** (T063, from T040-F1). The idle poll of `MachineInspectorPresenter` allocated about 23 KB per poll. Its cost grows as O(N²) with the machine count; see [Unity presentation boundary](./unity-presentation-boundary.md). (S001)

## T063 editor results (2026-09-28)

These allocation counts come from Unity Editor tests on the Windows host; they are not device timings. At W001 scale, polls with no selection or an unchanged revision allocate 0 times. A selected-machine poll on a revision change allocates 89 times at both 1 and 1,000 machines; the runtime host advance allocates 0 times, down from 105,907 per tick before T063. The idle-device result is reported under T064 below; the producing path has not been measured on the device. (S001)

## T064 results (2026-09-28)

- Three runs reached the T040 capture-start state with the standalone profiler attached. (S001)
- No game-code allocation remains in the idle D001 player, which confirms T063 on the device. The only remaining allocations come from the Input System (17 B per call) and a UI repaint. (S001)
- T040's roughly 20 MiB of render-texture memory were profiler screenshot buffers; the game keeps no render texture and about 5.8 MB of textures resident. (S001)
- The frame times are distorted, so T065 measures frame pacing unprofiled. (S001)

## Order and gating

T063, then T064, then T065 ran before the final acceptance T041. T065 reached the target, so the T064 profiler was not needed to find a frame-rate limit. T041 (2026-09-28) records all of T040–T065 as qualified, exploratory emulator evidence and not as a clean mobile baseline. It rests on one host, compares sets only within a session, and has no mobile evidence for an actively producing factory: every device capture used the output-blocked idle D001 checkpoint, and the producing-path result from T063 is editor-only. That gap stays open for future mobile work; see [Feature acceptance evidence](./feature-acceptance-evidence.md). (S001)

The general state and simulation architecture behind these targets is in [Core architecture](./core-architecture.md). (S001)

Feature 003 plans workload W003, a producing 12-slot factory, to close the producing-path gap; see [factory run simulation](./factory-run-simulation.md). T122 delivered the Windows player baseline in [W003 player timing baseline](./w003-player-timing-baseline.md); the emulator part, T124, passed on the emulator (8 h return 746 ms, producing FPS 61.1, no physical device; details in [Android emulator validation](./android-emulator-validation.md)). (S018)

## F004 frozen budgets (2026-10-29)

T412 froze the Feature 004 render budgets from the first B2 measurement (61.37 FPS, APK +8.99 MB, 490 variants, SetPass 0.77-0.81 against 7.86-13.96 at B1); four budgets are deferred to B3 (T444). Emulator evidence only. See [F004 B2 frozen budgets](./f004-b2-frozen-budgets.md). (S048)

## F006 budget 8 restated (2026-11-19)

The B2/B3 SetPass reading of about one pass per render came from an Editor probe whose batch counters read 0; in the Windows player the same differential reads 28 to 34 passes for F004 pages alone (F004-only baseline 34) and 42 to 44 with F006. The owner restated row 8: the F006 delta must be at most +12 passes (about +35 %) over the F004-only baseline on W006-V, with the `camera.Render()` CPU tier 1 bound binding; the absolute count is informational. T531 measured +6 to +10, which passes. `performance-budgets.md` takes the text at the T544 close-out. See [F006 batch 6](./f006-batch-6-verification-and-polish.md) and `specs/004-visual-identity/reviews/performance-b3.md` section 12. (S062)

## F006 B4b (2026-11-26)

On a quiet host with a cold-booted emulator the F006 build reads 46 to 47 FPS, the same as the B4a-era build and the fresh-run controls in an ABA, so B4a's 61.4 is not reproducible and no F006 code regression is shown. Budget 8 passes on the same-state delta (+8.5 to +11.4 over the F004-only value). The owner accepted SC-008 as a deviation (about 15 to 21 allocations per steady real-scene frame; no physical-device, battery or thermal data). See [B4b](./f006-batch-6b-fixes-captures-and-performance.md) and [final gates](./f006-final-gates-and-acceptance.md). (S063)

## F007 Pixel 11 Pro baseline (2026-11-29)

The first physical-device baseline (dev build, W005-L): p50/p95/p99 16 ms, GPU about 1.73 ms (about 10 % busy), PSS about 404 MB, cold load median 3.62 s, thermal status 0 over 10 minutes (minutes 2/3/5/9 degraded by frame gaps, likely screen timeout, kept as a caveat). Emulator control about 61.4 FPS. Device overdraw counters are unavailable (AGI 3.3.3 does not support the device); the owner accepted a Windows/Editor proxy of 1.65 layers per pixel, p95 9, max 15. Details: [F007 B4](./f007-batch-4-pixel-baseline-and-astc-cap.md). (S068)

F007 M2 (2026-12-11, dev build, Pixel 11 Pro, W007-D substitute): all looks hold 60 Hz; GPU busy 1.9 ms F006, +0.4 to +0.95 ms for A, B, C; every look including F006 allocates about 5 KB per frame (frozen budget 0, source unattributed); A world art 15.1 MB breaks the 8 MB budget. Draft budgets v2 and open phone gaps: [batch 9 performance](./f007-batch-9-m2-performance.md). (S073)
