"""T611, T656 (F007): the plated indicator glyph family. UX-1 (size and stroke), UX-3 (glyph against plate, per direction, the chevron included),
AD-1 (one plate family), FR-029 (fixed 24 pt screen size, calm chevron), decision condition 3 (storage full is not an arrow), determinism and the
committed outputs of `art-source/f007/prototype/indicators/`."""
import json
from io import BytesIO
from pathlib import Path

import pytest
from PIL import Image

from art_pipeline import indicators_f007 as ind
from art_pipeline.color import contrast_ratio
from art_pipeline.palette import PALETTE_V1_PATH, load_palette

REPO = Path(__file__).resolve().parents[3]
OUT = REPO / "art-source" / "f007" / "prototype" / "indicators"

# Screen classes (research R09): name -> pixels per point. n_min = ceil(24 * ppp / 24 - 0.01), at least 1 (CameraScaleModel.MinScale).
CLASSES = {"emuP": 2.625, "emuL": 2.625, "tabL": 2.0, "phoneP-card 720x1280": 2.0, "phoneP 360x640": 1.0, "phone 2.0046": 2.0046}
GLYPH_FLOOR_POINTS = 24.0
MAX_THIN_FRACTION = 0.10


@pytest.fixture(scope="module")
def pal():
    return load_palette(PALETTE_V1_PATH)


@pytest.fixture(scope="module")
def sprites(pal):
    return ind.build_all(pal)


def n_min(pixels_per_point: float, readable_cell_points: float = 24.0, art_px_per_cell: int = 24) -> int:
    import math
    return max(1, math.ceil(readable_cell_points * pixels_per_point / art_px_per_cell - 0.01))


def test_the_family_is_five_states_and_one_upgrade_glyph_on_one_plate():
    assert len(ind.STATE_KEYS) == 5
    assert ind.UPGRADE_KEY in ind.SPECS and len(ind.SPECS) == 6
    assert len({s[1] for s in ind.SPECS.values()}) == 6, "every glyph has its own plate fill"


