"""T615: the comparison sheet generator rejects sidecars that do not match their file name, fixture or commit, and lists the missing matrix cells."""
from __future__ import annotations

import json
from pathlib import Path

from PIL import Image

from comparison import make_sheets as ms

SHA_F006 = "a" * 40
SHA_DIR = "b" * 40
SEEDS = {"partial": 6060, "dense": 4040}
FIXTURES = {"captureCommit": SHA_F006, "states": {"partial": {"seed": 6060}, "dense": {"seed": 4040}}}
SIZES = {"emuP": (108, 240), "emuL": (240, 108), "tabL": (256, 160), "phoneP-card": (72, 128), "phoneL640": (64, 36)}


def _sidecar(stem: str) -> dict:
    look, geometry, cls, text, state = stem.split("-", 4) if stem.count("-") == 4 else _split(stem)
    w, h = SIZES[cls]
    return {
        "look": look, "geometry": geometry, "class": cls, "textScale": int(text[1:]), "factoryState": state, "seed": SEEDS[state],
        "commit": SHA_F006 if look == "F006" else SHA_DIR, "buildKind": "editor-playmode", "device": "test", "resolution": {"w": w, "h": h},
        "capturedAt": "2026-11-28T00:00:00Z", "deadAreaShare": 0.1, "medianMachineAreaPx": 100.0, "profile": "test", "buildId": "test",
        "framingRect": {"x": 0, "y": 0, "w": w, "h": h}, "route": "test", "layout": stem + "-layout.json", "bodyMask": stem + "-bodymask.png",
        "metricsVersion": "1.0.0",
    }


def _split(stem: str):
    # `phoneP-card` carries a hyphen: F006-same-phoneP-card-t100-dense
    look, geometry, rest = stem.split("-", 2)
    cls, text, state = rest.rsplit("-", 2)
    return look, geometry, cls, text, state


def _write(directory: Path, stem: str, mutate=None) -> None:
    side = _sidecar(stem)
    if mutate:
        mutate(side)
    w, h = SIZES[side["class"]]
    Image.new("RGB", (w, h), (90, 120, 150)).save(directory / f"{stem}.png")
    (directory / f"{stem}.json").write_text(json.dumps(side), encoding="utf-8")


def test_the_matrix_has_70_cells_and_the_reduced_check_6():
    cells = ms.matrix_cells()
    assert len(cells) == 70 and len(set(cells)) == 70
    assert len(ms.reduced_cells()) == 6
    assert len(ms.expected_cells()) == 76
    assert sum(c.startswith("F006-") for c in cells) == 10
    assert all(c.startswith("F006-same-") for c in cells if c.startswith("F006-"))
    assert not any(c.startswith("F006-proposed") for c in cells)
    reduced = ms.reduced_cells()
    assert all("-proposed-phoneL640-" in c and c.endswith("-dense") for c in reduced)
    assert {c.split("-")[0] for c in reduced} == {"A", "B", "C"}
    assert {c.split("-")[3] for c in reduced} == {"t100", "t200"}


def test_an_empty_directory_lists_every_cell_as_missing(tmp_path):
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES)
    assert len(report["missing"]) == 76 and report["present"] == 0 and report["rejected"] == {}
    assert (tmp_path / "out" / "index.json").exists()
    assert len(report["sheets"]) == len(ms.sheet_specs()) == 12
    assert all((tmp_path / "out" / name).exists() for name in report["sheets"])


def test_valid_captures_are_accepted_and_the_remaining_cells_are_missing(tmp_path):
    for stem in ms.expected_cells()[:5]:
        _write(tmp_path, stem)
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES, SHA_DIR)
    assert report["present"] == 5 and len(report["missing"]) == 71 and report["rejected"] == {}


def test_a_complete_matrix_passes_and_exit_code_is_zero(tmp_path, capsys):
    for stem in ms.expected_cells():
        _write(tmp_path, stem)
    code = ms.main([str(tmp_path), str(tmp_path / "out"), "--commit", SHA_DIR])
    assert code == 0
    assert "76/76 cells present" in capsys.readouterr().out


