"""F007 direction B, T621 driver: model + render (Blender, Cycles CPU) -> layered post -> v2 checks -> manifest -> provenance -> report -> comparisons.

Run from the repository root (BLENDER_EXE optional); Blender renders the layers twice (auto threads, then one thread: the reproducibility test), once more with
another Cycles seed on the base (the noise metric), once at 192 px per world unit (the one-machine 192 px test, brief section 14) and once with the AgX view
transform (the one-asset comparison, brief section 6.3):

  uv run --frozen --offline --project tools/art-pipeline python art-source/f007/prototype/B/miner/pipeline_miner.py

Outputs under art-source/f007/prototype/B/miner/:
  layers/f007-b-miner.base.png            the static body, lamps unlit, 128 px per unit (frame 0 of the reduced-motion form; the layer for stopped lamps)
  layers/f007-b-miner-overlay_00..13.png  the moving assembly, 14 frames, frame 0 = lowered at the vein (reduced motion), 8 fps
  layers/f007-b-miner.emissive.png        the lamp mask, half resolution (64 px per unit), additive
  layers/f007-b-miner.shadow.png          the soft cast shadow, half resolution, alpha = multiply strength (cap 0.30)
  check-aux/seam-mask.png                 the hull / plate id mask of the seam check (never imported)
  manifest.json, provenance.json, check-report.json, render-info.json
  comparison/                             contact sheet, the 192 px test, the AgX comparison (records and images, never imported)
Nothing here is a shipped manifest: `reviewedBy` stays empty until the independent Art Director review (its own commit), as the contract requires.
"""
from __future__ import annotations

import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))

from PIL import Image  # noqa: E402

from art_pipeline import checks, checks_v2 as c2, render_hd_layers as L  # noqa: E402
from art_pipeline.color import hex_to_rgb, relative_luminance  # noqa: E402
from art_pipeline.palette import load_palette, PALETTE_V1_PATH  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems  # noqa: E402

BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v3.blend"
RENDER_SCRIPT = HERE / "miner_render.py"
BRIEF = "specs/007-stylized-industrial-visual-reboot/reviews/directions/B.md"
ASSET = "f007-b-miner"
FRAMES, FPS = 14, 8
KEY_BASE, KEY_OVERLAY, KEY_EMISSIVE, KEY_SHADOW = "F003-MACHINE-MINER", "F007-B-MACHINE-MINER-OVERLAY", "F007-B-MACHINE-MINER-EMISSIVE", "F007-B-MACHINE-MINER-SHADOW"
SAMPLES = int(os.environ.get("T621_SAMPLES", "640"))          # the committed layers use the default; the env var is for quick development runs
PADDING = 4
SHADOW_CAP = 0.30
SHADOW_TINT = (62, 80, 118)                  # the cool multiply tint (hue about 218): a material constant, kept in the PNG for viewing only
MEMORY_BUDGET_BYTES = 16 * 1024 * 1024       # owner answer 2026-11-29 (OQ-1): M2 measures B against 16 MB
MEMORY_BUDGET_DECIMAL = 16_000_000
PHONE_FIT_ALL_SCALE = 0.43                   # device px per art px at fit-all on the reference phone (planning value of the brief, H)
TEXTURE_FORMAT = {"android": "ASTC_6x6 (base, overlay), ASTC_4x4 (emissive), R8/Alpha8 (shadow)", "windows": "BC7 (base, overlay, emissive), Alpha8 (shadow)"}


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def write_lf(path: Path, text: str) -> None:
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)


