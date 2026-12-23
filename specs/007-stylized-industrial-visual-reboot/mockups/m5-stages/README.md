# Build-out stages of the 3D machines: mockups for the owner (FR-027a)

Status: **the owner chose a mix of B and C (2026-12-22).** `stufen-D.jpg` shows it and **is approved** (owner, 2026-12-22: "Ja, so bauen"). It is the reference for the stage assets of all four machines.

The machines are the shipped X4 / R3-blob Miner and Smelter in the "soft" look; stage 0 is the machine the game shows today. The parts follow the D2 stage table (`../d2/D2-concept.md`, section 2, on the F007-X branch).

| File | Direction |
|---|---|
| `stufen-A.jpg` | A, add-ons: the machine keeps its size, every stage adds parts around it |
| `stufen-B.jpg` | B, grows: the same parts, and the machine itself gets taller and heavier |
| `stufen-C.jpg` | C, rebuilt: from stage 2 the machine has a new main body |
| `stufen-D.jpg` | B and C mixed: the machine gets taller at every stage, and has the new main body from stage 2 |
| `stufen-D-2.jpg` | The same direction applied to the Press and the Assembler (agent design after the approval, shown to the owner 2026-12-22; reworked the same day because the first version hid the machine in the row behind and made the Assembler look like the Press) |
| `im-spiel.jpg` | The built stages in the real game scene (capture of `F007MachineStageTests`) |

The facility finish tier (FR-027c) is not shown either.

Provenance: project-authored geometry, rendered with Blender 5.2.1 LTS by `tools/stages_blender.py` (it loads `mockups/x4/tools/x4_blender.py` from the F007-X branch through `X4_TOOL`), composed by `tools/make_sheets.py`.
