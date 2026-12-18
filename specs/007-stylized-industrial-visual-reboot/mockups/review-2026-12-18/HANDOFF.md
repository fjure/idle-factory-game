# F007 handoff, 2026-12-18

The owner's review page is `index.html` in this folder (artifact "F007 Gesamtstand 18.12.", slug 9569c1ea-504b-4f22-9886-b842111d4512).

## T700 done: 1746095e
All T700 regressions are fixed. The remaining failures also fail on base (lifecycle isMobilePlatform group, plus the flaky SessionLog 200 %). Gap: the full suites last ran on 282efcb2. The UiIcon test now runs in the desktop 1280 window.

## Running at hand-off (older notes)
- **T700** (`claude/f007-t700-portrait`, w/t700):
  - The baseline run is done.
  - **Pre-existing failures:** 23 Play Mode and 3 Edit Mode, all failing on base too.
  - **Regressions from T700:** UiIcon (16) and desktop RenderParity (3).
  - **Fixes:** the test expectation for the CompactPortrait storage glyph, and regenerated desktop baselines (approved; check that the 3-column lattice is the only diff).
  - **Still to clarify:** SessionLog 390x844 at 200 % (no baseline exists) and the CLitFloor timing flake.
  - **After the fixes:** rerun the affected classes, run check-settings-noise, then remove w/t700base.
- **X4 art** (`claude/f007-x4-art` in w/slice, started from fc9770af):
  - Stage A (Blender) is committed as 2851a6aa on the X branch. Result: geometry dominates, then light, then shading style.
  - Unity is done: 0ccd63de (6/6 Play Mode tests), captures f49806d2. Recommendation: soft stylized.
  - The Pixel step is blocked: the owner said "later".

## Open owner decisions
1. Render style: refined toon, soft stylized, or stylized PBR.
2. Tighter framing for the small factory on tall phones.
3. Pixel port for the X4 measurement.
4. Push approval for: the X branch (4 commits ahead of origin), claude/f007-x3-slice (fc9770af), claude/f007-t700-portrait and claude/f007-x4-art. None of these three branches is on origin.

No art-direction approval and no full asset production until the owner accepts the X4 Unity slice.
