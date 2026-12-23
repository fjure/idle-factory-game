---
title: F007 finale, the 3D look in production (T701-T711)
type: decision
sources: [S075]
updated: 2026-12-23
---

# F007 finale: the 3D look in production (T701-T711)

Follows [batch 10 direction decision](./f007-batch-10-m3-direction-decision.md). PR 914; state 2026-12-23: implemented, tested, reviewed by agents; the look and the five additions are accepted in principle, measured on the Pixel 11 Pro with development builds. The owner released F007 on 2026-12-23. Not done and not claimed: human trials, the p99 method, the signatures under the three rule documents, weaker phones, a release build on the phone. (S075)

## What the game shows now
- Four 3D machines with four build-out stages (base, 10, 25, 50), a 3D depot and bundled copper mains, on turned ground pads at all 12 locations. Row pitch 3.6, x pitch unchanged. (S075)
- Reference: `mockups/m5-stages/stufen-D.jpg`. View 152 degrees, tilt 38. Colours are regraded on import (`F007BakedTextureGrade`), the baked files stay as Blender wrote them. (S075)
- Mains end at the depot; a branch joins one built machine to a main, never two machines (FR-024 as amended, sign-off pending in T669). (S075)
- Five additions ordered on 2026-12-23, the owner can refuse single ones (the stage moment draws with the steam mesh, so removing the steam keeps `F007VapourView`): Press signs at the upper left, 6 pt between two depot warnings, a 0.9 s moment at level 10/25/50, steam and glow on working Smelters, pallets and crates by store fill. (S075)
- Steam, glow, dust and stage light of the whole site are one mesh with one material and at most 128 quads (`F007VapourView`), colour in the vertices, no texture. A new soft effect goes in there and costs no further draw. (S075)
- Moved out of F007 by the owner: finish tiers, more decoration, elaborate particles beyond these additions, more variants, more decorative motion, calmer warnings for material shortage and all UI work (F008). (S075)

## Rules that hold
- A tap is tested against a small baked outline of the drawn machine, front machines first; signs win over outlines; free floor falls back to the cell. Test on the rendered picture, not on boxes. (S075)
- Signs stand on the pad rim with a fixed lower edge and grow upward. Centring them made them cover the next row at small zoom. A sign that is large against the machines (tablet, small phone) also moves inward, or it reaches the tap shape of the next pad. A machine that works on its right rim (Smelter: ladle, fire door) or fills the front of its pad (Press) has its signs on the left, higher; on the Press they stack; signs of different machines keep 10 pt. Only the arrow of the upgrade sign is bright (owner 2026-12-22). (S075)
- `Screen.SetResolution` does nothing in the editor. A Play Mode test that needs a screen shape uses `ScreenShape.Set` (it proves the size) and `ApplyDeviceProfile` (sign size depends on pixel density), and restores both. (S075)
- A turning part needs an axis check, not only a "it moves" check: the miner's wheel tumbled round the vertical axis for weeks. `EveryWheelTurnsRoundItsOwnAxle` compares its box at several angles. (S075)
- A sign's minimum time counts from the end of the problem. Counting from its first appearance still blinks for machines that wait briefly in every cycle. (S075)
- Identical machines start 7.69 s of clock apart per location, without saved data. (S075)
- Textures: colour 1024, mask 512, ASTC 6x6, tested in `F007MachineAssetsTests`. (S075)

## Phone figures (Pixel 11 Pro, 2026-12-23, `reviews/performance-final.md`)
- GPU mean 3.16 to 3.29 ms after three savings nobody sees (ground under the floor, six sines per floor pixel, an empty shadow map); 3.9 ms before. Steam and glow cost 0.03 to 0.05 ms. Measure by switching parts off before removing an effect. (S075)
- Owner's provisional memory budget: goal +40 MB over the F006 look, up to +60 MB tolerable if explainable, without growth and without drawbacks for supported devices. Measured: +51 MB, 33 MB of it graphics memory, about 18 MB unexplained, no growth in ten minutes; cold start 3.2 to 3.7 s. Compare PSS only within one session and with a build that never loads the new look: the same look read 472 MB at noon and 496 MB in the evening. A start of a minute or more in `w007d-run.ps1` means that the screen was off (event log: `wm_pause_activity ... sleep`), not that the game was slow. (S075)
- Owner's graded limit for the GPU mean: 3.5 ms goal, up to 4.5 ms acceptable, above that investigate. (S075)
- A p99 taken in fixed 16.7 ms slices can count two frames as one; `gpu-per-frame.py` joins work periods into frames. The new method is not accepted by the owner yet, so give both. (S075)
- More than half of the extra power is the display, because the picture is brighter. (S075)

## Pitfalls
- A calculation in `half` can look right on Windows and on the Pixel and still draw hard, jagged patches with the shaders of the Android target in the editor (floor wave, fixed with `float`). Run render tests once with `-buildTarget Android` after a shader change and look at the picture. (S075)
- A picture test for people needs its answer key checked against the picture itself, not against a list written at another moment: three keys were wrong because the store filled up in between. (S075)
- The release check compares shader variants with a fixed baseline. A new shader raises it: list the new variants by name first, then change the baseline in `scripts/check-release-build.ps1`; the budget of 490 stays. (S075)
- A clip built from slowly saved screenshots plays at a false speed and fakes flicker. Record real time stamps. (S075)
- Large-text pictures need the text scale set again in every frame; the system-scale probe resets it. (S075)
- Deck chunks need a small overlap and opaque tile edges, or hairlines show once the joints are gone. (S075)
- `run_tests` over MCP can lose a full EditMode run to a domain reload; use `scripts/test-unity.ps1` for full suites. (S075)
- `taskkill` without `/F` does not close a Unity editor; a leftover editor makes a CLI run fail on the project lock. (S075)
- Tests in this assembly play the phone: another window in front suspends the run, and the HUD says "The factory is not available right now". A windowed picture or measuring session uses `LifecyclePlatform.Override(false)`. Pin the density with `ScreenShape.ApplyDensity`: the shell measures the PC again every now and then and shrinks signs and buttons. (S075)
- In a windowed editor the frame counters can include the game view: triangles and material switches double. Compare the triangle count before believing a jump, or measure without a window. (S075)
- The full Play Mode suite takes about 17 minutes on this PC; `scripts/test-unity.ps1` stops at 900 s unless `-TimeoutSeconds 3000` is given. (S075)
