"""T617 (F007 direction A): the D48 pixel pass, the A checks, and the committed first machine (Miner, stage 0) under
`art-source/f007/prototype/A/miner/`. The Blender regeneration test is skipped when Blender 5.2.1 is not installed."""
import hashlib
import json
import os
import subprocess
from pathlib import Path

import pytest
from PIL import Image

from art_pipeline import checks, checks_v2 as c2, pixel_a as pa
from art_pipeline.palette import load_palette, validate_palette
from art_pipeline.provenance import missing_provenance_fields

REPO = Path(__file__).resolve().parents[3]
A_DIR = REPO / "art-source" / "f007" / "prototype" / "A"
MINER = A_DIR / "miner"
PALETTE_PATH = A_DIR / "palette-f007-a.json"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v2.blend"
BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"


@pytest.fixture(scope="module")
def pal():
    return load_palette(PALETTE_PATH)


@pytest.fixture(scope="module")
def manifest():
    return json.loads((MINER / "manifest.json").read_text(encoding="utf-8"))


@pytest.fixture(scope="module")
def run_frames():
    return [Image.open(MINER / "pixel" / ("f007-a-miner-run_%02d.png" % i)).convert("RGBA") for i in range(8)]


@pytest.fixture(scope="module")
def still():
    return Image.open(MINER / "pixel" / "f007-a-miner-still_00.png").convert("RGBA")


# --- the prototype palette ------------------------------------------------------------------------------------------

def test_the_prototype_palette_is_valid_keeps_the_48_f004_ids_and_stays_under_96(pal):
    assert validate_palette(pal) == []
    assert pal.cap == 96 and len(pal.colors) == 70
    f004 = load_palette(REPO / "tools" / "art-pipeline" / "palette" / "palette-v1.json")
    for c in f004.colors:
        assert pal.rgb(c.id) == c.rgb, c.id
    assert len(pal.colors_in("ramp_steel")) + len(f004.colors_in("machine")) >= 6


def test_the_ramps_have_six_tones_ordered_by_luminance_and_amber_stays_in_the_key_hue(pal):
    import colorsys

    from art_pipeline.color import relative_luminance
    for name, ramp in pa.RAMPS.items():
        lum = [relative_luminance(pal.rgb(i)) for i in ramp]
        assert 5 <= len(ramp) <= 6 and lum == sorted(lum), name
    for i in pa.FALLOFF_IDS:
        r, g, b = [c / 255 for c in pal.rgb(i)]
        hue = colorsys.rgb_to_hsv(r, g, b)[0] * 360
        assert 30.0 <= hue <= 54.0, (i, hue)       # WB key hue 42 +/- 12


# --- the pass --------------------------------------------------------------------------------------------------------

def _blob(pal, rgb, size=(12, 12), at=(4, 4), canvas=(24, 24)):
    img = Image.new("RGBA", canvas, (0, 0, 0, 0))
    for y in range(at[1], at[1] + size[1]):
        for x in range(at[0], at[0] + size[0]):
            img.putpixel((x, y), rgb + (255,))
    return img


def test_the_outline_is_ink_on_the_shadow_side_only_and_the_lit_edge_takes_the_rim_tone(pal):
    body = _blob(pal, pal.rgb("steel_m1"))
    out = pa.selective_outline(pa.lit_rim(body, set(), pal), set(), pal)
    px = out.load()
    ink, rim = pal.rgb("ink_0") + (255,), pal.rgb("steel_3") + (255,)
    assert px[16, 8] == ink and px[8, 16] == ink            # right and bottom of the blob: ink outside
    assert px[3, 8][3] == 0 and px[8, 3][3] == 0            # left and top: no ink
    assert px[4, 8] == rim and px[8, 4] == rim              # the lit edge pixels carry the lightest ramp tone
    floors = [pal.rgb("floor_2"), pal.rgb("plate_1")]
    assert pa.check_selective_outline([out], [set()], pal, floors).passed


def test_a_moving_part_keeps_ink_on_all_sides(pal):
    body = _blob(pal, pal.rgb("copper_m1"))
    moving = {(x, y) for x in range(4, 16) for y in range(4, 16)}
    out = pa.selective_outline(pa.lit_rim(body, moving, pal), moving, pal)
    px = out.load()
    ink = pal.rgb("ink_0") + (255,)
    assert px[3, 8] == ink and px[8, 3] == ink and px[16, 8] == ink and px[8, 16] == ink
    assert px[4, 8] != pal.rgb("copper_3") + (255,), "a moving part has no lit rim"


def test_a_uniform_outline_fails_the_selective_check(pal):
    from art_pipeline.pixel_pass import add_outline
    uniform = add_outline(_blob(pal, pal.rgb("steel_m1")), pal.rgb("ink_0"))
    padded = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    padded.paste(uniform, (3, 3))
    floors = [pal.rgb("floor_2")]
    r = pa.check_selective_outline([padded], [set()], pal, floors)
    assert not r.passed and r.details["badFrames"][0]["litEdgeInk"] > 0


