---
title: F007 batch B4 Pixel baseline and ASTC page cap
type: decision
sources: [S068]
updated: 2026-11-29
---

# F007 B4: Pixel 11 Pro record, device baseline and ASTC page-cap sweep (T601, T604, T614)

Merged at 70ad1396 (main aba9511c). Closes the pixel gate described in [B3](./f007-batch-3-four-buildout-looks.md) and [B0 deferred items](./f007-batch-0-gates-and-tooling.md). Records: `reviews/devices-f007.md`, `reviews/baseline-device.md`, `reviews/page-cap-astc.md`; Issues #801, #810; PRs #850, #851, #852. (S068)

## T601 device record (PR #850)
- Pixel 11 Pro: Tensor G6, PowerVR C-Series CXTP-48-1536, Android 17. GLES runs on ANGLE over Vulkan. ASTC LDR yes, ETC2 yes. The dev APK launch passes. (S068)
- Use `-noProfilerAutoconnect`, which only the `BuildAndroidArm64DevelopmentGles3` build method supports. (S068)
- The WiFi adb port changes between sessions, and Unity CLI kills the ADB server, so reconnect the device afterwards. (S068)

## T604 baseline (#801, PR #851, e293d630)
All figures are dev builds with W005-L. (S068)
- ABAB p50/p95/p99 16 ms. GPU about 1.73 ms, about 10 % busy (Perfetto `gpu_work_period`). PSS about 404 MB. Cold load median 3.62 s. (S068)
- 10-minute sustained run: thermal status 0 throughout. Minutes 2, 3, 5 and 9 are degraded (frame gaps, likely screen timeout); the owner chose a caveat over a re-run. (S068)
- Emulator control about 61.4 FPS. (S068)
- **Overdraw.** QA loop 1 FAILED for the missing overdraw measurement. AGI 3.3.3 does not support this device (0/62 counters); the driver Perfetto `gpu.counters` producer is absent even with `debug.graphics.gpu.profiler.perfetto=1`. The owner chose a Windows/Editor proxy: a replacement-material fragment count at 1080 x 2410 gives 1.65 layers per screen pixel, p95 9, max 15. The URP Rendering Debugger has no 2D overdraw mode. It is a proxy, not a device counter. (S068)
- A follow-up removed AGI auth tokens, the host name, user paths and the mDNS serial from the evidence. (S068)

## T614 ASTC 6x6 page cap (#810, PR #852, 70ad1396)
- 1448 x 1448 (937,024 B) and 2048 x 2048 (1,871,424 B) both PASS: Pixel max 2.72 / 2.71 s, emulator 5.43 / 5.37 s. (S068)
- All RGBA32 controls also loaded, including the 2 MiB size where F006 hung. So the single-sprite probe cannot detect the hang, and the 1 MiB cap stays (`AtlasPageBudgetTests` unchanged). (S068)
- Mipmaps were excluded; ASTC 1448 x 1448 with mips would be about 1.19 MiB. The emulator advertises ASTC LDR but its decode path is unknown. (S068)
- This replaces the plan's hypothesis (hang follows byte size, measured by a plain sweep) in [directions and measurement plan](./f007-directions-and-measurement-plan.md); see [F006 hang page](./f006-android-load-hang-atlas-page-cap.md). (S068)

## Lessons
- Sustained phone runs need a screen-on hold (`svc power stayon`). (S068)
- When the IP:port adb entry drops, fall back to the mDNS serial. (S068)
- A probe needs a positive control or the real load path; the single-sprite probe is not hang-sensitive. (S068)
- Redact gapis auth tokens and host paths from tool logs before committing. (S068)
