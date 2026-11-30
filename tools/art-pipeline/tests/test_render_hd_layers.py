"""T621: the layered render-hd helpers (crop plan, shadow strength, alignment in canvas space, ring contrast, memory, page plan)."""
import pytest
from PIL import Image

from art_pipeline import checks_v2 as c2, render_hd_layers as L


def _rect(size, box, rgba):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    for y in range(box[1], box[3]):
        for x in range(box[0], box[2]):
            img.putpixel((x, y), rgba)
    return img


def test_the_shadow_layer_scales_by_the_cap_and_cuts_the_faint_tail():
    raw = Image.new("RGBA", (4, 1), (0, 0, 0, 0))
    for x, a in enumerate((255, 100, 8, 0)):
        raw.putpixel((x, 0), (0, 0, 0, a))
    out = L.shadow_layer(raw, 0.30, (62, 80, 118))
    assert [out.getpixel((x, 0))[3] for x in range(4)] == [round(255 * 0.30), 30, 0, 0]
    assert out.getpixel((0, 0))[:3] == (62, 80, 118)


def test_the_crop_plan_is_even_aligned_and_keeps_one_pivot_for_the_half_resolution_layers():
    base = _rect((64, 48), (11, 9, 40, 30), (200, 200, 200, 255))
    emissive = _rect((32, 24), (10, 8, 14, 12), (255, 211, 107, 255))
    shadow = _rect((32, 24), (12, 10, 26, 18), (60, 80, 120, 40))
    overlays = [_rect((64, 48), (20, 10 + i, 30, 20 + i), (255, 255, 255, 255)) for i in range(3)]
    plan = L.plan_crops(base, emissive, shadow, overlays, padding=4)
    x0, y0, x1, y1 = plan.base_box
    assert x0 % 2 == y0 % 2 == x1 % 2 == y1 % 2 == 0
    assert plan.pivot_px == (32 - x0, 24 - y0)
    assert plan.canvas == (x1 - x0, y1 - y0)
    assert plan.overlay_offset_px == (plan.overlay_box[0] - x0, plan.overlay_box[1] - y0)


def _layers(offset_ok=True):
    base = _rect((40, 30), (4, 4, 36, 26), (150, 160, 170, 255))
    emissive = _rect((20, 15), (4, 4, 8, 8), (255, 211, 107, 255))
    shadow = _rect((20, 15), (2, 2, 18, 13), (62, 80, 118, 40))
    ov = [_rect((14, 14), (4, 4, 10, 10), (200, 100, 50, 255))]
    return base, emissive, shadow, ov


def test_a_correct_layer_set_passes_the_canvas_space_alignment_check():
    base, emissive, shadow, ov = _layers()
    assert L.check_layered_alignment(base, emissive, shadow, ov, (10, 10), padding=4).passed


def test_a_separately_trimmed_half_resolution_layer_fails_the_alignment_check():
    base, emissive, shadow, ov = _layers()
    r = L.check_layered_alignment(base, emissive.crop((0, 0, 18, 15)), shadow, ov, (10, 10), padding=4)
    assert not r.passed and "not half" in " ".join(r.details["problems"])


def test_an_emissive_pixel_outside_every_beauty_layer_fails_the_check():
    base, emissive, shadow, ov = _layers()
    emissive.putpixel((18, 13), (255, 211, 107, 255))
    r = L.check_layered_alignment(base, emissive, shadow, ov, (10, 10), padding=4)
    assert not r.passed and r.details["emissiveOutsideBeauty"] > 0


def test_the_indicator_geometry_scales_the_f006_constants_to_128_px_per_unit():
    g = L.indicator_geometry((100.0, 200.0))
    assert g["indicator"] == pytest.approx((100 + 20 * 128 / 24, 200 - 12 * 128 / 24))
    assert g["plateHalf"] == pytest.approx(13 * 128 / 24)
    assert g["keepOut"] == pytest.approx((100 - 0.6875 * 128, 200 - 1.3958 * 128, 100 + 0.2708 * 128, 200 - 0.9375 * 128))


