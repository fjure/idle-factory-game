# F007 trial packets (T630, Issue #826), phase 1: answer-free material

Built by `tools/art-pipeline/trials/f007/f007_trials.py build` from the T629 comparison evidence (`../comparison/`). Everything here is safe to hand to a namer **folder by folder**; the answer keys, the secret salt and the SC-005 region/material file live outside the repository until scoring is finished, then are released here under `keys/` (as F006 did).

| Folder | Series | Sets | Content per set |
|---|---|---|---|
| `sc003/<code>/` | SC-003 silhouette naming | 4 | 4 sheets of 10 black-on-white silhouettes (40 tiles, 10 per machine type), `TASK.md`, `ANSWER-TEMPLATE.md` |
| `sc008/<code>/` | SC-008 blind state naming | 4 | 4 tile sheets (22 tiles: grayscale, deuteranopia, protanopia, tritanopia), 8 whole frames (one-stopped and dense reduced-motion frames, each in the 4 filters), `TASK.md`, `ANSWER-TEMPLATE.md` |
| `sc005/<code>/` | SC-005 material prompts | 3 | 10 region prompts, `TASK.md`, `ANSWER-TEMPLATE.md` |

SC-009 (owner timed trial): **NOT RUN, owner decision 2026-12-08** ("Skip it"), as for F006. No timed-trial pages were built.

Blinding: set codes are opaque and differ per series; file names are numbers; PNGs carry no metadata; the F006 key-colour background is replaced by a flat neutral. `seeds.json` (next to the tool) holds only integers; all shuffles also use the salt kept with the keys. See `NAMER-PLAN.md`.
