"""T655 remediation (F007 R1, owner pick "V2, but the lights of V1"): the warm ground, walls, pads and sky of look C, graded by `art-source/f007/prototype/C/r1/r1_environment.py`.

The deck itself is the lit-floor shader (`_DeckGain`, measured in Unity by F007CR1LookTests); these tests cover the unlit sprites: the graded outputs equal the grade of the kept T628 inputs, the value
steps the world keeps (void floor, mood cap, wall over ground, pad under machine, trunk and build-here marks on the new deck), the V1 dusk sky and the lifted ore light band."""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest
from PIL import Image

REPO = Path(__file__).resolve().parents[3]
ENV = REPO / "art-source" / "f007" / "prototype" / "C" / "environment"
R1 = REPO / "art-source" / "f007" / "prototype" / "C" / "r1"
sys.path.insert(0, str(ENV))
sys.path.insert(0, str(R1))

import env_checks_c as chk  # noqa: E402
import r1_environment as r1e  # noqa: E402

#: the deck the lit-floor shader shows with the R1 gain (measured in Unity); the sprites that sit on it are compared with this value
DECK_RGB = (118, 112, 113)


def lum(img_or_rgb):
    return chk.luminance(img_or_rgb)


def mean_y(path, box=None):
    img = Image.open(path).convert("RGBA")
    if box:
        img = img.crop(box)
    px = [p[:3] for p in img.getdata() if p[3] == 255]
    return chk.luminance(chk._mean_rgb(px)), px


def out(family, asset):
    return ENV / family / "pixel" / (asset + "_00.png")


def src(family, asset):
    return R1 / "environment-src" / family / (asset + "_00.png")


GRADED = sorted(a for a in r1e.ASSET_CLASS)


def family_of(asset):
    for fam in ("floor", "boundary", "infra", "slots", "deposits"):
        if out(fam, asset).exists():
            return fam
    raise AssertionError(asset)


@pytest.mark.parametrize("asset", GRADED)
def test_the_committed_output_is_the_grade_of_the_kept_t628_input(asset):
    fam = family_of(asset)
    graded = r1e.grade(asset, Image.open(src(fam, asset)).convert("RGBA"))
    stored = Image.open(out(fam, asset)).convert("RGBA")
    assert list(graded.getdata()) == list(stored.getdata()), asset
    assert Image.open(src(fam, asset)).size == stored.size


def test_the_grade_keeps_the_alpha_and_a_piece_that_is_not_graded_is_unchanged():
    img = Image.open(src("floor", "f007-c-env-ground")).convert("RGBA")
    assert list(r1e.grade("f007-c-env-ground", img).getchannel("A").getdata()) == list(img.getchannel("A").getdata())
    other = Image.new("RGBA", (4, 4), (10, 20, 30, 255))
    assert r1e.grade("f007-c-env-floor", other) is other


def test_the_ground_is_a_warm_dark_mauve_above_the_void_floor_and_the_deck_is_lighter_than_it():
    y, px = mean_y(out("floor", "f007-c-env-ground"))
    assert chk.R1_GROUND_Y_BAND[0] <= y <= chk.R1_GROUND_Y_BAND[1], y
    assert min(chk.luminance(p) for p in px) >= chk.MOOD_MIN_Y, "every ground pixel is at or above the void floor"
    assert chk.R1_GROUND_HUE_BAND[0] <= chk.hue_degrees(chk._mean_rgb(px)) <= chk.R1_GROUND_HUE_BAND[1]
    assert chk.contrast(lum(DECK_RGB), y) >= 2.0, "the deck reads over the ground at the kerb"


def test_the_walls_and_kerbs_are_lighter_than_the_ground_by_the_wall_step_and_below_the_mood_cap():
    ground, _ = mean_y(out("floor", "f007-c-env-ground"))
    wall = Image.open(out("boundary", "f007-c-env-wall-back")).convert("RGBA")
    face, _ = mean_y(out("boundary", "f007-c-env-wall-back"), (0, int(wall.height * 0.35), wall.width, int(wall.height * 0.85)))
    assert chk.contrast(face, ground) >= 1.3
    for asset in ("f007-c-env-wall-back", "f007-c-env-wall-side", "f007-c-env-kerb-front", "f007-c-env-buttress", "f007-c-env-wall-corner"):
        y, _ = mean_y(out("boundary", asset))
        assert y <= chk.MOOD_MAX_REGION_MEAN, asset
        assert chk.hue_degrees(chk._mean_rgb(mean_y(out("boundary", asset))[1])) < 30 or chk.hue_degrees(chk._mean_rgb(mean_y(out("boundary", asset))[1])) > 340, "warm brown: " + asset


