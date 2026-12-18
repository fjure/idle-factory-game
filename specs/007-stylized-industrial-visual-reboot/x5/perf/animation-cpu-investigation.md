# F007-X5 animation CPU investigation (probe design and run plan)

Status: code written and committed on `claude/f007-x4-art` (7607aa61), not yet compiled or run (Unity slot busy, no phone). Owner instruction: investigate the animation CPU p99 independently; do not assume noise without evidence. Budget stays as is: animation CPU p99 <= 0.25 ms, 0 recurring allocations.

## 1. What the existing X3.1 data does and does not show

What is timed (code, `Assets/IdleFactory/DevTools/SpikeX3/`):
- `X3SliceDriver.Advance` (about line 376): `evalWatch.Restart(); animator.Step(dt); evalWatch.Stop();`. Only `X3SliceAnimator.Step`. Core tick, `PresentAll` (where `SetState` runs and marks a slot dirty), UI refresh and the buy hold are outside. `evalWatch` is a `System.Diagnostics.Stopwatch`; `Sample()` reads `Elapsed.TotalMilliseconds * 1000` after `Advance` returned (about line 1111).
- Percentiles (`Report`, about line 1131): the array is sorted, p50 = `[n/2]`, p99 = `[(int)(0.99*n)]` (nearest rank). Runs have n = 3605..3606 samples (60 s at 60 Hz, `frames=3606` in `run01-dense-full-1-2-driver.txt`), so p99 is the 36th-largest value: a handful of frames decides it. Warm-up (20 s) is excluded. No frame is dropped for GC or slowness; Step samples are not filtered or correlated with anything.
- Resolution is not the issue: Stopwatch is ns/100 ns ticks against 8 us (Off p50) and 195 us (Full p50). The probe logs `Stopwatch.Frequency`/`IsHighResolution` to confirm.

What Off still executes inside `Step` (`X3SliceAnimator.Step`, about line 699): `time += dt`; a loop over every slot calling `Event(rt)` (returns at once when `evKind < 0`) and the skip test `still && !rt.dirty && rt.evKind < 0`; a loop over the env rigs (skip when `!mode.environment && !dirty`); `Puffs(dt)` (loop over the puff pool, `enabled` check). That is O(slots) of trivial work, consistent with the 8-10 us p50. **But Off is not "nothing"**: a slot with `rt.dirty` is fully posed (`Advance` plus `Pose`, which writes every channel through `Apply`, then `Body()` and `PropEmissive()` may assign `sharedMaterial` on several renderers). `dirty` is set by `SetState` (called from `PresentAll` every frame when the Core state of a machine changes, `Present` about line 248, `SetState` about line 435), by `SetMotion`, and at event end. In Off with `stateBlend=false` the lamp level jumps, so a Core state change (run/idle/blocked) is one full pose plus possible material swaps for that slot, inside the timed region.

Facts that point at event-driven real cost rather than noise (hypothesis, not yet proven):
- Off p99 (371, 385 us) is the same size as Full p99 (386, 406 us) although the p50 differs 20x. Random preemption of a timed window scales with window length (8 us vs 195 us would give very different hit rates); an event that costs the same in both modes does not. The tail being identical is what one would expect if both tails are the same state-change poses.
- The dense factory has 11 machines; 1 % of 3606 frames is 36 frames per 60 s, about 0.6 per second. 11 machines each changing state about every 18 s gives the same rate. This is a plausibility check only.
- Per posed slot the Full cost is about 16 us (195 us / 12 slots), so one pose of 380 us is not explained by pose arithmetic alone. Material swaps (`sharedMaterial` assignment dirties renderer/batching state) and several slots flipping in the same frame are the candidates. The probe separates them.
- Not proven: scheduler preemption or core migration, DVFS after the vsync idle (frame p50 16.65 ms means the main thread sleeps about 14 ms per frame), and GC are all still open.

