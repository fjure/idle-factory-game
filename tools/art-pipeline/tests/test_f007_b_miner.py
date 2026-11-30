"""T621 (F007 direction B): the committed first machine (Miner, stage 0) under `art-source/f007/prototype/B/miner/`: four layers, the layered checks on the
committed PNGs, the manifest, the memory figures, the provenance and the generated-text guard. The Blender regeneration test is skipped when Blender 5.2.1 is
not installed."""
import hashlib
import json
import os
import subprocess
from pathlib import Path

import pytest
from PIL import Image

from art_pipeline import checks_v2 as c2, render_hd_layers as L
from art_pipeline.palette import PALETTE_V1_PATH, load_palette
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems

REPO = Path(__file__).resolve().parents[3]
MINER = REPO / "art-source" / "f007" / "prototype" / "B" / "miner"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v3.blend"
BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
ASSET = "f007-b-miner"


@pytest.fixture(scope="module")
def manifest():
    return json.loads((MINER / "manifest.json").read_text(encoding="utf-8"))


@pytest.fixture(scope="module")
def layers():
    d = MINER / "layers"
    return {"base": Image.open(d / (ASSET + ".base.png")).convert("RGBA"), "emissive": Image.open(d / (ASSET + ".emissive.png")).convert("RGBA"),
            "shadow": Image.open(d / (ASSET + ".shadow.png")).convert("RGBA"),
            "overlays": [Image.open(d / ("%s-overlay_%02d.png" % (ASSET, i))).convert("RGBA") for i in range(14)]}


def _entry(manifest, layer):
    return next(e for e in manifest["entries"] if e["layer"] == layer)


