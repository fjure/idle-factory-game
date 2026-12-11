"""T628: the F007-C environment, slot, deposit and effect families (render-hd for the Blender pieces, scripted for the sky, silhouette, marks and effects).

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
ENV = REPO / "art-source" / "f007" / "prototype" / "C" / "environment"
sys.path.insert(0, str(ENV))

import env_checks_c  # noqa: E402
import pipeline_c_environment as pipe  # noqa: E402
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
    report = env_checks_c.run_checks(family, ENV / family, regenerate=regenerate)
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
    assert prov["look"] == "F007-C"
    assert prov["knownGaps"]
    for out in prov["outputs"]:
        assert env_checks_c.sha256_file(REPO / out["path"]) == out["sha256"]
    for src in prov["sources"]:
        assert env_checks_c.sha256_file(REPO / src["path"]) == src["sha256"]


def test_every_key_is_unique_and_every_frame_file_exists():
    keys = []
    for family in FAMILIES:
        manifest = json.loads((ENV / family / "manifest.json").read_text(encoding="utf-8"))
        for row in manifest["entries"]:
            keys.append(row["key"])
            keys.extend(row.get("aliases", []))
            assert row["ppu"] == 96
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
    # T623 remediation M1, M2, T628 lessons (WB v0.3 section 13): deck over ground, wall over ground, wall coping over the sky band, skyline foot under the ground
    report = env_checks_c.cross_family_checks(ENV)
    ratios = report["ratios"]
    assert ratios["deckOverGround"] >= 1.25, report
    assert ratios["wallFaceVsGround"] >= 1.3, report
    assert ratios["wallCopingVsSkyBand"] >= 1.3, report
    assert ratios["skylineFootVsGround"] >= 1.3, report
    # R1 (T655, owner pick "V2, but the lights of V1"): the outer ground is a warm dark mauve, no longer the WB 9 band (0.045 to 0.115); the void floor (0.028) still holds, see test_f007_c_r1_environment.py
    assert env_checks_c.R1_GROUND_Y_BAND[0] <= report["groundY"] <= env_checks_c.R1_GROUND_Y_BAND[1], report


def test_no_frame_has_a_pixel_within_one_step_of_the_key_colour():
    for family in FAMILIES:
        report = json.loads((ENV / family / "check-report.json").read_text(encoding="utf-8"))
        assert report["checks"]["key_colour_distance"]["passed"], family
        assert report["checks"]["atlas_page_cap"]["details"]["maxCanvas"] <= 508, family


def test_the_site_patch_carries_its_purpose_line():
    manifest = json.loads((ENV / "floor" / "manifest.json").read_text(encoding="utf-8"))
    row = next(e for e in manifest["entries"] if e["assetId"] == "f007-c-env-site-patch-t1")
    assert "hardstanding" in json.dumps(row).lower()


def test_the_corner_pilaster_closes_the_yard_with_a_purpose_line():
    manifest = json.loads((ENV / "boundary" / "manifest.json").read_text(encoding="utf-8"))
    row = next(e for e in manifest["entries"] if e["assetId"] == "f007-c-env-wall-corner")
    assert row["purpose"] and row["traceTest"].startswith("no"), row


def test_the_render_ran_at_96_samples_at_96_ppu_without_a_denoiser():
    for family in ("floor", "boundary", "infra", "slots", "deposits"):
        prov = json.loads((ENV / family / "provenance.json").read_text(encoding="utf-8"))
        render = prov["parameters"]["render"]
        assert render["ppu"] == 96 and render["samples"] >= 96 and render["denoiser"] is False, family
        assert prov["route"] == "render-hd", family
        # T655 (R1): the graded outputs are new art; the Art Director review is pending until the reviewer fills reviewedBy (its own commit)
        if prov["reviewedBy"]:
            assert prov["reviewedBy"]["role"].startswith("Art Director") and prov["reviewedBy"]["verdict"] == "APPROVE", family
        else:
            assert prov["r1Grade"]["reviewPending"] is True, family


def test_the_unity_site_art_set_matches_the_manifests():
    """SiteArtSet.C is typed data in C#; every row (key, canvas, pivot) must equal the manifest row it stands for (the integration tests check the catalog against the same rows)."""
    import re

    source = (REPO / "Assets" / "IdleFactory" / "Unity" / "Presentation" / "World" / "SiteArtSet.cs").read_text(encoding="utf-8")
    block = source[source.index("private static SiteArtSet BuildC()"):]
    rows = {}
    for match in re.finditer(r'ArtC\(SiteElementKind\.\w+, "([^"]+)", (\d+), (\d+), ([0-9.]+)f, ([0-9.]+)f', block):
        rows[match.group(1)] = (int(match.group(2)), int(match.group(3)), float(match.group(4)), float(match.group(5)))
    manifest_rows = {}
    for family in ("floor", "boundary", "infra", "background"):
        manifest = json.loads((ENV / family / "manifest.json").read_text(encoding="utf-8"))
        for e in manifest["entries"]:
            manifest_rows[e["key"]] = (e["canvas"][0], e["canvas"][1], e["pivot"][0], e["pivot"][1])
    assert set(rows) == set(manifest_rows)
    for key, (w, h, px, py) in rows.items():
        mw, mh, mpx, mpy = manifest_rows[key]
        assert (w, h) == (mw, mh), key
        assert abs(px - mpx) < 1e-5 and abs(py - mpy) < 1e-5, key
