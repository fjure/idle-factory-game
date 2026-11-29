---
title: F007 batch B1 indicators and build-out stages
type: decision
sources: [S065, S067]
updated: 2026-11-29
---

# F007 B1: MachineIndicatorView (T611) and build-out stages (T612)

See also [look profile and layout](./f007-batch-1-look-profile-and-layout.md) and [gates and owner decisions](./f007-batch-1-gates-and-owner-decisions.md). (S065)

## T611 indicator view (#807, PR #839, commit 25ce74ba)
- Delivers the plated glyph family on the scripted route (five state glyphs plus the upgrade glyph; "six" in the contract means six sprites, not six states, now corrected), `MachineIndicatorView`, per-look `CueAnchors` derived from layout pitch, and per-look `KeepOutOf` so F006 stays bit-identical. (S065)
- T610 F3 carry-over: at the dense 46 px pitch the F006 markers M1/M2 and upgrade marker sit outside their own cell; `IndicatorAnchorTests` checks marker and badge extents against own and neighbour cells. (S065)
- UI/UX and Art Director: APPROVE_WITH_CONDITIONS, C1-C5. C1: plate salience (26 px plates, about 128 % of the F006 badge area, also two plates per body) is measured at the M2 Art Director review; the lower-salience claim is unsupported until then. C2: hourglass thin pixels (6.9 %), waive or thicken to 2 px; the bound applies to apex tips only. C3: `cue_ok` is reserved in Art Bible v1 but used by the upgrade plate; amend at T639. C4: add the up/down arrow pair, grayscale and static, to the SC-008 trial. C5: fill `reviewedBy` in provenance. (S065)
- Not yet wired into a scene; wiring belongs to T617, T621 and T625. Tests: IndicatorAnchorTests 38, IndicatorGlyphSizeTests 10, EditMode 3266, PlayMode 3658. (S065)

## T612 build-out stages and finish tiers (#808, PR #840, commit 86022624)
> ⚠ conflict: S065 says stages 0-2 at levels 10/25; S067 (OD7-16, T646) says four looks, stages 0-3 at 10/25/50. S067 is current; see [B3 four build-out looks](./f007-batch-3-four-buildout-looks.md). The 25-vs-50 recommendation below is resolved by that decision.

- `MachineBuildOutStages` (levels 10/25, stages 0-2) and `FacilityFinishTiers` (prestige 1/3/6, tiers 0-3) are pure functions over existing state; the thresholds are existing speed milestones and the persisted `PermanentState.PrestigeCount`. No reward, currency, unlock or save field. (S065)
- Owner decision 2026-11-28 "follow Unity best practice": tuning lives in ScriptableObject settings assets in `Art/F007/Settings/`, with both SO types in the `JsonContentAuthorityTests` exemption list. `TheShippedAssetLoadsAndEqualsTheDefault` guards the asset. (S065)
- Game Systems review (APPROVE_WITH_CONDITIONS) corrected the worker's costs: engine uses `ceil(prev x 1.18)`; reaching level 10 costs 49 (Smelter) to 354 (Assembler), level 25 costs 611 to 4,260, level 50 38k to 267k; prestige needs 10M x 1.1^n (10M, 12.1M, 16.1M for the 1st, 3rd, 6th). Recommendation: keep 25 as the early payoff, though 50 mirrors speedPpm better (one-value asset change). (S065)
- The worker's own cost figures (level 10 about 93-133) were superseded by the Game Systems numbers above. (S065)
