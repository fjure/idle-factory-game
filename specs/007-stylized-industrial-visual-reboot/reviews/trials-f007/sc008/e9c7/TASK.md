# Task: machine state naming, set e9c7

You are an independent reviewer. You were not involved in making any of this art. Open only the files in this folder: `tiles_grayscale.png`, `tiles_deuteranopia.png`, `tiles_protanopia.png`, `tiles_tritanopia.png`, `frame_01.png` to `frame_8.png` and this task. No answer key exists in this folder; do not look for one, and do not read any other folder.

The images are deliberately grayscale or colour-vision simulated (deuteranopia, protanopia, tritanopia). Name only what you can see in each image.

## Series 1: tile sheets

Each `tiles_<filter>.png` is a grid of 22 numbered tiles. Each tile is a crop of a factory game screen, centred on one machine (two small ticks under the number chip mark the centre). Neighbouring machines may be partly visible; name the machine under the ticks. **The tile order differs on every sheet**; name each sheet on its own and do not carry numbers over. Name, for every tile, the machine type and its state:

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

## Series 2: whole frames

Each `frame_NN.png` is a whole game screen in portrait. The machines stand in a grid of 4 rows of 3 machines; count rows from the top (1 to 4) and columns from the left (1 to 3) among those 12 machines. Other objects at the edges (a store, plates, the heads-up display) are not machines in the grid. For each frame, list every machine in the grid that is NOT running, with its row, column and state. If every machine in a frame is running, say `none`. Judge every frame on its own; if you recognise a factory from another image, still report only what you can see in this frame.

## Answer

Copy `ANSWER-TEMPLATE.md` to a new file `answer.md` in this folder (or return the completed text in your reply). Use the headings and table columns exactly as in the template: one table per tile sheet and one table for the frames. Give a certainty (`sure` or `unsure`) and the deciding visual cue (shape, glyph, brightness, position) for each row. At the end list the hard tile pairs you could not separate with confidence, and any state name that rests on a guess about what a glyph means.
