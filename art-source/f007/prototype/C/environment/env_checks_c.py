"""F007 direction C, T628: the checks of the environment families (hash, canvas, alpha, mood anchors, void floor, tile seams, infrastructure vocabulary, determinism).

`run_checks(family, family_dir, regenerate=None)` reads the manifest and the PNGs from disk, so the pytest re-runs it on the committed files. Luminance is the sRGB relative luminance
Y; contrast is (Y1 + 0.05) / (Y2 + 0.05).
"""
from __future__ import annotations

import colorsys
import hashlib
import io
import json
from pathlib import Path

from PIL import Image

MOOD_Y_BAND = (0.045, 0.115)
MOOD_HUE_BAND = (215.0, 225.0)
MOOD_MIN_Y = 0.028
MOOD_MIN_SHARE = 0.995
MOOD_MAX_REGION_MEAN = 0.30
#: R1 (T655, owner pick "V2, but the lights of V1"): the outer ground is a warm dark mauve instead of the cool WB band (WB 9 deviation, C.md section 20); the void floor and the mood cap stay
R1_GROUND_Y_BAND = (0.030, 0.075)
#: the final look (owner, 2026-12-22, "Boden etwas waermer und ruhiger") moves the ground from mauve to warm earth and the deck to warm stone; the value bands stay. A hue above 360 is the hue minus 360.
R1_GROUND_HUE_BAND = (340.0, 380.0)
DECK_ASSETS = ("f007-c-env-floor",)
DECK_Y_BAND = (0.15, 0.27)
DECK_HUE_BAND = (20.0, 50.0)
#: R1: the cosmetic infrastructure may be a warm brown metal, but no bright warm tone (lit tones stay the lamps and cues)
INFRA_WARM_V_MAX = 0.65
SEAM_MAX_CONTRAST = 1.15
ATLAS_MAX_CANVAS = 508
#: the families drawn from Blender renders; the others are scripted
RENDER_FAMILIES = {"floor", "boundary", "infra", "slots", "deposits"}
GROUND_ASSETS = {"f007-c-env-floor"}
R1_GROUND_ASSETS = {"f007-c-env-ground"}
SEAM_ASSETS = {"f007-c-env-floor", "f007-c-env-ground", "f007-c-env-kerb-front", "f007-c-env-kerb-back", "f007-c-env-wall-back", "f007-c-env-conduit", "f007-c-env-walkway",
               "f007-c-env-rail", "f007-c-env-drain", "f007-c-env-gantry-truss"}
#: where the infrastructure may carry a saturated tone: only the cool band (lamps and cues are the only warm tones of the world)
INFRA_FAMILIES = {"infra", "boundary", "floor"}
INFRA_COOL_HUE = (190.0, 260.0)
INFRA_SATURATION_FLOOR = 0.12


def lin(c: int) -> float:
    v = c / 255.0
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


def luminance(rgb) -> float:
    return 0.2126 * lin(rgb[0]) + 0.7152 * lin(rgb[1]) + 0.0722 * lin(rgb[2])


def contrast(y1: float, y2: float) -> float:
    hi, lo = max(y1, y2), min(y1, y2)
    return (hi + 0.05) / (lo + 0.05)


def hue_degrees(rgb) -> float:
    h, _, _ = colorsys.rgb_to_hsv(*(c / 255.0 for c in rgb))
    return h * 360.0


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def _opaque(img: Image.Image):
    return [px[:3] for px in img.getdata() if px[3] == 255]


def _mean_rgb(pixels):
    n = max(1, len(pixels))
    return tuple(sum(p[i] for p in pixels) / n for i in range(3))


def _result(passed: bool, **details) -> dict:
    return {"passed": bool(passed), "details": details}