def test_the_lamp_falloff_steps_baked_ambers_around_a_lit_pixel_and_leaves_ink_and_lit_alone(pal):
    img = _blob(pal, pal.rgb("steel_m1"), size=(14, 14), at=(5, 5), canvas=(24, 24))
    img.putpixel((12, 12), pal.rgb("lit_1") + (255,))
    out = pa.lamp_falloff(img, pal)
    px = out.load()
    assert px[12, 12][:3] == pal.rgb("lit_1")
    assert px[13, 12][:3] == pal.rgb("amber_0") and px[14, 12][:3] == pal.rgb("amber_1") and px[15, 12][:3] == pal.rgb("amber_2")
    assert px[16, 12][:3] == pal.rgb("steel_m1")


def test_the_ordered_dither_is_a_fixed_pattern_in_sprite_space_on_flat_areas_of_at_least_24_px(pal):
    a, b = pal.rgb("floor_1"), pal.rgb("floor_2")
    img = _blob(pal, a, size=(30, 30), at=(1, 1), canvas=(32, 32))
    out = pa.ordered_dither(img, (1, 1, 31, 31), a, b, 2)
    assert out.load()[2, 2][:3] != out.load()[3, 2][:3] or out.load()[2, 2][:3] != out.load()[2, 3][:3]
    assert out.tobytes() == pa.ordered_dither(img, (1, 1, 31, 31), a, b, 2).tobytes()
    with pytest.raises(ValueError):
        pa.ordered_dither(img, (1, 1, 20, 20), a, b, 2)


def test_the_keepout_box_is_the_f006_marker_band_at_d48():
    # CueAnchors.KeepOutBox(1) and (2) in world units, converted at 48 art px per unit.
    marker = 11 / 24
    m1 = ((29 - 40) / 24 - marker / 2, (49 - 21) / 24 - marker / 2)
    m2 = ((41 - 40) / 24 - marker / 2, m1[1])
    x0, x1 = m1[0] * 48, (m2[0] + marker) * 48
    y0, y1 = m1[1] * 48, (m1[1] + marker) * 48
    left, right = pa.PIVOT_TOPLEFT[0] + x0, pa.PIVOT_TOPLEFT[0] + x1
    top, bottom = pa.PIVOT_TOPLEFT[1] - y1, pa.PIVOT_TOPLEFT[1] - y0
    assert (pa.KEEPOUT_BOX[0], pa.KEEPOUT_BOX[2] + 1) == (round(left), round(right))
    assert (pa.KEEPOUT_BOX[1], pa.KEEPOUT_BOX[3] + 1) == (round(top), round(bottom))


# --- the committed Miner ---------------------------------------------------------------------------------------------

def test_the_miner_is_eight_run_frames_and_a_lamps_off_still_on_the_160_by_128_canvas(run_frames, still, manifest, pal):
    assert len(run_frames) == 8 and all(f.size == (160, 128) for f in run_frames + [still])
    run = manifest["entries"][0]
    assert run["fps"] == 8 and run["ppu"] == 48 and run["canvas"] == [160, 128] and run["pivot"] == [0.5, 0.234375]
    assert run["key"] == "F003-MACHINE-MINER" and run["look"] == "F007-A" and run["route"] == "pixel"
    assert manifest["entries"][1]["key"] == "F007-A-MACHINE-MINER-STILL"
    assert pa.check_lamp(run_frames, still, pal).passed


def test_the_committed_frames_match_their_manifest_hashes(manifest):
    for entry in manifest["entries"]:
        for fr in entry["frames"]:
            assert hashlib.sha256((MINER / fr["file"]).read_bytes()).hexdigest() == fr["sha256"], fr["file"]