def test_the_miner_is_a_base_a_fourteen_frame_overlay_and_half_resolution_emissive_and_shadow(manifest, layers):
    base = _entry(manifest, "base")
    assert base["key"] == "F003-MACHINE-MINER" and base["look"] == "F007-B" and base["route"] == "render-hd" and base["ppu"] == 128
    assert list(layers["base"].size) == base["canvas"]
    ov = _entry(manifest, "overlay")
    assert ov["frames"] == 14 and ov["fps"] == 8 and len(layers["overlays"]) == 14 and all(list(o.size) == ov["canvas"] for o in layers["overlays"])
    assert ov["canvas"][0] * ov["canvas"][1] < base["canvas"][0] * base["canvas"][1]
    for name in ("emissive", "shadow"):
        e = _entry(manifest, name)
        assert e["ppu"] == 64 and layers[name].size == (base["canvas"][0] // 2, base["canvas"][1] // 2) and e["pivot"] == base["pivot"]


def test_the_committed_layers_match_their_manifest_hashes(manifest):
    for entry in manifest["entries"]:
        for fr in entry["files"]:
            assert hashlib.sha256((MINER / fr["file"]).read_bytes()).hexdigest() == fr["sha256"], fr["file"]


def test_the_layers_are_aligned_in_canvas_space_and_the_emissive_lies_within_the_beauty_union(layers, manifest):
    offset = tuple(_entry(manifest, "overlay")["offsetInBaseCanvasPx"])
    r = L.check_layered_alignment(layers["base"], layers["emissive"], layers["shadow"], layers["overlays"], offset, 4)
    assert r.passed, r.details


def test_the_miner_passes_the_geometry_flash_keepout_anchor_and_contrast_checks(layers, manifest):
    base = _entry(manifest, "base")
    offset = tuple(_entry(manifest, "overlay")["offsetInBaseCanvasPx"])
    bodies = [L.composite_body(layers["base"], o, offset) for o in layers["overlays"]]
    entry = {"canvas": base["canvas"], "pivot": base["pivot"], "frames": 14}
    assert all(r.passed for r in c2.check_v2_geometry(bodies, entry))
    assert c2.check_key_colour_absent([layers["base"], layers["emissive"], layers["shadow"]] + layers["overlays"]).passed
    assert L.check_flash_layers(bodies, layers["emissive"], 8).passed
    geo = L.indicator_geometry((base["pivotPx"][0], base["pivotPx"][1]))
    assert L.check_keepout_layers(bodies, geo["keepOut"]).passed
    assert L.check_anchors_on_body(bodies, {"indicator": geo["indicator"]}).passed
    pal = load_palette(PALETTE_V1_PATH)
    fills = {i: pal.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
    assert L.check_ring_contrast(bodies, geo["indicator"], geo["plateHalf"], fills, pal.rgb("ink_0")).passed


def test_the_highlights_stay_unclipped_and_the_hull_separates_from_the_plate_at_the_seam(layers, manifest):
    offset = tuple(_entry(manifest, "overlay")["offsetInBaseCanvasPx"])
    bodies = [L.composite_body(layers["base"], o, offset) for o in layers["overlays"]]
    clip = L.check_highlight_clip(bodies)
    assert clip.passed and clip.details["worstShare"] <= 0.02, clip.details
    mask = Image.open(MINER / "check-aux" / "seam-mask.png").convert("RGBA")
    assert mask.size == layers["base"].size
    seam = L.check_seam_separation(layers["base"], mask)
    assert seam.passed and seam.details["ratio"] >= 1.5, seam.details


def test_the_shadow_strength_never_exceeds_the_cap_and_the_lamp_mask_keeps_the_key_hue_band(layers):
    import colorsys

    assert layers["shadow"].getchannel("A").getextrema()[1] <= round(255 * 0.30)
    px = layers["emissive"].load()
    lit = 0
    for y in range(layers["emissive"].height):
        for x in range(layers["emissive"].width):
            r, g, b, a = px[x, y]
            if a >= 64:
                lit += 1
                hue = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0] * 360
                assert 28.0 <= hue <= 58.0, (x, y, (r, g, b, a), hue)        # WB v0.3 key hue 42 +/- 12 (a little slack for 8-bit edges)
            assert not (a == 255 and (r, g, b) == (0, 0, 0)), "opaque black in the mask (transparent bounce limit)"
    assert lit > 50


def test_the_check_report_passes_and_records_reproducibility_alignment_and_the_memory_figures(manifest):
    report = json.loads((MINER / "check-report.json").read_text(encoding="utf-8"))
    assert report["passed"] is True
    names = {r["name"] for r in report["assets"][ASSET]}
    assert {"layer_alignment", "reproducibility", "noise", "flash", "marker_keepout", "indicator_contrast", "texture_memory", "provenance", "highlight_clip", "seam_separation"} <= names
    mem = manifest["textureMemory"]
    assert mem["levered"]["bytesNoMips"] < mem["unlevered"]["bytesNoMips"] < manifest["memoryBudget"]["bytes"] == 16 * 1024 * 1024
    assert mem["levered"]["setPassMaterials"] == ["body", "emissive-additive", "shadow-multiply"]
    assert report["metrics"]["worstPlateContrast"] >= 3.0
    assert report["metrics"]["highlightClipShareWorst"] <= 0.02 and report["metrics"]["seamSeparationRatio"] >= 1.5


def test_the_ppu192_test_is_recorded_with_the_derived_memory_and_the_device_part_tagged_h():
    study = json.loads((MINER / "comparison" / "ppu192.json").read_text(encoding="utf-8"))
    assert study["ppuBase"] == 128 and study["ppuTest"] == 192
    assert study["texelRatio"] == pytest.approx(2.25, rel=0.02)
    assert study["memory"]["ratioLevered"] == pytest.approx(2.25, rel=0.05)
    assert "H" in study["tag"]


def test_the_agx_comparison_is_recorded_and_standard_stays_the_shipped_transform():
    rec = json.loads((MINER / "comparison" / "agx-vs-standard.json").read_text(encoding="utf-8"))
    assert {"Standard", "AgX"} <= set(rec) and "never imported" in rec["note"]


def test_the_provenance_is_complete_and_names_the_brief_rig_and_procedural_textures():
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    assert [m for m in missing_provenance_fields(prov, "render-hd", for_manifest=True) if not m.startswith("reviewedBy")] == []
    assert v2_provenance_problems(prov, for_manifest=True) == []
    assert prov["look"] == "F007-B" and prov["pipeline"] == "v2-prototype" and prov["route"] == "render-hd"
    assert prov["artBibleVersion"] == "none (prototype brief)" and prov["artDirectionBrief"]["path"].endswith("reviews/directions/B.md")
    assert prov["rigVersion"]["version"] == "rig-v3" and hashlib.sha256(RIG.read_bytes()).hexdigest() == prov["rigVersion"]["sha256"]
    assert prov["generatedTextures"] == [] and "node networks" in prov["parameters"]["proceduralTextures"]
    assert prov["renderPasses"] == ["beauty", "shadow", "emissiveMask"]
    assert prov["parameters"]["denoiser"] is False and prov["parameters"]["viewTransform"] == "Standard"
    for src in prov["sources"]:
        assert hashlib.sha256((REPO / src["path"]).read_bytes()).hexdigest() == src["sha256"], src["path"]
    for out in prov["outputs"]:
        assert hashlib.sha256((REPO / out["path"]).read_bytes()).hexdigest() == out["sha256"], out["path"]


def test_the_decision_texts_and_the_review_carry_over_are_generated_by_the_driver_so_a_hand_edit_is_detected():
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    driver = (MINER / "pipeline_miner.py").read_text(encoding="utf-8")
    static = [d for d in prov["decisions"] if d.startswith(("Beat", "Light:", "Tileable", "Shadow:", "Reproducibility:"))]
    assert len(static) >= 4
    for text in static:
        assert text.split("%")[0][:80] in driver, text[:60]
    assert 'for key in ("reviewedBy",)' in driver
    review = prov["reviewedBy"]
    assert review["verdict"] == "APPROVE_WITH_CONDITIONS" and review["role"].startswith("Art Director") and review["date"] == "2026-11-30"
    assert review["commit"] == "34b7c09fb99aafa9bc109c455c6ae65a0d2efdff", "the reviewed commit, written in its own commit after the re-review"
    assert review.get("session")
    assert prov["knownGaps"] and all(g in driver for g in prov["knownGaps"]), "the known gaps are generated by the driver"
    assert any("upgrade-glyph" in g for g in prov["knownGaps"]) and any("192" in g for g in prov["knownGaps"]) and any("Static feed rail" in g for g in prov["knownGaps"])


def _blender():
    return BLENDER if os.path.exists(BLENDER) else None


@pytest.mark.skipif(_blender() is None, reason="Blender 5.2.1 not installed; the committed-output tests above still run")
def test_a_fresh_render_reproduces_the_committed_base_within_the_reproducibility_tolerance(tmp_path, layers):
    raw = tmp_path / "raw"
    prov = json.loads((MINER / "provenance.json").read_text(encoding="utf-8"))
    cmd = [_blender(), "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(MINER / "miner_render.py"), "--",
           "--out", str(raw), "--threads", "2", "--samples", str(prov["parameters"]["samples"]), "--only", "base"]
    r = subprocess.run(cmd, capture_output=True, text=True, timeout=1800)
    assert r.returncode == 0 and "RENDER-OK" in r.stdout, r.stdout[-800:] + r.stderr[-800:]
    fresh = Image.open(raw / "base.png").convert("RGBA")
    metrics = json.loads((MINER / "check-report.json").read_text(encoding="utf-8"))["metrics"]
    pivot = metrics["pivotPx"]
    x0, y0 = int(round(fresh.width / 2 - pivot[0])), int(round(fresh.height / 2 - pivot[1]))
    cw, ch = metrics["canvasPx"]
    crop = L.dilate_edges(fresh.crop((x0, y0, x0 + cw, y0 + ch)), 2)
    assert c2.check_reproducibility(layers["base"], crop).passed
