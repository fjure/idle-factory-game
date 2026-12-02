"""T622 (F007 direction B): the remaining machines (Smelter, Press, Assembler), the Depot (EMPTY, LOW, HIGH, FULL), the Miner at build-out stage 1 and at finish tier 1, committed under
`art-source/f007/prototype/B/machines/<family>/`, the silhouette table, the glyph record and the 192 px base layer. The committed outputs are checked here; the Blender regeneration test is
skipped when Blender 5.2.1 is missing."""
import hashlib
import itertools
import json
import os
import subprocess
from pathlib import Path

import pytest
from PIL import Image, ImageChops

from art_pipeline import checks_v2 as c2, render_hd_layers as L
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems

REPO = Path(__file__).resolve().parents[3]
B_DIR = REPO / "art-source" / "f007" / "prototype" / "B"
MACHINES = B_DIR / "machines"
MINER = B_DIR / "miner"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v3.blend"
BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
LOOPS = ["smelter", "press", "assembler"]
ALL = LOOPS + ["depot", "miner-s1", "miner-t1"]
GLYPH = (-8, -8)
K = 128.0 / 24.0
PLATE_HALF = 13.0 * K
CANVAS, ORIGIN = (1024, 768), (512, 384)


def manifest_of(fam):
    d = MINER if fam == "miner" else MACHINES / fam
    return d, json.loads((d / "manifest.json").read_text(encoding="utf-8"))


def entry_of(man, layer):
    return next(e for e in man["entries"] if e["layer"] == layer)


def load(d, entry):
    return [Image.open(d / f["file"]).convert("RGBA") for f in entry["files"]]


def silhouette(base, pivot, overlay=None, offset=(0, 0)):
    c = Image.new("L", CANVAS, 0)
    left, top = ORIGIN[0] - round(pivot[0]), ORIGIN[1] - round(pivot[1])
    c.paste(base.getchannel("A").point(lambda v: 255 if v > 8 else 0), (left, top))
    if overlay is not None:
        t = Image.new("L", CANVAS, 0)
        t.paste(overlay.getchannel("A").point(lambda v: 255 if v > 8 else 0), (left + offset[0], top + offset[1]))
        c = ImageChops.lighter(c, t)
    return c


def type_masks():
    types = {}
    d, man = manifest_of("miner")
    ov = entry_of(man, "overlay")
    ovs = load(d, ov)
    masks = []
    for fam in ("miner", "miner-s1", "miner-t1"):
        fd, fm = manifest_of(fam)
        b = entry_of(fm, "base")
        base = load(fd, b)[0]
        masks += [silhouette(base, b["pivotPx"], o, ov["offsetInBaseCanvasPx"]) for o in ovs]
    types["miner"] = masks
    for fam in LOOPS:
        fd, fm = manifest_of(fam)
        b, o = entry_of(fm, "base"), entry_of(fm, "overlay")
        base = load(fd, b)[0]
        types[fam] = [silhouette(base, b["pivotPx"], im, o["offsetInBaseCanvasPx"]) for im in load(fd, o)]
    return types


def iou(a, b):
    inter = ImageChops.logical_and(a, b).histogram()[255]
    union = ImageChops.logical_or(a, b).histogram()[255]
    return inter / union if union else 0.0


@pytest.fixture(scope="module")
def masks():
    return type_masks()


def test_every_new_family_is_committed_with_a_manifest_whose_hashes_match_the_files():
    for fam in ALL:
        d, man = manifest_of(fam)
        assert man["look"] == "F007-B" and man["pipeline"] == "v2-prototype" and man["route"] == "render-hd"
        for entry in man["entries"]:
            for fr in entry["files"]:
                assert hashlib.sha256((d / fr["file"]).read_bytes()).hexdigest() == fr["sha256"], fr["file"]
        base = entry_of(man, "base")
        assert base["ppu"] == 128 and base["look"] == "F007-B"


