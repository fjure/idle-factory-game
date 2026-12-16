# F007 R1 trial packets (T663, Issue #904), phase 1: answer-free material

Built by `tools/art-pipeline/trials/f007/f007_trials.py build --profile r1` from the R1 re-capture ([`../comparison-r1/`](../comparison-r1/)). Everything here is safe to hand to a namer **folder by folder**. The answer keys, the secret salt and the SC-005 region/material file live outside the repository until scoring is finished, then are released here under `keys/` (as T630 did).

| Folder | Series | Sets | Content per set |
|---|---|---|---|
| `sc003/<code>/` | SC-003 silhouette naming with a labelled reference sheet | 2 | `reference.png` (two labelled example silhouettes per machine type), 4 sheets of 10 numbered silhouettes (40 tiles, 10 per type), `TASK.md`, `ANSWER-TEMPLATE.md` |
| `sc008/<code>/` | SC-008 blind state naming | 2 | 4 tile sheets of 30 tiles (grayscale, deuteranopia, protanopia, tritanopia; six states including waiting and inactive), 8 whole frames (one-stopped and dense reduced-motion frames, each in the 4 filters), `TASK.md`, `ANSWER-TEMPLATE.md` |
| `sc005/<code>/` | SC-005 material prompts | 1 | 10 region prompts, `TASK.md`, `ANSWER-TEMPLATE.md` |

Blinding: set codes are opaque and differ per series; file names are numbers; PNGs carry no metadata; the F006 key-colour background is replaced by a flat neutral. All shuffles use fresh integer seeds (`seeds-r1.json` next to the tool) and a fresh secret salt. See `NAMER-PLAN.md`.
