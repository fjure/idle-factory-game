# Task: machine state naming, set t5p6

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `tiles_grayscale.png`, `tiles_deuteranopia.png`, `tiles_protanopia.png`, `tiles_tritanopia.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

The images are deliberately grayscale or colour-vision simulated (deuteranopia, protanopia, tritanopia). Name only what you can see.

Each `tiles_<filter>.png` is a grid of 8 numbered tiles. Each tile is a crop of a factory game screen, centred on one machine (two small ticks under the number chip mark the centre). Neighbouring machines may be partly visible; name the machine under the ticks. **The tile order differs on every sheet**; name each sheet on its own. Name, for every tile, the machine type and its state:

| Machine type | What it does in the game |
|---|---|
| `miner` | extracts iron ore from the ground |
| `smelter` | melts iron ore into iron bars |
| `press` | presses iron bars into iron plates |
| `assembler` | assembles iron plates into iron gears |

| Field | Allowed names |
|---|---|
| Machine type | `miner`, `smelter`, `press`, `assembler` (see the list above) |
| State | `running`, `waiting`, `missing input`, `storage full`, `paused`, `inactive` |

A running machine shows no state cue by design: a machine with no cue is `running`. The other states are shown by a small badge or by the machine's own appearance. You are not told what each cue looks like; decide from shape and brightness first and say when a name rests on a guess about what a glyph means.

Copy `ANSWER-TEMPLATE.md` to `answer.md` (or return the completed text in your reply), one table per sheet exactly as in the template, with certainty (`sure` or `unsure`) and the deciding cue for each row.