def test_every_sprite_is_the_declared_size_with_an_ink_outline(sprites, pal):
    ink = pal.rgb(ind.INK_ID) + (255,)
    for key, img in sprites.items():
        assert img.size == (ind.SIZE, ind.SIZE), key
        px = img.load()
        # The outline is on the silhouette edge: every opaque pixel with a transparent 4-neighbour (or the border) is ink.
        for y in range(img.height):
            for x in range(img.width):
                if px[x, y][3] != 255:
                    continue
                edge = any(not (0 <= x + dx < img.width and 0 <= y + dy < img.height) or px[x + dx, y + dy][3] != 255
                           for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if edge:
                    assert px[x, y] == ink, f"{key} edge pixel {x},{y}"


@pytest.mark.parametrize("name,ppp", list(CLASSES.items()))
def test_the_plated_glyph_is_at_least_24_pt_at_n_min_on_every_class(name, ppp):
    n = n_min(ppp)
    points = ind.SIZE * n / ppp
    assert points >= GLYPH_FLOOR_POINTS, f"{name}: n_min {n}, {points:.2f} pt"


def test_strokes_are_at_least_2_art_px(pal):
    for key in ind.SPECS:
        mask = ind.glyph_mask(key)
        assert ind.thin_fraction(mask) <= MAX_THIN_FRACTION, f"{key}: more than {MAX_THIN_FRACTION:.0%} of the glyph is thinner than {ind.MIN_STROKE_PX} px"
    # The simple strokes (bars, stems, rings) have no thin pixel at all.
    for key in ("F007-IND-MISSING-INPUT", "F007-IND-STORAGE-FULL", "F007-IND-PAUSED", "F007-IND-INACTIVE"):
        assert ind.thin_fraction(ind.glyph_mask(key)) == 0.0, key


@pytest.mark.parametrize("direction", ind.DIRECTIONS)
def test_glyph_against_plate_contrast_is_at_least_3_to_1_in_every_direction(pal, direction):
    for key in ind.SPECS:
        ratio = ind.contrast_in_direction(key, pal, direction)
        assert ratio >= ind.MIN_CONTRAST, f"{key} {direction}: {ratio:.2f}:1"


def test_the_rendered_pixels_carry_that_contrast(sprites, pal):
    # Measure on the sprite itself: the dominant glyph colour against the dominant plate colour.
    for key, img in sprites.items():
        colours = {}
        for px in img.getdata():
            if px[3] == 255:
                colours[px[:3]] = colours.get(px[:3], 0) + 1
        fill = pal.rgb(ind.SPECS[key][1])
        assert fill in colours, key
        ink = pal.rgb(ind.INK_ID)
        glyph = pal.rgb(ind.SPECS[key][4])
        rim = {pal.rgb(ind.RIM_ID)} if key == ind.UPGRADE_KEY else set()
        assert set(colours) == {fill, glyph, ink} | rim, f"{key}: only the plate fill, the glyph colour, the ink_0 outline and the chevron's muted rim are used"
        assert contrast_ratio(glyph, fill) >= ind.MIN_CONTRAST, key


def test_every_plate_including_the_chevron_has_at_least_3_to_1_plate_contrast(pal):
    """FR-029, decision condition 1: every glyph sits on a plate with at least 3:1 contrast, the upgrade chevron included (the first family's unplated chevron
    measured 1.70 to 2.19:1)."""
    for key in ind.SPECS:
        ratio = contrast_ratio(pal.rgb(ind.SPECS[key][4]), pal.rgb(ind.SPECS[key][1]))
        assert ratio >= ind.MIN_CONTRAST, f"{key}: {ratio:.2f}:1"
    assert contrast_ratio(pal.rgb(ind.SPECS[ind.UPGRADE_KEY][4]), pal.rgb(ind.SPECS[ind.UPGRADE_KEY][1])) >= 5.0, "the calm chevron is still clearly legible"


def test_the_plate_colours_follow_the_approved_r1_mockup(pal):
    """Missing input red, storage full amber, paused light, the chevron on a muted plate (mockups/r1/README.md, UI/UX check)."""
    fills = {k: ind.SPECS[k][1] for k in ind.SPECS}
    assert fills["F007-IND-MISSING-INPUT"] == "cue_alert"
    assert fills["F007-IND-STORAGE-FULL"] == "cue_warn"
    assert fills["F007-IND-PAUSED"] == "cue_neutral"
    assert fills[ind.UPGRADE_KEY] == "plate_0"
    assert ind.luma(pal.rgb("cue_neutral")) > ind.luma(pal.rgb("cue_dim")), "paused is the light plate"


def test_the_chevron_keeps_the_size_floor_and_is_less_saturated_than_the_problem_plates(pal):
    """Brief 6.2: problems must win attention. The chevron plate is as large as a state plate (24 pt floor) with a thin muted rim, and far less saturated than missing input and storage full."""
    assert ind.screen_points(ind.UPGRADE_KEY) == pytest.approx(ind.TARGET_POINTS, abs=0.01)
    chevron = ind.saturation(pal.rgb(ind.SPECS[ind.UPGRADE_KEY][1]))
    for key in ind.PROBLEM_KEYS:
        problem = ind.saturation(pal.rgb(ind.SPECS[key][1]))
        assert chevron < 0.5 * problem, f"{key}: chevron plate saturation {chevron:.2f} against {problem:.2f}"
    assert all(ind.screen_points(k) == 24.0 for k in ind.STATE_KEYS), "every state plate is 24 pt (FR-029)"


def test_the_chevron_is_calm_and_as_legible_as_before(pal):
    """Owner 2026-12-22: calmer, but no less legible. Only the arrow is bright; the rim is darker than the arrow and still parts the plate from its own fill."""
    sprite = ind.build_sprite(ind.UPGRADE_KEY, pal)
    bright = tuple(pal.rgb(ind.SPECS[ind.UPGRADE_KEY][4])) + (255,)
    drawn = sum(1 for x in range(ind.SIZE) for y in range(ind.SIZE) if sprite.getpixel((x, y)) == bright)
    arrow = sum(1 for row in ind.glyph_mask(ind.UPGRADE_KEY) for v in row if v)
    assert drawn == arrow, "nothing but the arrow is drawn in the bright colour"
    assert contrast_ratio(pal.rgb(ind.SPECS[ind.UPGRADE_KEY][4]), pal.rgb(ind.SPECS[ind.UPGRADE_KEY][1])) >= 5.8, "the arrow keeps the contrast of the reviewed sign"
    assert ind.luma(pal.rgb(ind.RIM_ID)) < 0.65 * ind.luma(pal.rgb(ind.SPECS[ind.UPGRADE_KEY][4]))
    assert contrast_ratio(pal.rgb(ind.RIM_ID), pal.rgb(ind.SPECS[ind.UPGRADE_KEY][1])) >= 1.8


def test_storage_full_has_no_arrow_and_is_not_the_chevron():
    """Decision condition 3: a crate filled to the lid. No upward arrow: the widest ink row is the lid at the top, and no later row is wider, so there
    is no narrowing tip. The IoU against the chevron is far below the SC-003 limit of 0.70."""
    mask = ind.glyph_mask("F007-IND-STORAGE-FULL")
    widths = [sum(row) for row in mask if any(row)]
    assert widths[0] == max(widths), "the lid is the widest row and nothing narrower sits above it"
    assert min(widths[:3]) >= 0.5 * widths[0], "no pointed top: the first three ink rows are at least half the lid width"
    iou = ind.glyph_iou("F007-IND-STORAGE-FULL", ind.UPGRADE_KEY)
    assert iou < 0.70, f"storage full against the chevron: IoU {iou:.3f}"
    assert iou < 0.30
    # The scaled chevron (0.78 on screen) is no closer either: shrink it about the plate centre and compare again.
    from art_pipeline import cues
    small = cues._sample(ind.INNER, cues._scaled(ind._GLYPHS["chevron"], 0.78))
    crate = ind.glyph_mask("F007-IND-STORAGE-FULL")
    inter = sum(1 for y in range(ind.INNER) for x in range(ind.INNER) if small[y][x] and crate[y][x])
    union = sum(1 for y in range(ind.INNER) for x in range(ind.INNER) if small[y][x] or crate[y][x])
    assert inter / union < 0.70


def test_the_chevron_and_the_missing_input_arrow_differ_in_direction():
    """The chevron points up, the missing-input arrow points down: their IoU is low even though both are arrowheads."""
    assert ind.glyph_iou("F007-IND-UPGRADE", "F007-IND-MISSING-INPUT") < 0.70


def test_the_glyphs_are_distinct_by_shape_not_only_by_colour():
    masks = {k: ind.glyph_mask(k) for k in ind.SPECS}
    keys = list(masks)
    for i, a in enumerate(keys):
        for b in keys[i + 1:]:
            union = sum(1 for y in range(ind.INNER) for x in range(ind.INNER) if masks[a][y][x] or masks[b][y][x])
            inter = sum(1 for y in range(ind.INNER) for x in range(ind.INNER) if masks[a][y][x] and masks[b][y][x])
            assert inter / union < 0.6, f"{a} and {b} share more than 60 % of their ink"


def test_the_glyph_sits_inside_the_plate_with_a_margin(pal):
    for key in ind.SPECS:
        x0, y0, x1, y1 = ind.ink_bbox(ind.glyph_mask(key))
        assert x0 >= 2 and y0 >= 2 and x1 <= ind.INNER - 2 and y1 <= ind.INNER - 2, key


def test_a_rerun_is_byte_identical(pal):
    first = ind.build_outputs(pal)
    second = ind.build_outputs(pal)
    assert first == second


def test_the_committed_outputs_match_a_fresh_build(pal):
    """The files under art-source/f007/prototype/indicators equal what the generator writes now (rerun `python -m art_pipeline.indicators_f007`)."""
    expected = ind.build_outputs(pal)
    on_disk = {p.relative_to(OUT).as_posix() for p in OUT.rglob("*") if p.is_file()}
    assert on_disk == set(expected), "the committed file set differs from the generator's"
    for rel, data in expected.items():
        assert (OUT / rel).read_bytes() == data, rel


def test_the_manifest_names_every_sprite_with_its_size():
    manifest = json.loads((OUT / "manifest.json").read_text(encoding="utf-8"))
    assert [s["key"] for s in manifest["sprites"]] == list(ind.SPECS)
    for s in manifest["sprites"]:
        assert s["screenPoints"] == ind.screen_points(s["key"]), "the manifest records the fixed on-screen size in points"
        img = Image.open(BytesIO((OUT / s["file"]).read_bytes()))
        assert img.size == (s["widthPx"], s["heightPx"]) == (ind.SIZE, ind.SIZE)
        assert s["pivotPx"] == [ind.SIZE // 2, ind.SIZE // 2]
