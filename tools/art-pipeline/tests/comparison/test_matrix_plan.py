"""T615: the capture driver's matrix plan covers exactly the cells that the sheet generator expects, with the pinned seeds of fixtures.json."""
from __future__ import annotations

import json
from pathlib import Path

import pytest

from comparison import make_sheets as ms
from metrics.capture_plan import build_matrix_plan, main as plan_main
from metrics.sidecar import stem_of

REPO = Path(__file__).resolve().parents[4]
FIXTURES = json.loads((REPO / "specs/007-stylized-industrial-visual-reboot/reviews/comparison/fixtures.json").read_text(encoding="utf-8"))
SHA = "d" * 40


def test_the_matrix_plan_is_the_70_cells_plus_the_reduced_check():
    plan = build_matrix_plan(FIXTURES, SHA)
    stems = [j["stem"] for j in plan["jobs"]]
    assert len(stems) == 76 and len(set(stems)) == 76
    assert sorted(stems) == sorted(ms.expected_cells()), "the driver plan and the sheet generator agree on the matrix"


def test_every_job_carries_its_look_geometry_seed_and_the_commit():
    for job in build_matrix_plan(FIXTURES, SHA)["jobs"]:
        assert job["commit"] == SHA
        assert job["seed"] == FIXTURES["states"][job["state"]]["seed"]
        assert job["stem"] == stem_of({"look": job["look"], "geometry": job["geometry"], "class": job["cls"], "textScale": job["textScale"], "factoryState": job["state"]})
        assert job["look"] in ("F006", "A", "B", "C") and job["geometry"] in ("same", "proposed")
        if job["look"] == "F006":
            assert job["geometry"] == "same"
        if job["cls"] == "phoneL640":
            assert job["geometry"] == "proposed" and job["state"] == "dense" and job["textScale"] in (100, 200)


def test_the_card_open_class_opens_the_card_and_the_others_do_not():
    for job in build_matrix_plan(FIXTURES, SHA)["jobs"]:
        assert (job["cardSlot"] >= 0) == (job["cls"] == "phoneP-card")


def test_looks_can_be_planned_separately_and_a_repeat_cell_is_added():
    plan = build_matrix_plan(FIXTURES, SHA, ("B",), "B-proposed-emuP-t100-dense")
    stems = [j["stem"] for j in plan["jobs"]]
    assert all(s.startswith("B-") for s in stems)
    assert stems.count("B-proposed-emuP-t100-dense-repeat") == 1 and len(stems) == 22 + 1


def test_a_repeat_of_an_unknown_cell_is_refused():
    with pytest.raises(SystemExit):
        build_matrix_plan(FIXTURES, SHA, ("A",), "Z-same-emuP-t100-dense")


def test_the_cli_writes_the_plan_and_needs_a_commit(tmp_path):
    fixtures = REPO / "specs/007-stylized-industrial-visual-reboot/reviews/comparison/fixtures.json"
    out = tmp_path / "plan.json"
    with pytest.raises(SystemExit):
        plan_main([str(fixtures), str(out), "--matrix"])
    assert plan_main([str(fixtures), str(out), "--matrix", "--commit", SHA, "--looks", "A"]) == 0
    assert len(json.loads(out.read_text(encoding="utf-8"))["jobs"]) == 22
