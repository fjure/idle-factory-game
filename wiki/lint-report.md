# Wiki Lint Report - 2026-12-23 (after the ingest of the F007 additions)

Later the same day `f007-finale-3d-look.md` got the phone figures and two pitfalls (S075). No page, link or source ID was added, so the mechanical checks below still hold.

Scope: pass after the F007 finalisation ingest (S075, S064 re-ingested; `f007-finale-3d-look.md` updated). Corpus: 157 pages, 75 sources. Config: `stale_after_days` 90, `auto_fix` index-and-links.

Mechanical checks, by script: index drift 0 (each page listed once, no dead index line); dead links 0; unknown source IDs 0; frontmatter complete on every page; unresolved conflict markers 0; pages without an inbound page link 0.

Semantic checks: staleness is judged only from the frontmatter `sources` against the last ingest date in the registry. No page pairs were compared for contradictions, and citation coverage was not sampled. S064 is the whole feature folder of F007, so its new date marks every older page that cites it, also pages on topics the finalisation did not touch.

| # | Check | Severity | Page | Finding | Suggested fix |
|---|-------|----------|------|---------|---------------|
| 1 | stale | semantic | android-emulator-validation.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-27 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 2 | stale | semantic | art-production-pipeline.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-27 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 3 | stale | semantic | f006-android-load-hang-atlas-page-cap.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-29 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 4 | stale | semantic | f006-batch-p1-enabling-refactor.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-12 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 5 | stale | semantic | f006-batch-p2-art-and-presentation.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-13 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 6 | stale | semantic | f006-world-presentation-design.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-19 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 7 | stale | semantic | f007-baseline-capture-lessons.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-28 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 8 | stale | semantic | f007-batch-0-gates-and-tooling.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-29 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 9 | stale | semantic | f007-directions-and-measurement-plan.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-12-11 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 10 | stale | semantic | f007-plan-overview.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-12-01 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 11 | stale | semantic | future-free-building-vision.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 12 | stale | semantic | pixel-camera-scale.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-27 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 13 | stale | semantic | run-shell-and-panels.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 14 | stale | semantic | unity-presentation-boundary.md | Cites S056, last ingested 2026-11-26; page `updated` is 2026-11-11 | re-read the cited sections on this topic; bump `updated` if still accurate |
| 15 | stale | semantic | visual-identity-art-direction.md | Cites S064, last ingested 2026-12-23; page `updated` is 2026-11-29 | re-read the cited sections on this topic; bump `updated` if still accurate |

Counts: stale 15, all other checks 0 except as named above.