def run_checks(family: str, family_dir: Path, regenerate=None) -> dict:
    manifest = json.loads((family_dir / "manifest.json").read_text(encoding="utf-8"))
    entries = manifest["entries"]
    checks: dict = {}

    bad_hash, bad_canvas, bad_alpha, oversize = [], [], [], []
    images: dict = {}
    for e in entries:
        frames = []
        for f in e["frames"]:
            path = family_dir / f["file"]
            if sha256_file(path) != f["sha256"]:
                bad_hash.append(f["file"])
            img = Image.open(path)
            if img.mode != "RGBA":
                bad_alpha.append(f["file"] + " mode " + img.mode)
            img = img.convert("RGBA")
            if list(img.size) != e["canvas"]:
                bad_canvas.append(f["file"])
            if max(img.size) > ATLAS_MAX_CANVAS:
                oversize.append(f["file"])
            frames.append(img)
        images[e["assetId"]] = frames
        px = e["pivotPx"]
        if not (0 <= px[0] <= e["canvas"][0] and 0 <= px[1] <= e["canvas"][1]):
            bad_canvas.append(e["assetId"] + " pivot outside the canvas")
    checks["hashes"] = _result(not bad_hash, mismatched=bad_hash)
    checks["canvas_and_pivot"] = _result(not bad_canvas, problems=bad_canvas)
    checks["alpha_mode"] = _result(not bad_alpha, problems=bad_alpha)
    max_canvas = max((max(e["canvas"]) for e in entries), default=0)
    checks["atlas_page_cap"] = _result(not oversize and max_canvas <= ATLAS_MAX_CANVAS, over=oversize, cap=ATLAS_MAX_CANVAS, maxCanvas=max_canvas)

    # the reserved key colour (0, 255, 0): no opaque pixel of any frame lies within distance 1 of it (QA-8 forbids the exact key; T623 remediation S5 keeps the resampled neighbours away too)
    near_key = []
    for e in entries:
        for f, img in zip(e["frames"], images[e["assetId"]]):
            if any(p[3] > 0 and p[0] <= 1 and p[1] >= 254 and p[2] <= 1 for p in img.getdata()):
                near_key.append(f["file"])
    checks["key_colour_distance"] = _result(not near_key, nearKey=near_key)

    # mood anchors: the floor and the ground sit in the dark band at a cool hue, no region is brighter than 0.30, at least 99.5 percent of opaque pixels are above Y 0.028
    mood, void = {}, {}
    for e in entries if family not in ("fx", "marks") else []:
        img = images[e["assetId"]][0]
        pixels = _opaque(img)
        if not pixels:
            continue
        ys = [luminance(p) for p in pixels]
        mean_y = sum(ys) / len(ys)
        share = sum(1 for y in ys if y >= MOOD_MIN_Y) / len(ys)
        entry = {"meanY": round(mean_y, 4), "shareAbove": round(share, 4), "hue": round(hue_degrees(_mean_rgb(pixels)), 1)}
        ok = mean_y <= MOOD_MAX_REGION_MEAN
        if e["assetId"] in DECK_ASSETS:
            ok = ok and DECK_Y_BAND[0] <= mean_y <= DECK_Y_BAND[1] and DECK_HUE_BAND[0] <= entry["hue"] <= DECK_HUE_BAND[1] and share >= MOOD_MIN_SHARE
        elif e["assetId"] in GROUND_ASSETS:
            ok = ok and MOOD_Y_BAND[0] <= mean_y <= MOOD_Y_BAND[1] and MOOD_HUE_BAND[0] <= entry["hue"] <= MOOD_HUE_BAND[1] and share >= MOOD_MIN_SHARE
        elif e["assetId"] in R1_GROUND_ASSETS:
            ok = (ok and R1_GROUND_Y_BAND[0] <= mean_y <= R1_GROUND_Y_BAND[1] and R1_GROUND_HUE_BAND[0] <= (entry["hue"] if entry["hue"] >= 180.0 else entry["hue"] + 360.0) <= R1_GROUND_HUE_BAND[1] and share >= MOOD_MIN_SHARE)
        elif e["assetId"] == "f007-c-env-wall-back":
            ok = ok and share >= 0.97
        entry["ok"] = ok
        mood[e["assetId"]] = entry
        if e["assetId"] in GROUND_ASSETS or e["assetId"] in R1_GROUND_ASSETS or e["assetId"].startswith("f007-c-env-sky"):
            void[e["assetId"]] = sum(1 for p in img.getdata() if p[3] != 255)
    checks["mood_anchors"] = _result(all(v["ok"] for v in mood.values()), assets=mood)
    checks["void_floor"] = _result(all(v == 0 for v in void.values()), transparentPixels=void)

    # seams: a tiled piece repeats at its own width, so the mean of its first and of its last column must not differ by more than a seam tone (1.15:1, brief section 8)
    seams = {}
    for e in entries:
        if e["assetId"] in SEAM_ASSETS:
            img = images[e["assetId"]][0]
            left = [p[:3] for p in (img.getpixel((0, y)) for y in range(img.height)) if p[3] == 255]
            right = [p[:3] for p in (img.getpixel((img.width - 1, y)) for y in range(img.height)) if p[3] == 255]
            if left and right:
                seams[e["assetId"]] = round(contrast(luminance(_mean_rgb(left)), luminance(_mean_rgb(right))), 3)
    checks["tile_seams"] = _result(all(v <= SEAM_MAX_CONTRAST for v in seams.values()), columnContrast=seams, note="mean first column against mean last column of each tiled piece")

    # infrastructure vocabulary: no warm or lit tone in the cosmetic pieces (the lamp lens is dark glass, lamps are state cues of the machines)
    warm = {}
    if family in INFRA_FAMILIES:
        for e in entries:
            count = 0
            for p in images[e["assetId"]][0].getdata():
                if p[3] < 255:
                    continue
                h, s, v = colorsys.rgb_to_hsv(p[0] / 255.0, p[1] / 255.0, p[2] / 255.0)
                if s >= INFRA_SATURATION_FLOOR and v > 0.2 and not (INFRA_COOL_HUE[0] <= h * 360.0 <= INFRA_COOL_HUE[1]) and v > INFRA_WARM_V_MAX:
                    count += 1
            warm[e["assetId"]] = count
    checks["infra_without_lit_tones"] = _result(all(v == 0 for v in warm.values()), warmPixels=warm)

    purposes = {}
    for e in entries:
        if "purpose" in e:
            purposes[e["key"]] = bool(e["purpose"]) and str(e.get("traceTest", "")).lower().startswith("no")
    checks["infrastructure_purposes"] = _result(all(purposes.values()), keys=purposes)

    if regenerate is not None and family not in RENDER_FAMILIES:
        again = regenerate()
        differs = []
        for item in again:
            for i, frame in enumerate(item["frames"]):
                buf = io.BytesIO()
                frame.save(buf, "PNG")
                stored = Image.open(family_dir / "pixel" / ("%s_%02d.png" % (item["assetId"], i))).convert("RGBA")
                if list(frame.getdata()) != list(stored.getdata()):
                    differs.append("%s_%02d" % (item["assetId"], i))
        checks["determinism"] = _result(not differs, differs=differs)
    return {"family": "f007-c-env-" + family, "passed": all(c["passed"] for c in checks.values()), "checks": checks}


