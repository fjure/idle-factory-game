"""T658: the trunk strip and the build-here mark of F007-C (marks family, scripted route)."""
from __future__ import annotations

import json
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[3]
MARKS = REPO / "art-source" / "f007" / "prototype" / "C" / "environment" / "marks"


def _rows():
    manifest = json.loads((MARKS / "manifest.json").read_text(encoding="utf-8"))
    return {e["key"]: e for e in manifest["entries"]}


def _img(row):
    return Image.open(MARKS / row["frames"][0]["file"]).convert("RGBA")


def test_marks_carry_the_trunk_strip_and_the_build_here_mark():
    rows = _rows()
    assert rows["F007-C-TRUNK"]["canvas"] == [32, 8]
    assert rows["F007-C-BUILD-HERE"]["canvas"] == [240, 136]
    assert rows["F007-C-TRUNK"]["pivot"] == [0.5, 0.5]


def test_the_unity_overlay_art_matches_the_manifest_rows():
    source = (REPO / "Assets/IdleFactory/Unity/Presentation/World/SiteTrunkPlan.cs").read_text(encoding="utf-8")
    rows = _rows()
    assert "TrunkKey = \"F007-C-TRUNK\"" in source and "BuildHereKey = \"F007-C-BUILD-HERE\"" in source
    assert "TrunkKey, 32, 8, 0.5f, 0.5f" in source and "BuildHereKey, 240, 136, 0.5f, 0.5f" in source
    assert rows["F007-C-TRUNK"]["ppu"] == 96


def test_the_trunk_strip_is_a_dark_line_with_an_amber_core_and_uniform_along_its_length():
    img = _img(_rows()["F007-C-TRUNK"])
    px = img.load()
    for y in range(img.height):
        assert len({px[x, y] for x in range(img.width)}) == 1, "row %d is not uniform" % y
    assert px[0, 0][3] == 0 and px[0, 7][3] == 0
    core, edge = px[0, 3], px[0, 1]
    assert core[0] > 200 and core[2] < 90, "amber core"
    assert sum(edge[:3]) < 90, "dark keyline"


def test_the_build_here_mark_is_a_dashed_outline_with_a_plus_not_a_filled_plate():
    img = _img(_rows()["F007-C-BUILD-HERE"])
    a = img.getchannel("A")
    covered = sum(1 for v in a.getdata() if v > 0) / (img.width * img.height)
    assert covered < 0.3, "most of the plate canvas stays clear"
    # the plus: pale pixels on the centre row and column; the outline is broken: the top edge row has gaps
    px = img.load()
    cx, cy = img.width // 2, img.height // 2
    assert px[cx, cy][3] > 0 and px[cx - 15, cy][3] > 0 and px[cx, cy - 15][3] > 0
    top = [px[x, 22][3] > 0 for x in range(30, img.width - 30)]
    assert any(top) and not all(top), "dashed, not solid"
    assert max(px[cx, cy][:3]) > 150, "pale strokes on the dark plate"