def test_the_miner_passes_the_a_checks(run_frames, still, pal, manifest):
    frames = run_frames + [still]
    entry = {"canvas": [160, 128], "pivot": manifest["entries"][0]["pivot"], "frames": 8}
    assert checks.check_canvas(frames, pa.CANVAS).passed
    assert pa.check_pivot_a(frames, entry).passed
    assert pa.check_palette_a(frames, pal).passed
    assert checks.check_alpha(frames).passed
    assert pa.check_keepout_a(frames).passed
    assert pa.check_anchors_inside(frames, {"indicator": pa.INDICATOR_ANCHOR, "upgrade": pa.UPGRADE_ANCHOR}).passed
    assert c2.check_key_colour_absent(frames).passed
    fills = {i: pal.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
    assert pa.check_indicator_over_body(frames, pa.INDICATOR_ANCHOR, fills, pal.rgb("ink_0")).passed


def test_the_run_loop_flashes_at_most_three_times_per_second_including_the_lamp_glow(run_frames, pal):
    r = checks.flash_rate(run_frames, 8)
    assert r["maxFlashesPerSecond"] <= 3
    assert max(r["transitions"]) < checks.FLASH_DELTA / 2, "the loop changes well below the flash threshold"
    # The Light2D accent is additive on the lamp only: model it as +gain on the lit pixels of every frame (constant lamp, so the loop gains no flash).
    glow = []
    for f in run_frames:
        g = f.copy()
        px = g.load()
        for y in range(g.height):
            for x in range(g.width):
                if px[x, y][3] and px[x, y][:3] in (pal.rgb("lit_0"), pal.rgb("lit_1")):
                    px[x, y] = (255, 255, 200, 255)
        glow.append(g)
    assert checks.flash_rate(glow, 8)["maxFlashesPerSecond"] <= 3


def test_the_miner_has_no_more_than_28_colours_per_sprite_and_uses_the_baked_lamp_ramp(run_frames, pal):
    for f in run_frames:
        used = {p[:3] for p in f.getdata() if p[3]}
        assert len(used) <= 28
        assert {pal.rgb("lit_0"), pal.rgb("lit_1"), pal.rgb("amber_0")} <= used


def test_the_page_plan_fits_nine_frames_in_one_1_mib_page_and_the_memory_is_inside_the_16_mb_budget(manifest):
    plan = manifest["pagePlan"]
    assert plan["fitsPage"] and plan["frames"] == 9 and plan["pageBytes"] == 1024 * 1024 and plan["contentSize"] == [488, 392]
    mem = manifest["textureMemory"]
    assert mem["minerPageBytes"] <= mem["budgetBytes"] == 16 * 1024 * 1024
    assert mem["plannedScopeUnleveredMiB"] == 10.0


def test_the_provenance_is_complete_including_the_independent_review(manifest):
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    assert missing_provenance_fields(prov, "blender", for_manifest=True) == []
    assert prov["look"] == "F007-A" and prov["artBibleVersion"] == "none (prototype brief)"
    assert prov["artDirectionBrief"]["path"].endswith("reviews/directions/A.md")
    assert prov["rigVersion"]["version"] == "rig-v2" and len(prov["rigVersion"]["sha256"]) == 64
    review = prov["reviewedBy"]
    assert review["verdict"] == "APPROVE_WITH_CONDITIONS" and review["role"].startswith("Art Director") and review["date"] == "2026-11-30"
    assert review["commit"] == "77a83a6762c62e0d70e534a7840cde746ed2705e", "the reviewed commit, written in its own commit after the review"
    assert len(prov["knownGaps"]) == 5
    for src in prov["sources"]:
        assert hashlib.sha256((REPO / src["path"]).read_bytes()).hexdigest() == src["sha256"], src["path"]
    report = json.loads((MINER / "check-report.json").read_text(encoding="utf-8"))
    assert report["passed"] is True


def _blender():
    return BLENDER if os.path.exists(BLENDER) else None


@pytest.mark.skipif(_blender() is None, reason="Blender 5.2.1 not installed; the committed-output tests above still run")
def test_a_fresh_render_reproduces_the_committed_frames_pixel_for_pixel(tmp_path, pal, run_frames, still):
    raw = tmp_path / "raw"
    cmd = [_blender(), "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(MINER / "miner_render.py"), "--",
           "--out", str(raw), "--threads", "2"]
    r = subprocess.run(cmd, capture_output=True, text=True, timeout=900)
    assert r.returncode == 0 and "RENDER-OK" in r.stdout, r.stdout[-800:] + r.stderr[-800:]
    committed = run_frames + [still]
    for i, expected in enumerate(committed):
        beauty = Image.open(raw / ("miner-run-%02d.png" % i)).convert("RGBA")
        mask = Image.open(raw / ("miner-run-%02d.moving.png" % i)).convert("RGBA")
        frame, _ = pa.run_pass(beauty, mask, pal)
        assert frame.tobytes() == expected.tobytes(), "frame %d" % i


def test_the_decision_texts_of_the_provenance_are_what_the_driver_emits_so_a_hand_edit_is_detected():
    """provenance.json is generated by pipeline_miner.py. The static decision texts (no formatted numbers) must occur verbatim in the driver, and the
    review metadata must be carried by the driver, so that a hand edit that a re-run would destroy fails here."""
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    driver = (MINER / "pipeline_miner.py").read_text(encoding="utf-8")
    static = [d for d in prov["decisions"] if d.startswith(("Beat:", "Dither:", "Boom ink"))]
    assert len(static) == 3
    for text in static:
        assert text in driver, text
    assert "peaks on frames 3-4" in prov["decisions"][2] and "peaks on frames 2 to 3" not in driver
    assert 'for key in ("reviewedBy", "knownGaps")' in driver
    assert prov["reviewedBy"].get("session") and len(prov["knownGaps"]) == 5
