# F007-X5 handoff, 2026-12-19 (for any agent: Codex, Gemini, Claude)

The Claude weekly limit is about to run out. This file is the handoff for the next agent, whatever the runtime. It is self-contained: it uses no Claude-only tools.

## Rules that still apply

- Follow `AGENTS.md` and the docs it lists, especially `docs/agents/workstation-pitfalls.md`.
- Answer the owner in German, in plain language without jargon.
- Leases go through `scripts/resource-lease.ps1` for every Unity, emulator or GPU job. The Pixel uses the `emulator` lease; phone performance runs hold `unity,emulator,gpu`.
- **Pixel rule:** never run an `adb` command on the owner's Pixel before the owner has given an explicit OK for that measurement segment. Each segment needs a new OK and a time limit. After each segment:
  - restore the phone settings (the before/after dumps are in `x5/perf/seg1/phone-settings-*.txt`);
  - release the leases;
  - report to the owner.
- Never guess the wireless-debugging port; ask the owner (checking mDNS is allowed). The phone has a secure lock, and agents never enter the PIN.
- Never invent measurements, and never mark a gate passed without evidence. Do not relax budgets: GPU mean ≤ 3.5 ms at 60 FPS, animation CPU p99 ≤ 0.25 ms, 0 recurring allocations.
- Pushing to the branches below is approved. New PRs and merges into `main` need the owner's OK.
- Do not commit or delete `x5/F007-X5-Zwischenstand.zip`.

## Read first (all paths under `specs/007-stylized-industrial-visual-reboot/`)

1. `x5/HANDOFF.md` (the original assignment and the 2026-12-18 update), then `x5/brief-x5-integrated-production-experience.md` and `x5/brief-x5-performance-addendum.md`.
2. `x5/owner-feedback-interim-2026-12-18.md`. This is the owner's **binding** interim decisions:
   - UI: the Industrial Craft hybrid;
   - camera: variant C with persistence;
   - animation: balanced, with 3 throughput levels;
   - investigate the animation CPU cost independently;
   - work in parallel.
3. `x5/integration-strategy.md`: branch classification, conflicts, work packages, checkpoints.
4. `x5/perf/seg1/README.md`: Pixel segment 1 results (the GPU is limited by pixel shading) and the proposals R1–R5.
5. `x5/t700-final-regression.md`: T700 run 1 results and the run 2 plan.
6. `x5/camera/decision.md`, `x5/animation/decision.md`, `x5/animation/architecture.md`, `x5/mockups/v08-craft/README.md`.

## Worktrees and branches

All worktrees are under `C:\Users\Domenik\ai-projects\idle-factory-game\.claude\worktrees\f007-x-explore`.

| Path | Branch | Head | Content |
|---|---|---|---|
| `.` | `claude/f007-x-holistic-exploration` | this commit | X5 docs, mockups, perf evidence |
| `w/slice` | `claude/f007-x4-art` | 69703cc8 | X4 DevTools spike, isolation driver, AnimCpuProbe |
| `w/t700` | `claude/f007-t700-portrait` | 34785680 | T700 portrait on top of the D2 chain (run 1) |
| `w/t700m` | `claude/f007-t700-main` (local only) | 85bea29a | **clean** T700: origin/main 1790da6c + specs state + T700 commits. The Unity `Library/` has been copied but not yet used |

## State at handoff

- **Done:**
  - strategy;
  - camera and animation concepts and decisions;
  - UI mockups v08 and v08-craft;
  - T700 run 1;
  - Pixel segment 1 (50 runs, committed as 8ff991b5);
  - the animation CPU investigation (`x5/perf/animation-cpu-investigation.md`).
- **R1–R3 rendering variants: design only, nothing implemented.**
  - The full design is in `x5/perf/r-variants.md` (commit c523ceba). It covers the knobs, the bake approach (numpy post-process in new Blender modes `bake_r1`/`bake_pools`), the pool decals, the blob contact shadows, the matrix layout, risks and the exact next steps.
  - Nothing was baked, compiled or measured, and `w/slice` has no changes from it.
  - The GPU lease `x5-r-variants` has been released.
- **Uncompiled:**
  - `w/slice` commit 7607aa61 (AnimCpuProbe for X3 and X4, the `animcpu-matrix.tsv` and `x4iso-animcpu.tsv` files, and the `-SchedTrace` option in the runner) has never been compiled.
  - Its GUIDs are hand-written; check them.
- **Leases:** `unity` and `emulator` are free (released at handoff).

## Next steps (in order)

1. **Make the measurement build** (no phone needed; lease `unity,emulator`):
   - In `w/slice`, implement R1–R3 following `x5/perf/r-variants.md` (bakes with the `gpu` lease, then the shaders and knobs), commit the `.meta` files Unity generates, and compile.
   - Run `scripts/test-unity.ps1` Edit Mode and Play Mode, which includes `X4IsolationTests`, `X3SliceTests` and the AnimCpuProbe tests.
   - Build the GLES3 dev APK (as before: `Builds/apk/F007-x4slice-dev-gles3.apk`) and record its sha256.
   - Reconnect adb only with the owner's OK.
2. **T700 run 2 in `w/t700m`** (lease `unity,emulator`):
   - Run the full Edit Mode suite and the full Play Mode suite (`-TimeoutSeconds 6000`), then `-StandaloneWindowsPlayer`.
   - If the 23 Play Mode failures from run 1 come back (the lifecycle and SessionLog group), check them on a clean `origin/main` worktree to prove whether they are pre-existing.
   - Then:
     - `scripts/check-settings-noise.ps1`;
     - `tools/test-ids/compare_test_ids.py` with `reviews/rebaseline-map.md`;
     - a review of the URP and ProjectSettings diff;
     - the emulator portrait journey (`scripts/android-emulator-journey.ps1`) and the merged-manifest `configChanges` check.
   - Afterwards restore the noise files (see the pitfalls doc).
   - A PR only with the owner's OK.
3. **Pixel segment 2**, only after the owner's OK and within the time the owner grants: run `x4iso-seg2.tsv` (R variants, ABAB) with `scripts/f007-x4/x4iso-phone-run.ps1`, plus a picture comparison for the owner. Later segments:
   - segment 3: 3 × 600 s sustained, `x4iso-sustained.tsv`;
   - an animation CPU segment with the X3.1 and X4 matrices and `-SchedTrace`.
4. **Open analysis items:**
   - the 5 single frames of 33–50 ms in segment 1;
   - 49 B/frame GC;
   - revise the animation storyboards to the recipes (Press 2 bars, Assembler 2 plates).
5. **Gate A wrap-up:**
   - update the owner review page `x5/review-zwischenstand/` with the segment 1 images, the T700 status and the next steps toward Gates B/C;
   - then the proposals WP-S (spec/tasks update), WP-R, and so on, from `integration-strategy.md`.

## Known pitfalls in this run

- Every Unity run or build kills the adb server; reconnect afterwards.
- After Unity runs, these noise files appear:
  - `ProjectSettings/ProjectSettings.asset` (iOS slots);
  - prototype `.png.meta` files;
  - `Assets/UI Toolkit/`;
  - the URP global settings.
- Restore them; never commit them.
- The main checkout's local `main` has diverged from origin: it has 4 agent-doc commits 40847ebd..61c699a5 and is missing #912. Do not work in the main checkout.