def test_the_machines_are_a_base_a_fourteen_frame_overlay_and_half_resolution_emissive_and_shadow():
    for fam in LOOPS:
        d, man = manifest_of(fam)
        base, ov = entry_of(man, "base"), entry_of(man, "overlay")
        assert ov["frames"] == 14 and ov["fps"] == 8 and len(ov["files"]) == 14
        assert ov["canvas"][0] * ov["canvas"][1] < base["canvas"][0] * base["canvas"][1]
        for name in ("emissive", "shadow"):
            e = entry_of(man, name)
            assert e["ppu"] == 64 and e["canvas"] == [base["canvas"][0] // 2, base["canvas"][1] // 2] and e["pivot"] == base["pivot"]


def test_the_depot_is_the_empty_body_three_fill_stills_and_two_half_resolution_layers():
    d, man = manifest_of("depot")
    assert entry_of(man, "base")["key"] == "F006-DEPOT-S1-EMPTY"
    fills = [e for e in man["entries"] if e["layer"] == "fill"]
    assert [e["key"] for e in fills] == ["F007-B-DEPOT-FILL-LOW", "F007-B-DEPOT-FILL-HIGH", "F007-B-DEPOT-FILL-FULL"]
    base = entry_of(man, "base")
    for e in fills:
        assert e["frames"] == 1 and e["canvas"][0] * e["canvas"][1] < base["canvas"][0] * base["canvas"][1] / 4, "a small still inside the window, not a full depot render"
    sizes = [sum(1 for v in load(d, e)[0].getchannel("A").getdata() if v) for e in fills]
    assert sizes[0] < sizes[1] < sizes[2], "LOW, HIGH and FULL hold a growing heap"
    for name in ("emissive", "shadow"):
        assert entry_of(man, name)["ppu"] == 64


def test_the_variants_are_base_layers_on_the_miner_canvas_with_the_miner_pivot_and_change_at_least_four_hundred_pixels():
    _, miner = manifest_of("miner")
    mb = entry_of(miner, "base")
    mimg = load(MINER, mb)[0]
    for fam, key in (("miner-s1", "F007-B-MACHINE-MINER-S1"), ("miner-t1", "F007-B-MACHINE-MINER-T1")):
        d, man = manifest_of(fam)
        b = entry_of(man, "base")
        assert b["key"] == key and b["canvas"] == mb["canvas"] and b["pivot"] == mb["pivot"] and b["pivotPx"] == mb["pivotPx"]
        img = load(d, b)[0]
        diff = ImageChops.difference(img.convert("RGB"), mimg.convert("RGB")).convert("L").point(lambda v: 255 if v > 24 else 0)
        assert sum(1 for v in diff.getdata() if v) >= 400
        half = lambda im: im.resize((im.width // 2, im.height // 2), Image.Resampling.BILINEAR)  # noqa: E731
        dh = ImageChops.difference(half(img).convert("RGB"), half(mimg).convert("RGB")).convert("L").point(lambda v: 255 if v > 16 else 0)
        assert sum(1 for v in dh.getdata() if v) >= 100, "readable at 0.5x"


def test_the_layers_are_aligned_in_canvas_space_and_the_emissive_lies_within_the_beauty_union():
    for fam in LOOPS + ["depot"]:
        d, man = manifest_of(fam)
        base = load(d, entry_of(man, "base"))[0]
        emissive, shadow = load(d, entry_of(man, "emissive"))[0], load(d, entry_of(man, "shadow"))[0]
        ovs = load(d, entry_of(man, "overlay")) if fam != "depot" else [im for e in man["entries"] if e["layer"] == "fill" for im in load(d, e)]
        off = entry_of(man, "overlay")["offsetInBaseCanvasPx"] if fam != "depot" else [e for e in man["entries"] if e["layer"] == "fill"][0]["offsetInBaseCanvasPx"]
        r = L.check_layered_alignment(base, emissive, shadow, ovs, tuple(off), 4)
        assert r.passed, (fam, r.details)


def test_every_family_report_passes_every_gate():
    for fam in ALL:
        report = json.loads((MACHINES / fam / "check-report.json").read_text(encoding="utf-8"))
        assert report["passed"] is True, fam
        assert report["memory"]["levered"]["bytesNoMips"] > 0, fam


def test_every_pair_of_machine_types_overlaps_by_at_most_seventy_percent_at_every_stage_tier_and_frame_pair_at_scales_one_and_one_half(masks):
    table = json.loads((MACHINES / "silhouette-iou.json").read_text(encoding="utf-8"))
    assert table["typeFrameCounts"] == {"miner": 42, "smelter": 14, "press": 14, "assembler": 14}
    for scale in (1.0, 0.5):
        scaled = {k: [m if scale == 1.0 else m.resize((int(m.width * scale), int(m.height * scale)), Image.Resampling.BILINEAR).point(lambda v: 255 if v > 127 else 0) for m in v] for k, v in masks.items()}
        scaled = {k: [m.convert("1") for m in v] for k, v in scaled.items()}
        worst = {}
        for a, b in itertools.combinations(sorted(scaled), 2):
            worst["%s/%s" % (a, b)] = max(iou(x, y) for x in scaled[a] for y in scaled[b])
        assert max(worst.values()) <= 0.70, (scale, worst)
        recorded = table["scales"]["%.1f" % scale]["worstPerPair"]
        for k, v in worst.items():
            assert abs(recorded[k] - v) < 0.005, (scale, k, recorded[k], v)


def _under_plate(images_offsets, centre):
    worst = 0
    box = (int(centre[0] - PLATE_HALF), int(centre[1] - PLATE_HALF), int(centre[0] + PLATE_HALF), int(centre[1] + PLATE_HALF))
    for img, off in images_offsets:
        a = Image.new("L", (1200, 1000), 0)
        a.paste(img.getchannel("A").point(lambda v: 255 if v > 8 else 0), (off[0], off[1]))
        worst = max(worst, sum(1 for v in a.crop(box).getdata() if v))
    return worst


def test_the_upgrade_glyph_sits_on_the_body_outside_the_state_indicator_and_clear_of_every_new_overlay_sweep():
    record = json.loads((MACHINES / "glyph.json").read_text(encoding="utf-8"))
    assert record["glyphCentreF006Px"] == {"before": [-18, 12], "after": list(GLYPH)}
    for fam in ["miner"] + LOOPS + ["depot"]:
        d, man = manifest_of(fam)
        base = entry_of(man, "base")
        anchor = (base["pivotPx"][0] + GLYPH[0] * K, base["pivotPx"][1] - GLYPH[1] * K)
        for e in man["entries"]:
            assert abs(e["upgradeGlyphAnchor"][0] - anchor[0]) < 0.01 and abs(e["upgradeGlyphAnchor"][1] - anchor[1]) < 0.01, (fam, e["layer"])
        img = load(d, base)[0]
        assert img.getpixel((int(anchor[0]), int(anchor[1])))[3] == 255, fam
        ind = (base["pivotPx"][0] + 20 * K, base["pivotPx"][1] - 12 * K)
        assert abs(anchor[0] - ind[0]) >= 2 * PLATE_HALF or abs(anchor[1] - ind[1]) >= 2 * PLATE_HALF, "disjoint plates"
        layers = [e for e in man["entries"] if e["layer"] in ("overlay", "fill")]
        pairs = [(im, tuple(e["offsetInBaseCanvasPx"])) for e in layers for im in load(d, e)]
        covered = _under_plate(pairs, anchor)
        rec = record["machines"][fam]
        assert rec["after"]["overlayPixelsUnderPlate"] == covered
        if fam == "miner":
            assert covered < (2 * PLATE_HALF) ** 2 * 0.20, "the T621 carriage sweep reaches the deck front: at most a fifth of the plate (known gap)"
            assert rec["before"]["centreOnBody"] is False and rec["after"]["centreOnBody"] is True
        else:
            assert covered == 0, fam


def test_every_loop_has_fourteen_distinct_frames_no_duplicated_halves():
    for fam in LOOPS:
        d, man = manifest_of(fam)
        base = load(d, entry_of(man, "base"))[0]
        off = tuple(entry_of(man, "overlay")["offsetInBaseCanvasPx"])
        frames = [L.composite_body(base, o, off).tobytes() for o in load(d, entry_of(man, "overlay"))]
        assert len(set(frames)) == 14, fam
        prov = json.loads((MACHINES / fam / "provenance.json").read_text(encoding="utf-8"))
        assert prov["parameters"]["metrics"]["distinctFrames"] == 14


def test_the_texture_memory_of_the_b_machine_families_stays_inside_the_sixteen_megabyte_budget():
    total = 0
    for fam in ["miner"] + ALL:
        _, man = manifest_of(fam)
        total += man["textureMemory"]["levered"]["bytesNoMips"]
        assert man["memoryBudget"]["bytes"] == 16 * 1024 * 1024
    assert 0 < total <= 16 * 1024 * 1024


def test_the_192_px_miner_base_is_one_point_five_times_the_128_crop_and_recorded_for_the_dev_only_side_by_side():
    man = json.loads((MINER / "comparison" / "ppu192-manifest.json").read_text(encoding="utf-8"))
    e = man["entries"][0]
    assert e["key"] == "F007-B-MACHINE-MINER-PPU192" and e["ppu"] == 128 and "2/3" in e["importPpuNote"]
    assert hashlib.sha256((MINER / "comparison" / "ppu192-base.png").read_bytes()).hexdigest() == e["files"][0]["sha256"]
    _, miner = manifest_of("miner")
    mb = entry_of(miner, "base")
    assert e["canvas"] == [round(mb["canvas"][0] * 1.5), round(mb["canvas"][1] * 1.5)]
    assert abs(e["pivotPx"][0] - mb["pivotPx"][0] * 1.5) < 0.01 and abs(e["pivotPx"][1] - mb["pivotPx"][1] * 1.5) < 0.01
    t621 = json.loads((MINER / "comparison" / "ppu192.json").read_text(encoding="utf-8"))
    assert t621["texelRatio"] == pytest.approx(2.25, abs=0.01) and t621["memory"]["ratioLevered"] == pytest.approx(2.25, abs=0.2)
    assert "H" in t621["tag"], "the device capture and the blind side-by-side stay an owner-run H item"


def test_the_provenance_of_every_family_is_complete_and_the_review_is_pending_or_recorded():
    for fam in ALL:
        prov = json.loads((MACHINES / fam / "provenance.json").read_text(encoding="utf-8"))
        assert [m for m in missing_provenance_fields(prov, "render-hd", for_manifest=True) if not m.startswith("reviewedBy")] == [], fam
        assert v2_provenance_problems(prov, for_manifest=True) == [], fam
        assert prov["look"] == "F007-B" and prov["pipeline"] == "v2-prototype" and prov["route"] == "render-hd"
        assert prov["artBibleVersion"] == "none (prototype brief)" and prov["artDirectionBrief"]["path"].endswith("reviews/directions/B.md")
        assert prov["rigVersion"]["version"] == "rig-v3" and hashlib.sha256(RIG.read_bytes()).hexdigest() == prov["rigVersion"]["sha256"]
        assert prov["generatedTextures"] == [] and "node networks" in prov["parameters"]["proceduralTextures"]
        assert isinstance(prov["reviewedBy"], dict)
        assert prov["knownGaps"] and prov["decisions"]
        for src in prov["sources"]:
            assert hashlib.sha256((REPO / src["path"]).read_bytes()).hexdigest() == src["sha256"], (fam, src["path"])
        for out in prov["outputs"]:
            assert hashlib.sha256((REPO / out["path"]).read_bytes()).hexdigest() == out["sha256"], (fam, out["path"])


def test_the_art_director_review_is_recorded_with_its_conditions_f1_to_f5_in_every_family_and_the_192_manifest():
    for fam in ALL:
        prov = json.loads((MACHINES / fam / "provenance.json").read_text(encoding="utf-8"))
        r = prov["reviewedBy"]
        assert r["verdict"] == "APPROVE_WITH_CONDITIONS" and r["date"] == "2026-12-02" and r["commit"] == "703db2f23a8376a74b8d7268361451b577953584", fam
        assert r["role"].startswith("Art Director") and r["conditions"] == ["F1", "F2", "F3", "F4", "F5"] and "APPROVED WITH CONDITIONS on 703db2f2" in r["summary"]
        assert any(g.startswith("Art Director F3") for g in prov["knownGaps"]), fam
    smelter = json.loads((MACHINES / "smelter" / "provenance.json").read_text(encoding="utf-8"))
    depot = json.loads((MACHINES / "depot" / "provenance.json").read_text(encoding="utf-8"))
    assert any(g.startswith("Art Director F1") for g in smelter["knownGaps"]) and any(g.startswith("Art Director F2") for g in depot["knownGaps"])
    for fam in ("miner-s1", "miner-t1"):
        assert any(g.startswith("Art Director F4") for g in json.loads((MACHINES / fam / "provenance.json").read_text(encoding="utf-8"))["knownGaps"])
    man = json.loads((MINER / "comparison" / "ppu192-manifest.json").read_text(encoding="utf-8"))
    assert man["review"]["note"].startswith("Art Director F5")


def test_the_known_gaps_and_decisions_are_generated_by_the_driver_so_a_hand_edit_is_detected():
    driver = (MACHINES / "pipeline_b_machines.py").read_text(encoding="utf-8")
    for fam in ALL:
        prov = json.loads((MACHINES / fam / "provenance.json").read_text(encoding="utf-8"))
        assert all(g[:80] in driver for g in prov["knownGaps"]), fam
        assert all(d[:80] in driver for d in prov["decisions"]), fam


def test_the_machines_render_script_reads_the_miner_script_and_keeps_the_prototype_out_of_release():
    text = (MACHINES / "machines_render.py").read_text(encoding="utf-8")
    assert "miner_render.py" in text and "never copied" in text
    assert "Art/F007/Prototype" not in text


def _blender():
    return BLENDER if os.path.exists(BLENDER) else None


@pytest.mark.skipif(_blender() is None, reason="Blender 5.2.1 not installed; the committed-output tests above still run")
def test_a_fresh_low_sample_render_of_the_press_base_runs_and_stays_within_the_committed_canvas(tmp_path):
    cmd = [_blender(), "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(MACHINES / "machines_render.py"), "--", "--family", "press", "--out", str(tmp_path), "--samples", "8",
           "--only", "base"]
    r = subprocess.run(cmd, capture_output=True, text=True)
    assert r.returncode == 0 and "RENDER-OK" in r.stdout, r.stdout[-800:] + r.stderr[-800:]
    raw = Image.open(tmp_path / "base.png").convert("RGBA")
    _, man = manifest_of("press")
    base = entry_of(man, "base")
    bb = raw.getchannel("A").getbbox()
    committed = load(MACHINES / "press", base)[0].getchannel("A").getbbox()
    assert abs((bb[2] - bb[0]) - (committed[2] - committed[0])) <= 12 and abs((bb[3] - bb[1]) - (committed[3] - committed[1])) <= 12
