"""T619: the F007-A environment, slot, accent, effect and deposit families (scripted route).

Re-runs the family checks on the committed PNGs, checks the manifests (keys, pivots, hashes), the provenance fields and the purpose table of the cosmetic infrastructure.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
ENV = REPO / "art-source" / "f007" / "prototype" / "A" / "environment"
sys.path.insert(0, str(ENV))

import env_checks  # noqa: E402
import pipeline_a_environment as pipe  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields  # noqa: E402

FAMILIES = pipe.FAMILIES


@pytest.mark.parametrize("family", FAMILIES)
def test_family_checks_pass_on_committed_files(family):
    report = env_checks.run_checks(family, ENV / family, regenerate=lambda: pipe.families()[family])
    failed = {k: v for k, v in report["checks"].items() if not v["passed"]}
    assert not failed, failed


@pytest.mark.parametrize("family", FAMILIES)
def test_committed_check_report_is_green_and_current(family):
    committed = json.loads((ENV / family / "check-report.json").read_text(encoding="utf-8"))
    fresh = env_checks.run_checks(family, ENV / family, regenerate=lambda: pipe.families()[family])
    assert committed["passed"] is True
    assert committed == fresh


@pytest.mark.parametrize("family", FAMILIES)
def test_provenance_is_complete_and_hashes_match(family):
    prov = json.loads((ENV / family / "provenance.json").read_text(encoding="utf-8"))
    missing = [m for m in missing_provenance_fields(prov, "scripted", for_manifest=True) if not m.startswith("reviewedBy")]
    assert not missing
    assert prov["look"] == "F007-A"
    assert prov["knownGaps"]
    for out in prov["outputs"]:
        assert env_checks.sha256_file(REPO / out["path"]) == out["sha256"]
    for src in prov["sources"]:
        assert env_checks.sha256_file(REPO / src["path"]) == src["sha256"]


def test_every_key_is_unique_and_every_frame_file_exists():
    keys = []
    for family in FAMILIES:
        manifest = json.loads((ENV / family / "manifest.json").read_text(encoding="utf-8"))
        for row in manifest["entries"]:
            keys.append(row["key"])
            keys.extend(row.get("aliases", []))
            assert row["ppu"] == 48
            for f in row["frames"]:
                assert (ENV / family / f["file"]).is_file()
    assert len(keys) == len(set(keys))


def test_the_accents_are_one_process_effect_per_machine_type():
    keys = set()
    for machine in ("miner", "smelter", "press", "assembler"):
        manifest = json.loads((ENV / ("accent-" + machine) / "manifest.json").read_text(encoding="utf-8"))
        (row,) = manifest["entries"]
        assert row["key"] == "F004-ACCENT-" + machine.upper()
        assert len(row["frames"]) == 8 and row["fps"] == 8
        assert row["canvas"] == [160, 128]
        keys.add(row["key"])
    assert len(keys) == 4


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


def test_atlas_pages_stay_within_one_mebibyte():
    # 512 x 512 RGBA32 = 1 MiB per page; the integration step reports the packed pages, this guards the largest single frame
    for family in FAMILIES:
        manifest = json.loads((ENV / family / "manifest.json").read_text(encoding="utf-8"))
        for row in manifest["entries"]:
            w, h = row["canvas"]
            assert w <= 508 and h <= 508, row["key"]
