"""T629: the motion plan, the motion finalizer (APNG strip, frozen reduced-motion capture, validation) and the whole-site context sidecar."""
from __future__ import annotations

import json
from pathlib import Path

import pytest
from PIL import Image, ImageDraw

from comparison import motion as mo
from metrics.capture_plan import build_motion_plan, main as plan_main

REPO = Path(__file__).resolve().parents[4]
FIXTURES = json.loads((REPO / "specs/007-stylized-industrial-visual-reboot/reviews/comparison/fixtures.json").read_text(encoding="utf-8"))
SHA = "e" * 40


def test_the_motion_plan_has_the_clips_strips_and_reduced_captures_of_the_real_run_camera():
    plan = build_motion_plan(FIXTURES, SHA)
    jobs = plan["jobs"]
    stems = [j["stem"] for j in jobs]
    assert len(stems) == len(set(stems)) == 8 + 3 + 16
    assert all(j["kind"] == "motion" and j["state"] == "dense" and j["commit"] == SHA and j["fps"] == 30 for j in jobs)
    assert all(j["seed"] == FIXTURES["states"]["dense"]["seed"] for j in jobs)
    clips = [j for j in jobs if j["stem"].endswith("-motion")]
    assert {(j["look"], j["cls"]) for j in clips} == {(look, cls) for look in ("F006", "A", "B", "C") for cls in ("emuP", "phoneP-card")}
    assert all(j["frames"] == 300 and not j["motionReduced"] and j["geometry"] == "same" for j in clips), "10 s at 30 fps, reduced motion off"
    strips = [j for j in jobs if j["stem"].endswith("-strip")]
    assert sorted(j["look"] for j in strips) == ["A", "B", "C"] and all(j["geometry"] == "proposed" and j["cls"] == "emuP" for j in strips)
    reduced = [j for j in jobs if "-reduced" in j["stem"]]
    assert len(reduced) == 16 and all(j["motionReduced"] and j["frames"] == 301 and j["sampleEvery"] == 150 for j in reduced)
    assert {j["variant"] for j in reduced} == {"", "one-stopped"}
    # the phoneP-card framing keeps the machine card open, as in the matrix
    assert all((j["cardSlot"] >= 0) == (j["cls"] == "phoneP-card") for j in jobs)


def test_the_motion_plan_needs_a_full_commit(tmp_path):
    fx = tmp_path / "f.json"
    fx.write_text(json.dumps(FIXTURES), encoding="utf-8")
    with pytest.raises(SystemExit):
        plan_main([str(fx), str(tmp_path / "p.json"), "--motion", "--commit", "abc"])
    assert plan_main([str(fx), str(tmp_path / "p.json"), "--motion", "--commit", SHA]) == 0
    assert len(json.loads((tmp_path / "p.json").read_text(encoding="utf-8"))["jobs"]) == 27


