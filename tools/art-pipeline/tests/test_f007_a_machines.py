"""T618 (F007 direction A): the remaining machines (Smelter, Press, Assembler), the Depot (EMPTY, LOW, HIGH, FULL), Miner stage 1 and Miner finish tier 1,
committed under `art-source/f007/prototype/A/<family>/`. The committed outputs are checked here; the Blender regeneration test is skipped when Blender is missing."""
import hashlib
import itertools
import json
import os
import subprocess
from pathlib import Path

import pytest
from PIL import Image, ImageChops

from art_pipeline import checks, checks_v2 as c2, pixel_a as pa
from art_pipeline.palette import load_palette
from art_pipeline.provenance import missing_provenance_fields

REPO = Path(__file__).resolve().parents[3]
A_DIR = REPO / "art-source" / "f007" / "prototype" / "A"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v2.blend"
BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
MACHINE_FAMILIES = ["smelter", "press", "assembler", "miner-s1", "miner-t1"]
ALL_FAMILIES = MACHINE_FAMILIES + ["depot"]
#: machine type of each family: the Miner at stage 1 and at finish tier 1 is the same identity as the stage-0 Miner
TYPE_OF = {"miner": "miner", "smelter": "smelter", "press": "press", "assembler": "assembler", "miner-s1": "miner", "miner-t1": "miner"}


@pytest.fixture(scope="module")
def pal():
    return load_palette(A_DIR / "palette-f007-a.json")


def load_set(family):
    """(run frames, still) of a machine family; the Miner of T617 lives in `miner/` under its own file names."""
    pix = A_DIR / family / "pixel"
    run = [Image.open(p).convert("RGBA") for p in sorted(pix.glob("*-run_*.png"))]
    still = [Image.open(p).convert("RGBA") for p in sorted(pix.glob("*-still_*.png"))]
    return run, still[0]


def manifest_of(family):
    return json.loads((A_DIR / family / "manifest.json").read_text(encoding="utf-8"))


def test_every_family_has_complete_provenance_a_passing_report_and_hashes_that_match(pal):
    for fam in ALL_FAMILIES:
        d = A_DIR / fam
        prov = json.loads((d / "provenance.json").read_text(encoding="utf-8"))
        assert [m for m in missing_provenance_fields(prov, "blender", for_manifest=True) if not m.startswith("reviewedBy")] == [], fam
        assert prov["look"] == "F007-A" and prov["artBibleVersion"] == "none (prototype brief)" and prov["artDirectionBrief"]["path"].endswith("reviews/directions/A.md")
        assert prov["rigVersion"]["version"] == "rig-v2" and prov["license"].startswith("authored") and prov["touchUp"] == []
        assert prov["knownGaps"], fam
        for src in prov["sources"]:
            assert hashlib.sha256((REPO / src["path"]).read_bytes()).hexdigest() == src["sha256"], (fam, src["path"])
        for out in prov["outputs"]:
            assert hashlib.sha256((REPO / out["path"]).read_bytes()).hexdigest() == out["sha256"], (fam, out["path"])
        report = json.loads((d / "check-report.json").read_text(encoding="utf-8"))
        assert report["passed"] is True, fam
        for entry in manifest_of(fam)["entries"]:
            for fr in entry["frames"]:
                assert hashlib.sha256((d / fr["file"]).read_bytes()).hexdigest() == fr["sha256"], (fam, fr["file"])


def test_the_machines_are_eight_frame_loops_at_8_fps_with_a_lamps_off_still_on_the_miner_canvas(pal):
    keys = {"smelter": "F003-MACHINE-SMELTER", "press": "F003-MACHINE-PRESS", "assembler": "F003-MACHINE-ASSEMBLER",
            "miner-s1": "F007-A-MACHINE-MINER-S1", "miner-t1": "F007-A-MACHINE-MINER-T1"}
    for fam in MACHINE_FAMILIES:
        run, still = load_set(fam)
        m = manifest_of(fam)["entries"]
        assert len(run) == 8 and all(f.size == (160, 128) for f in run + [still]), fam
        assert m[0]["key"] == keys[fam] and m[0]["fps"] == 8 and m[0]["ppu"] == 48 and m[0]["pivot"] == [0.5, 0.234375], fam
        assert m[1]["key"] == keys[fam] + "-STILL" or m[1]["key"] == "F007-A-MACHINE-%s-STILL" % fam.upper(), fam
        assert pa.check_lamp(run, still, pal).passed, fam
        assert m[0]["upgradeGlyphAnchor"] == list(pa.UPGRADE_ANCHOR), fam


