# Performance on the phone, final look (T685, PR 914)

Pixel 11 Pro (Android, 60 Hz fixed, brightness 128 of 255, battery saver off), 2026-12-23, 11:43 to 13:31. The owner released the measurement (`owner-checkpoints.md`, 2026-12-23). Everything below is **measured on the device** unless it says otherwise.

**Power supply:** all final runs (60 s pairs, ten minutes, power, many Smelters) ran on battery. The "before" pairs and the first switch-off runs ran on the charger. The GPU time does not depend on it as far as the runs show, but before and after differ in this point.

**Build:** development builds with the measuring tools (`BuildAndroidArm64DevelopmentGles3DevTools`, no profiler connection). "Before" is `c4e77980`, the state of the owner's page of 2026-12-23. "After" (`idle-factory-f007-pixel2.apk`, built 12:28 from the working tree, SHA-256 `24ef27c7f2a5d383896d72114e539545914d46d9121f3bfd211f9494bf2bdf10`) adds the three savings of section 2. Later changes are not in it: the models without tangents and the text of the header (commit `a203ff7a` and after), and the floor formula in full precision (`ffa4286c`, section 2). A release build does less work on the processor; it was not measured, because it would play on the owner's own save.

**Scene:** checkpoint W005-L (12 machines at levels 52 to 59, all at the last stage), 30 s warm-up, then a fixed camera path of 10 s at each of three zoom levels. Scripts: `scripts/f007-t632/w007d-run.ps1`, `summarize-run.py`, `gpu-per-frame.py`, `gpu-by-variant.py`, `power-rails.py`. Raw data: `test-results/pixel-20261223/` (not in the repository); the tables are in `performance-final/`.

## 1. Result against the limits

| Item | Limit | F007-C, final | Verdict |
|---|---|---|---|
| GPU mean | goal 3.5 ms, acceptable 4.5 ms | 3.28 / 3.29 ms (60 s), 3.27 ms (10 min); **with the final floor formula 3.19 / 3.26 / 3.16 ms** (section 9) | **goal reached**, confirmed on the final state |
| GPU p99 | 6 ms | per frame 3.53 to 3.65 ms in all six runs; in the 16.7 ms slices of R1 4.89 / 6.45 / 6.003 (ten minutes) and 4.78 / 6.27 / 5.06 ms (final state) | **met per frame, not met by the R1 method in 3 of 6 runs**. The method was changed after the measurement; the owner has to accept it (section 3) |
| Frame rate | 60 Hz, p95 and p99 at most 17 ms | 60.0 per second, p95 at most 16.75 ms, p99 at most 16.83 ms in every minute | met |
| Intervals of 33 ms or more | at most 3 per 3,500 frames | 0 in both 60 s runs, 1 in ten minutes by the game's timer (2 by the display's) | met |
| Intervals of 50 ms or more | at most 1 in ten minutes | 0 | met |
| Ten minutes | no drift, no thermal warning, graphics memory +3 MB at most | minute 1 and 10 alike, thermal status 0, graphics memory constant | met |
| New managed memory per frame | at most 10 % above F006 | equal | met |
| Process memory | at most +20 MB over F006 | **+51 MB** on the mean of three runs each, single pairs +46 to +57 MB (section 9) | old limit **not met**; the owner's provisional budget of 2026-12-23 (goal +40, tolerable to +60 MB): **tolerable**, section 10 |
| Cold start | at most 5 s | 3.22 to 3.67 s in 8 valid starts; F006 3.21 to 3.42 s in 6 (section 9) | met |

The owner needed the phone at 13:30. The cold-start series, the clean memory comparison and the GPU check of the final state followed the same evening, 21:40 to 22:08 (**section 9**). Still missing: the last three minutes of the F006 ten-minute run, and a release build.

The owner graded the GPU mean on 2026-12-23: up to 3.5 ms goal reached, 3.5 to 4.5 ms acceptable, above that investigate.

## 2. What cost GPU time, and what was saved

The first run gave a GPU mean of 3.89 and 3.91 ms, above the goal of 3.5 ms. The order was to compare with and without steam and glow first and to remove nothing as a precaution. One session switched single parts off in turn (30 s each, the same camera path, two rounds):

| Left out | GPU mean | Difference |
|---|---|---|
| nothing | 3.91 ms | |
| **steam and glow** | 3.86 ms | **-0.05 ms** (the two rounds differ by 0.10, so this is noise) |
| lit floor | 3.17 ms | -0.74 ms |
| machines, depot, lines | 3.27 ms | -0.64 ms |
| near models (far models for all) | 3.92 ms | none |
| contact shadows | 3.89 ms | -0.02 ms |
| the whole world | 1.34 ms | the interface and the empty screen |

