# F007 budget set v2 (T672)

**Status: draft, owner approval open (T669).** No number here is accepted by the owner beyond the ones marked [OA]. "Measured" names its source; the phone was measured on 2026-12-23 (`performance-final.md`); the emulator was not.

Workload: 12 machines, all at level 50, three of each type, all producing, depot and lines on show, phone screen 1080 x 2400, default view. The phone run uses the checkpoint W005-L instead: 6 Miners and 2 of each other type at levels 52 to 59, all at the last stage. Its figures and the editor figures are therefore not compared with each other, only each with its limit and the phone run with the F006 look on the same checkpoint.

| Item | Limit | Basis | Known so far |
|---|---|---|---|
| Frame pacing, phone | 60 Hz; p95 and p99 at most 17 ms; at most 3 intervals of 33 ms or more per 3,500 frames; none of 50 ms or more per 60 s, at most 1 per 10 minutes | `performance-r1.md` section 8 | **Phone, measured 2026-12-23:** p95 at most 16.75, p99 at most 16.83 ms, 0 intervals of 33 ms or more in 60 s, none of 50 ms or more in ten minutes: met (`performance-final.md`) |
| GPU, phone, mean | up to 3.5 ms: goal reached. 3.5 to 4.5 ms: acceptable if every other limit holds. Above 4.5 ms: find the cause and optimise if possible | [OA] T665 (3.5 ms), graded by the owner on 2026-12-23 (`owner-checkpoints.md`) | **Phone, measured:** 3.28 / 3.29 ms, 3.27 ms over ten minutes: goal reached. Before three savings of hidden work it was 3.89 / 3.91 ms. Steam and glow cost about 0.05 ms, also with 6 and 12 working Smelters. The 3.82 ms named here before came from early machines in a test scene, not from `performance-r1.md`, whose 3.82 ms is a p95 (`performance-final.md`, section 8) |
| GPU, phone, slowest percent | p99 at most 6 ms | `performance-r1.md` | **Phone, measured:** 3.65 / 3.59 / 3.62 ms per frame: below the limit. By the R1 method, with which the limit was set (slices of 16.7 ms): 4.89 / 6.45 / 6.003 ms, **two of three runs above**. A slice can hold two frames; the owner has to accept the new method (`performance-final.md`, section 3) |
| Triangles in view | at most 150,000 | 12 x the largest stage plus pads and depot as the standard camera draws them (second detail level; all near models together would be about 241,000) | Editor: 120,070 mixed types, 130,650 with 12 Miners |
| Draw calls / SetPass calls | at most 200 / 50 | R1 SetPass limit kept; one draw per material and mesh part | Editor: 161 / 43 (one draw is the shared steam and glow mesh) |
| Shared materials of the machines | at most 17, none created at runtime | one per stage and pad | Editor: 12 in this workload, constant over 3,600 frames |
| World-art texture memory | **at most 16 MB** (M2 figure; the older plan value was 8 MB) | 16 stages x one 1024 colour and one 512 mask at ASTC 6x6, plus pads, depot, site | Computed about 13 MB. The owner accepted 16 MB on 2026-12-22, **subject to the device measurement**. 8 MB needs 512 colour textures, which look visibly softer at the closest zoom |
| Process memory, phone | at most +20 MB over the F006 look | `performance-r1.md` | **Phone, measured: about +36 to +44 MB against the F006 runs of 2026-12-16, not met.** A clean pair with a build that never loads the new look is still open. The accepted 16 MB of textures and 11 MB of models are the known parts |
| Memory per frame (managed) | no growth above the F006 look by more than 10 % | `performance-r1.md` | **Phone, measured:** equal in both looks (5.1 KB, 80 allocations): met. Editor heap 83.1 to 80.5 MB over 3,600 frames, no growth |
| New memory per frame in the steady state | none from the F007 code (plan) | `plan.md` | **Phone:** 5.1 KB per frame in both looks, from the shared interface and snapshots; F007-C adds none |
| Release APK | at most 150 MB in all; at most +10 MB over the F006 release | F004 budget; `performance-r1.md` | See `finale-evidence.md` |
| Shader variants | at most 490 per graphics API | F004 budget | See `finale-evidence.md` |
| Cold start | at most 5 s on the phone, 12 s on the emulator | `performance-r1.md` | Phone: 3.2 to 3.65 s in 7 starts, once 5.19 s directly after an installation. The planned series is open |
| Ten-minute run | p95 and p99 unchanged, no thermal warning, graphics memory drift at most 3 MB | `performance-r1.md` | **Phone, measured:** p95 and p99 unchanged, thermal status 0, graphics memory constant at 172 MB: met |
| Power, phone | no limit; assessment asked for | owner, 2026-12-23 | **Phone, measured:** 1.37 / 1.38 W against 1.06 / 1.03 W for the whole phone. More than half of the difference is the display, because the new picture is brighter |
| Closest zoom | capped at 2.0 | `performance-r1.md` | Unchanged |