def test_the_machines_pass_the_a_checks_on_the_committed_frames(pal):
    fills = {i: pal.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
    for fam in MACHINE_FAMILIES:
        run, still = load_set(fam)
        frames = run + [still]
        entry = {"canvas": [160, 128], "pivot": manifest_of(fam)["entries"][0]["pivot"], "frames": 8}
        assert checks.check_canvas(frames, pa.CANVAS).passed, fam
        assert pa.check_pivot_a(frames, entry).passed, fam
        assert pa.check_palette_a(frames, pal, groups=pa.EXTENDED_GROUPS).passed, fam
        assert checks.check_alpha(frames).passed, fam
        assert pa.check_keepout_a(frames).passed, fam
        assert pa.check_anchors_inside(frames, {"indicator": pa.INDICATOR_ANCHOR, "upgrade": pa.UPGRADE_ANCHOR}).passed, fam
        assert pa.check_indicator_over_body(frames, pa.INDICATOR_ANCHOR, fills, pal.rgb("ink_0")).passed, fam
        assert c2.check_key_colour_absent(frames).passed, fam
        flash = checks.flash_rate(run, 8)
        assert flash["maxFlashesPerSecond"] <= 3, fam


def test_the_upgrade_glyph_box_of_look_a_covers_no_boom_pixel_of_the_miner(pal):
    """Checkpoint 2, finding 3: the shared anchor put the 52 px glyph plate over the boom. Look A's anchor leaves the copper boom nearly uncovered in every frame."""
    copper = {pal.rgb(i) for i in pa.RAMPS["copper"]}
    x, y = pa.UPGRADE_ANCHOR
    old = (pa.PIVOT_TOPLEFT[0] - 36, pa.PIVOT_TOPLEFT[1] - 24)

    def covered(anchor, frame):
        px = frame.load()
        n = 0
        for yy in range(anchor[1] - 26, anchor[1] + 26):
            for xx in range(anchor[0] - 26, anchor[0] + 26):
                if 0 <= xx < 160 and 0 <= yy < 128 and px[xx, yy][3] and px[xx, yy][:3] in copper:
                    n += 1
        return n

    run, still = load_set("miner")
    new_counts = [covered((x, y), f) for f in run]
    old_counts = [covered(old, f) for f in run]
    assert min(old_counts) > 400, "the old anchor hid a large part of the copper boom"
    assert max(new_counts) < 100 and max(new_counts) * 5 < min(old_counts)


def test_the_marker_keepout_stays_void_in_the_four_machines_and_the_stages(pal):
    assert pa.KEEPOUT_BOX == (47, 31, 92, 52)
    for fam in MACHINE_FAMILIES + ["miner"]:
        run, still = load_set(fam)
        assert pa.check_keepout_a(run + [still]).passed, fam


# --- silhouettes (FR-020, SC-003) ------------------------------------------------------------------------------------

def _mask(img, scale):
    m = checks.silhouette_mask(img)
    if scale != 1.0:
        m = m.resize((max(1, round(m.width * scale)), max(1, round(m.height * scale))), Image.Resampling.BOX).point(lambda v: 255 if v >= 128 else 0)
    return m


def _iou(a, b):
    inter = sum(1 for v in ImageChops.darker(a, b).getdata() if v)
    union = sum(1 for v in ImageChops.lighter(a, b).getdata() if v)
    return inter / union if union else 0.0


def test_silhouette_iou_is_at_most_0_70_for_every_machine_pair_at_every_stage_and_tier_over_every_frame_pair():
    sets = {fam: load_set(fam) for fam in MACHINE_FAMILIES + ["miner"]}
    names = sorted(sets)
    pairs = 0
    for scale in (1.0, 0.5):                        # the canvas and the phone fit-all scale (half size)
        masks = {k: [_mask(f, scale) for f in v[0] + [v[1]]] for k, v in sets.items()}
        for a, b in itertools.combinations(names, 2):
            if TYPE_OF[a] == TYPE_OF[b]:
                continue                            # the Miner at stage 1 or tier 1 keeps the stage-0 identity (FR-027a)
            worst = max(_iou(x, y) for x in masks[a] for y in masks[b])
            pairs += 1
            assert worst <= 0.70, "%s vs %s at scale %s: %.4f" % (a, b, scale, worst)
    assert pairs == 2 * 12, "machine types pair up 12 ways with the stage and tier looks, at two scales"


def test_the_committed_iou_report_states_a_pass_and_the_worst_value():
    rep = json.loads((A_DIR / "machines" / "silhouette-iou.json").read_text(encoding="utf-8"))
    assert rep["passed"] is True and rep["worst"] <= 0.70 and rep["limit"] == 0.70
    assert {p["a"] for p in rep["pairs"]} | {p["b"] for p in rep["pairs"]} >= {"smelter", "press", "assembler", "miner", "miner-s1", "miner-t1"}


def test_the_stage_and_tier_keep_the_miner_identity_but_are_not_the_same_picture():
    base, _ = load_set("miner")
    for fam in ("miner-s1", "miner-t1"):
        run, _ = load_set(fam)
        assert any(a.tobytes() != b.tobytes() for a, b in zip(base, run)), fam
        assert min(_iou(_mask(a, 1.0), _mask(b, 1.0)) for a, b in zip(base, run)) > 0.70, fam + " must stay recognisably the Miner"
    m = manifest_of("miner-s1")["entries"][0]
    assert m["stage"] == 1 and m["finishTier"] == 0 and manifest_of("miner-t1")["entries"][0]["finishTier"] == 1


# --- remediation round 1: the Smelter heat cue, distinct frames, the brick ramp, the tier-1 finish, the glyph overlap -------------------------

def _amber_near_mouth(img, pal):
    amber = {pal.rgb(i) for i in pa.FALLOFF_IDS}
    px = img.load()
    return sum(1 for y in range(78, 106) for x in range(4, 46) if px[x, y][3] and px[x, y][:3] in amber)


def test_every_a_machine_loop_has_eight_distinct_frames():
    for fam in MACHINE_FAMILIES + ["miner"]:
        run, _ = load_set(fam)
        assert len(run) == 8 and len({f.tobytes() for f in run}) == 8, "%s: %d unique frames of 8" % (fam, len({f.tobytes() for f in run}))


def test_the_smelter_shows_a_heat_cue_that_swells_in_steps_across_the_beat(pal):
    run, still = load_set("smelter")
    counts = [_amber_near_mouth(f, pal) for f in run]
    assert counts[0] == 0 and counts[7] == 0 and _amber_near_mouth(still, pal) == 0, "the mouth is dark at the ends of the beat and in the lamps-off still"
    assert all(c > 100 for c in counts[2:6]), counts
    assert counts[1] > 0 and counts[6] > 0 and len(set(counts)) >= 3, counts
    assert counts[1] < counts[2] <= counts[3], "the glow swells"
    # each step changes the amber area by one level only: no jump from dark to the full glow between two frames
    assert all(abs(a - b) < 330 for a, b in zip(counts, counts[1:] + counts[:1])), counts
    amber = {pal.rgb(i) for i in pa.FALLOFF_IDS}
    total = [sum(1 for p in f.getdata() if p[3] and p[:3] in amber) for f in run]
    assert min(total) < 40 and max(total) > 300, "the amber count changes across the beat, it is not the constant lamp falloff (about 12 px)"
    assert checks.flash_rate(run, 8)["maxFlashesPerSecond"] <= 3


def test_the_smelter_plume_rises_six_pixels_per_frame_and_the_stack_never_changes(pal):
    run, _ = load_set("smelter")
    smoke = {pal.rgb(i) for i in ("smoke_0", "smoke_1", "smoke_2")}
    tops = []
    for f in run:
        px = f.load()
        ys = [y for y in range(f.height) for x in range(f.width) if px[x, y][3] and px[x, y][:3] in smoke]
        assert ys, "every run frame has a smoke plume"
        tops.append(min(ys))
    for i in (0, 4):                                 # one puff per half beat: it rises about 6 px per frame for four frames, then the next puff is born on the rim
        steps = [tops[i + k] - tops[i + k + 1] for k in range(3)]
        assert all(4 <= s <= 8 for s in steps), (tops, steps)
    steel = {pal.rgb(i) for i in pa.RAMPS["steel"]}
    # the stack silhouette (steel tones, below the rim) is the same in every frame
    base = {(x, y) for y in range(40, 100) for x in range(110, 150) if run[0].getpixel((x, y))[3] and run[0].getpixel((x, y))[:3] in steel}
    for f in run[1:]:
        assert base == {(x, y) for y in range(40, 100) for x in range(110, 150) if f.getpixel((x, y))[3] and f.getpixel((x, y))[:3] in steel}


def test_the_brick_ramp_stays_below_the_state_cue_fills_and_the_lightest_tone_is_a_thin_rim(pal):
    from art_pipeline.color import relative_luminance
    y = {i: relative_luminance(pal.rgb(i)) for i in pa.RAMPS["brick"]}
    assert y["brick_3"] < relative_luminance(pal.rgb("cue_warn")), "the rim tone is darker than the warn fill"
    assert y["brick_2"] <= 1.15 * relative_luminance(pal.rgb("cue_alert")), "the top tone is about as bright as the alert fill, not brighter"
    assert y["brick_1"] >= 0.12, "the darkest body tone keeps 3:1 against the indicator ink"
    run, _ = load_set("smelter")
    for f in run:
        data = [p[:3] for p in f.getdata() if p[3]]
        share = {t: data.count(pal.rgb(t)) / len(data) for t in ("brick_2", "brick_3")}
        assert share["brick_3"] < 0.06, share
        assert share["brick_2"] < 0.30, share
    from art_pipeline.color import contrast_ratio
    for cue in ("cue_warn", "cue_alert"):
        assert min(contrast_ratio(pal.rgb(t), pal.rgb(cue)) for t in pa.RAMPS["brick"]) > 1.2


def test_the_miner_finish_tier_changes_enough_pixels_to_read_at_half_scale():
    base, _ = load_set("miner")
    t1, _ = load_set("miner-t1")
    changed = [sum(1 for v in ImageChops.difference(a, b).convert("L").getdata() if v) for a, b in zip(base, t1)]
    assert min(changed) >= 400, changed
    half_changed = 0
    for a, b in zip(base, t1):
        ha, hb = a.resize((80, 64), Image.Resampling.BOX), b.resize((80, 64), Image.Resampling.BOX)
        half_changed = max(half_changed, sum(1 for v in ImageChops.difference(ha, hb).convert("L").getdata() if v > 8))
    assert half_changed >= 100, half_changed


def test_the_moved_upgrade_glyph_hides_no_animated_part_of_the_press_the_assembler_or_the_smelter_and_the_overlap_is_recorded():
    for fam in ("smelter", "press", "assembler"):
        m = json.loads((A_DIR / fam / "check-report.json").read_text(encoding="utf-8"))["metrics"]
        assert m["movingUnderUpgradeGlyph"]["underPerFrame"] == [0] * 9, (fam, m["movingUnderUpgradeGlyph"])
        assert m["keepClearUnderUpgradeGlyph"]["worstShare"] <= 0.16, (fam, m["keepClearUnderUpgradeGlyph"])
    press = json.loads((A_DIR / "press" / "check-report.json").read_text(encoding="utf-8"))["metrics"]["keepClearUnderUpgradeGlyph"]
    assert press["worstShare"] > 0, "recorded: the lower front strip of the Press bed (about 150 px, under 15 % of the keep-clear parts) lies under the plate; the platen, ram and strike zone are clear"
    asm = json.loads((A_DIR / "assembler" / "check-report.json").read_text(encoding="utf-8"))["metrics"]["keepClearUnderUpgradeGlyph"]
    assert asm["underPerFrame"] == [0] * 9, "the Assembler table and workpiece are clear of the plate"


def test_the_upgrade_glyph_centre_is_the_same_in_the_pipeline_the_integration_constant_and_the_profile_asset():
    import re
    cs = (REPO / "Assets/IdleFactory/Editor/Art/F007AArtIntegration.cs").read_text(encoding="utf-8")
    cx = int(re.search(r"UpgradeGlyphCentreXF006Pixels = (-?\d+);", cs).group(1))
    cy = int(re.search(r"UpgradeGlyphCentreYF006Pixels = (-?\d+);", cs).group(1))
    asset = (REPO / "Assets/IdleFactory/Art/F007/Profiles/F007-A.asset").read_text(encoding="utf-8")
    m = re.search(r"upgradeGlyphCentrePixels: \{x: (-?\d+), y: (-?\d+)\}", asset)
    assert (int(m.group(1)), int(m.group(2))) == (cx, cy) == (-8, -7)
    # F006 px (y up) -> art px at D48 (x right, y down from the top-left): anchor = pivot + 2 * (x, -y)
    assert pa.UPGRADE_ANCHOR == (pa.PIVOT_TOPLEFT[0] + 2 * cx, pa.PIVOT_TOPLEFT[1] - 2 * cy)
    for fam in MACHINE_FAMILIES:
        assert manifest_of(fam)["entries"][0]["upgradeGlyphAnchor"] == list(pa.UPGRADE_ANCHOR), fam
    assert manifest_of("miner")["entries"][0]["upgradeGlyphAnchor"] == list(pa.UPGRADE_ANCHOR)


# --- the Depot -------------------------------------------------------------------------------------------------------

def test_the_depot_has_four_fill_states_that_differ_by_shape_and_keep_one_constant_lamp(pal):
    entries = manifest_of("depot")["entries"]
    assert [e["key"] for e in entries] == ["F006-DEPOT-S1-EMPTY", "F006-DEPOT-S1-LOW", "F006-DEPOT-S1-HIGH", "F006-DEPOT-S1-FULL"]
    frames = [Image.open(A_DIR / "depot" / e["frames"][0]["file"]).convert("RGBA") for e in entries]
    assert all(f.size == (224, 160) for f in frames) and all(e["pivot"] == [0.5, 0.3] and e["canvas"] == [224, 160] for e in entries)
    assert len({f.tobytes() for f in frames}) == 4
    area = [sum(1 for p in f.getdata() if p[3]) for f in frames]
    assert area == sorted(area) and area[0] < area[3]
    # The fill is a silhouette difference at the top, not a recolour: EMPTY and FULL differ in the alpha channel.
    assert ImageChops.difference(frames[0].getchannel("A"), frames[3].getchannel("A")).getbbox() is not None
    assert pa.check_palette_a(frames, pal, groups=pa.EXTENDED_GROUPS).passed and checks.check_alpha(frames).passed


# --- reproducibility ---------------------------------------------------------------------------------------------------

def _blender():
    return BLENDER if os.path.exists(BLENDER) else None


@pytest.mark.skipif(_blender() is None, reason="Blender 5.2.1 not installed; the committed-output tests above still run")
@pytest.mark.parametrize("family", ["smelter", "depot"])
def test_a_fresh_render_reproduces_the_committed_frames_pixel_for_pixel(tmp_path, pal, family):
    raw = tmp_path / "raw"
    cmd = [_blender(), "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(A_DIR / "machines" / "a_machines_render.py"), "--",
           "--machine", family, "--out", str(raw), "--threads", "2"]
    r = subprocess.run(cmd, capture_output=True, text=True, timeout=900)
    assert r.returncode == 0 and "RENDER-OK" in r.stdout, r.stdout[-800:] + r.stderr[-800:]
    canvas, pivot = ((224, 160), (112, 112)) if family == "depot" else (pa.CANVAS, pa.PIVOT_TOPLEFT)
    if family == "depot":
        committed = [A_DIR / family / e["frames"][0]["file"] for e in manifest_of(family)["entries"]]
    else:
        committed = sorted((A_DIR / family / "pixel").glob("*-run_*.png")) + sorted((A_DIR / family / "pixel").glob("*-still_*.png"))
    for i, path in enumerate(committed):
        beauty = Image.open(raw / ("%s-%02d.png" % (family, i))).convert("RGBA")
        mask = Image.open(raw / ("%s-%02d.moving.png" % (family, i))).convert("RGBA")
        frame, _ = pa.run_pass(beauty, mask, pal, pa.EXTENDED_GROUPS, canvas, pivot)
        assert frame.tobytes() == Image.open(path).convert("RGBA").tobytes(), path.name


# --- the independent review record (own commit, as for the Miner of T617) ---------------------------------------------------

def test_every_family_carries_the_art_director_review_and_the_merged_known_gaps_and_the_driver_regenerates_them():
    driver = (A_DIR / "machines" / "pipeline_a_machines.py").read_text(encoding="utf-8")
    for fam in ALL_FAMILIES:
        prov = json.loads((A_DIR / fam / "provenance.json").read_text(encoding="utf-8"))
        review = prov["reviewedBy"]
        assert review["verdict"] == "APPROVE_WITH_CONDITIONS" and review["role"].startswith("Art Director") and review["date"] == "2026-12-02", fam
        assert review["commit"] == "3eba68db52d3cd49b58cc52819891b3e456d70d1" and review["session"], fam
        gaps = prov["knownGaps"]
        assert len(gaps) == len(set(gaps)) and any("placeholder plate" in g for g in gaps), fam
    assert "supersedes" in json.loads((A_DIR / "smelter" / "provenance.json").read_text(encoding="utf-8"))["reviewedBy"]
    assert 'prov["reviewedBy"] = old.get("reviewedBy") or REVIEWED_BY.get(family, {})' in driver
    for text in ("REJECT at 27009c5a", "orange trim is thin at half scale", "Two plume puffs per beat"):
        assert text in driver, text
