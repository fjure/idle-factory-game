---
title: F007 batch 8 site environments and world integration (A, B, C)
type: decision
sources: [S072, S073]
updated: 2026-12-11
---

# F007 batch 8: site environments and world integration for directions A, B and C

Batch 8 merged T619 #820 (PR #880, main 10f4f289), T623 #822 (PR #881, 908342bd) and T628 #824 (PR #882, 15e15928), each QA PASS on the exact merged commit. Evidence is workstation evidence; Pixel steps stay with the owner. Records: `reviews/directions/A.md` section 9, `B.md` section 20, `C.md` section 19, `contracts/look-profile.md` and the `reviews/checkpoint-2/device-report.md` addendum. Entry conditions came from [batch 7](./f007-batch-7-remaining-machines.md). (S072)

## Site environment seam
- `SiteEnvironmentPlan.Build(layout, stage, tier, SiteArtSet)` with `SiteArtSet.A`, `B`, `C`; `LookProfileWorldViews.Apply(LookProfile, catalog)` applies it. (S072)
- `LookProfile` has a serialized `ownsSiteEnvironment` flag tied to a site family (`IsSiteFamily`, `ForFamily`), checked both ways and failing closed. A site-owning profile with a null `SiteArtSet` throws (`Configure(catalog, null)` gives `ArgumentNullException`, `Apply` gives `ArgumentException`); `Configure(catalog)` and the 3-argument `Apply` are explicit A shortcuts. (S072)
- **F2 (tasks.md:454) is closed for all three looks.** A and B bypass the F006 deck tile through the site-owned path (`FactoryDeckView` draws no tile, no pitch error, proven by tests); C sits on the F006 lattice (70x54), so its `CellSize` equals the layout pitch. (S072)
- **`running` from the read-model cue row** now drives `LayeredMachineView` (B) and `MeshMachineView` (C): stopped means frame 0 or a still pose, lamps and emissive 0, tested through the real `SlotGridView` path (closes the batch 7 carry-over). (S072)
- **Import rule:** `F007SpriteImportPostprocessor.TiledEnvironmentFolders` (Floor, Boundary, Infrastructure, Background) get full-rect meshes; Slots, Marks, Deposits and Effects keep tight meshes. C imports at PPU 96. (S072)

## C world wiring (T628)
- Sort orders come from `SortOrderTable` (`C1SortTable` forwards to `ForPrototypeC()`; `MeshLookSettings` rejects `rowStride < 4`); `LookProfile.MeshSet` is derived from `meshMachines`, retiring the duplication. `MeshPrefabFor` fails closed (logs `world.mesh.unmapped` once). The depot draws one of four meshes by `DepotFillState`; the lamp pool is fed by the real world. (S072)
- **Renderer hook refusal:** `LookRendererHook` (runtime) and `DevLookRendererRegistration` (`IDLEFACTORY_DEV`). When the hook is absent, `Apply` refuses a mesh profile, logs `lookprofile.renderer.unavailable` and hides the world views until the next successful `Apply`; the Universal renderer is allowed only on prototype profiles. This extends the platform-state rule of [batch 6](./f007-batch-6-first-machines.md). (S072)
- Hygiene: `MeshMachineWorld.Dispose` destroys the lamp-pool host; `SpriteMaterialPolicy.Explicit` is reset in every `Apply`, in a `SubsystemRegistration` hook and in test teardowns. (S072)

## Measurements
- Smelter SetPass in the real C world (editor): empty 6, one Smelter 8, twelve Smelters 8, so no growth (closes T627 F2). (S072)
- **G2 lit floor, workstation:** 12 Miners, 1.572 ms lit against 1.588 ms unlit, within noise. The Pixel GPU cost is not re-measured (T625 synthetic +0.31 ms); the owner protocol is in `C.md` 19.2(d). B has no lit floor. G2 is therefore workstation-closed and device-open. (S072)

## Lessons
- **Scale on drawMode:** Unity rewrites a `SpriteRenderer`'s scale when `drawMode` leaves Tiled or Sliced (5.83x4.5 tiled became scale (2,2) after Simple), which caused the C lit-floor chunk seams (step 45.9 down to 1.64 of 255). Pooled renderers reset `localScale` after the setters. (S072)
- **Sky seams:** tiled sky pieces showed 1 px dark seams; C draws each as one Sliced quad overlapped by 0.1 u. A seam test must check vertical as well as horizontal neighbour steps (the first test missed a 22/255 join); chunk-boundary and sky-join tests still lack a negative control. (S072)
- **Value-step rule** (from the T623 review, applied to C): deck/ground at least 1.25, wall face/ground at least 1.3, wall top/sky at least 1.3, skyline foot/ground at least 1.3, pinned by art-pipeline pytest. B measured 1.36, 1.65, 1.81, 1.47 in engine; C art 1.438, 1.534, 1.937, 1.388, and C engine wall/ground about 1.27 (Art Director accepted). (S072)
- **Process:** reviewers must open each capture they cite (a parent pixel check found the last sky seam); a review commit must not edit hashed sources (T619 left 10 A provenance hashes stale, refreshed in T623); `maqa-merge.ps1` needs a full 40-character SHA in the `qa-pass` marker and does not release `gpu`. See `docs/agents/workstation-pitfalls.md`. (S072)

## Owner decision pending (M2, T639)
The run camera (`RunCameraFraming.FrameContent`) frames only `layout.Bounds`, about 41 % of the site height, so the sky, gantry and front kerb are cropped in play for A, B and C. Recorded in `C.md` 19.5, `A.md` section 9 and `B.md` section 20; the owner decides the framing. (S072)

## Accepted deviations and carried items
- **Reported to the owner:** B has no corner posts and narrow side walls, rectangular slot plates, a stage-independent depot, resampled A effects and faint ground banding; A depot art overhangs the kerb by about 0.9 u and the skyline sheds (the owner may ask lower); the ghost preview draws nothing in mesh mode; the C mesh path is covered by editor tests only. (S072)
- **To device:** C T626 F2, F4, F6 and T627 F5, F8. Depot touch target and keep-out go to T634. (S072)
- **Open follow-ups:** widen or median-of-N the `F007CLitFloorTests` flake; negative controls for the seam tests; native B effects; S9 finish-tier settings injection (scene field); packed-page ASTC report; trunks at dense pitch; markers and badges under A. Known flakes: `DisplayPreferencesV2Tests.ManyConsecutiveRealSavesAllSucceedAndTheLastOneWins`, one `W001PerformanceTests` timeout. (S072)
- **Final QA counts:** T619 Edit 3547, Play 3747 of 3748 (lit-floor flake), player 94; T623 3568, 3758, 103; T628 3581, 3778, 110; DevTools 127 each; art-pipeline 721, 752, 786; release check 0 findings each time. (S072)

See [batch 7](./f007-batch-7-remaining-machines.md), [batch 6](./f007-batch-6-first-machines.md), [look profile and layout](./f007-batch-1-look-profile-and-layout.md), [directions and measurement plan](./f007-directions-and-measurement-plan.md).

> Follow-up: batch 9 put all three looks into the real game and measured them (M2); see [batch 9 evidence](./f007-batch-9-m2-evidence.md). The run-camera framing question above is still a visible defect in the Play-Tester report (B crops the factory at 1080x2400). (S073)
