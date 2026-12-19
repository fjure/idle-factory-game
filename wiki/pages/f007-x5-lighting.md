---
title: F007 X5 lighting experiment
type: component
sources: [S075]
updated: 2026-12-19
---

# F007 X5 lighting experiment

The X4 DevTools scene isolates alternatives to the [earlier rendering directions](./f007-directions-and-measurement-plan.md). The first Pixel segment measured 6.31 and 6.39 ms of GPU work per 16.67 ms interval at two machines. Removing shadows and additional lights still left 3.78 and 3.81 ms against 3.5 ms. This motivated a separate material experiment. (S075)

R1 packs surface detail and emission into two texture reads. R2 replaces point lights with clipped floor and wall quads plus a warm lift on machine tops. R3 compares fitted hard shadows against soft contact quads. Neither contact nor top light reproduces directional light on machine sides. Evaluate window glow, grounding and wall clipping at phone scale before selecting a candidate. (S075)

Use the configuration echoed by the player to identify controls. All 50 first-segment runs had full animation. Whole-frame allocation averages cannot establish animation cost. Keep screenshot capture after the sampling window and diagnose allocations separately from scoring. A fresh owner time window and all three leases are required for each Pixel segment. (S075)
