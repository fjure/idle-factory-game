---
title: F007 batch B1 art pipeline v2 and release isolation
type: component
sources: [S065]
updated: 2026-11-28
---

# F007 B1: art pipeline v2 (T613) and capture/release tooling (T615)

See also [art production pipeline](./art-production-pipeline.md) and [look profile and layout](./f007-batch-1-look-profile-and-layout.md). (S065)

## T613 art pipeline v2 (#809, PR #837, merged at 0633eb26)
- QA FAIL round 1 on 41fa0fda: the mesh-export route (Blender, CLI subcommand, sidecar) and the per-family Sprite Atlas v2 existed only as library helpers. Round 2 added the Blender GLB `mesh-export` CLI with sidecar, checks, report and provenance, and `F007SpriteAtlasSettings.CreateFamilyAtlas`; QA PASS 13/13. Lesson: a contract route must be invocable end to end, not only unit-tested helpers. (S065)
- Remaining warnings: `pivotTolerance` provisional at 0.025, mesh route proven only on the procedural reference, silhouette IoU unwired until T617-T619, `CreateFamilyAtlas` not yet called by a build step. (S065)
- Art Director N1-N6 (APPROVE_WITH_CONDITIONS): retune dusk split after WB v0.3 (T607); README says rig-v3 is not Art Bible v1 conformant until T639; record the AgX one-asset comparison (T615/M2); record the C 128 PPU / Bilinear / mips-off shimmer question (T614/T617); reference fixture was clipped and is re-goldened with `check_not_clipped`; extend the prompt denylist before prompt-based generation (T615/T639). (S065)
- Tests at merge: art pipeline 508, EditMode 3227. (S065)

## T615 capture matrix, sheets and release isolation (#811, PR #841, commit 820c01a6)
- Delivers the capture matrix driver, `make_sheets.py` with pytest, `PrototypeReferenceGuardTests`, and release isolation in `check-release-build.ps1`, which reads BuildReport packedAssets by path and GUID through `F007BuildReportExport`. Release APK and Windows player pass with 0 findings; a dev control containing the holder scene fails the same check. (S065)
- Shader variant baselines per API, pinned and bounded at 490: GLES3x 356, Vulkan 352, D3D11 329, D3D12 329. Only GLES3 356 matches earlier F004 evidence. A release gate must pass `-BuildReport -RequireVariantCount` for the bound to be enforced. (S065)
- N1 from T609: `CoreGameFoundationBootstrap` has a serialized `shippedLookProfile` pointing at `Art/F007/Profiles/F006.asset`; null fails closed with `presentation.lookprofile.missing`, and `CreateF006()` leaves the start-up path. The scene change is one line through Unity tooling. (S065)
- Warning: the C# path for non-F006 captures is exercised end to end only once prototype profiles exist (T617 onward). (S065)