So steam and glow are not the cause. Three pieces of work that nobody sees were:

1. **A hidden layer.** The ground was drawn over the full screen and then covered by the floor. It is now left out under the floor (`SiteEnvironmentView.DrawGroundAroundFloor`).
2. **Six sines per floor pixel** for the soft wear. A cheap wave gives the same picture (largest difference 0.03 of one brightness step of 255). **Changed after the measurement:** the measured build computed this wave in half precision. That drew hard, jagged patches in the editor with the shaders of the Android target; the phone pictures show none. It is now computed in full precision (`ffa4286c`). Measured on the phone afterwards: no extra cost (section 9).
3. **An empty shadow map** read by every machine pixel, although this look has no realtime shadows. The unused shader variants are gone.

No effect, model, texture or resolution was reduced. Pictures of the phone before and after differ only in moving parts, signs and numbers.

F006 below is from the session of "before"; in the session of "after" it was 2.18 / 2.02 ms.

| | F006 look | Before | After |
|---|---|---|---|
| GPU mean, two runs | 2.02 / 2.02 ms | 3.89 / 3.91 ms | **3.28 / 3.29 ms** |

Many working Smelters, after the savings, with and without steam in turn (30 s each):

| Factory | With steam and glow | Without | Difference |
|---|---|---|---|
| 6 Miners and 6 Smelters, levels 52 to 59; in one part 6 machines stood because the store was full | 3.26 ms | 3.23 ms | 0.03 ms |
| 12 Smelters of level 9, all producing for the first 90 s, which are the ones counted; then the ore was used up | 3.07 ms | 3.04 ms | 0.03 ms |

Twelve Smelters of level 50 cannot keep producing in the game: they burn a full store in seconds. A first attempt with level 30 stood still during the run and is not used.

## 3. The slowest frames: two ways to count

`pftrace-gpu.py` (used since R1) cuts time into fixed slices of 16.7 ms. When the GPU starts a little earlier, the work of two frames falls into one slice. Its p99 then shows twice the cost of a frame. `gpu-per-frame.py` joins the work periods into frames (it finds 60.0 frames per second, so the grouping is right). Both are given:

| Run | Mean | p99 in slices (old method, limit 6 ms) | p99 per frame |
|---|---|---|---|
| Before, F007-C | 3.89 / 3.91 ms | 7.21 / 7.47 ms | 4.31 / 4.26 ms |
| After, F007-C | 3.28 / 3.29 ms | 4.89 / 6.45 ms | 3.65 / 3.59 ms |
| After, F007-C, ten minutes | 3.27 ms | 6.003 ms | 3.62 ms |
| F006 | 2.18 / 2.02 ms | 4.17 / 3.94 ms | 2.68 / 2.48 ms |

With the R1 method, which is the one the limit was set with, two of the three final runs are over 6 ms (6.45 and 6.003). Per frame all three are far below. The per-frame method was written after these numbers were seen. The reason for it holds without them (a slice can contain two frames, and the F006 look shows the same doubling), but the change is the owner's to accept.

The workload was the running game, so not every machine worked all the time: at the start of the two final 60 s windows 6 and 10 of the 12 machines were running. In the runs with Smelters in section 2 the machines did not all work to the end either; see there.

## 4. Frame pacing and memory per frame

| 60 s window | F006 | F007-C after |
|---|---|---|
| Frames of the game | 3,605 / 3,605 | 3,605 / 3,605 |
| Longest frame | 17.7 / 18.1 ms | 17.1 / 17.5 ms |
| Frames of 33 ms or more | 0 / 0 | 0 / 0 |
| SetPass calls, mean / most | 38.8 / 48 | 24.7 / 38 |
| Triangles | 830 | 117,300 |
| New managed memory per frame | 5.1 KB in 80 allocations | 5.1 KB in 80 allocations |

The new look allocates no more than the old one. The 5 KB come from the interface and the simulation snapshots that both looks share (`performance-r1.md`, section 4); it is not zero, and lowering it is no F007 work.

## 5. Ten minutes: stability, heat, power

F007-C ran the full ten minutes on battery (75 %, screen on, 60 Hz):

| | Minute 1 | Minute 5 | Minute 10 |
|---|---|---|---|
| Frame p95 / p99 | 16.74 / 16.81 ms | 16.75 / 16.82 ms | 16.69 / 16.72 ms |
| Graphics memory | 172.0 MB | 172.0 MB | 172.0 MB |
| Resident memory of the game | 414.9 MB | 408.3 MB | 408.9 MB |

