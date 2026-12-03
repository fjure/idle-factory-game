"""T623: the F007-B environment, slot, deposit and effect families (render-hd for the Blender pieces, scripted for the sky, silhouette, marks and effects).

Re-runs the family checks on the committed PNGs, checks the manifests (keys, pivots, hashes), the provenance fields and the purpose table of the cosmetic infrastructure. The Blender
regeneration of the render families is not repeated here (the render takes minutes); the committed output hashes are checked instead.
"""
from __future__ import annotations

import json
import warnings
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
ENV = REPO / "art-source" / "f007" / "prototype" / "B" / "environment"
sys.path.insert(0, str(ENV))

import env_checks_b  # noqa: E402
import pipeline_b_environment as pipe  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems  # noqa: E402

FAMILIES = pipe.FAMILIES
RENDER = pipe.RENDER_FAMILIES


@pytest.mark.parametrize("family", FAMILIES)
def test_family_checks_pass_on_committed_files(family):
    # The raw renders live in the untracked test-results folder; without them (a fresh worktree) the scripted families are checked on the committed files only.
    regenerate = (lambda: pipe.families()[family]) if family not in RENDER else None
    if regenerate is not None and not pipe.RAW_DIR.exists():
        # The scripted families are regenerated from the untracked raw renders. Without them (a fresh worktree) the committed files are still checked, and the skipped regeneration is reported.
        warnings.warn("raw renders " + str(pipe.RAW_DIR) + " are missing: regeneration of the scripted family " + family + " skipped")
        regenerate = None
    report = env_checks_b.run_checks(family, ENV / family, regenerate=regenerate)
    failed = {k: v for k, v in report["checks"].items() if not v["passed"]}
    assert not failed, failed


@pytest.mark.parametrize("family", FAMILIES)
def test_committed_check_report_is_green(family):
    committed = json.loads((ENV / family / "check-report.json").read_text(encoding="utf-8"))
    assert committed["passed"] is True


@pytest.mark.parametrize("family", FAMILIES)
def test_provenance_is_complete_and_hashes_match(family):
    prov = json.loads((ENV / family / "provenance.json").read_text(encoding="utf-8"))
    route = "render-hd" if family in RENDER else "scripted"
    assert prov["route"] == route
    missing = [m for m in missing_provenance_fields(prov, route, for_manifest=True) if not m.startswith("reviewedBy")]
    assert not missing
    if route == "render-hd":
        assert v2_provenance_problems(prov, for_manifest=True) == []
    assert prov["look"] == "F007-B"
    assert prov["knownGaps"]
    for out in prov["outputs"]:
        assert env_checks_b.sha256_file(REPO / out["path"]) == out["sha256"]
    for src in prov["sources"]:
        assert env_checks_b.sha256_file(REPO / src["path"]) == src["sha256"]


def test_every_key_is_unique_and_every_frame_file_exists():
    keys = []
    for family in FAMILIES:
        manifest = json.loads((ENV / family / "manifest.json").read_text(encoding="utf-8"))
        for row in manifest["entries"]:
            keys.append(row["key"])
            keys.extend(row.get("aliases", []))
            assert row["ppu"] == 128
            for f in row["frames"]:
                assert (ENV / family / f["file"]).is_file()
    assert len(keys) == len(set(keys))


def test_the_infrastructure_table_answers_the_trace_test_for_every_element():
    for key, (items, purpose, trace) in pipe.INFRA_PURPOSES.items():
        assert items and purpose and trace, key
        low = (purpose + trace).lower()
        for banned in ("arrow", "chevron", "flow", "trunk", "feeds", "connects"):
            assert banned not in low, (key, banned)


def test_the_cosmetic_infrastructure_has_a_purpose_line_in_its_manifest():
    manifest = json.loads((ENV / "infra" / "manifest.json").read_text(encoding="utf-8"))
    for row in manifest["entries"]:
        assert row["purpose"] and row["traceTest"].startswith("no"), row["key"]


def test_atlas_pages_stay_within_one_page():
    # a 512 x 512 atlas page holds the largest canvas with a 2 px padding each side
    for family in FAMILIES:
        manifest = json.loads((ENV / family / "manifest.json").read_text(encoding="utf-8"))
        for row in manifest["entries"]:
            w, h = row["canvas"]
            assert w <= 508 and h <= 508, row["key"]



def test_the_surfaces_keep_their_value_steps():
    # T623 remediation M1, M2 (WB v0.3 section 13): deck over ground, wall over ground, wall coping over the sky band, skyline foot under the ground
    report = env_checks_b.cross_family_checks(ENV)
    ratios = report["ratios"]
    assert ratios["deckOverGround"] >= 1.25, report
    assert ratios["wallFaceVsGround"] >= 1.3, report
    assert ratios["wallCopingVsSkyBand"] >= 1.3, report
    assert ratios["skylineFootVsGround"] >= 1.3, report
    assert 0.045 <= report["groundY"] <= 0.115, report


def test_no_frame_has_a_pixel_within_one_step_of_the_key_colour():
    for family in FAMILIES:
        report = json.loads((ENV / family / "check-report.json").read_text(encoding="utf-8"))
        assert report["checks"]["key_colour_distance"]["passed"], family
        assert report["checks"]["atlas_page_cap"]["details"]["maxCanvas"] <= 508, family


def test_the_site_patch_carries_its_purpose_line():
    manifest = json.loads((ENV / "floor" / "manifest.json").read_text(encoding="utf-8"))
    row = next(e for e in manifest["entries"] if e["assetId"] == "f007-b-env-site-patch-t1")
    assert "hardstanding" in json.dumps(row).lower()
