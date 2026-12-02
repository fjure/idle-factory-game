# Wiki Lint Report - 2026-12-02 (full pass, after F007 batch 7 ingest)

Scope: full pass after the F007 batch 7 ingest (S071: T618, T622, T627, plus T648 and T649). Corpus: 151 pages, 71 sources (S001-S071). Mechanical checks: index-drift 0 (151 pages listed once, no dead lines; `f007-batch-7-remaining-machines.md` added), links 0, unknown source IDs 0, orphans 0, frontmatter complete, unresolved conflict markers 0. Stale (source last-ingested date newer than page `updated`): 13 pages (6 on S056 carried over, 7 on S064 whose registry date moved to 2026-12-01 in earlier batch closes while these pages kept their content; not re-verified here). Mechanical fixes applied: 0. Not a lint check, noted only: the new page and several F007 pages exceed the 600-word split rule.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 2 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 3 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 4 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 5 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 6 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 7 | stale | semantic | android-emulator-validation.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 8 | stale | semantic | art-production-pipeline.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 9 | stale | semantic | f006-android-load-hang-atlas-page-cap.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 10 | stale | semantic | f007-baseline-capture-lessons.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 11 | stale | semantic | f007-batch-0-gates-and-tooling.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 12 | stale | semantic | pixel-camera-scale.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 13 | stale | semantic | visual-identity-art-direction.md | Cites S064, last ingested 2026-12-01; page `updated` is older | re-read the S064 sections on this topic; bump `updated` if still accurate |