Other facts from the logs relevant to the budget gate:
- `gcPerFrame mean=64.5 max=2269` bytes ("GC Allocated In Frame" recorder) is identical in Full and Off, and `sliceUpdateBytes` (thread allocation counter around `Advance`) is 0. So the recurring 64.5 B/frame allocation is not the animator; it is some other frame work (UI Toolkit, input, `Debug`-free engine code). The budget "0 recurring allocations" for the animation step holds, but the frame as a whole allocates; that needs its own finding (a Perfetto/Profiler allocation capture), not the probe.
- X4: `X4SliceDriver.Animate` (about line 443) is not timed at all today, and with `anim=off` `Update` skips it completely. X4 animation cost has never been measured.

## 2. Hypotheses and how the probe discriminates them

| # | Hypothesis | Probe evidence for | Evidence against |
|---|---|---|---|
| H1 | Real cost: Core state change makes a slot dirty, Step poses it (writes, material swaps) | `probe tail`: most of the top 1 % have `posed>0`; `stat step cond=posed0` p99 is small (tens of us), `cond=posed>0` p99 ~ 300+ us; P2/P3/P4 (pose-eval, writes, material swaps) carry the tail in `tail-list`; `swap>0` correlates | tail frames have `posed=0` |
| H2 | Scheduler preemption or core migration | the controls see it too: `ctlEmptySw`/`ctlFixSmall`/`ctlFixLarge` p99 and `tail ... fixSmallAlsoSlow`; with `-SchedTrace`: main thread descheduled or on another cluster at the tail times | controls flat, tail only in Step |
| H3 | Timer resolution or Stopwatch artefact | `ctlEmptySw` (legacy Restart/Stop with nothing inside) and `ctlEmptyRaw` p99; `stopwatchFrequency`; legacy `animEvalUs` vs probe `step` agree (probe overhead) | empty controls ~ 0.1-1 us at all percentiles |
| H4 | GC | `cond=gc>0` vs `cond=gc0` for step; `tail gc>0` count; `gcCollectionsInWindow` | tail frames have `gc=0` |
| H5 | Frame-phase coincidence (slow frame, vsync wake, UI refresh every 0.25 s) | `prevSlow>25` / `nextSlow>25`, `tail-gaps(frames)` (UI refresh = 15, 1 s timers = 60), tail `realtime` against the X4 `slow33-list` | gaps irregular, no slow frames |
| H6 | DVFS: first work after the vsync idle runs at low clock | `ctlFixSmall` and `ctlFixLarge` p50/p99 and their ratio (the large loop shows ramp-up: large/small time per iteration); `-SchedTrace` `cpu_frequency` on the main thread's cluster | per-iteration time equal for both loops |

Reading rule (decide in this order):
1. If `ctlEmptySw` p99 is above 20 us or the controls' p99/p50 ratio is comparable to Step's: the tail is measurement or scheduling (H2/H3/H6); the animator's Step tail is then not attributable and the gate is judged on the controls-corrected figure below.
2. If the controls are flat (p99 within 3x of their p50) and the Step tail is dominated by `posed>0` frames: H1, a real cost. Then `swap>0` / P4 / P3 tell which part (material swaps, writes) to remove.
3. A mix: report the share of the tail per cause from the `probe tail` line (counts out of about 36).

## 3. Probe design (what was implemented)

New `SpikeX3/AnimCpuProbe.cs` (shared by both drivers, same assembly), object exists only when `probe>=1` is in the command file; without it nothing changes and the legacy numbers are reproduced.

