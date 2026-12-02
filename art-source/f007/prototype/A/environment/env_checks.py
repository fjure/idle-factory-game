"""F007 direction A, T619: the checks of the environment families (palette, alpha, canvas, mood anchors, infrastructure vocabulary, legibility, flash, determinism).

`run_checks(family, family_dir, regenerate=None)` reads the manifest and the PNGs from disk, so the pytest re-runs it on the committed files. Luminance is the sRGB relative
luminance Y; contrast is (Y1 + 0.05) / (Y2 + 0.05).
"""
from __future__ import annotations

import colorsys
import hashlib
import io
import json
from pathlib import Path

from PIL import Image

import env_draw as ed

MOOD_Y_BAND = (0.045, 0.115)
MOOD_HUE_BAND = (215.0, 225.0)
MOOD_MIN_Y = 0.028
MOOD_MIN_SHARE = 0.995
MOOD_MAX_REGION_MEAN = 0.30
SEAM_MAX_CONTRAST = 1.15
STAGE_MIN_CONTRAST = 1.3
FLASH_MAX_PER_SECOND = 3
FORBIDDEN_INFRA_PREFIXES = ("lit_", "amber_", "cue_", "warn_")

GROUND_ASSETS = {"f007-a-env-floor", "f007-a-env-ground"}
FIELD_REGIONS = {"floor", "background"}


def lin(c: int) -> float:
    v = c / 255.0
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def luminance(rgb) -> float:
    return 0.2126 * lin(rgb[0]) + 0.7152 * lin(rgb[1]) + 0.0722 * lin(rgb[2])


def contrast(y1: float, y2: float) -> float:
    hi, lo = max(y1, y2), min(y1, y2)
    return (hi + 0.05) / (lo + 0.05)


def named(name: str) -> tuple:
    return ed.C[name]


def hue_degrees(rgb) -> float:
    h, _, _ = colorsys.rgb_to_hsv(*(c / 255.0 for c in rgb))
    return h * 360.0


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def _opaque(img: Image.Image):
    return [px[:3] for px in img.getdata() if px[3] == 255]


def _result(passed: bool, **detail) -> dict:
    return {"passed": bool(passed), **detail}


def load_family(family_dir: Path):
    manifest = json.loads((family_dir / "manifest.json").read_text(encoding="utf-8"))
    rows = []
    for row in manifest["entries"]:
        frames = [Image.open(family_dir / f["file"]).convert("RGBA") for f in row["frames"]]
        rows.append((row, frames))
    return manifest, rows


