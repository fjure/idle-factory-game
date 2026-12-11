# Wiki Lint Report - 2026-12-11 (full pass, after F007 batch 10 ingest)

Scope: full pass after the F007 batch 10 M3 ingest (S074, commit of the batch 10 ingest; new page `f007-batch-10-m3-direction-decision.md`). Corpus: 156 pages, 74 sources (S001-S074). Config: `stale_after_days` 90, `auto_fix` index-and-links.

Mechanical checks: index-drift 0 (156 pages, each listed once in INDEX.md, no dead index lines); links 0 real dead links (one scanner hit, `android-emulator-profiling.md`, is a false positive: `BLAST` sits inside a code span, not a link); unknown source IDs 0; orphans 0; frontmatter complete (title, type, sources, updated on every page); unresolved `> ⚠ conflict:` markers 0; pages without any source ID 0; pages older than 90 days 0. Mechanical fixes applied: 0 (INDEX.md already matched pages/ and no link was dead, so no regeneration was needed).

Semantic checks: contradictions were bounded to conflict markers only; no shared-source or shared-link pair comparison was run in this pass. Stale is judged from frontmatter `sources` against the registry's last-ingested date. Claim-level citation coverage was not sampled.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | android-emulator-validation.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 2 | stale | semantic | art-production-pipeline.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 3 | stale | semantic | f006-android-load-hang-atlas-page-cap.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-29 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 4 | stale | semantic | f007-baseline-capture-lessons.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-28 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 5 | stale | semantic | f007-batch-0-gates-and-tooling.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-29 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 6 | stale | semantic | f007-plan-overview.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-12-01 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 7 | stale | semantic | pixel-camera-scale.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-27 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 8 | stale | semantic | visual-identity-art-direction.md | Cites S064, last ingested 2026-12-03; page `updated` is 2026-11-29 | re-read the S064 sections on this topic; bump `updated` if still accurate |
| 9 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 10 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 11 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 12 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 13 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |
| 14 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the S056 sections on this topic; bump `updated` if still accurate |

Counts by check (this pass): index-drift 0, links 0 (1 false-positive scanner hit, see scope), orphans 0, contradictions 0 (conflict markers), stale 14 (from frontmatter sources only), citations 0 (every page carries at least one source ID; claim-level citation not sampled). Mechanical fixes applied 0; suggested 0.

Not lint checks, noted only: the S073 and S074 pages carry `updated: 2026-12-11`, matching the ingest. The 2026-12-03 report's stale rows for `f007-directions-and-measurement-plan.md` and the S064 pages not listed above no longer surface from frontmatter; those pages may still need the S064 re-read if their body cites S064 without frontmatter.
