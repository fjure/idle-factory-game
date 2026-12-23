# F007 budget set v2 (T672)

**Status: draft, owner approval open (T669).** No number here is accepted by the owner beyond the ones marked [OA]. "Measured" names its source; everything on the phone with the 3D machines is still **not measured**.

Workload: 12 machines, all at level 50, three of each type, all producing, depot and lines on show, phone screen 1080 x 2400, default view. The phone run uses the checkpoint W005-L instead: 6 Miners and 2 of each other type at levels 52 to 59, all at the last stage. Its figures and the editor figures are therefore not compared with each other, only each with its limit and the phone run with the F006 look on the same checkpoint.

| Item | Limit | Basis | Known so far |
|---|---|---|---|
| Frame pacing, phone | 60 Hz; p95 and p99 at most 17 ms; at most 3 intervals of 33 ms or more per 3,500 frames; none of 50 ms or more per 60 s, at most 1 per 10 minutes | `performance-r1.md` section 8 | Phone: open. Windows editor: `f007-final-figures.txt` |
| GPU, phone | mean at most 3.5 ms | [OA] T665 | Open. An earlier run with start-stage machines in a test scene gave 3.82 ms, so **this limit is at risk**. Steam and glow of the Smelters add blended area that was not in that run; W005-L has only 2 Smelters, so the phone run also needs a site with 12; its checkpoint does not exist yet |
| GPU, phone, slowest percent | p99 at most 6 ms | `performance-r1.md` | Open |
| Triangles in view | at most 150,000 | 12 x the largest stage plus pads and depot as the standard camera draws them (second detail level; all near models together would be about 241,000) | Editor: 120,070 mixed types, 130,650 with 12 Miners |
| Draw calls / SetPass calls | at most 200 / 50 | R1 SetPass limit kept; one draw per material and mesh part | Editor: 161 / 43 (one draw is the shared steam and glow mesh) |
| Shared materials of the machines | at most 17, none created at runtime | one per stage and pad | Editor: 12 in this workload, constant over 3,600 frames |
| World-art texture memory | **at most 16 MB** (M2 figure; the older plan value was 8 MB) | 16 stages x one 1024 colour and one 512 mask at ASTC 6x6, plus pads, depot, site | Computed about 13 MB. The owner accepted 16 MB on 2026-12-22, **subject to the device measurement**. 8 MB needs 512 colour textures, which look visibly softer at the closest zoom |
| Process memory, phone | at most +20 MB over the F006 look | `performance-r1.md` | Open. The comparison build starts F007-C first and then switches to F006, so its F006 memory and cold start may contain F007-C parts and the difference can look too small. This limit and the cold start of F006 need an F006 release build |
| Memory per frame (managed) | no growth above the F006 look by more than 10 % | `performance-r1.md` | Editor heap 83.1 to 80.5 MB over 3,600 frames with mixed types, 78.6 to 75.7 MB with 12 Miners; editor code included |
| New memory per frame in the steady state | none from the F007 code (plan) | `plan.md` | **Open.** The editor shows about 261 KB per frame, its own code included; the share of the game is not separated |
| Release APK | at most 150 MB in all; at most +10 MB over the F006 release | F004 budget; `performance-r1.md` | See `finale-evidence.md` |
| Shader variants | at most 490 per graphics API | F004 budget | See `finale-evidence.md` |
| Cold start | at most 5 s on the phone, 12 s on the emulator | `performance-r1.md` | Open |
| Ten-minute run | p95 and p99 unchanged, no thermal warning, graphics memory drift at most 3 MB | `performance-r1.md` | Open |
| Closest zoom | capped at 2.0 | `performance-r1.md` | Unchanged |