def run_checks(family: str, family_dir: Path, regenerate=None) -> dict:
    manifest, rows = load_family(family_dir)
    palette = set(ed.C.values())
    checks: dict = {}

    bad_hash, bad_alpha, bad_palette, bad_canvas = [], [], [], []
    for row, frames in rows:
        for f, im in zip(row["frames"], frames):
            if sha256_file(family_dir / f["file"]) != f["sha256"]:
                bad_hash.append(f["file"])
            if im.size != tuple(row["canvas"]):
                bad_canvas.append(f["file"])
            alphas = {px[3] for px in im.getdata()}
            if not alphas <= {0, 255}:
                bad_alpha.append(f["file"])
            used = set(_opaque(im))
            if not used <= palette:
                bad_palette.append(f["file"])
    checks["hashes_match_manifest"] = _result(not bad_hash, bad=bad_hash)
    checks["canvas_matches_manifest"] = _result(not bad_canvas, bad=bad_canvas)
    checks["alpha_is_0_or_255"] = _result(not bad_alpha, bad=bad_alpha)
    checks["palette_membership"] = _result(not bad_palette, bad=bad_palette, paletteColours=len(palette))

    pivots_ok = all(0.0 <= row["pivot"][0] <= 1.0 and 0.0 <= row["pivot"][1] <= 1.0 for row, _ in rows)
    checks["pivot_inside_canvas"] = _result(pivots_ok)

    # mood anchors on the ground, sky and background regions
    mood = {}
    mood_ok = True
    for row, frames in rows:
        aid = row["assetId"]
        px = _opaque(frames[0])
        if not px:
            continue
        ys = [luminance(p) for p in px]
        mean_y = sum(ys) / len(ys)
        share = sum(1 for y in ys if y >= MOOD_MIN_Y) / len(ys)
        entry = {"meanY": round(mean_y, 4), "shareAtOrAbove0.028": round(share, 4)}
        if aid in GROUND_ASSETS:
            mean_rgb = tuple(sum(p[i] for p in px) / len(px) for i in range(3))
            hue = hue_degrees(mean_rgb)
            entry["hue"] = round(hue, 1)
            ok = MOOD_Y_BAND[0] <= mean_y <= MOOD_Y_BAND[1] and MOOD_HUE_BAND[0] <= hue <= MOOD_HUE_BAND[1] and share >= MOOD_MIN_SHARE
            entry["passed"] = ok
            mood_ok &= ok
        elif aid.startswith("f007-a-env-sky") or aid == "f007-a-env-silhouette":
            if aid.startswith("f007-a-env-sky"):
                ok = share >= MOOD_MIN_SHARE and mean_y <= MOOD_MAX_REGION_MEAN
            else:
                ok = 0.04 <= mean_y <= 0.09 and share >= MOOD_MIN_SHARE
            entry["passed"] = ok
            mood_ok &= ok
        elif aid == "f007-a-env-gantry-lamp":
            # a baked lamp is a local warm light (WB: few and local), not a region; it is bounded by its 24 x 28 canvas
            ok = share >= MOOD_MIN_SHARE
            entry["passed"] = ok
            entry["note"] = "local warm light, exempt from the region mean"
            mood_ok &= ok
        elif family in ("boundary", "infra", "floor"):
            ok = mean_y <= MOOD_MAX_REGION_MEAN
            entry["passed"] = ok
            mood_ok &= ok
        mood[aid] = entry
    checks["mood_anchors"] = _result(mood_ok, sprites=mood)

    if family == "floor":
        seams = {}
        seam_ok = True
        for row, frames in rows:
            if row["assetId"] not in GROUND_ASSETS:
                continue
            im = frames[0]
            w, h = im.size

            def colmean(x):
                return sum(luminance(im.getpixel((x, y))[:3]) for y in range(h)) / h

            def rowmean(y):
                return sum(luminance(im.getpixel((x, y))[:3]) for x in range(w)) / w

            cx = contrast(colmean(0), colmean(w - 1))
            cy = contrast(rowmean(0), rowmean(h - 1))
            seams[row["assetId"]] = {"edgeContrastX": round(cx, 4), "edgeContrastY": round(cy, 4)}
            seam_ok &= cx <= SEAM_MAX_CONTRAST and cy <= SEAM_MAX_CONTRAST
        checks["tile_seam_contrast"] = _result(seam_ok, limit=SEAM_MAX_CONTRAST, tiles=seams)

    if family == "infra":
        bad = []
        for row, frames in rows:
            for im in frames:
                for p in set(_opaque(im)):
                    name = next((n for n, c in ed.C.items() if c == p and not n.startswith(FORBIDDEN_INFRA_PREFIXES)), None)
                    names_of = [n for n, c in ed.C.items() if c == p]
                    if names_of and all(n.startswith(FORBIDDEN_INFRA_PREFIXES) for n in names_of):
                        bad.append(row["assetId"] + ":" + names_of[0])
        checks["infrastructure_has_no_lit_tones"] = _result(not bad, bad=bad)
        missing = [row["key"] for row, _ in rows if not row.get("purpose") or not row.get("traceTest", "").startswith("no")]
        checks["infrastructure_has_purpose_and_trace_answer"] = _result(not missing, missing=missing)

    if family == "background":
        sil = next(frames[0] for row, frames in rows if row["assetId"] == "f007-a-env-silhouette")
        only = set(_opaque(sil)) == {named("dusk_far_0")}
        checks["silhouette_uses_dusk_far_0_only"] = _result(only)

    if family == "boundary":
        coping = luminance(named("conc_3"))
        face = luminance(named("conc_1"))
        haze = luminance(named("dusk_sky_1"))
        zenith = luminance(named("dusk_sky_0"))
        far = luminance(named("dusk_far_0"))
        ground_y = luminance(named("floor_1"))
        steel2 = luminance(named("steel_2"))
        steel3 = luminance(named("steel_3"))
        legib = {
            "copingOverHaze": round(contrast(coping, haze), 3),
            "copingOverZenith": round(contrast(coping, zenith), 3),
            "copingOverFar": round(contrast(coping, far), 3),
            "wallFaceOverGround": round(contrast(face, ground_y), 3),
            "gantryLitEdgeOverFar": round(contrast(steel2, far), 3),
            "gantryTopEdgeOverFar": round(contrast(steel3, far), 3),
        }
        ok = (legib["copingOverHaze"] >= STAGE_MIN_CONTRAST and legib["wallFaceOverGround"] >= STAGE_MIN_CONTRAST
              and legib["gantryLitEdgeOverFar"] >= STAGE_MIN_CONTRAST)
        checks["stage_legibility_contrast"] = _result(ok, minimum=STAGE_MIN_CONTRAST, ratios=legib)
        up = next(frames[0] for row, frames in rows if row["assetId"] == "f007-a-env-gantry-upright")
        truss = next(frames[0] for row, frames in rows if row["assetId"] == "f007-a-env-gantry-truss")
        steel3_rgb = named("steel_3") + (255,)
        edge_up = all(up.getpixel((x, y)) == steel3_rgb for x in (2, 3) for y in range(0, 192))
        edge_truss = all(truss.getpixel((x, 0)) == steel3_rgb for x in range(truss.width))
        checks["gantry_lit_edge_is_continuous"] = _result(edge_up and edge_truss, upright=edge_up, truss=edge_truss)

    if family.startswith("accent-") or family == "fx":
        flashes = {}
        flash_ok = True
        lit = {named(n) for n in ("lit_0", "lit_1")}
        for row, frames in rows:
            if len(frames) < 2:
                continue
            counts = [sum(1 for p in _opaque(im) if p in lit) for im in frames]
            events = sum(1 for i in range(len(counts)) if counts[i] > 0 and counts[i - 1] == 0)
            per_second = events * row["fps"] / len(frames)
            flashes[row["assetId"]] = {"litPixelsPerFrame": counts, "flashEventsPerSecond": round(per_second, 3)}
            flash_ok &= per_second <= FLASH_MAX_PER_SECOND
        checks["flash_rate"] = _result(flash_ok, maximumPerSecond=FLASH_MAX_PER_SECOND, sprites=flashes)

    if family.startswith("accent-"):
        row, frames = rows[0]
        distinct = len({im.tobytes() for im in frames})
        checks["accent_loop_has_motion"] = _result(distinct >= 2 and len(frames) == 8, distinctFrames=distinct)

    if family == "slots":
        names = {row["key"] for row, _ in rows}
        need = {"F003-SLOT-EMPTY", "F003-SLOT-OCCUPIED-BASE", "F003-SLOT-LOCKED-L2", "F003-SLOT-SELECTED-FRAME"} | {"F004-LABEL-LOCK-L%d" % n for n in (2, 3, 4, 5)}
        checks["slot_keys_present"] = _result(need <= names, missing=sorted(need - names))

    if regenerate is not None:
        again = {e["assetId"]: [hashlib.sha256(_png(im)).hexdigest() for im in e["frames"]] for e in regenerate()}
        now = {row["assetId"]: [f["sha256"] for f in row["frames"]] for row, _ in rows}
        checks["deterministic_second_run"] = _result(again == now)

    return {"family": family, "checks": checks, "passed": all(c["passed"] for c in checks.values())}


def _png(img: Image.Image) -> bytes:
    buf = io.BytesIO()
    img.convert("RGBA").save(buf, format="PNG", compress_level=9, optimize=False)
    return buf.getvalue()