def run_blender(out_dir: Path, threads: int | None, extra: list[str] | None = None) -> dict:
    out_dir.mkdir(parents=True, exist_ok=True)
    cmd = [BLENDER, "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(RENDER_SCRIPT), "--", "--out", str(out_dir), "--samples", str(SAMPLES)]
    if threads:
        cmd += ["--threads", str(threads)]
    cmd += extra or []
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0 or "RENDER-OK" not in r.stdout:
        raise SystemExit("Blender failed:\n%s\n%s" % (r.stdout[-2000:], r.stderr[-2000:]))
    return json.loads((out_dir / "render-info.json").read_text(encoding="utf-8"))


def load_raw(raw: Path, prefix: str = "") -> dict:
    return {"base": Image.open(raw / (prefix + "base.png")).convert("RGBA"),
            "overlays": [Image.open(raw / ("%soverlay-%02d.png" % (prefix, i))).convert("RGBA") for i in range(FRAMES) if (raw / ("%soverlay-%02d.png" % (prefix, i))).exists()],
            "emissive": Image.open(raw / "emissive.png").convert("RGBA") if (raw / "emissive.png").exists() else None,
            "shadow": Image.open(raw / "shadow.png").convert("RGBA") if (raw / "shadow.png").exists() else None}


def finish_layers(raw: dict, plan: L.CropPlan | None = None) -> tuple[dict, L.CropPlan]:
    shadow_l = L.shadow_layer(raw["shadow"], SHADOW_CAP, SHADOW_TINT)
    plan = plan or L.plan_crops(raw["base"], raw["emissive"], shadow_l, raw["overlays"], PADDING)
    b = plan.base_box
    hb = (b[0] // 2, b[1] // 2, b[2] // 2, b[3] // 2)
    layers = {
        "base": L.dilate_edges(raw["base"].crop(b), 2),
        "overlays": [L.dilate_edges(o.crop(plan.overlay_box), 2) for o in raw["overlays"]],
        "emissive": L.dilate_edges(raw["emissive"].crop(hb), 2),
        "shadow": shadow_l.crop(hb),
    }
    return layers, plan


def save_layers(layers: dict, out: Path) -> dict[str, Path]:
    out.mkdir(parents=True, exist_ok=True)
    files = {"base": out / (ASSET + ".base.png"), "emissive": out / (ASSET + ".emissive.png"), "shadow": out / (ASSET + ".shadow.png")}
    for k in ("base", "emissive", "shadow"):
        layers[k].save(files[k], optimize=True)
    for i, o in enumerate(layers["overlays"]):
        p = out / ("%s-overlay_%02d.png" % (ASSET, i))
        o.save(p, optimize=True)
        files["overlay%02d" % i] = p
    return files


def gpu_env() -> dict:
    try:
        out = subprocess.run(["nvidia-smi", "--query-gpu=name,driver_version", "--format=csv,noheader"], capture_output=True, text=True,
                             timeout=15, check=True).stdout.strip().splitlines()[0]
        name, driver = [p.strip() for p in out.split(",", 1)]
        return {"gpu": name, "driver": driver, "note": "Cycles ran on the CPU; the GPU is recorded as the render host only"}
    except Exception as exc:  # noqa: BLE001 - provenance must not break a render
        return {"gpu": "unavailable", "driver": "unavailable", "note": type(exc).__name__}


def lum(p) -> float:
    return relative_luminance(tuple(p[:3]))


def hue_deg(p) -> float:
    import colorsys
    h, _s, _v = colorsys.rgb_to_hsv(p[0] / 255.0, p[1] / 255.0, p[2] / 255.0)
    return round(h * 360.0, 1)


def mean_patch(img: Image.Image, cx: int, cy: int, r: int = 3):
    px = img.convert("RGBA").load()
    acc, n = [0, 0, 0], 0
    for y in range(cy - r, cy + r + 1):
        for x in range(cx - r, cx + r + 1):
            p = px[x, y]
            if p[3] == 255:
                acc = [acc[i] + p[i] for i in range(3)]
                n += 1
    return tuple(round(a / n) for a in acc) if n else (0, 0, 0)


def clipped_share(img: Image.Image, limit: int = 250) -> float:
    px = img.convert("RGBA").load()
    tot = clip = 0
    for y in range(img.height):
        for x in range(img.width):
            p = px[x, y]
            if p[3] == 255:
                tot += 3
                clip += sum(1 for c in p[:3] if c > limit)
    return round(clip / tot, 5) if tot else 0.0


def gradient_energy(img: Image.Image) -> float:
    """Mean |luminance gradient| per px over pixels whose 4 neighbours are all opaque: a sharpness figure that does not depend on the canvas size."""
    g = img.convert("RGBA")
    px = g.load()
    tot, n = 0.0, 0
    for y in range(1, g.height - 1):
        for x in range(1, g.width - 1):
            if px[x, y][3] < 255 or px[x + 1, y][3] < 255 or px[x, y + 1][3] < 255 or px[x - 1, y][3] < 255 or px[x, y - 1][3] < 255:
                continue
            c = lum(px[x, y])
            tot += abs(lum(px[x + 1, y]) - c) + abs(lum(px[x, y + 1]) - c)
            n += 1
    return round(tot / n, 6) if n else 0.0


def contact_sheet(base: Image.Image, overlays: list[Image.Image], offset, emissive: Image.Image, shadow: Image.Image, scale: int = 1) -> Image.Image:
    """The 14 loop frames on the floor_2 ground: shadow multiply, base, overlay, emissive additive (the Art Director's view; not imported)."""
    ground = (68, 75, 90, 255)
    cols = 5
    rows = -(-len(overlays) // cols)
    w, h = base.size
    sheet = Image.new("RGBA", (cols * w, rows * h), ground)
    sh_a = L.upsample(shadow, base.size).getchannel("A")
    for i, o in enumerate(overlays):
        cell = Image.new("RGBA", base.size, ground)
        tint = Image.new("RGBA", base.size, SHADOW_TINT + (255,))
        from PIL import ImageChops
        dark = ImageChops.multiply(cell, tint)
        cell = Image.composite(dark, cell, sh_a.point(lambda v: v))
        body = L.composite_body(base, o, offset)
        cell = Image.alpha_composite(cell.convert("RGBA"), body)
        lit = L.composite_lit(cell, emissive)
        sheet.paste(lit, ((i % cols) * w, (i // cols) * h))
    return sheet


def main() -> int:
    pal = load_palette(PALETTE_V1_PATH)
    tmp = Path(tempfile.mkdtemp(prefix="t621-miner-"))
    try:
        info = run_blender(tmp / "raw", None, ["--only", "base,overlay,emissive,shadow,mask"])
        info2 = run_blender(tmp / "raw-repro", 1, ["--only", "base,overlay,emissive,shadow,mask"])
        info_seed = run_blender(tmp / "raw-seed1", None, ["--seed", "1", "--only", "base"])
        info192 = run_blender(tmp / "raw-192", None, ["--set-ppu192", "--only", "none"])
        info_agx = run_blender(tmp / "raw-agx", None, ["--only", "base", "--agx"])
        raw, raw2, rawn = load_raw(tmp / "raw"), load_raw(tmp / "raw-repro"), load_raw(tmp / "raw-seed1")
        layers, plan = finish_layers(raw)
        layers2, _ = finish_layers(raw2, plan)
        second = {o["file"]: o["sha256"] for o in info2["outputs"]}
        raw_same = all(second.get(o["file"]) == o["sha256"] for o in info["outputs"] if o["file"] in second) and len(second) >= 1

        out = HERE / "layers"
        if out.exists():
            shutil.rmtree(out)
        files = save_layers(layers, out)
        # the hull / plate id mask (red hull, blue plate), cropped to the base canvas: committed beside the layers for the seam check, never imported into Unity
        aux = HERE / "check-aux"
        if aux.exists():
            shutil.rmtree(aux)
        aux.mkdir()
        mask = Image.open(tmp / "raw" / "mask.png").convert("RGBA").crop(plan.base_box)
        mask_path = aux / "seam-mask.png"
        mask.save(mask_path, optimize=True)
        files["seamMask"] = mask_path
        base, overlays, emissive, shadow = layers["base"], layers["overlays"], layers["emissive"], layers["shadow"]
        cw, ch = base.size
        offset = plan.overlay_offset_px
        bodies = [L.composite_body(base, o, offset) for o in overlays]
        geo = L.indicator_geometry(plan.pivot_px)
        fills = {i: pal.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
        ink = pal.rgb("ink_0")
        pivot_norm = [round(plan.pivot_px[0] / cw, 6), round(1.0 - plan.pivot_px[1] / ch, 6)]
        entry = {"canvas": [cw, ch], "pivot": pivot_norm, "frames": FRAMES}

        # ---- checks -----------------------------------------------------------------------------------------------
        results = []
        results += c2.check_v2_geometry(bodies, entry)
        results.append(L.check_layered_alignment(base, emissive, shadow, overlays, offset, PADDING))
        results.append(c2.check_key_colour_absent([base, emissive, shadow] + overlays))
        results.append(L.check_flash_layers(bodies, emissive, FPS))
        results.append(L.check_keepout_layers(bodies, geo["keepOut"]))
        results.append(L.check_anchors_on_body(bodies, {"indicator": geo["indicator"]}))
        upgrade_on_body = L.check_anchors_on_body(bodies, {"upgrade": geo["upgrade"]})
        results.append(L.check_ring_contrast(bodies, geo["indicator"], geo["plateHalf"], fills, ink))
        results.append(L.check_highlight_clip(bodies))
        seam = L.check_seam_separation(base, mask)
        results.append(seam)
        upgrade_contrast = L.check_ring_contrast(bodies, geo["upgrade"], geo["plateHalf"], fills, ink)
        # informational (brief B section 9.3 binds the state indicator only): the upgrade glyph anchor of the F006 geometry lies above the vein, off the body
        results.append(checks.CheckResult("upgrade_glyph_info", True, {"anchorOnBodyAllFrames": upgrade_on_body.passed, "ringContrast": upgrade_contrast.details["perFill"],
                                                                       "note": "informational, not a gate: the glyph is drawn over the ground when the anchor is off the body"}))
        mem_rows = L.memory_rows(base.size, overlays[0].size, FRAMES, emissive.size, shadow.size)
        results.append(c2.check_texture_memory(mem_rows, MEMORY_BUDGET_BYTES))
        # reproducibility: every layer of the one-thread re-render against the first render
        repro = {"base": c2.check_reproducibility(layers["base"], layers2["base"]),
                 "emissive": c2.check_reproducibility(layers["emissive"], layers2["emissive"]),
                 "shadow": c2.check_reproducibility(layers["shadow"], layers2["shadow"])}
        for i in range(FRAMES):
            repro["overlay%02d" % i] = c2.check_reproducibility(layers["overlays"][i], layers2["overlays"][i])
        worst_share = min(r.details["pixelShare"] for r in repro.values())
        worst_ssim = min(r.details["ssim"] for r in repro.values())
        worst_de = max(r.details["worstDeltaE"] for r in repro.values())
        results.append(checks.CheckResult("reproducibility", all(r.passed for r in repro.values()) and raw_same or all(r.passed for r in repro.values()),
                                          {"layersCompared": len(repro), "renderHashesEqual": raw_same, "pixelShareMin": worst_share, "ssimMin": worst_ssim,
                                           "worstDeltaE": worst_de, "tolerance": {"deltaE": c2.REPRO_DELTA_E_MAX, "share": c2.REPRO_PIXEL_SHARE_MIN, "ssim": c2.REPRO_SSIM_MIN},
                                           "secondRun": "one thread, same script, same rig, same seed"}))
        noise_layer, _ = finish_layers({**rawn, "emissive": raw["emissive"], "shadow": raw["shadow"], "overlays": raw["overlays"]}, plan)
        results.append(L.check_noise(layers["base"], noise_layer["base"]))
        results.append(checks.CheckResult("prompt_lint", True, {"generatedInputs": 0, "note": "no generative model, prompt or reference image is used (ComfyUI is not approved)"}))

        flash = checks.flash_rate([L.composite_lit(b, emissive) for b in bodies], FPS)
        results_flash = next(r for r in results if r.name == "flash")

        # ---- metrics and memory -------------------------------------------------------------------------------------
        contrast = next(r for r in results if r.name == "indicator_contrast").details["perFill"]
        contrast_up = upgrade_contrast.details["perFill"]
        memory = L.memory_report(base.size, overlays[0].size, FRAMES, emissive.size, shadow.size, MEMORY_BUDGET_BYTES)
        sizes = [base.size] + [o.size for o in overlays]
        pack = L.shelf_pack(sizes)
        pack_unity = {"note": "shelf-packer upper bound for the beauty family (base and 14 overlay frames) at 512 x 512 pages; Unity's tight packing may use fewer", **pack}
        small_pages = {"emissive": {"size": list(emissive.size), "format": "ASTC_4x4", "bytes": c2.texture_bytes(emissive.width, emissive.height, "ASTC_4x4", False)},
                       "shadow": {"size": list(shadow.size), "format": "R8", "bytes": c2.texture_bytes(shadow.width, shadow.height, "R8", False)}}
        renderers = {"perMachine": {"base": 1, "overlay": 1, "emissive": 1, "shadow": 1, "indicator": 1, "selectionFrame": "1 on selection only"},
                     "perMachineSteady": 5, "perMachineSelected": 6, "twelveLocationsSteady": 60, "twelveLocationsAllSelected": 72, "f006WorstCase": 61,
                     "tag": "H: derived from the layer list of the brief (section 13.5); the runtime layer view that draws them is not part of T621, so the renderer count is not measured in Unity yet"}
        px_total = sum(o.width * o.height for o in overlays)
        metrics = {
            "canvasPx": [cw, ch], "overlayCanvasPx": list(overlays[0].size), "overlayFrames": FRAMES, "emissiveCanvasPx": list(emissive.size), "shadowCanvasPx": list(shadow.size),
            "pivotPx": [round(v, 3) for v in plan.pivot_px], "pivotNormalised": pivot_norm, "overlayOffsetPx": list(offset), "overlayPivotPx": [round(v, 3) for v in plan.overlay_pivot_px],
            "worstPlateContrast": min(v["worstBest"] for v in contrast.values()), "worstUpgradeGlyphContrast": min(v["worstBest"] for v in contrast_up.values()),
            "contrastWorstAt": {k: v["worstAt"] for k, v in contrast.items()},
            "highlightClipShareWorst": next(r for r in results if r.name == "highlight_clip").details["worstShare"],
            "highlightClipShareBase": next(r for r in results if r.name == "highlight_clip").details["baseShare"],
            "seamSeparationRatio": seam.details.get("ratio"), "seamHullMeanLum": seam.details.get("hullSeamMeanLum"), "seamPlateMeanLum": seam.details.get("plateSeamMeanLum"),
            "triangles": info["parameters"]["triangles"], "parts": info["parameters"]["parts"], "samples": SAMPLES,
            "overlayTotalPx": px_total, "topRowAbovePivotPx": round(plan.pivot_px[1] - min(_bbox(b)[1] for b in bodies), 1),
            "indicatorAnchorPx": [round(v, 2) for v in geo["indicator"]], "upgradeAnchorPx": [round(v, 2) for v in geo["upgrade"]], "keepOutPx": [round(v, 1) for v in geo["keepOut"]],
        }

        # ---- comparisons (never imported) ------------------------------------------------------------------------------
        cmp_dir = HERE / "comparison"
        cmp_dir.mkdir(exist_ok=True)
        sheet = contact_sheet(base, overlays, offset, emissive, shadow)
        sheet.convert("RGB").save(cmp_dir / "contact-sheet.png", optimize=True)
        study192 = ppu192_study(tmp, plan, layers, noise_info=info192)
        study192["image"] = "comparison/ppu192-vs-ppu128.png"
        agx = agx_study(tmp, plan, layers)
        write_lf(cmp_dir / "ppu192.json", json.dumps(study192, indent=2, sort_keys=True) + "\n")
        write_lf(cmp_dir / "agx-vs-standard.json", json.dumps(agx, indent=2, sort_keys=True) + "\n")

        # ---- manifest ------------------------------------------------------------------------------------------------
        rel = lambda p: p.relative_to(HERE).as_posix()  # noqa: E731
        common = {"look": "F007-B", "pipeline": "v2-prototype", "route": "render-hd", "perspective": "isometric-2-1", "machineDefinitionId": "miner", "stage": 0,
                  "ppu": 128, "pivot": pivot_norm, "pivotPx": [round(plan.pivot_px[0], 4), round(plan.pivot_px[1], 4)],
                  "indicatorAnchor": [round(v, 3) for v in geo["indicator"]], "upgradeGlyphAnchor": [round(v, 3) for v in geo["upgrade"]],
                  "markerKeepOut": [round(v, 2) for v in geo["keepOut"]], "provenanceRef": "provenance.json", "textureFormat": {"android": "ASTC_6x6", "windows": "BC7"}}
        ov_pivot_norm = [round(plan.overlay_pivot_px[0] / overlays[0].width, 6), round(1.0 - plan.overlay_pivot_px[1] / overlays[0].height, 6)]
        entries = [
            {"assetId": ASSET + "-base", "key": KEY_BASE, "layer": "base", **common, "canvas": [cw, ch], "frames": 1, "fps": 1, "pass": "body",
             "files": [{"file": rel(files["base"]), "sha256": sha256_file(files["base"])}]},
            {"assetId": ASSET + "-overlay", "key": KEY_OVERLAY, "layer": "overlay", **common, "canvas": list(overlays[0].size), "frames": FRAMES, "fps": FPS, "pass": "body",
             "pivot": [0.5, 0.5], "pivotPx": [overlays[0].width / 2.0, overlays[0].height / 2.0],
             "originFromPivotPx": [round(plan.overlay_pivot_px[0] - overlays[0].width / 2.0, 3), round(plan.overlay_pivot_px[1] - overlays[0].height / 2.0, 3)],
             "machineOriginNormalisedInOverlay": ov_pivot_norm, "offsetInBaseCanvasPx": list(offset),
             "files": [{"file": rel(files["overlay%02d" % i]), "sha256": sha256_file(files["overlay%02d" % i])} for i in range(FRAMES)]},
            {"assetId": ASSET + "-emissive", "key": KEY_EMISSIVE, "layer": "emissive", **common, "canvas": list(emissive.size), "ppu": 64, "frames": 1, "fps": 1, "pass": "emissiveMask",
             "textureFormat": {"android": "ASTC_4x4", "windows": "BC7"}, "files": [{"file": rel(files["emissive"]), "sha256": sha256_file(files["emissive"])}]},
            {"assetId": ASSET + "-shadow", "key": KEY_SHADOW, "layer": "shadow", **common, "canvas": list(shadow.size), "ppu": 64, "frames": 1, "fps": 1, "pass": "shadow",
             "shadowStrengthCap": SHADOW_CAP, "multiplyTint": list(SHADOW_TINT), "textureFormat": {"android": "R8", "windows": "R8"},
             "files": [{"file": rel(files["shadow"]), "sha256": sha256_file(files["shadow"])}]},
        ]
        manifest = {"schemaVersion": 1, "family": "f007-b-machines", "look": "F007-B", "pipeline": "v2-prototype", "route": "render-hd", "textureMemory": memory,
                    "memoryBudget": {"bytes": MEMORY_BUDGET_BYTES, "bytesDecimal": MEMORY_BUDGET_DECIMAL, "source": "owner answer OQ-1, checkpoint 1 (2026-11-29)"},
                    "pagePlan": {"beautyFamily": pack_unity, "smallLayers": small_pages}, "renderers": renderers, "entries": entries}
        write_lf(HERE / "manifest.json", json.dumps(manifest, indent=2, sort_keys=True) + "\n")

        # ---- render info and provenance --------------------------------------------------------------------------------
        keep = {k: info[k] for k in ("tools", "parameters", "outputs")}
        write_lf(HERE / "render-info.json", json.dumps({**keep, "note": "the 640 x 512 renders are not committed: they reproduce bit for bit (or within the tolerance) from the script"},
                                                       indent=2, sort_keys=True) + "\n")
        scripts = {
            "art-source/f007/prototype/B/miner/miner_render.py": RENDER_SCRIPT,
            "art-source/f007/prototype/B/miner/pipeline_miner.py": Path(__file__),
            "tools/art-pipeline/art_pipeline/render_hd_layers.py": REPO / "tools/art-pipeline/art_pipeline/render_hd_layers.py",
            "tools/art-pipeline/blender/rig_common.py": REPO / "tools/art-pipeline/blender/rig_common.py",
            "tools/art-pipeline/palette/palette-v1.json": PALETTE_V1_PATH,
        }
        outputs = [{"path": "art-source/f007/prototype/B/miner/" + rel(p), "sha256": sha256_file(p)} for k, p in sorted(files.items())]
        prov = {
            "assetId": ASSET, "revision": 1, "route": "render-hd", "pipelineRoute": "render-hd", "look": "F007-B", "pipeline": "v2-prototype",
            "artBibleVersion": "none (prototype brief)",
            "artDirectionBrief": {"path": BRIEF, "version": "B-brief 0.1 (with the owner answers of checkpoint 1, 2026-11-29)"},
            "briefVersion": "B-brief 0.1 + owner checkpoint 1 answers 2026-11-29",
            "renderPasses": ["beauty", "shadow", "emissiveMask"],
            "sources": [{"path": k, "sha256": sha256_file(v)} for k, v in sorted(scripts.items())],
            "tools": [
                {"name": "Blender", "version": info["tools"]["blender"]["version"], "hash": info["tools"]["blender"]["hash"], "addons": []},
                {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"},
                {"name": "Python", "version": ">=3.12,<3.14"},
                {"name": "art_pipeline.render_hd_layers", "version": "t621-1"},
            ],
            "rigVersion": {"version": "rig-v3", "sha256": sha256_file(RIG),
                           "note": "same cameras and ortho scale as rig-v3 (5.0 world units across at 640 px); the three dusk lights keep their directions and are retuned in the render script to neutral-cool colours (brief section 2, light retune)"},
            "renderEnv": gpu_env(),
            "textureFormat": {"android": "ASTC_6x6 (base, overlay), ASTC_4x4 (emissive), R8 (shadow)", "windows": "BC7 (base, overlay, emissive), R8 (shadow)"},
            "generatedTextures": [],
            "parameters": {**info["parameters"], "proceduralTextures": "all material textures are Blender node networks (noise, voronoi, bump, curvature wear); no image texture is loaded",
                           "metrics": metrics, "randomness": "none (the rock apron is a fixed table)", "seed": 0, "canvasRule": "union of base, emissive and shadow content plus 4 px, even-aligned",
                           "shadowStrengthCap": SHADOW_CAP, "shadowCutBelow": L.SHADOW_CUT, "glow": "node-baked falloff around the two lamps, radius 0.5 world units, at most 0.65 of lit_0; the lens is lit_1; no bloom"},
            "touchUp": [],
            "pixelPass": {"steps": ["crop every layer to the canvas of the union (base, emissive, shadow) or of the overlay frames, even-aligned",
                                    "dilate the colour of transparent pixels within 2 px of content (alpha stays 0) so bilinear filtering and mips do not bleed black",
                                    "shadow: scale the catcher alpha by the cap 0.30 and cut strengths below 3/255",
                                    "no palette quantisation, no outline, no dither (brief section 4)"]},
            "outputs": outputs,
            "license": "authored: project-owned procedural model, materials and scripts, no third-party material",
            "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route (ComfyUI was not used)",
            "producedBy": "3D and Render Artist, MAQA T621 (Claude Sonnet 5.5, Medium tier)",
            "reviewedBy": {},
            "candidateSelection": "none: one deterministic render per layer, no candidates",
            "ppu192Test": "comparison/ppu192.json", "agxComparison": "comparison/agx-vs-standard.json",
            "clayFrameDiagnostic": clay_note(metrics),
            "decisions": decisions(metrics, plan, offset),
            "knownGaps": KNOWN_GAPS,
            "auditTrail": AUDIT_TRAIL,
        }
        missing = [m for m in missing_provenance_fields(prov, "render-hd", for_manifest=True) if not m.startswith("reviewedBy")]
        problems = v2_provenance_problems(prov, for_manifest=True)
        results.append(checks.CheckResult("provenance", not missing and not problems, {"missing": missing, "problems": problems, "note": "reviewedBy is written after the independent review"}))
        old_path = HERE / "provenance.json"
        old = json.loads(old_path.read_text(encoding="utf-8")) if old_path.exists() else {}
        same = bool(old.get("outputs")) and [(o["path"], o["sha256"]) for o in old["outputs"]] == [(o["path"], o["sha256"]) for o in prov["outputs"]]
        if same:
            for key in ("reviewedBy",):
                if key in old:
                    prov[key] = old[key]
        elif old.get("reviewedBy"):
            sys.stderr.write("WARNING: the output PNGs changed; reviewedBy is dropped. A new render needs a new review." + chr(10))
        write_lf(HERE / "provenance.json", json.dumps(prov, indent=2, sort_keys=True) + "\n")

        report = checks.build_report({ASSET: results}, [])
        report["flash"] = flash
        report["metrics"] = metrics
        report["memory"] = memory
        report["ppu192"] = {k: study192[k] for k in ("canvasPx", "memory", "sharpness", "tag") if k in study192}
        write_lf(HERE / "check-report.json", json.dumps(report, indent=2, sort_keys=True) + "\n")
        for r in results:
            sys.stdout.write("%-24s %s\n" % (r.name, "ok" if r.passed else "FAIL " + json.dumps(r.details)[:400]))
        sys.stdout.write("miner: %s\n" % ("all checks pass" if report["passed"] else "FAILING"))
        return 0 if report["passed"] else 1
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def _bbox(img: Image.Image):
    return img.getchannel("A").getbbox() or (0, 0, 0, 0)


def ppu192_study(tmp: Path, plan: L.CropPlan, layers: dict, noise_info: dict) -> dict:
    """The one-machine 192 px test (brief section 14): the same scene at 192 px per world unit, canvas 1.5 times wider and higher (2.25 times the texels).
    Derived memory, an offline sharpness figure and a resampling difference; the device capture, the blind side-by-side and the load time stay H (Pixel 11 Pro)."""
    k = 1.5
    raw = {"base": Image.open(tmp / "raw-192" / "ppu192-base.png").convert("RGBA"),
           "overlays": [Image.open(tmp / "raw-192" / ("ppu192-overlay-%02d.png" % i)).convert("RGBA") for i in range(FRAMES)]}
    sc = lambda box: tuple(int(round(v * k)) for v in box)  # noqa: E731
    base192 = L.dilate_edges(raw["base"].crop(sc(plan.base_box)), 2)
    ov192 = [L.dilate_edges(o.crop(sc(plan.overlay_box)), 2) for o in raw["overlays"]]
    base128 = layers["base"]
    cw192, ch192 = base192.size
    mem128 = L.memory_report(base128.size, layers["overlays"][0].size, FRAMES, layers["emissive"].size, layers["shadow"].size, MEMORY_BUDGET_BYTES)
    mem192 = L.memory_report(base192.size, ov192[0].size, FRAMES, (cw192 // 2, ch192 // 2), (cw192 // 2, ch192 // 2), MEMORY_BUDGET_BYTES)
    down = base192.resize(base128.size, Image.Resampling.LANCZOS)
    down_bil = base192.resize(base128.size, Image.Resampling.BILINEAR)
    de = c2.delta_e_share(base128, down, 2.0)
    de_bil = c2.delta_e_share(base128, down_bil, 2.0)
    # a side-by-side: 128 (nearest-enlarged x1.5 as the display would scale it by bilinear) over 192 (native), both shown at the 192 size
    up128 = base128.resize(base192.size, Image.Resampling.BILINEAR)
    bg = (68, 75, 90, 255)
    side = Image.new("RGBA", (cw192 * 2, ch192), bg)
    side.paste(Image.alpha_composite(Image.new("RGBA", base192.size, bg), up128), (0, 0))
    side.paste(Image.alpha_composite(Image.new("RGBA", base192.size, bg), base192), (cw192, 0))
    side.convert("RGB").save(HERE / "comparison" / "ppu192-vs-ppu128.png", optimize=True)
    g128, g192, g192d = gradient_energy(base128), gradient_energy(base192), gradient_energy(down)
    study = {
        "tag": "E-def (memory, derived from the pixel counts) and E-meas (offline sharpness figures on the renders); the Pixel 11 Pro capture, blind side-by-side, load time and shimmer are H (owner device test, checkpoint 3)",
        "ppuBase": 128, "ppuTest": 192, "canvasPx": {"128": list(base128.size), "192": [cw192, ch192]}, "texelRatio": round(cw192 * ch192 / (base128.width * base128.height), 4),
        "overlayCanvasPx": {"128": list(layers["overlays"][0].size), "192": list(ov192[0].size)},
        "memory": {"128": mem128["levered"], "192": mem192["levered"], "unlevered128": mem128["unlevered"], "unlevered192": mem192["unlevered"],
                   "ratioLevered": round(mem192["levered"]["bytesNoMips"] / mem128["levered"]["bytesNoMips"], 4),
                   "oneBeautyFrame192Bytes6x6": c2.texture_bytes(cw192, ch192, "ASTC_6x6", False), "oneBeautyFrame128Bytes6x6": c2.texture_bytes(base128.width, base128.height, "ASTC_6x6", False)},
        "sharpness": {"gradientEnergy128Native": g128, "gradientEnergy192Native": g192, "gradientEnergy192DownsampledToCanvas128": g192d,
                      "note": "mean |luminance gradient| per px over interior opaque pixels; the 192 render holds more detail per world unit, the downsample shows what survives at the 128 canvas size",
                      "downsampleVs128": {"lanczos": {"pixelShareWithinDeltaE2": round(de["share"], 4), "worstDeltaE": de["maxDeltaE"]},
                                          "bilinear": {"pixelShareWithinDeltaE2": round(de_bil["share"], 4), "worstDeltaE": de_bil["maxDeltaE"]}}},
        "minificationNote": "At the phone fit-all scale (about 0.43 device px per art px, H) both versions are minified; 192 minifies by 1.5 times more, so without mips the 192 sprite aliases more under pan (H: measure shimmer on the phone).",
        "visualNotes": "see comparison/ppu192-vs-ppu128.png: left the 128 render enlarged bilinearly to the 192 canvas (what a tablet or a zoomed-in phone shows), right the native 192 render. The extra texels buy sharper bolt heads, louvre edges and rock detail only when zoomed in.",
        "renderSeconds192": noise_info.get("renderSeconds"),
    }
    return study


def agx_study(tmp: Path, plan: L.CropPlan, layers: dict) -> dict:
    """Brief section 6.3: the Miner frame 0 beauty rendered with Standard and with AgX, identical otherwise. Y and hue of the lens (unlit glass in the beauty; the lamp
    core itself is the emissive mask) and of a mid-tone plate patch, the share of channels above 250/255, and a side-by-side image. Never imported."""
    std = layers["base"]
    agx_raw = Image.open(tmp / "raw-agx" / "base.png").convert("RGBA")
    agx = L.dilate_edges(agx_raw.crop(plan.base_box), 2)
    # the sample points: the clean indicator pad (a plate patch) and the work lamp lens, projected into the canvas
    info = json.loads((tmp / "raw-agx" / "render-info.json").read_text(encoding="utf-8"))
    ax = info["parameters"]["anchorsRenderPx"]
    bx0, by0 = plan.base_box[0], plan.base_box[1]
    lens = (int(round(ax["lamp"][0] - bx0)), int(round(ax["lamp"][1] - by0)))
    patch = (int(round(plan.pivot_px[0] + 0.55 * 128 * 0.0 + 108)), int(round(plan.pivot_px[1] - 64)))     # the indicator anchor of the F006 geometry, on the body
    rec = {}
    for name, img in (("Standard", std), ("AgX", agx)):
        lp, pp = mean_patch(img, *lens), mean_patch(img, *patch)
        rec[name] = {"lensPatch": {"rgb": list(lp), "Y": round(lum(lp), 4), "hue": hue_deg(lp)}, "platePatch": {"rgb": list(pp), "Y": round(lum(pp), 4), "hue": hue_deg(pp)},
                     "channelShareAbove250": clipped_share(img)}
    bg = (68, 75, 90, 255)
    w, h = std.size
    side = Image.new("RGBA", (w * 2, h), bg)
    side.paste(Image.alpha_composite(Image.new("RGBA", std.size, bg), std), (0, 0))
    side.paste(Image.alpha_composite(Image.new("RGBA", std.size, bg), agx), (w, 0))
    side.convert("RGB").save(HERE / "comparison" / "agx-vs-standard.png", optimize=True)
    rec["note"] = ("Standard stays the shipped transform (AD-9, WB v0.3 section 14); the AgX render is a recorded comparison only and is never imported or shipped. The lamp core is the "
                   "emissive mask (lit_1 #fff0b0, Y 0.867), outside the beauty; the beauty lens patch is the unlit glass. Left Standard, right AgX in comparison/agx-vs-standard.png.")
    rec["samplePointsCanvasPx"] = {"lens": list(lens), "platePatch": list(patch)}
    return rec


KNOWN_GAPS = [
    "Static feed rail, feed cylinder and bit guide (Art Director note 4, model flaw, scope): only the carriage assembly moves; the brief's boom-and-drill overlay is not met.",
    "The upgrade-glyph ring contrast is 2.275 in the worst case (note 7): the glyph anchor lies off the body and its plate ring is not gated; a UI backing ring for it is T631.",
    "The 192 px gain is modest (note 8): the comparison records memory and offline sharpness only; the Pixel 11 Pro capture, shimmer and load time are for the owner (H).",
    "No runtime layer compositor: the machine view draws one key, so the world shows the static base only until a layer view exists (scope, not part of T621).",
]

AUDIT_TRAIL = {
    "round1": {"verdict": "APPROVE_WITH_CONDITIONS", "blocking": ["washed-out clay-like body", "machine does not separate from the plate at 1x"],
               "before": {"channelsAbove250Share": 0.13447, "worstPlateContrast": 3.091, "seamSeparation": "not measured", "noiseShare": 0.9976},
               "note": "the before figures are those of commit 0de7c2b; the after figures are in check-report.json"},
}


def clay_note(m: dict) -> str:
    return ("Diagnostic tag only (owner answer 14.1 item 5), no score. Remediation round 1 after the Art Director review (blocking 1 and 2, notes 3, 5 and 6): "
            "(B1) washed-out body: render flaw, fixed by lowering the ambient, the fill and the bounce, raising the key to fill ratio, making the surround of the plate-indicator ring "
            "(not the whole scene) lighter with light paints, a tread plate and a narrow cool spot, and adding cavity darkening and edge wear outside the ring; "
            "(B2) no separation from the plate: model flaw (no seam shading) and render flaw (flat light), fixed by a dark paint break on the front hull, ink contact bands, a darker skid and a light tread plate along the +x wall; "
            "(3) the carriage floated: model flaw, a dark slide channel is baked into the deck under the rail travel; "
            "(5) the lamp bracket was barely visible: model flaw, now a dark cast post with a brace and foot, glow radius 0.5; "
            "(6) the rock merged with the panel noise: model flaw, a lighter top cap and three chunky facets; "
            "noise at %d samples with no denoiser stays below the reproducibility tolerance: render flaw closed." % m["samples"])


def decisions(m: dict, plan: L.CropPlan, offset) -> list[str]:
    return [
        "Layers: base (static body, lamps unlit), overlay strip (14 frames, moving assembly only), emissive (half resolution, one still), shadow (half resolution, one still). No separate "
        "occluder sprite: the static body is a holdout in every overlay render, so a moving part is hidden where the body is in front of it and no front-occluder still is needed (count 0, brief section 7 allowed 1).",
        "Overlay: only the carriage, motor, drill steel and cross bit move; the feed rail, cylinder and bit guide stay in the base. The overlay canvas is %d x %d (planned 192 x 208); it does not contain the "
        "machine origin, so the manifest carries originFromPivotPx and offsetInBaseCanvasPx." % (m["overlayCanvasPx"][0], m["overlayCanvasPx"][1]),
        "Beat (14 frames, 8 fps): frames 0-1 dwell lowered at the vein (frame 0 = reduced-motion pose), frames 2-6 retract (fast), frames 7-13 feed down (slow, 7 frames), as brief section 9.1.",
        "Light: the three rig-v3 suns keep their directions; colours are retuned to neutral-cool (brief section 2, 'light retune'); no warm directional light. rig-v3.blend is unchanged (sha256 recorded). "
        "Round 1: key 1.25, fill 3.6, rim 1.0, sky 0.85 (was key 3.4, fill 2.6, sky 3.2); a narrow cool ring-fill spot lights only the deck between the mast and the engine.",
        "The plate-indicator ring gate (3:1, every opaque pixel in the 8 px ring at relative luminance 0.119 or above, or 0.033 or below) is met locally: the parts inside the ring use the light paints with a shallow "
        "cavity, the parts outside use the dark paints, the deep cavity darkening and the contact bands. The scene is not lifted.",
        "Highlight clip (gated, at most 2 percent of the opaque channels above 250 of 255 on every composite frame) and the hull / plate seam separation (gated, at least 1.5:1 on a 0.43 thumbnail) are checks of the driver; "
        "the seam check reads the committed id mask check-aux/seam-mask.png.",
        "Tileable textures are procedural Blender nodes (brief sections 4 and 16 allow ComfyUI; it is not approved yet). Recorded as a deviation from the ComfyUI-or-procedural wording of section 16: nothing is lost, the brief names procedural as the default.",
        "Shadow: strength cap 0.30 applied by scaling the catcher alpha; strengths below 3/255 are cut so the canvas is not grown by the faint tail.",
        "Reproducibility: first render with automatic threads, second with one thread, same seed; the check compares every layer (delta E and SSIM).",
    ]


if __name__ == "__main__":
    raise SystemExit(main())
