# F007-X5 handoff, 2026-12-18 (from the X3/X4 session)

## The owner's assignment
These two documents are binding, in full:
- `brief-x5-integrated-production-experience.md`
- `brief-x5-performance-addendum.md`

Owner remarks from 2026-12-18:
- "Very good work". Asset generation may take longer, and nights may be used; there is no time pressure.
- The owner is an art layperson. Ask only about taste, scope, cost and licensing, and always with images (AGENTS.md).

## Branches (all on origin, nothing merged into main)
| Branch | Head | Base | Content |
|---|---|---|---|
| `claude/f007-x-holistic-exploration` | 02c1214a or later | main (older) | Mockups X2–X4, plans, `mockups/review-2026-12-18/` (overview page + HANDOFF), `mockups/x4/` (Blender tools, renders, exports, Unity captures, device data) |
| `claude/f007-x3-slice` | fc9770af | r1.1 4447a688 + D2 059ab8a7 (merge f273c62d) | DevTools/SpikeX3: X3.1 Unity slice, dock, Core presets, 41 tests, Pixel evidence |
| `claude/f007-x4-art` | 0ccd63de | x3-slice fc9770af | DevTools/SpikeX4: X4 scene, 3 render styles, 6 tests |
| `claude/f007-t700-portrait` | 1746095e | r1.1 4447a688 | T700 portrait-only (production code + tests) |

- Worktrees: `.claude/worktrees/f007-x-explore` (X branch), `w/slice` (currently on x4-art; it holds the Unity Library), `w/t700`.
- main is at 1790da6c (#912). x3-slice and t700 both branch from 4447a688, which is not on main.

## Evidence and known gaps (addendum §1)
- **X4 Pixel raw data exists:** `mockups/x4/unity/device/` holds perf-summary.tsv, protocol.txt, Perfetto config, timestats, meminfo and 3 trace files.
  - The GPU ms values come from the Perfetto GPU work periods.
  - FrameTiming GPU p50 shows 12.6 ms and is unreliable.
  - Battery was at 29 %, not charging. Thermal status was 0.
  - The scene had 2 machines and 143k tris/frame including the shadow pass.
  - SetPass reads 3 and draw calls read 0: the counters are incomplete in this build.
- **The X4 extra cost is NOT isolated yet.** The attribution to lighting is a hypothesis. The isolation matrix in addendum §3 is mandatory.
- **X3.1 baseline** (`w/slice` at fc9770af, `mockups/x3-1/unity/device/`): GPU 2.60 ms, SetPass 5, GC 64 B/frame. 33–50 ms single frames occur in the Off runs and the small runs and have not been investigated.
- **T700:**
  - Full suites last ran on 282efcb2: Edit Mode 3621 tests, 3 failed; Play Mode 2730 tests, 43 failed; Windows player 113/113.
  - After the fixes, only the affected classes were rerun.
  - Pre-existing, proven on base 4447a688: 3 Edit Mode tests and 23 lifecycle Play Mode tests (`isMobilePlatform` under the Windows target).
  - Flaky: SessionLog 390x844 at 200 %.
  - UiIconIntegration now runs in the desktop 1280 window, so the portrait-strip case is no longer tested. Check this.
  - Details are in `specs/007-.../reviews/t700-test-map.md` on the T700 branch.
  - Still missing: a full final regression run on the integrated commit (brief §15), the emulator journey, and the landscape remnants in the Python art tooling and `lattice-geometry.json`.
- **X3.1 slice gaps:** hall levels 2–4 reuse the L5 plate, there is no research screen, Off mode has animation-evaluation spikes, and the small-factory framing is too wide (owner confirmed: brief §6).
- **X4 gaps:** only Miner and Smelter exist; the Miner looks too light (brief §5); Gamma colour space; the X3 comparison machines are approximations.

## Recommended order (to be checked)
1. **Gate A first:**
   - Integration strategy as a doc: what is production and what stays DevTools.
   - Merge T700 into main through its own PR after a full regression.
   - X4 rendering-cost isolation (addendum §3) and the scalability benchmark with 2/6/12 machines, sustained ≥10 min with Perfetto.
2. **In parallel, independent of the performance gate** (addendum §8): V08 UI redesign mockups, the A01–A08 animation architecture, the adaptive camera, audio/haptics concepts.
3. **Then Gate B/C/D** as in the brief §18.

## Process rules (AGENTS.md)
- Show mockups before building visible things.
- Leases (unity/emulator/gpu) through `scripts/resource-lease.ps1`. The Pixel shares the emulator lease. Its wireless-debugging port changes, so ask the owner for it.
- Subagents always get an explicit model tier. Reviewers are independent.
- Push only with the owner's OK. For this branch family the owner gave it on 2026-12-18; ask again for new PRs and merges into main.

## Update 2026-12-18 (X5 Gate A session)

- **Strategy:** `x5/integration-strategy.md` (08f8dbd7) sets out the branch facts, production vs DevTools, conflicts, and work packages G-A1..WP-V.
- **Raw data checked (addendum §1):**
  - `mockups/x4/unity/device/` holds `perf-summary.tsv`, `protocol.txt`, Perfetto configs, timestats and meminfo, plus 3 traces.
  - The APK sha256 for those runs was aaa980ca….
  - The X3.1 and X4 URP assets match in MSAA (off), HDR (off), render scale (1), depth and opaque textures (off), and SRP Batcher (on).
  - X4 alone adds main-light shadows (2048, soft, 56 m), 3 per-pixel point lights and the normal/ORM/emission shaders on 3D meshes. X3.1 is mostly sprites.
  - These are the only differences, so the isolation matrix needs no MSAA, HDR or render-scale axis to explain the gap.
  - Shadow casters sit 33–52 m from the camera (near plane 20 m). Shadow distance can only be lowered by a closer camera, not freely.
- **Measurement build:** `claude/f007-x4-art` 8e06e997 (driver knobs, 126 material variants, 9/9 X4 DevTools tests pass, APK sha256 71E1D4BD…).
  - Matrix: `scripts/f007-x4/x4iso-matrix.tsv`, 41 configs, ABAB, about 164 min.
  - Sustained runs: `x4iso-sustained.tsv`, 3 × 600 s.
- **Device status:** still connected at 192.168.2.181:42699, but battery is 25 %, the phone is locked and not charging. The owner has been asked to plug it in and unlock it.
- **T700:**
  - Gaps closed, tests not yet run:
    - UiIcon portrait strip;
    - 640×360 leftovers;
    - 41 test ids mapped in `rebaseline-map.md`;
    - one restored test;
    - a new portrait size-change test.
  - Full final regression started on 34785680.
- **Design streams (without Unity):** `x5/mockups/v08/` (3 UI variants), `x5/animation/` (architecture and storyboards), `x5/camera/` (concept and 3 framing variants).
- **Animation budget:** X3.1 dense Full animation CPU p99 was 0.39–0.41 ms, but Off already measured a 0.37 ms p99. The p99 metric therefore contains about 0.37 ms of non-animation noise (stopwatch around `animator.Step`). See `x5/animation/architecture.md` §4.2.