def test_a_missing_cell_fails_unless_allowed(tmp_path):
    for stem in ms.expected_cells()[1:]:
        _write(tmp_path, stem)
    assert ms.main([str(tmp_path), str(tmp_path / "o1"), "--commit", SHA_DIR]) == 1
    assert ms.main([str(tmp_path), str(tmp_path / "o2"), "--commit", SHA_DIR, "--allow-missing"]) == 0


def test_a_sidecar_that_does_not_match_its_file_name_is_rejected(tmp_path):
    stem = "A-same-emuP-t100-dense"
    _write(tmp_path, stem, lambda s: s.update(geometry="proposed"))
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES, SHA_DIR)
    assert stem + ".json" in report["rejected"]
    assert any("does not match" in p for p in report["rejected"][stem + ".json"])
    assert stem in report["missing"], "a rejected cell counts as missing"
    assert ms.main([str(tmp_path), str(tmp_path / "o"), "--commit", SHA_DIR, "--allow-missing"]) == 1


def test_a_sidecar_with_another_commit_is_rejected(tmp_path):
    _write(tmp_path, "A-same-emuP-t100-dense")
    _write(tmp_path, "B-same-emuP-t100-dense", lambda s: s.update(commit="c" * 40))
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES, SHA_DIR)
    assert "B-same-emuP-t100-dense.json" in report["rejected"]
    assert any("commit" in p for p in report["rejected"]["B-same-emuP-t100-dense.json"])
    assert "A-same-emuP-t100-dense" not in report["missing"]


def test_without_an_explicit_commit_the_first_direction_commit_wins(tmp_path):
    _write(tmp_path, "A-same-emuP-t100-dense")
    _write(tmp_path, "B-same-emuP-t100-dense", lambda s: s.update(commit="c" * 40))
    accepted, rejected = ms.load_captures(tmp_path, FIXTURES)
    assert list(accepted) == ["A-same-emuP-t100-dense"] and list(rejected) == ["B-same-emuP-t100-dense.json"]


def test_the_f006_capture_commit_is_pinned_by_the_fixtures(tmp_path):
    _write(tmp_path, "F006-same-emuP-t100-dense", lambda s: s.update(commit=SHA_DIR))
    accepted, rejected = ms.load_captures(tmp_path, FIXTURES, SHA_DIR)
    assert not accepted and "F006-same-emuP-t100-dense.json" in rejected


def test_a_seed_that_differs_from_the_fixture_is_rejected(tmp_path):
    _write(tmp_path, "C-proposed-emuL-t100-partial", lambda s: s.update(seed=1))
    _, rejected = ms.load_captures(tmp_path, FIXTURES, SHA_DIR)
    assert any("seed" in p for p in rejected["C-proposed-emuL-t100-partial.json"])


def test_a_png_without_a_sidecar_and_a_sidecar_without_a_png_are_rejected(tmp_path):
    Image.new("RGB", (4, 4)).save(tmp_path / "A-same-emuP-t100-dense.png")
    (tmp_path / "B-same-emuP-t100-dense.json").write_text(json.dumps(_sidecar("B-same-emuP-t100-dense")), encoding="utf-8")
    _, rejected = ms.load_captures(tmp_path, FIXTURES, SHA_DIR)
    assert rejected["A-same-emuP-t100-dense.png"] == ["no JSON sidecar"]
    assert rejected["B-same-emuP-t100-dense.json"] == ["sidecar without a PNG"]


