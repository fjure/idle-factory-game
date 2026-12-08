# Namer plan (T630 phase 2)

Eleven fresh namer agents, Sonnet, Medium tier (`model: sonnet`), one folder each. A namer reads only the files of its own folder (listed in its `TASK.md`) and writes one answer file. A namer never sees a key, the salt, the regions file, producer notes, a direction name, the T629 evidence, `tools/`, another folder, or another namer's work. No namer runs more than one set (a namer who had seen two looks could carry shape or cue knowledge across looks and fixtures).

| Namer | Folder (the only folder it may read) |
|---|---|
| N1 | `sc003/b8f7/` |
| N2 | `sc003/d8h5/` |
| N3 | `sc003/m6f7/` |
| N4 | `sc003/z6b4/` |
| N5 | `sc008/e9c7/` |
| N6 | `sc008/n4t7/` |
| N7 | `sc008/q6s8/` |
| N8 | `sc008/y6q4/` |
| N9 | `sc005/a3y5/` |
| N10 | `sc005/k4k4/` |
| N11 | `sc005/t6m6/` |

Assignment text for every namer (fill in the folder): "You are an independent reviewer. Read `<folder>/TASK.md` and follow it. Read only the files in `<folder>`; do not open any other path, do not search the repository, do not run code. Return the completed answer table in your reply."  Allowed tools: Read only. Forbidden: Bash, Grep, Glob, any write. The parent saves each reply verbatim as `<series>-<code>.md` in a results folder outside the repository.

SC-009: not run (owner decision 2026-12-08).

## Supplementary sets (T630 phase 2)

Replacement tiles for tiles of the first round that were packet defects (blank, cut off by the frame, or under heads-up-display panels). Four more fresh namers, same rules and tools as above, one folder each, no namer from the first round.

| Namer | Folder | Replaces tiles of |
|---|---|---|
| N12 | `sc003/h5u5/` | `sc003/b8f7/` |
| N13 | `sc003/b5y4/` | `sc003/z6b4/` |
| N14 | `sc008/t5p6/` | `sc008/e9c7/` |
| N15 | `sc008/j4a8/` | `sc008/y6q4/` |

The builder now rejects, before any packet is written, silhouettes with less than half the median body area of their type or with machine pixels cut by the frame edge, and state tiles of which more than 30 % lie outside the frame or under a UI rectangle.