def test_the_ring_contrast_passes_on_light_steel_and_fails_on_a_mid_dark_tone():
    fills = {"cue_dim": (0x8b, 0x93, 0xa5)}
    ink = (0x14, 0x12, 0x1c)
    light = Image.new("RGBA", (60, 60), (200, 205, 215, 255))
    assert L.check_ring_contrast([light], (30, 30), 10, fills, ink, band=4).passed
    mid = Image.new("RGBA", (60, 60), (80, 85, 95, 255))
    assert not L.check_ring_contrast([mid], (30, 30), 10, fills, ink, band=4).passed


def test_the_keepout_check_reports_content_inside_the_box_and_ignores_the_rest():
    img = Image.new("RGBA", (50, 50), (0, 0, 0, 0))
    assert L.check_keepout_layers([img], (10, 10, 20, 20)).passed
    img.putpixel((12, 12), (255, 255, 255, 255))
    assert not L.check_keepout_layers([img], (10, 10, 20, 20)).passed


def test_the_memory_report_gives_the_levered_figure_below_the_unlevered_one():
    m = L.memory_report((430, 340), (200, 190), 14, (215, 170), (215, 170), 16 * 1024 * 1024)
    assert m["levered"]["bytesNoMips"] < m["unlevered"]["bytesNoMips"]
    assert m["levered"]["bytesFullChain"] > m["levered"]["bytesNoMips"]
    assert sorted(m["levered"]["setPassMaterials"]) == ["body", "emissive-additive", "shadow-multiply"]
    assert c2.texture_bytes(430, 340, "ASTC_6x6", False) == 64978


def test_the_shelf_packer_reports_pages_and_rejects_a_sprite_wider_than_a_page():
    assert L.shelf_pack([(200, 190)] * 14)["pages"] >= 3
    with pytest.raises(ValueError):
        L.shelf_pack([(600, 100)])


def test_the_flash_check_passes_for_a_constant_emissive_over_a_still_body_and_the_noise_check_flags_a_different_render():
    body = Image.new("RGBA", (20, 20), (120, 130, 140, 255))
    em = _rect((10, 10), (2, 2, 5, 5), (255, 211, 107, 255))
    assert L.check_flash_layers([body] * 14, em, 8).passed
    other = Image.new("RGBA", (20, 20), (160, 130, 140, 255))
    assert not L.check_noise(body, other).passed


def test_the_highlight_clip_check_counts_opaque_channels_above_250():
    img = Image.new("RGBA", (10, 10), (100, 100, 100, 255))
    assert L.check_highlight_clip([img]).passed
    for x in range(10):
        img.putpixel((x, 0), (255, 255, 255, 255))
    r = L.check_highlight_clip([img])
    assert not r.passed and r.details["worstShare"] == pytest.approx(0.1)
    translucent = Image.new("RGBA", (10, 10), (255, 255, 255, 100))
    assert L.clipped_share(translucent) == 0.0


def _seam_scene(hull_rgb, plate_rgb):
    body = Image.new("RGBA", (100, 60), (0, 0, 0, 0))
    mask = Image.new("RGBA", (100, 60), (0, 0, 0, 255))
    for y in range(60):
        for x in range(100):
            if y < 30:
                body.putpixel((x, y), hull_rgb + (255,))
                mask.putpixel((x, y), (255, 0, 0, 255))
            else:
                body.putpixel((x, y), plate_rgb + (255,))
                mask.putpixel((x, y), (0, 0, 255, 255))
    return body, mask


def test_the_seam_check_passes_when_the_hull_is_darker_than_the_plate_and_fails_when_they_match():
    body, mask = _seam_scene((60, 66, 80), (200, 205, 215))
    ok = L.check_seam_separation(body, mask)
    assert ok.passed and ok.details["ratio"] > 1.5 and ok.details["hullSeamPixels"] > 0
    body, mask = _seam_scene((150, 155, 165), (160, 165, 175))
    bad = L.check_seam_separation(body, mask)
    assert not bad.passed and bad.details["ratio"] < 1.5


def test_the_seam_check_fails_closed_without_a_seam():
    body = Image.new("RGBA", (40, 40), (100, 100, 100, 255))
    mask = Image.new("RGBA", (40, 40), (255, 0, 0, 255))
    r = L.check_seam_separation(body, mask)
    assert not r.passed and "no hull / plate seam" in r.details["problem"]
