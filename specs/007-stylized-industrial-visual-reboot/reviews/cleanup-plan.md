# F007 cleanup plan for the rejected looks (T637, ARCH-12)

Written by the parent on 2026-12-11, after the T636 decision (`reviews/direction-decision.md`). The decision chose "Revise R1": C's meshes, light, motion and renderer, recoloured with A's per-material palette. B is rejected. A and C are not taken forward on their own, but each is a parent of R1.

This record plans the cleanup. The cleanup itself is task T666 (`tasks.md`, Phase 7), and it runs only after the owner's look at R1 on the Pixel (T665). Until then, A stays buildable in the dev build, because a rejected R1 would fall back to "A as is" or to an R2 round (`direction-brief.md` §2.5), and both need A's assets.

## 1. Order and gate

1. T653 to T664 build and measure R1 on the `F007-C` profile. A and B stay untouched.
2. T665: the owner looks at R1 on the Pixel and confirms or rejects it.
3. On "confirm": T666 runs this plan. On "reject": T666 is closed as not needed, and the parent opens T640 (revise loop) with the owner.
4. After T666, `scripts/check-release-build.ps1` runs on the release APK and the Windows build, with the dev-build positive control (research R07). The variant count is reported.

## 2. Inventory and disposition

Verified on `docs/007-t637-cleanup-plan` (tip of `docs/007-t636-direction-decision`, 2026-12-11).

### 2.1 Removed (B, and A apart from its palette)

| Item | Paths | Notes |
|---|---|---|
| B prototype art | `Assets/IdleFactory/Art/F007/Prototype/B/` (incl. `Ppu192/`), `art-source/f007/prototype/B/` | Rejected in T644 and T636. |
| A prototype art | `Assets/IdleFactory/Art/F007/Prototype/A/`, `art-source/f007/prototype/A/` **except** `palette-f007-a.json` | The palette is R1's colour source. T655 (done) keeps a byte-equal copy at `art-source/f007/prototype/C/r1/palette-f007-a.json`, which the R1 ramp script reads; `art-source/f007/prototype/C/r1/manifest.json` records its sha256, and the pytest `test_f007_c_r1_ramps.py` checks the copy against A's original while A exists. T666 may therefore delete the whole A folder, palette included, and checks that the copy is still byte-identical to the recorded hash. |
| Profiles | `Assets/IdleFactory/Art/F007/Profiles/F007-A.asset`, `F007-B.asset` | Removal through Unity tooling. `LookProfileHolder` registrations in `DevTools/Scenes/F007LookProfiles.unity` change through Unity tooling. |
| Profile code paths | `LookProfile.cs` ids `PrototypeAId`, `PrototypeBId`; A and B branches in `LookProfileWorldViews.cs`, `SiteArtSet.cs`, `SiteEnvironmentPlan.cs`, `SiteEnvironmentView.cs`, `FactoryDeckView.cs`, `DepotLinkView.cs`, `WorldCompositionSettings.cs`, `FirstMachineShowcaseModel.cs`, `CoreGameFoundationBootstrap.cs` | Only the A and B branches go. The `F006` and `F007-C` paths stay unchanged. |
| Editor integration | `Assets/IdleFactory/Editor/Art/F007AArtIntegration.cs`, `F007BArtIntegration.cs`; A and B entries in `F007FirstMachineLayouts.cs`, `DevTools/Editor/F007FirstMachineShowcaseAssets.cs`, `DevTools/FirstMachineShowcase.cs` | |
| Per-profile tests of A and B | Edit Mode `F007AEnvironmentTests`, `F007AFirstMachineTests`, `F007AMachinesTests`, `F007BEnvironmentTests`, `F007BFirstMachineTests`, `F007BMachinesTests`; Play Mode `F007ASiteWorldTests`, `F007AWorldCaptureTests`, `F007AWorldWiringTests`, `F007BSiteWorldTests`, `F007BWorldCaptureTests`; the A and B legs of `LookParityRig`, `LookProfileDeterminismParityTests`, `LookProfileUnderTest` and the DevTools showcase tests | Every removed test id gets a row in `reviews/rebaseline-map.md` with reason "look rejected at M3 (T636)". `tools/test-ids/compare_test_ids.py` must pass. |
| Pipeline tests and routes | `tools/art-pipeline/tests/test_f007_a_*.py`, `test_f007_b_*.py`; A and B cases in `test_render_hd.py` and `art_pipeline/provenance.py` | `scripts/test-art-pipeline.ps1` exit 0 afterwards. |
| Perf scripts | A and B legs in `scripts/f007-t632/w007d-run.ps1`, `w007d-win.ps1` | The M2 evidence in `reviews/performance-m2.md` stays as history. |
| Test runner | A and B profile values in `scripts/test-unity.ps1` (T652 profile parameter) | |
| Test-player build inputs | A and B scenes or assets in the Windows test-player build list, if any | Checked with the build log. |

### 2.2 Kept

| Item | Reason |
|---|---|
| `F006` profile and all F006 assets | Shipped default until M5 families replace them (FR-035a). |
| `F007-C` profile, `Art/F007/Prototype/C/`, `art-source/f007/prototype/C/` | R1 is built on them (T655 to T660). M5 (T673) moves the approved R1 assets to production paths. |
| `DevTools/Rendering/F007C_UniversalURP.asset`, `F007C_UniversalRenderer.asset` | The R1 renderer. T671 decides how the Universal Renderer reaches the release build (brief §4.1 "Renderer"). |
| `F007CSpike.unity`, the C spike rig and its tests | Kept until T671. T671 removes the spike scene and rig once the production renderer path exists, and records the removal in `rebaseline-map.md`. |
| `F007LookProfiles.unity`, `DevLookProfileSource`, the look switch | Still used to compare F006 against R1 in M4 and M5. Removed or reduced at M6 close (T688). |
| `Art/F007/Prototype/Indicators/`, `art-source/f007/prototype/indicators/` | Replaced by the v2 indicator in T656; removed then, not here. |
| `Art/F007/Settings/` (build-out stages, finish tiers) | Look-independent presentation data. |
| The comparison evidence under `reviews/` (captures, sheets, sidecars) | Decision evidence (SC-013). Never deleted. |

### 2.3 Open item found while planning

- `data-model.md` line 124 already says "the 8 visual FR-037 dimensions". The carried nit "RubricScore dimension count (10 → 8)" from brief §3.6 is therefore done; T688 only confirms it.

## 3. Verification for T666

- `scripts/test-unity.ps1` Edit Mode and Play Mode with the same pass set minus the mapped removals; `-DevTools` with a count above 0; `-StandaloneWindowsPlayer` once.
- `tools/test-ids/compare_test_ids.py` against `origin/main` with the updated `rebaseline-map.md`.
- `powershell -NoProfile -File scripts/test-art-pipeline.ps1` exit 0.
- `scripts/check-release-build.ps1` on the release APK and the Windows build, plus the dev-build positive control. 490 variants or the reported new count.
- `scripts/check-settings-noise.ps1 -Commit <sha>`.
- `git grep -n "PrototypeAId\|PrototypeBId\|F007-A\|F007-B\|Prototype/A\|Prototype/B"` returns only history records under `specs/` and `wiki/`.
- Software Architect review (Medium) and QA PASS.