- 36,005 GPU frames in 599.9 s, mean 3.27 ms, p99 3.62 ms per frame. The longest frame was 33.2 ms, once, in minute 2.
- Thermal status 0 all the time. Skin 31.4 to 31.5 degrees, battery 28.9 to 29.3 degrees, chip 31.5 to 32.5 degrees.

F006 was stopped by hand after about seven of ten minutes because the owner needed the phone: GPU mean 2.14 ms, p99 2.67 ms per frame, 2 intervals of 33 ms or more, thermal status 0, skin 31.2 to 31.9 degrees.

**Power** (energy counters of the phone, whole phone; rails overlap and are not added up):

| 60 s runs | F006 | F007-C | Difference |
|---|---|---|---|
| Whole phone | 1.06 / 1.03 W | 1.37 / 1.38 W | about +0.33 W, a third more |
| of it display | 0.31 / 0.30 W | 0.50 / 0.50 W | about +0.20 W |
| of it GPU | 0.05 / 0.05 W | 0.09 / 0.09 W | about +0.05 W |

- More than half of the extra power is the **display**: the new picture is brighter, and an OLED screen needs more power for bright pixels. The GPU is a small part. This holds for the brightness of the test (half of the scale).
- F007-C stayed at 1.37 to 1.50 W for ten minutes without rising.
- In the long F006 run the display power fell from 0.30 to 0.17 W after about one minute although nothing was changed on the phone. The cause is unknown, so that run (0.96 W on average) is **not** used for the comparison.
- There is no limit for power in the specification. The owner asked for the assessment on 2026-12-23.

## 6. Process memory (first comparison, replaced by section 9)

| | PSS | Graphics |
|---|---|---|
| F006, builds without the 3D machines, 2026-12-16 (`performance-r1.md`) | 428 to 436 MB | 138.8 MB |
| F007-C, final, 2026-12-23 | 472 MB in both runs | 171.0 to 172.0 MB |
| F006 in the same build as F007-C, 2026-12-23 | 474 to 485 MB | 171.8 MB |

The last row is no baseline: this build loads F007-C first and then changes to F006. Against the runs of 2026-12-16 the difference is **about 36 to 44 MB, limit 20 MB**. The builds are a week apart, so this is an indication and not a clean pair. Known parts, from the build report: 13 to 15 MB of textures (16 machine stages at 1024) and 11 MB of 3D models. That explains 24 to 26 MB; **10 to 20 MB are not explained**. The value also varies a lot between runs of the same look: 467 to 475 MB in the final build, 492 to 495 MB in the "before" pairs and 499 MB in the first run after the new installation. The owner accepted 16 MB of texture memory on 2026-12-22.

First saving, without any change of the picture: the models carried tangents that no shader reads. They are no longer imported. Section 9 shows no effect of it: the graphics memory is the same as before.

## 7. Start time (first session; the series is in section 9)

The planned cold-start series did not run. The starts that every run needs anyway were timed: F007-C 3.34, 3.34, 3.34, 3.65, 3.35, 3.41, 3.2 and 3.3 s, and once 5.19 s (the first F007-C start after a new installation); F006 3.3 to 3.63 s. One F006 start of 69.92 s and one F007-C start without a value are not used, the phone was not ready. A start after an installation is not the case the limit of 5 s describes, and the series in section 9 stays below 3.7 s, also directly after an installation.

## 8. Two different figures of 3.82 ms

The owner pointed out on 2026-12-23 that `performance-r1.md` lists 3.82 ms as a **p95** (its mean is 2.98 ms; 2.96 in the other run). That is right for that file. The 3.82 ms in the texts of this finalisation came from another run, though: `B-stress-m12`, 12 early 3D machines (`R3-blob`, second detail level) alone in a test scene, reported as a GPU time of 3.82 ms in the closure report of the exploration branch `claude/f007-x-holistic-exploration` (`x5/closure/F007-CLOSURE-REPORT.md`, section 8 and DOD-08). The two numbers are equal by chance.

So "an earlier run with start-stage machines in a test scene gave 3.82 ms" was right. During this session the agent wrongly told the owner that it was a mix-up with the p95. Both are now named with their source. The exception of 4.0 ms in DOD-08 is replaced by the owner's graded limit of 2026-12-23. The final look is measured here; neither older figure is used for the verdict.

## 9. Second session: final state, clean memory comparison, cold starts

2026-12-23, 21:40 to 22:08, released by the owner. Battery 52 to 49 %, no charger, 60 Hz, brightness 128, thermal status 0, skin 29.9 to 30.7 degrees. Same scene and camera path as before; the pause before each run was 30 s instead of 120 s.

