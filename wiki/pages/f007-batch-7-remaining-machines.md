---
title: F007 batch 7 remaining machines (A, B, C), glyph placement and Art Director lessons
type: decision
sources: [S071, S072]
updated: 2026-12-03
---

# F007 batch 7: remaining machines for directions A, B and C

Batch 7 merged T618 #819 (PR #876, 6323862d), T622 #821 (PR #877, c361141e) and T627 #823 (PR #878, 9ac8d611). Before it, T648 (lit C clay, `182fdbd0`) and T649 (LF mesh export, `e8dfa564`), merged ahead of the batch, were folded into this close because their hooks had not run. All evidence is workstation evidence; nothing ran on the Pixel yet (T642). Entry conditions came from [batch 6](./f007-batch-6-first-machines.md). (S071)

## T648 and T649 (pre-batch)
- **T648:** `F007CClay.shader` and `.mat` now give a neutral, untextured, **lit** clay (key light Lambert plus scene ambient; still no ramp, rim, emissive, lamps or shadow), because checkpoint-2 finding 1 showed one flat grey value (127,127,127) that made the model-versus-render tag (owner Q10) unjudgeable. A DevTools shading test (`ClayShading`) and the Miner render test fail on a single-value silhouette. (S071)
- **Drift later found:** the builder used clay grey 0.5 while the `.mat` held 0.75; T627 aligned the builder to 0.75. Keep builder constants and `.mat` values in one place. (S071)
- **T649:** `.gitattributes` stores `*.json` and `*.py` as LF, but the headless Blender exporter wrote sidecars in Windows text mode (CRLF) and T626 hashed CRLF bytes, so three art-pipeline tests failed on a fresh checkout. `mesh_export.py` now writes LF and a guard test checks LF hashes and writers. (S071)

## What the batch delivered
| Task | Direction | Added |
|------|-----------|-------|
| T618 | A | Smelter, Press, Assembler, Depot EMPTY/LOW/HIGH/FULL, Miner stage 1, finish tier 1 under `art-source/f007/prototype/A/machines/` |
| T622 | B | same set; B glyph on the body; dev-only 192 px side-by-side |
| T627 | C | same set; per-machine mesh mapping; C glyph; Press glyph exception |
(S071)

## Checkpoint-2 findings 2 and 3, addressed for A, B and C
- **Finding 2, run loops animate while stopped:** `LayeredMachineView.Advance(ms, reducedMotion, running)` and `MeshMachineView.Advance(ms, reduced, running)` hold frame 0 (or a still pose) when `running` is false. **Carry-over:** T619, T620 and T628 must pass `running` from the read model. (S071)
- **Finding 3, glyph placement:** the upgrade glyph centre is profile data: `CueAnchors.WithUpgradeGlyphCentrePixels` and `LookProfile.ConfigureUpgradeGlyphCentre`; A (-8,-7) F006 px (`pixel_a.py UPGRADE_ANCHOR`), B (-8,-8), C (14,3). Overlap with moving parts is tested per direction: B new families 0 px under the plate (the T621 B Miner keeps about 13 %, condition F4); C at most 4 % per machine except the Press (a named exception, at most 10 %). `FactoryWorldLayout.CueAnchors` stays pitch-only. (S071)
- **Still open:** the B lit-floor re-measure stays in T623; T628 owns C world wiring (marker, slot and effect order, the world-view mesh branch, lamp-pool inputs, machine-definition-to-mesh-key mapping, a Depot `IndicatorAnchor` node on the mesh, retiring the `MeshSet` duplication). (S071)

## C per-machine mesh mapping
`LookProfile.MeshMachines` and `MeshPrefabFor` replace `MeshSet[0]`, so each machine type resolves its own mesh prefab and a missing entry is an error (fail closed, as in the [look-profile seam](./f007-batch-1-look-profile-and-layout.md)). (S071)

## F007-A key convention
A content keys pair a new key with the F003 base key it replaces, for example `F007-A-MACHINE-SMELTER-STILL` against `F003-MACHINE-SMELTER`, set in `pipeline_a_machines.py`. Every A machine key must resolve in `LookProfileResolutionTests`; a missing key never falls back to another profile's art. (S071)

## Art Director reviews and the lessons that apply to every direction
- **T618 first review rejected the Smelter** (no amber mouth, a 4-frame loop, a grey plume, pale brick); remediation gave an amber heat cue, eight distinct frames and a darker brick ramp, then APPROVE_WITH_CONDITIONS. (S071)
- **T622 conditions, carried to the owner checkpoint:** F1 Smelter glow near-white; F2 Depot HIGH versus FULL ambiguous; F3 indicator ring contrast worst 2.27:1; F4 Miner glyph about 13 % over the carriage sweep; F5 the 192 px comparison image is imported at PPU 128 and drawn at 2/3 scale. (S071)
- **T627 carried items:** F2 SetPass re-check in T628; T626 F2, F4, F6 still open; F5 tier 1 is a finish only; F7 Press poses; F8 Depot evidence. (S071)
- **Rules for any direction:** a hot smelter must read amber; a loop needs enough distinct frames; Depot FULL needs its own cue (for example overspill); the glyph stays off moving sweeps; the indicator ring needs 3:1 contrast. (S071)

## Workflow pitfalls
- **Review commit order:** the Art Director `reviewedBy` goes in its own commit via the driver's `--review-only` mode, after the remediation commit, because any driver edit changes every provenance source hash. (S071)
- **Test cost:** `scripts/test-unity.ps1` runs the art-pipeline pytest first (about 4 minutes) and a failing art test aborts the Unity run; the full PlayMode suite needs `-TimeoutSeconds` above 900 (about 22 minutes). (S071)
- **Pixel order:** the Unity pixel array is bottom-up; flip it before a Python IoU comparison. (S071)
- **Noise:** the UI Toolkit folder and `ProjectSettings` noise appear after every Unity run; clean before committing. (S071)

See [batch 6](./f007-batch-6-first-machines.md), [direction briefs](./f007-batch-5-direction-briefs.md), [directions and measurement plan](./f007-directions-and-measurement-plan.md), [indicators and build-out](./f007-batch-1-indicators-and-buildout.md).

> Follow-up: T619, T623 and T628 (batch 8) closed the carry-overs: `running` now comes from the read model for B and C, T628 wired the C world (mesh mapping, sort orders, lamp pool, depot mesh), and the B lit-floor re-measure moved to T628 because B has no lit floor. See [batch 8](./f007-batch-8-environments-and-world-integration.md). (S072)
