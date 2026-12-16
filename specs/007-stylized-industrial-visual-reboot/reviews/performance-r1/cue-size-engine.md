# R1 cue plate size in engine (#904, requested by the coordinator during T664)

Label: **measured, editor** (Unity 6000.6.0f1 Editor Play Mode, D3D12, real scene `CoreGameFoundation.unity`, profile F007-C, W005-L checkpoint, shipped `MachineIndicatorView.UseFixedScreenSize` path). Measurement only; no production change.

Test: `Assets/IdleFactory/Tests/DevTools/T664R1MeasureTests.cs`, `CueSizeInEngine` (4 cases; run log `test-results/t664/unity.log`, result XML 12/12 passed with the other T664 tests). Raw: `editor/cue-<class>-t<text>.json`, sprite dumps `editor/cue-sprite-*.png`.

Method. The plate is a 26 x 26 px sprite. Its on-screen size is `sprite.bounds.size.x x view.IndicatorWorldScale (state plates) or view.UpgradeWorldScale (chevron) x bootstrap.CurrentPixelsPerCell` (points per world unit; the same `PixelsPerPoint` the shell panel uses, 420 dpi to 2.63 px/pt on emuP, 320 dpi on phoneP-card). The rects of the shown `SpriteRenderer`s (`renderer.bounds` x points per world unit) agree with it (24.00 and 18.72 pt). Fill, outline and glyph come from the sprite's own pixels (alpha at least 128; outline colour sampled at the plate's left edge; fill = pixels that differ from the outline colour; glyph = pixels inside the fill that differ from the fill colour by more than 60 summed channels), times pt per sprite pixel. The fill/glyph split is a heuristic on 26 px art (plus or minus 1 px = 0.9 pt); the outer size is exact.

Classes: emuP 1080 x 2400 at 420 dpi, phoneP-card 720 x 1280 at 320 dpi with the machine card open (slot 0); text 100 % and 200 %; each at the fit zoom and the capped zoom 2.0.

| Cue | Plate + outline (pt) | Plate fill (pt) | Glyph (pt, w x h px) | >= 24 pt (plate+outline) | >= 24 pt (fill) |
|---|---|---|---|---|---|
| waiting | 24.0 | 22.2 | 16.6 (18 x 20) | **yes (24.0)** | no (22.2) |
| missing input | 24.0 | 22.2 | 12.9 (14 x 19) | **yes (24.0)** | no (22.2) |
| storage full | 24.0 | 22.2 | 16.6 (18 x 17) | **yes (24.0)** | no (22.2) |
| paused | 24.0 | 22.2 | 12.9 (14 x 14) | **yes (24.0)** | no (22.2) |
| inactive | 24.0 | 22.2 | 14.8 (16 x 16) | **yes (24.0)** | no (22.2) |
| upgrade chevron | **18.7** | **17.3** | 13.0 (18 x 10) | **NO (18.7)** | no (17.3) |

Identical in all 4 class/text cases and at both zoom stops (the plate is held at a fixed point size; points per world unit moved 27.4 to 73.0 on emuP and 24.0 to 95.8 / 73.1 on phoneP-card, the scales moved inversely: 0.809 to 0.304 for plates, 0.631 to 0.237 for the chevron). Text scale does not change the world cue size (it scales the shell, not the world camera), so 100 % and 200 % are equal.

Reading.

- The reviewers' numbers are reproduced and explained. The state plates (red/amber and the others) measure **24.0 pt including the 1 px outline** (the sprite bounds, equal to `indicatorScreenPoints` = 24), 22.2 pt of that is the fill; the reviewers' ~23.9 pt is the outer size. #903's "24 pt" therefore holds for the outer size and not for the fill.
- The **upgrade chevron is 18.7 pt by design**: `IndicatorGlyphs.UpgradeSizeRatio` = 0.78 of the 24 pt target (`MachineIndicatorView` doc comment and `IndicatorAnchorTests` assert exactly 24 x 0.78). The reviewers' 18.6 pt (17.1 pt fill) matches 18.7 (17.3). It is below 24 pt on every class, at both text scales and at every zoom. If the 24 pt minimum (`IndicatorGlyphs.MinimumPoints`) is meant to apply to the chevron too, the ratio, not the camera path, is what has to change.
- No cue is "at least 24 pt" by its fill (22.2 pt); that depends on whether the floor counts the outline.
