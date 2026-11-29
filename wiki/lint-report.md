# Wiki Lint Report — 2026-11-29 (full pass, after F007 batch B4 ingest)

Scope: full pass after the F007 batch B4 ingest (S068, T601/T604/T614, main aba9511c). Config: stale_after_days 90, auto_fix index-and-links. Corpus: 146 pages, 68 sources (S001-S068). Stale cutoff: 2026-08-31.

Mechanical checks: index-drift 0 (all 146 pages listed in INDEX.md once, no dead index lines; INDEX.md already in sync, so it was not rewritten), links 0 (the `BLAST` target in android-emulator-profiling.md line 26 sits inside a double-backtick code span, so it is text, not a link; no edit), orphans 0 (every page has an inbound link), unknown source IDs 0, frontmatter complete on all pages, every page cites at least one source ID. Contradictions: 2 unresolved `> ⚠ conflict:` markers (rows 1 and 2); shared-source conflict pairs were not assessed in prose, only the marker check was run mechanically. Stale over 90 days: 0. Source re-ingested after page update: 11 pages (rows 3 to 13). Citations: heuristic only, 0 uncited pages. Mechanical fixes applied: 0. Suggested fixes: 13 (11 stale, 2 conflict). Not a lint check, noted only: 38 pages exceed the 600-word split rule in SCHEMA.md; not actioned.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | contradictions | semantic | f007-batch-1-indicators-and-buildout.md | Line 19 `> ⚠ conflict:` S065 (stages 0-2 at 10/25) vs S067 (OD7-16, stages 0-3 at 10/25/50); marker still present | keep the S067 claim (already noted as current), edit the stage text, drop the marker |
| 2 | contradictions | semantic | f007-plan-overview.md | Line 23 `> ⚠ conflict:` stage count superseded by OD7-16 (S067) | update the stage-count text to four looks (0-3), drop the marker |
| 3 | stale | semantic | android-emulator-validation.md | Cites S064, re-ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 4 | stale | semantic | art-production-pipeline.md | Cites S064, re-ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 5 | stale | semantic | f007-baseline-capture-lessons.md | Cites S064, re-ingested 2026-11-29; page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 6 | stale | semantic | pixel-camera-scale.md | Cites S064, re-ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 7 | stale | semantic | visual-identity-art-direction.md | Cites S064, re-ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 8 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read S056 against the page; bump `updated` if still accurate |
| 9 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read S056 against the page; bump `updated` if still accurate |
| 10 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read S056 against the page; bump `updated` if still accurate |
| 11 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 12 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 13 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