Per frame, allocation free (preallocated arrays of 40000 samples; `FramePathAllocatesNothing` test):
- `Step` total with raw `Stopwatch.GetTimestamp` inside the driver's own `evalWatch` region, so legacy `animEvalUs` (unchanged) and probe `step` can be compared (probe overhead).
- Controls (`probectl`): 1 = empty `Stopwatch.Restart/Stop/Elapsed` (the legacy method with nothing inside) and an empty raw timestamp pair, both just before the Step. 2 = plus two fixed deterministic dependent-float loops (`probefixsmall`, default 4000 iterations, about the Off cost; `probefixlarge`, default 80000, about the Full cost) before the Step. 3 = the fixed loops after the Step (no warm-up effect on the Step). The achieved p50 of the fixed loops is logged; retune the iteration counts if they are far from 10 / 200 us.
- Phases (X3): P1 = event + advance (per slot), P2 = pose evaluation (whole `Pose` minus writes, plus env), P3 = transform writes (`Apply`, level 2), P4 = material swaps as a subset (`Body` and the emissive `sharedMaterial` loop, level 2). `other` = step - P1 - P2 - P3 (loop, puffs, timestamp cost). X4: P1/P2/P3 = Spin/Swing/Pump movers (level 2), in `anim=off` the timed region is empty (an in-place empty-region control).
- Per sample: realtime (`Time.realtimeSinceStartup`, same clock as the X4 `slow33-list`), frame number, previous frame ms, GC collection delta (`GC.CollectionCount(0)`), slots posed, slots with a running event, pose writes, material swaps (new always-on int counters `LastPosedSlots/LastEventSlots/LastMaterialSwaps` in `X3SliceAnimator`).
- Report (once, after the run, in the driver's `result` path): `probe cfg ...`, `probe stat series=<s> cond=<c> n mean p50 p90 p99 p99.9 max` for every series and for step under conditions posed0, posed>0, event>0, gc>0, gc0, prevSlow>25, nextSlow>25, swap>0, swap0 (and for the controls under posed, gc, nextSlow), `probe tail` (composition of the slowest 1 %), `probe tail-list` (i:frame:realtime:step/emptySw/fixS/fixL/P1/P2/P3/P4:posed:swaps:gc:dt) and `probe tail-gaps(frames)`.

Cost of the probe itself: level 1 adds about 2 timestamps per slot (about 1 us over 12 slots), level 2 about 2 per channel (about 10 us in Full). Hence the `...-legacy` row (no probe object) in each matrix and the comparison probe `step` vs legacy `animEvalUs` in the same run. A Full figure measured at probe=2 carries that overhead; use probe=1 for the final Full number if the overhead matters (p50 only, the tail question is answered at level 2).

Command keys: X3 `x3slice-cmd.txt` and X4 `x4slice-cmd.txt`: `probe=0|1|2`, `probectl=0|1|2|3`, `probefixsmall=n`, `probefixlarge=n` (X4 keys are parsed by `X4IsoConfig`, echoed in `Describe`).

## 4. Run plan

Holds `unity,emulator,gpu` leases (phone). New runner options: X3 `-Matrix <tsv> -Repeats n -ExtraKeys "k=v;k=v"`, and on both runners `-SchedTrace` (adds `sched_switch`, `sched_waking`, `cpu_frequency`, `cpu_idle`, task names and process/thread names to the Perfetto trace; larger buffer). The default device protocol is unchanged.

```
# X3.1 slice: small (3 machines) / dense (11 machines) x Off/Reduced/Full, ABAB x2, 60 s each, plus fixed-work controls and a legacy row
powershell -NoProfile -File scripts/f007-x3slice/x3slice-phone-run.ps1 -Serial <phone> -OutDir test-results/x5-animcpu/x3 -Matrix scripts/f007-x3slice/animcpu-matrix.tsv -Repeats 2 -CaptureSeconds 60 -CooldownSeconds 30 -SchedTrace

# X4 slice: 2 / 12 machines x Off/Reduced/Full (cheap render configuration), ABAB x2
powershell -NoProfile -File scripts/f007-x4/x4iso-phone-run.ps1 -Serial <phone> -OutDir test-results/x5-animcpu/x4 -Matrix scripts/f007-x4/x4iso-animcpu.tsv -Repeats 2 -CooldownSeconds 30 -SchedTrace
```
Each is 18 runs, about 50 min. Dry run first (`-DryRun` on the X4 runner). The probe lines are in `<run>-driver.txt` (they match `X3SLICE|X4SLICE`). For the X3 runner the per-run command file is kept as `<run>-cmd.txt`. `pftrace-gpu.py` reads only GPU periods; confirm it ignores the extra sched data (not tested).

Perfetto analysis for H2/H6 (trace_processor, not run): main Unity thread = the tid logged by logcat on the `X3SLICE` lines (`1 2` columns in the existing driver logs: pid 8081, tid 8108). Per run: count of `sched` slices of that utid per CPU, number of CPU changes, share of run time per cluster, `cpu_frequency` counter on the CPU(s) it ran on, and gaps in its running time longer than 100 us (runnable-but-not-running). Time alignment: the trace holds a ClockSnapshot (BOOTTIME and MONOTONIC); the probe prints `t0Ticks` (Stopwatch ticks, `stopwatchFrequency`) and `realtime` per tail sample.

## 5. Decision rule

- The gate stays: animation CPU p99 <= 0.25 ms with 0 recurring allocations. It is not redefined and not loosened by this investigation.
- Judge the animator on its own tail, not on the controls: take Step p99 at probe level 1 or 2 per mode and machine count and subtract nothing; use the controls only to attribute the tail.
- Controls flat and tail = state-change poses (H1): the p99 is a real cost; if it is above 0.25 ms the fix is in the animator (spread dirty poses over frames, skip identical emissive steps, batch material swaps), not in the measurement. Re-measure after the fix with the same matrix.
- Controls show the same tail (H2/H3/H6): the number is an environment effect of this phone and frame position; the gate is then judged on the p99 of Step minus nothing but accepted only with the control evidence attached (control p99 within the gate and a Step tail that matches it), never by assertion.
- Mixed: split by the `probe tail` composition; only the real share counts against the budget.

## 6. What the parent must verify at compile/test time

1. Compile: `AnimCpuProbe.cs` (new), `X3SliceAnimator.cs` (Step rewritten with the same semantics when `Probe == null`; `Pose`, `PropEmissive`, `Body` extended), `X3SliceDriver.cs`, `X4IsoConfig.cs`, `X4SliceDriver.cs` (`using IdleFactory.DevTools.SpikeX3;`). Nothing was compiled by me.
2. Step equivalence: the old `continue` chain became a `pose` boolean (`type>=0 && variant>=0 && !(still && !dirty && evKind<0)`, evaluated after `Event`). Existing `X3SliceTests` (Off still frame, `LastPoseWrites` == 0, events, era changes) must still pass unchanged.
3. New tests `Tests/DevTools/X3/AnimCpuProbeTests.cs` (category `AnimCpuProbe`): allocation test (`GC.GetAllocatedBytesForCurrentThread`), report format (`LogAssert.Expect` order may need loosening if the log order differs), X4 key parsing. `X4IsolationTests` `Describe`/`ToString` expectations use `Contain`, so the added ` probe=0 probectl=0` should be harmless.
4. In the Unity editor, run X4 with `probe=2` once (Play Mode `X4SliceTests`/manual) to see `X4SLICE probe ...` lines; X3 `probe=2` for `X3SLICE probe ...`.
5. `.meta` files for the two new files carry hand-written GUIDs (MonoImporter); let Unity re-save if it rewrites them.
6. `animcpu-matrix.tsv` header row is tab separated; the X3 runner reads `name`, `run`, `keys`; the X4 runner reads `name`, `keys`, `capture`, `warmup`. The first lines are `#` comments.

## 7. Risks

- Level 2 overhead (per-channel timestamps) inflates Full p50 by about 5 %; the legacy row and probe vs legacy `animEvalUs` quantify it. P4 is a subset of P2/P3 and is not subtracted from `other`.
- Fixed loops are dependent float chains; if IL2CPP or the compiler folds them, `ctlFix*` collapses to about 0 (visible immediately in `stat`); retune via `probefixsmall/large` or use another loop.
- Running the fixed loops before the Step (`probectl=2`) warms the core and can shrink the tail it is meant to expose; use `probectl=3` for the Step-faithful comparison (rows `...-c3`).
- `GC.CollectionCount(0)` counts only collections; allocation without collection is not shown (the existing `gcPerFrame` recorder covers it).
- `-SchedTrace` volume (sched_switch for 60 s) may overflow the 192 MB buffer on a busy phone (DISCARD policy then loses the newest data); watch the `perfetto.err` file.
- The `tail` composition has n = about 36 per 60 s run; two cycles (ABAB x2) are needed before concluding.
- The dense state-change rate depends on the Core save the preset builds; `posed>0` frame share is logged (`stat step cond=posed>0 n=`) so a different rate is visible.