def test_helper_files_of_the_capture_driver_are_not_sidecars(tmp_path):
    stem = "A-same-emuP-t100-dense"
    _write(tmp_path, stem)
    Image.new("RGB", (4, 4)).save(tmp_path / f"{stem}-bodymask.png")
    (tmp_path / f"{stem}-layout.json").write_text("{}", encoding="utf-8")
    (tmp_path / f"{stem}-raw.json").write_text("{}", encoding="utf-8")
    (tmp_path / "baseline-metrics.json").write_text("{}", encoding="utf-8")
    (tmp_path / "fixtures.json").write_text(json.dumps(FIXTURES), encoding="utf-8")  # reviews/comparison/ keeps the pinned fixtures next to the captures
    accepted, rejected = ms.load_captures(tmp_path, FIXTURES, SHA_DIR)
    assert list(accepted) == [stem] and rejected == {}


def test_a_cell_outside_the_matrix_is_reported_as_extra_not_rejected(tmp_path):
    _write(tmp_path, "F006-same-phoneL640-t100-dense")  # the T603 F006 baseline has the reduced class, the matrix does not
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES, SHA_DIR)
    assert report["extra"] == ["F006-same-phoneL640-t100-dense"] and report["rejected"] == {}


def test_an_unreadable_sidecar_is_rejected(tmp_path):
    Image.new("RGB", (4, 4)).save(tmp_path / "A-same-emuP-t100-dense.png")
    (tmp_path / "A-same-emuP-t100-dense.json").write_text("{not json", encoding="utf-8")
    _, rejected = ms.load_captures(tmp_path, FIXTURES, SHA_DIR)
    assert "unreadable" in rejected["A-same-emuP-t100-dense.json"][0]


def test_a_whole_site_context_frame_is_not_a_cell_and_is_not_rejected(tmp_path):
    """T629: a context frame from the per-direction world rig sits in `context/` or carries the rig name; either way it is neither counted nor rejected."""
    _write(tmp_path, "A-same-emuP-t100-dense")
    Image.new("RGB", (8, 6)).save(tmp_path / "A-whole-site-context-stage2-dense.png")
    (tmp_path / "A-whole-site-context-stage2-dense.json").write_text(json.dumps({"rig": "whole-site-context", "look": "A"}), encoding="utf-8")
    context = tmp_path / "context"
    context.mkdir()
    Image.new("RGB", (8, 6)).save(context / "B-whole-site-context-stage2-dense.png")
    (context / "B-whole-site-context-stage2-dense.json").write_text(json.dumps({"rig": "whole-site-context", "look": "B"}), encoding="utf-8")
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES, SHA_DIR)
    assert report["present"] == 1 and report["rejected"] == {} and report["extra"] == []
    assert not any("context" in stem for stem in report["missing"])


def test_a_motion_folder_is_not_read_as_cells(tmp_path):
    _write(tmp_path, "A-same-emuP-t100-dense")
    motion = tmp_path / "motion"
    motion.mkdir()
    Image.new("RGB", (8, 6)).save(motion / "A-same-emuP-t100-dense-reduced.png")
    (motion / "A-same-emuP-t100-dense-reduced.json").write_text("{}", encoding="utf-8")
    report = ms.make_sheets(tmp_path, tmp_path / "out", FIXTURES, SHA_DIR)
    assert report["present"] == 1 and report["rejected"] == {}


def test_extra_directories_add_cells_and_the_f006_pin_still_applies(tmp_path):
    main_dir, extra = tmp_path / "main", tmp_path / "f006"
    main_dir.mkdir()
    extra.mkdir()
    _write(main_dir, "A-same-emuP-t100-dense")
    _write(extra, "F006-same-emuP-t100-dense")
    report = ms.make_sheets(main_dir, tmp_path / "out", FIXTURES, SHA_DIR, (extra,))
    assert report["present"] == 2 and report["rejected"] == {}
    _write(extra, "F006-same-emuL-t100-dense", lambda s: s.update(commit=SHA_DIR))  # not the pinned F006 commit
    report = ms.make_sheets(main_dir, tmp_path / "out", FIXTURES, SHA_DIR, (extra,))
    assert "F006-same-emuL-t100-dense.json" in report["rejected"]
    assert ms.main([str(main_dir), str(tmp_path / "o"), "--commit", SHA_DIR, "--extra", str(tmp_path / "nope")]) == 2