def test_the_pads_are_darker_than_the_deck_and_than_a_lit_machine_and_the_machines_keep_the_step():
    machine_y = 0.15  # the lit machine mean measured in Unity (F007CR1LookTests, about 0.15)
    for asset in ("f007-c-slot-empty", "f007-c-slot-occupied", "f007-c-slot-locked"):
        y, _ = mean_y(out("slots", asset))
        assert y < lum(DECK_RGB) / 2.0, asset
        assert chk.contrast(machine_y, y) >= 1.3, asset
    locked, _ = mean_y(out("slots", "f007-c-slot-locked"))
    empty, _ = mean_y(out("slots", "f007-c-slot-empty"))
    assert locked > empty, "a locked plate stays lighter than an empty one"


def test_the_site_patch_matches_the_lit_deck():
    y, px = mean_y(out("floor", "f007-c-env-site-patch-t1"))
    assert abs(y - lum(DECK_RGB)) / lum(DECK_RGB) < 0.12, y
    assert chk.R1_GROUND_HUE_BAND[1] <= chk.hue_degrees(chk._mean_rgb(px)) or chk.hue_degrees(chk._mean_rgb(px)) < 30, "warm grey, not the old cool blue"


def test_the_trunk_and_the_build_here_mark_read_on_the_new_deck_and_pads():
    trunk = Image.open(out("marks", "f007-c-trunk")).convert("RGBA")
    colours = {p[:3] for p in trunk.getdata() if p[3] == 255}
    keyline = min(colours, key=chk.luminance)
    core = max(colours, key=chk.luminance)
    deck = lum(DECK_RGB)
    assert chk.contrast(deck, chk.luminance(keyline)) >= 3.0, "the dark keyline reads on the deck"
    assert chk.contrast(chk.luminance(core), deck) >= 2.0, "the amber core separates from the deck"
    mark = Image.open(out("marks", "f007-c-build-here")).convert("RGBA")
    ys = sorted(chk.luminance(p[:3]) for p in mark.getdata() if p[3] == 255)
    dash = ys[int(len(ys) * 0.9)]
    pad, _ = mean_y(out("slots", "f007-c-slot-empty"))
    assert chk.contrast(dash, pad) >= 3.0, "the build-here dashes read on the empty pad"


def test_the_sky_is_the_v1_dusk_a_mauve_zenith_over_an_orange_horizon_and_stays_under_the_mood_cap():
    band = Image.open(out("background", "f007-c-env-sky-band")).convert("RGBA")
    top, bottom = band.getpixel((0, 0))[:3], band.getpixel((0, band.height - 1))[:3]
    zenith = Image.open(out("background", "f007-c-env-sky-zenith")).convert("RGBA").getpixel((0, 0))[:3]
    assert zenith == top, "the flat zenith block continues into the band"
    assert top[2] > top[0] and top[0] < 90, "mauve at the top"
    assert bottom[0] > 200 and bottom[0] - bottom[2] > 90, "orange at the horizon"
    y, _ = mean_y(out("background", "f007-c-env-sky-band"))
    assert y <= chk.MOOD_MAX_REGION_MEAN, y
    assert chk.contrast(lum(DECK_RGB), chk.luminance(zenith)) >= 1.0
    shed, _ = mean_y(out("background", "f007-c-env-silhouette"))
    assert shed < chk.luminance(bottom) / 5.0, "the skyline stays a dark mass against the horizon"


def test_the_ore_light_band_is_lifted_and_the_shade_band_is_not():
    for fam_asset in ("f007-c-deposit-s1", "f007-c-deposit-s2", "f007-c-deposit-s3"):
        before = sorted(r1e.luma(*p[:3]) for p in Image.open(src("deposits", fam_asset)).convert("RGBA").getdata() if p[3] == 255)
        after = sorted(r1e.luma(*p[:3]) for p in Image.open(out("deposits", fam_asset)).convert("RGBA").getdata() if p[3] == 255)
        n = len(before)
        assert after[int(n * 0.9)] >= before[int(n * 0.9)] * 1.1, "the light band is lifted by at least 10 percent"
        assert after[int(n * 0.9)] <= before[int(n * 0.9)] * 1.55, "slightly: no more than 55 percent"
        assert abs(after[int(n * 0.1)] - before[int(n * 0.1)]) <= 3, "the shade band stays"


def test_the_infrastructure_keeps_its_warm_tones_below_the_lit_tone_limit():
    report = json.loads((ENV / "infra" / "check-report.json").read_text(encoding="utf-8"))
    assert report["checks"]["infra_without_lit_tones"]["passed"]
    assert chk.INFRA_WARM_V_MAX <= 0.65
