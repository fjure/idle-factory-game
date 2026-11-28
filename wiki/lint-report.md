# Wiki Lint Report — 2026-11-28 (full pass)

Scope: full pass after the F007 batch B1 ingest (S065, commit c4fb8924). Config: stale_after_days 90, auto_fix index-and-links. Corpus: 143 pages, 65 sources (S001-S065). Stale cutoff: 2026-08-30.

Mechanical checks: index-drift 0 (all 143 pages listed in INDEX.md once, no dead index lines; INDEX.md already in sync, so it was not rewritten), links 0 (the `BLAST` target in android-emulator-profiling.md line 26 sits inside a double-backtick code span, so it is text, not a link; closed without an edit, same as the previous pass), orphans 0 (every page has an inbound link), unknown source IDs 0, frontmatter complete on all pages, every page cites at least one source ID. Contradictions: 0 unresolved `> ⚠ conflict:` markers; shared-source conflict pairs were not assessed in prose, only the marker check was run mechanically. Stale over 90 days: 0. Source re-ingested after page update: 19 pages (rows 1 to 19; S065 pages are all updated 2026-11-28, so none is stale). Mechanical fixes applied: 0. Suggested fixes: 19 (19 stale, 0 citation). Not a lint check, noted only: 29 pages exceed the 600-word split rule in SCHEMA.md; not actioned.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | f004-b1-builtin-baseline.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-28 | re-read S038 against the page; if still accurate, bump `updated`, else edit the claim |
| 2 | stale | semantic | run-panel-conventions.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 3 | stale | semantic | f004-s1-spike-assets.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 4 | stale | semantic | f004-urp-phase0-results.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 5 | stale | semantic | f004-us8-polish-review.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 6 | stale | semantic | f004-batch-7-workflow-pitfalls.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-10-29 | re-read S038 against the page; bump `updated` if still accurate |
| 7 | stale | semantic | f004-batch-9-pipeline-camera-catalog-import.md | Cites S038, last ingested 2026-11-05; page `updated` is 2026-11-03 | re-read S038 against the page; bump `updated` if still accurate |
| 8 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read S056 against the page; bump `updated` if still accurate |
| 9 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 10 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 11 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 12 | stale | semantic | f006-p0-baseline.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 13 | stale | semantic | f006-p0-direction-decision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 14 | stale | semantic | f006-p0-art-tooling.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 15 | stale | semantic | f006-batch-p0-workflow-pitfalls.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read S056 against the page; bump `updated` if still accurate |
| 16 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read S056 against the page; bump `updated` if still accurate |
| 17 | stale | semantic | f006-batch-p1-workflow-pitfalls.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read S056 against the page; bump `updated` if still accurate |
| 18 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read S056 against the page; bump `updated` if still accurate |
| 19 | stale | semantic | f006-batch-p2-workflow-pitfalls.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read S056 against the page; bump `updated` if still accurate |
