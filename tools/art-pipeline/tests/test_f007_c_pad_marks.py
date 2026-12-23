"""T658: the selection frame and the build-here mark of F007-C (marks family, scripted route)."""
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


def test_marks_carry_square_pad_marks_and_no_trunk_strip():
    rows = _rows()
    assert "F007-C-TRUNK" not in rows, "the production lines are a mesh now (SitePipeView)"
    assert rows["F007-C-BUILD-HERE"]["canvas"] == [190, 190]
    assert rows["F003-SLOT-SELECTED-FRAME"]["canvas"] == [236, 236]


def test_the_unity_overlay_art_matches_the_manifest_rows():
    source = (REPO / "Assets/IdleFactory/Unity/Presentation/World/SitePipePlan.cs").read_text(encoding="utf-8")
    assert "BuildHereKey = \"F007-C-BUILD-HERE\"" in source
    assert "BuildHereKey, 190, 190, 0.5f, 0.5f" in source


def test_the_selection_frame_is_a_closed_line_with_strong_corners():
    img = _img(_rows()["F003-SLOT-SELECTED-FRAME"])
    a = img.getchannel("A").load()
    n = img.width
    assert all(a[x, 7] == 255 for x in range(5, n - 5)), "closed top edge"
    assert a[14, 14] == 255 and a[n // 2, 14] == 0, "thick corners, thin middle"
    assert a[n // 2, n // 2] == 0, "open in the middle"


def test_the_build_here_mark_is_a_dashed_outline_with_a_plus_not_a_filled_plate():
    img = _img(_rows()["F007-C-BUILD-HERE"])
    a = img.getchannel("A")
    covered = sum(1 for v in a.getdata() if v > 0) / (img.width * img.height)
    assert covered < 0.3, "most of the canvas stays clear"
    # the plus: pale pixels on the centre row and column; the outline is broken: the top edge row has gaps
    px = img.load()
    cx, cy = img.width // 2, img.height // 2
    assert px[cx, cy][3] > 0 and px[cx - 15, cy][3] > 0 and px[cx, cy - 15][3] > 0
    top = [px[x, 10][3] > 0 for x in range(10, img.width - 10)]
    assert any(top) and not all(top), "dashed, not solid"
    assert max(px[cx, cy][:3]) > 150, "pale strokes on the dark plate"