**Builds**, installed in turn (new, old, new, old):
- F007-C: `idle-factory-f007-pixel4.apk`, code `8202e3b6`, SHA-256 `ccdd63642863d40fb0e3e4a5d32682cb996209b1c704c589228de46443d01fad`.
- F006 baseline: `idle-factory-main-pixel.apk`, branch `claude/f007-t700-portrait` (`34785680`), which has no 3D machines to load, SHA-256 `fa43c267f598be7e3084713451b5a05e6c9e2356e4acea645463607844c56613`.

| 60 s run | GPU mean | p99 per frame | p99 in slices | Frames 33 ms or more / 50 ms or more | PSS | Graphics |
|---|---|---|---|---|---|---|
| F007-C 1 | 3.19 ms | 3.57 ms | 4.78 ms | 1 / 0 | 491.8 MB | 172.0 MB |
| F007-C 2 | 3.26 ms | 3.53 ms | **6.27 ms** | 0 / 0 | 501.7 MB | 171.8 MB |
| F007-C 3 | 3.16 ms | 3.57 ms | 5.06 ms | 1 / 0 (49.9 ms) | 495.1 MB | 171.7 MB |
| F006 1 | 2.01 ms | 2.47 ms | 3.83 ms | 0 / 0 | 444.7 MB | 138.8 MB |
| F006 2 | 2.00 ms | 2.47 ms | 3.92 ms | 0 / 0 | 446.2 MB | 138.8 MB |
| F006 3 | 1.99 ms | 2.48 ms | 4.32 ms | 1 / 0 | 444.4 MB | 138.8 MB |

- **GPU:** the floor formula in full precision costs nothing measurable; the goal of 3.5 ms holds on the final state.
- **Memory:** mean 496.2 against 445.1 MB, **+51 MB, limit 20 MB**. The clean pair is worse than the first comparison of 36 to 44 MB. Of it 33 MB are graphics memory (textures and models), about 16 MB lie in the group "private other" and 3 MB in the native heap. The cause of these is not known (section 10). MB here are 1,000 kB, as in section 6.
- PSS of F007-C was 472 MB at noon and 492 to 502 MB in the evening with the same graphics memory. PSS counts shared libraries by how many apps use them, so only values of the same session are compared.

**Cold starts** (app stopped before, screen on, start until the first playable picture):

| | Valid starts | Values |
|---|---|---|
| F007-C | 8 | 3.67 and 3.50 s directly after an installation; 3.23, 3.28, 3.26, 3.22, 3.28, 3.24 s |
| F006 | 6 | 3.42 s directly after an installation; 3.30, 3.33, 3.22, 3.38, 3.21 s |

Two more starts are **not used**: one F006 start without a value and one F007-C start of 84.88 s. The event log of the phone shows why: the script puts the screen timeout back between two parts, the screen had switched off, and the app was started behind it (`wm_pause_activity ... sleep`). In the F006 case the game got its window only 151 s later. The 69.92 s of the first session look the same, but its log is gone. The files of the game were still in the cache of the phone, as in `performance-r1.md`; a start after a reboot is not measured.

The phone was put back afterwards: the owner's app, settings and all 14 save files are identical to the copy taken before (checksums).

## 10. Verdict on memory under the owner's provisional budget

The owner set on 2026-12-23: goal at most +40 MB, up to +60 MB tolerable under three conditions (`owner-checkpoints.md`). **+51 MB misses the goal and lies in the tolerable range** (single pairs +46 to +57 MB).

| Condition | Finding | Met |
|---|---|---|
| Technically explainable | 33 MB of 51 are graphics memory for the textures and models of the 3D look. About 18 MB are not explained | for about two thirds |
| No continuous growth | Ten minutes: graphics memory constant at 172.0 MB, resident memory from 413.9 to 408.9 MB | yes, for ten minutes |
| No relevant drawback for the supported devices | Pixel 11 Pro: 60 frames per second, no thermal warning, cold start below 3.7 s | on this phone; **others not measured** |

**Remaining uncertainties:**

1. About 18 MB (16 MB "private other", 3 MB native heap, small differences elsewhere) have no proven cause. The models and textures are not kept readable, and the game code keeps only two small meshes in memory itself, so an obvious double copy is ruled out. Memory of the engine or the graphics driver is likely, not shown. A memory snapshot on the phone would tell.
2. The game allows Android 8 and later. Only one strong phone was measured. On a phone with little memory the system could end the game in the background sooner.
3. Growth is excluded for ten minutes on one unchanged factory, not for hours, for building and upgrading, or for repeated switching between apps.
4. All values come from development builds. A release build should need less; it was not measured.
5. PSS varies by about 10 MB between runs of the same build, and by more between sessions.