def cross_family_checks(env_dir: Path) -> dict:
    """The value steps between surfaces of different families (T623 remediation M1, M2; WB v0.3 section 13): measured on the committed art, so a change of a material cannot silently lose them.

    ground against deck: the outer ground is darker than the deck (a visible edge at the kerb); the wall face against the ground and the wall coping against the sky band reach 1.3:1;
    the far silhouette is darker than the sky band at its horizon and than the ground.
    """
    def mean_y(img, box=None):
        px = [p for p in (img.crop(box) if box else img).getdata() if p[3] == 255]
        return luminance(_mean_rgb(px))

    def load(family, asset):
        manifest = json.loads((env_dir / family / "manifest.json").read_text(encoding="utf-8"))
        row = next(e for e in manifest["entries"] if e["assetId"] == asset)
        return Image.open(env_dir / family / row["frames"][0]["file"]).convert("RGBA")

    floor, ground = load("floor", "f007-c-env-floor"), load("floor", "f007-c-env-ground")
    wall = load("boundary", "f007-c-env-wall-back")
    band = load("background", "f007-c-env-sky-band")
    shed = load("background", "f007-c-env-silhouette")
    y_floor, y_ground = mean_y(floor), mean_y(ground)
    face = mean_y(wall, (0, int(wall.height * 0.35), wall.width, int(wall.height * 0.85)))
    coping = mean_y(wall, (0, 0, wall.width, max(8, int(wall.height * 0.12))))
    y_band_low = mean_y(band, (0, band.height - 8, band.width, band.height))
    shed_px = [p for p in shed.getdata() if p[3] == 255]
    y_shed = luminance(_mean_rgb(shed_px))
    foot_rows = [p for p in shed.crop((0, shed.height - 6, shed.width, shed.height)).getdata() if p[3] == 255]
    y_foot = luminance(_mean_rgb(foot_rows)) if foot_rows else y_shed
    off = 0.05
    ratios = {
        "deckOverGround": round((y_floor + off) / (y_ground + off), 3),
        "wallFaceVsGround": round(contrast(face, y_ground), 3),
        "wallCopingVsSkyBand": round(contrast(coping, y_band_low), 3),
        "skylineFootVsGround": round(contrast(y_ground, y_foot), 3),
        "skylineFootVsSkyBand": round(contrast(y_band_low, y_foot), 3),
    }
    return {"ratios": ratios, "floorY": round(y_floor, 4), "groundY": round(y_ground, 4), "wallFaceY": round(face, 4), "wallCopingY": round(coping, 4),
            "skyBandLowY": round(y_band_low, 4), "skylineFootY": round(y_foot, 4)}
