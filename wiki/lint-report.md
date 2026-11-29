# Wiki Lint Report - 2026-11-29 (full pass, after F007 batch B5 ingest)

Scope: full pass after the F007 batch B5 ingest (S069, docs-only: T605-T608, T616, T620, T624). Config: stale_after_days 90, auto_fix index-and-links. Corpus: 149 pages, 69 sources (S001-S069). Stale cutoff: 2026-08-31.

Mechanical checks: index-drift 0 (all 149 pages listed in INDEX.md once, no dead index lines; the three new B5 pages were added by the ingest), links 0 (no relative link to a missing page), unknown source IDs 0, orphans 0 (every page has an inbound link), frontmatter complete on all pages, every page cites at least one source ID. Contradictions: 0 unresolved `> conflict` markers (the two stage-count markers from the B4 pass, on f007-batch-1-indicators-and-buildout.md and f007-plan-overview.md, were resolved by marking the S065/S064 stage text as superseded by OD7-16 (S067); the same superseded note in f007-directions-and-measurement-plan.md was reworded). Shared-source conflict pairs were not assessed in prose, only the marker check was run mechanically. Stale over 90 days: 0. Source re-ingested after page update: 10 pages (rows 1 to 10). Citations: heuristic only, 0 uncited pages. Mechanical fixes applied: 0 (INDEX.md was extended by the ingest, not by lint). Suggested fixes: 10 (all stale). Not a lint check, noted only: pages over the 600-word split rule in SCHEMA.md were not actioned.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | android-emulator-validation.md | Cites S064, last ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 2 | stale | semantic | art-production-pipeline.md | Cites S064, last ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 3 | stale | semantic | f007-baseline-capture-lessons.md | Cites S064, last ingested 2026-11-29; page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 4 | stale | semantic | pixel-camera-scale.md | Cites S064, last ingested 2026-11-29; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 5 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 6 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 7 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 8 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 9 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 10 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
