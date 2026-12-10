---
title: F007 batch 6 first machines (A, B, C), owner checkpoints and the dev showcase
type: decision
sources: [S070, S071, S072]
updated: 2026-12-03
---

# F007 batch 6: owner checkpoints 1 and 3, first machines A, B, C, showcase T647

Batch 6 merged T639 (PR #861), T625 #817 (PR #862), T643 (PR #863), T617 #815 (PR #864), T621 #816 (PRs #865, #868), T647 #867 (PR #869) and T626 #818 (PR #870). Everything below is workstation or test evidence; **no first machine has run on the Pixel yet** (the owner does that at T642). (S070)

## Owner answers (checkpoint 1, 2026-11-29; verdict for A, B and C: "Adjust", meaning "just apply my answers")
| Q | Answer | Effect |
|---|---|---|
| Q1/Q1a | Raise budget for M2: 16 MB | A and B are measured against 16 MB in M2; the production budget is decided later from the measurements |
| Q2 | Route 1 | A may relax `m_Strip2DUnusedVariants` to 0 in the prototype build only; Route 2 is the fallback |
| Q3 | Measure, no fixed cap | B has no renderer cap in M2 |
| Q4 | Yes, A and B | ComfyUI run in principle; model, download, path and `gpu` lease still need their own confirmation |
| Q5 | Miner | B's 192 px test uses the Miner |
| Q6 | Blob only | C has contact-shadow blobs, no shadow cascade |
| Q7 | Accept priority | C lamps: depot, selected machine, then running machines nearest the camera centre |
| Q8 | Meshes where needed | narrowed by G3 below |
| Q9 | Spike tests lit floor | superseded by G2 |
| Q10 | All directions | the model-flaw versus render-flaw tag is diagnostic only, on A, B and C records |

Checkpoint 3 (T643, 2026-11-30): **G1** Continue C. **G2** build the **lit floor** in T626 (spike: +0.62 ms; about +1.6 ms for the whole factory, unmeasured). **G3** multi-row pieces such as the stage-3 gantry are **meshes** with row-consistent depth; single-row pieces stay 2D. No ranking; all directions stay in M2 (OD7-2). (S070)

## Why T647 exists, and N1
- Look-profile contract rule 3 (a missing key is an error, never another profile's art) and the start-up content-key check keep a one-machine prototype profile out of the real game. The dev-only showcase scene `F007FirstMachines` (`DevTools/FirstMachineShowcase`, drawing through `LayeredMachineView` for A and B) is the one place each first machine is shown in the engine, for checkpoint 2. It is dev-build only; the release check excludes prototype assets. (S070)
- **N1:** `LookProfile.RendererProblem()` (`lookprofile.renderer.missing`) is deliberately **not** part of `FirstProblem`: the renderer is platform state, not art. A Universal-renderer profile with a missing dev pipeline asset logs an error, leaves the shipped 2D renderer active and draws nothing, neither C art nor another direction's art. (S070)

## Direction C design data (T626)
- **Sort table** is profile data (`SortOrderTable`): floor 0, blob Default -100, mesh 8 x row, marker Overlay 1000 + 8 x row, effect Overlay 2000 + 8 x row (moved off the `Effects` layer), frame 3000 + 8 x row, indicator and upgrade marker 4000 + 8 x row. Meshes sit in the transparent queue (route b). A, B and F006 keep the shipped constants. (S070)
- **S3 depth:** `z = zBase + (plateY - yFrontRow) x cot(e)` with zBase 4.0, e 30 degrees, maxMeshHeight 3.4, margin 0.5, minimum zBase 2.2, enforced by `FirstProblem`. (S070)
- **Lamps (Q7):** a global pool of **4** point lights, equal to Forward's per-object limit, so no chunk can exceed the pool and the priority is decided once; a changed slot fades 0.25 s (instant with reduced motion); a stopped machine is never a real light. (S070)
- **Lit floor chunking:** chunks a pool lamp reaches use the lamp material, all others key-only (`_LampsOn` 0, no second variant); a lamp beyond range adds zero, so no seam (pixel-equality test). (S070)
- **Granularity finding:** a 2 x 2 pitch chunk (about 26 wu²) versus a lamp footprint of about 27.7 wu², so each lamp marks 4 to 6 chunks and four lamps reach about half or more of a fit-all floor. The synthetic 4 x 3 fixture reached 8 of 32 chunks (**50 %**). Overdraw table: key-only floor costs the same as unlit, the lamp loop is +53 % (mean) to +71 % (p50) where it runs. Workstation timings do not separate the variants (submit-bound). (S070)
- **G2 stays open:** the whole-world cost is an owner device step (Pixel, variants A to D). If it fails, lever order is **L1** finer chunks or per-lamp reach quad, **L2** lamp range 3.2 to about 2.5, **L3** floor reads at most two lamps, **L6** key-only floor as stop line; L4 and L5 change the look and need an owner decision. (S070)

## Pitfalls
- **Render queue:** an opaque clay material in queue 2000 was covered by the transparent-queue (3000) floor sprites; queue order beats sorting order, so the clay mesh must share the toon queue. The isolated render had no floor and hid it. (S070)
- **Test isolation:** a DevTools fixture left its showcase scene active and broke 54 overlay tests; class renames hid the cause. Fix: teardown that leaves the scene and restores ambient, plus a guard test comparing ambient to the ordinary scene's own baseline. (S070)
- **QA of PNG evidence:** describe what is visible, not "renders"; an empty clay frame was reported as rendering. The showcase now has a test for clay-grey mesh pixels inside the machine rect. (S070)
- **Stale `Library/Bee/Android`** gave a 67 MB dev APK in this batch (parent report; the C APK built after deleting it is 47,130,874 bytes). Delete it before every APK build, see [F006 pitfalls](./f006-batch-5-workflow-pitfalls.md). (S070)
- **Art Director `reviewedBy`** goes in its own commit with the test updated; the A, B and C provenance carry APPROVE_WITH_CONDITIONS with `knownGaps` (A: F3 lamp bracket, F5 run-loop peak, F7 boom ink, wall AO, N1 boom dominates; B: static feed rail, glyph ring contrast 2.275, modest 192 px gain, no runtime layer compositor). C's F2 (rim only on bevels), F4 (faint lamp pool) and F6 stay open. (S070)

## T627 entry conditions
Wire marker, effect and frame orders of the table into `AttentionMarkerView`, `SlotGridView` and the effect path (only the indicator uses it today); replace `MeshSet[0]` and the Miner node contract by a per-machine-type mapping; retire the DevTools `C1SortTable` copy; add the mesh branch to the world views and give the lamp pool the real depot, selection and camera-centre inputs. (S070)

See [directions and measurement plan](./f007-directions-and-measurement-plan.md), [direction briefs](./f007-batch-5-direction-briefs.md), [look profile and layout](./f007-batch-1-look-profile-and-layout.md), [plan overview](./f007-plan-overview.md).

> Follow-up: the T627 entry conditions above were worked in [batch 7](./f007-batch-7-remaining-machines.md) (per-machine mesh mapping done; world wiring moved to T628). (S071)

> Follow-up: G2 (lit floor) was wired into the real C world and measured on the workstation in [batch 8](./f007-batch-8-environments-and-world-integration.md) (1.572 ms lit against 1.588 ms unlit, within noise); the Pixel GPU cost stays an owner device step. (S072)
