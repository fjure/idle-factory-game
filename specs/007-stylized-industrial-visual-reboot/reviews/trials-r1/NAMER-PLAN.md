# Namer plan (T663 phase 1)

Five fresh namer agents, Sonnet, Medium tier (`model: sonnet`), one folder each, none of them a namer from T630. A namer reads only the files of its own folder (listed in its `TASK.md`) and returns one answer table in its reply. A namer never sees a key, the salt, the regions file, a direction name, the comparison evidence, `tools/`, another folder, or another namer's work. No namer runs more than one set (a namer who had seen two sets could carry shape or cue knowledge across them).

| Namer | Folder (the only folder it may read) | Series |
|---|---|---|
| R1 | `sc003/h5y9/` | SC-003 silhouettes with a reference sheet |
| R2 | `sc003/x4t2/` | SC-003 silhouettes with a reference sheet |
| R3 | `sc008/g2c3/` | SC-008 states |
| R4 | `sc008/s9y5/` | SC-008 states |
| R5 | `sc005/f5g2/` | SC-005 materials |

Assignment text for every namer (fill in the folder): "You are an independent reviewer. Read `<folder>/TASK.md` and follow it. Read only the files in `<folder>`; do not open any other path, do not search the repository, do not run code. Return the completed answer table in your reply."

Allowed tools: Read only. Forbidden: Bash, Grep, Glob, any write. The parent saves each reply verbatim as `<series>-<code>.md` (for example `sc003-h5y9.md`) in a results folder outside the repository, then resumes the preparer for scoring (`score-all`).

SC-009: not run (owner decision 2026-12-08).

Notes for the parent: every folder is complete on its own (no supplements are planned; defective tiles are rejected at build time). If a namer's reply is truncated or unparsable, re-run that one folder with a new namer rather than correcting the reply.