def _write_job(scratch: Path, stem: str, frames: int, every: int, reduced: bool, moving: bool, fps: int = 30, jitter_ms: int = 0) -> None:
    names = []
    for k in range(0, frames, every):
        image = Image.new("RGB", (108, 240), (40, 50, 60))
        if moving and not reduced:
            ImageDraw.Draw(image).rectangle((10 + k % 40, 20, 30 + k % 40, 40), fill=(200, 100, 50))
        name = f"{stem}-f{k:04d}.png"
        image.save(scratch / name)
        names.append(name)
    look, geometry, cls, text, _ = stem.split("-", 4)[0], stem.split("-")[1], stem.split("-")[2], stem.split("-")[3], None
    kept = len(names)
    frame_ms = [round(j * every * 1000.0 / fps) + (jitter_ms if j == kept // 2 else 0) for j in range(kept)]
    raw = {
        "look": look, "geometry": geometry, "class": cls, "textScale": int(text[1:]), "factoryState": "dense", "seed": FIXTURES["states"]["dense"]["seed"], "commit": SHA,
        "device": "test", "resolution": {"w": 108, "h": 240}, "capturedAt": "2026-12-03T00:00:00Z", "profile": "test", "buildId": "test", "route": "test", "notes": "n",
        "fps": fps, "frames": frames, "sampleEvery": every, "reducedMotionRequested": reduced, "reducedMotionEffective": reduced,
        "frameMs": ",".join(str(v) for v in frame_ms), "frameWidth": 108, "frameHeight": 240, "downscale": 1, "realSeconds": 12.5, "rig": "real-run-camera", "variant": "", "frameFiles": ",".join(names), "kind": "motion",
    }
    (scratch / f"{stem}-motion.json").write_text(json.dumps(raw), encoding="utf-8")


def test_a_clip_becomes_an_apng_of_at_least_30_fps_with_a_valid_sidecar(tmp_path):
    scratch, dest = tmp_path / "s", tmp_path / "d"
    scratch.mkdir()
    _write_job(scratch, "A-same-emuP-t100-dense-motion", 300, 1, False, True)
    sides = mo.finalize_motion(scratch, dest, FIXTURES, width=54)
    assert len(sides) == 1
    side = sides[0]
    apng = dest / "A-same-emuP-t100-dense-motion.apng"
    assert apng.exists() and side["bytes"] == apng.stat().st_size
    with Image.open(apng) as image:
        assert image.n_frames == 300 and image.is_animated and image.size == (54, 120)
    assert side["apng"]["effectiveFps"] >= 30 and side["changedFrames"] > 250 and side["durationSeconds"] == 10.0
    assert (dest / "A-same-emuP-t100-dense-motion.json").exists()
    assert mo.validate_motion_sidecar(side, FIXTURES, apng.name) == []


def test_a_clip_that_does_not_move_is_refused(tmp_path):
    scratch = tmp_path / "s"
    scratch.mkdir()
    _write_job(scratch, "B-same-emuP-t100-dense-motion", 300, 1, False, False)
    with pytest.raises(SystemExit, match="does not move"):
        mo.finalize_motion(scratch, tmp_path / "d", FIXTURES, 54)


def test_a_frame_far_off_the_30_fps_schedule_of_the_clock_is_refused(tmp_path):
    scratch = tmp_path / "s"
    scratch.mkdir()
    _write_job(scratch, "B-same-emuP-t100-dense-motion", 300, 1, False, True, jitter_ms=60)
    with pytest.raises(SystemExit, match="schedule of the animation clock"):
        mo.finalize_motion(scratch, tmp_path / "d", FIXTURES, 54)


def test_a_clip_below_30_fps_or_with_too_few_frames_is_refused(tmp_path):
    scratch = tmp_path / "s"
    scratch.mkdir()
    _write_job(scratch, "C-same-emuP-t100-dense-motion", 300, 1, False, True, fps=24)
    with pytest.raises(SystemExit, match="below 30"):
        mo.finalize_motion(scratch, tmp_path / "d", FIXTURES, 54)
    for f in scratch.iterdir():
        f.unlink()
    _write_job(scratch, "C-same-emuP-t100-dense-motion", 100, 1, False, True)
    with pytest.raises(SystemExit, match="fewer than 300"):
        mo.finalize_motion(scratch, tmp_path / "d", FIXTURES, 54)


def test_a_reduced_motion_capture_proves_the_frames_at_0_5_and_10_seconds_identical(tmp_path):
    scratch, dest = tmp_path / "s", tmp_path / "d"
    scratch.mkdir()
    _write_job(scratch, "A-same-emuP-t100-dense-reduced", 301, 150, True, True)
    side = mo.finalize_motion(scratch, dest, FIXTURES)[0]
    assert side["identicalOver10s"] is True and len(side["frameSha256"]) == 3 and side["sampledAtSeconds"] == [0.0, 5.0, 10.0]
    assert (dest / "A-same-emuP-t100-dense-reduced.png").exists()


def test_a_reduced_motion_capture_whose_frames_differ_is_refused(tmp_path):
    scratch = tmp_path / "s"
    scratch.mkdir()
    _write_job(scratch, "A-same-emuP-t100-dense-reduced", 301, 150, True, True)
    ImageDraw.Draw(img := Image.open(scratch / "A-same-emuP-t100-dense-reduced-f0300.png").convert("RGB")).point((3, 3), fill=(255, 255, 255))
    img.save(scratch / "A-same-emuP-t100-dense-reduced-f0300.png")
    with pytest.raises(SystemExit, match="not byte-identical"):
        mo.finalize_motion(scratch, tmp_path / "d", FIXTURES)


def test_the_context_frame_carries_the_rig_name_and_is_marked_as_no_cell(tmp_path):
    png = tmp_path / "a-normal-stage2.png"
    Image.new("RGB", (64, 48), (1, 2, 3)).save(png)
    side = mo.finalize_context(png, tmp_path / "context", "A", SHA, "F007AWorldCaptureTests.CaptureTheAWorld", "2026-12-03T00:00:00Z")
    assert side["rig"] == "whole-site-context" and side["isMatrixCell"] is False and side["stage"] == 2
    assert (tmp_path / "context" / "A-whole-site-context-stage2-dense.json").exists()
    assert "C.md section 19.5" in side["note"]
    with pytest.raises(SystemExit):
        mo.finalize_context(png, tmp_path / "context", "F006", SHA, "x", "")


def test_a_half_size_capture_is_checked_against_its_full_size_reference(tmp_path):
    scratch = tmp_path / "s"
    scratch.mkdir()
    stem = "A-same-emuP-t100-dense-motion"
    _write_job(scratch, stem, 300, 1, False, True)
    raw = json.loads((scratch / f"{stem}-motion.json").read_text(encoding="utf-8"))
    raw["downscale"] = 2
    (scratch / f"{stem}-motion.json").write_text(json.dumps(raw), encoding="utf-8")
    with pytest.raises(SystemExit, match="reference frame"):
        mo.finalize_motion(scratch, tmp_path / "d", FIXTURES, 54)
    first = Image.open(scratch / f"{stem}-f0000.png").convert("RGB")
    first.resize((216, 480), Image.NEAREST).save(scratch / f"{stem}-f0000-full.png")
    side = mo.finalize_motion(scratch, tmp_path / "d", FIXTURES, 54)[0]
    assert side["downscaleCheckMeanAbsDiff"] < 1
    ImageDraw.Draw(brighter := Image.new("RGB", (216, 480), (140, 150, 160))).point((1, 1))
    brighter.save(scratch / f"{stem}-f0000-full.png")
    with pytest.raises(SystemExit, match="changed the colours"):
        mo.finalize_motion(scratch, tmp_path / "d2", FIXTURES, 54)


def test_static_drift_tolerates_single_level_noise_but_not_motion(tmp_path):
    from PIL import Image
    from comparison import motion
    a = Image.new("RGB", (64, 64), (10, 20, 30))
    b = a.copy()
    b.putpixel((3, 3), (11, 20, 30))
    c = a.copy()
    for x in range(40):
        c.putpixel((x, 5), (90, 20, 30))
    for name, img in (("a", a), ("b", b), ("c", c)):
        img.save(tmp_path / f"{name}.png")
    noise = motion.static_drift([tmp_path / "a.png", tmp_path / "b.png"])
    assert noise == {"maxChannelDiff": 1, "differingPixels": 1}
    moved = motion.static_drift([tmp_path / "a.png", tmp_path / "c.png"])
    assert moved["maxChannelDiff"] > motion.STATIC_MAX_CHANNEL_DIFF and moved["differingPixels"] > motion.STATIC_MAX_PIXELS
