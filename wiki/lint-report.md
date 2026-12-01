# Wiki Lint Report - 2026-12-01 (full pass, after F007 batch 6 ingest)

Scope: full pass after the F007 batch 6 ingest (S070: T639, T643, T617, T621, T625, T626, T647). Corpus: 150 pages, 70 sources (S001-S070). Mechanical checks: index-drift 0 (150 pages listed once, no dead lines; the new page `f007-batch-6-first-machines.md` was added by the ingest), links 0, unknown source IDs 0, orphans 0, frontmatter complete, uncited pages 0, unresolved conflict markers 0. Stale (source re-ingested after page update): 6 pages, all S056 (F006), carried over from the previous pass; the S064 findings of the previous pass are cleared (S064 was not re-ingested in this run). Mechanical fixes applied: 0. Not a lint check, noted only: the new page and several F007 pages exceed the 600-word split rule and were not actioned.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 2 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 3 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 4 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 5 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 6 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
