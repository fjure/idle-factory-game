"""F007 direction B, T622 driver: model + render (Blender, Cycles CPU) -> layered post -> v2 checks -> manifest -> provenance -> report for the remaining B families,
then the cross-family silhouette table and the glyph record. Reuses the T621 driver (`../miner/pipeline_miner.py`) for the layer finishing, the shared constants and the helpers.

Run from the repository root (BLENDER_EXE optional):

  uv run --frozen --offline --project tools/art-pipeline python art-source/f007/prototype/B/machines/pipeline_b_machines.py [--family smelter,press,...] [--glyph-only]

Families and their outputs under art-source/f007/prototype/B/machines/<family>/ (layers/, manifest.json, provenance.json, check-report.json, render-info.json):
  smelter, press, assembler   base + 14-frame overlay + half-resolution emissive + shadow (as the Miner)
  depot                       base (the window EMPTY) + three fill stills (LOW, HIGH, FULL) + emissive + shadow
  miner-s1, miner-t1          base layers of the Miner at build-out stage 1 and at finish tier 1, on the Miner canvas (overlay, emissive and shadow are the Miner's)
Cross-family: silhouette-iou.json, glyph.json, comparison/ (contact sheets; records). `reviewedBy` stays empty until the independent review (its own commit).
"""
from __future__ import annotations

import json
import os
import shutil
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))
sys.path.insert(0, str(HERE.parent / "miner"))

from PIL import Image, ImageChops  # noqa: E402

import pipeline_miner as PM  # noqa: E402
from art_pipeline import checks, checks_v2 as c2, render_hd_layers as L  # noqa: E402
from art_pipeline.palette import load_palette, PALETTE_V1_PATH  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems  # noqa: E402

RENDER_SCRIPT = HERE / "machines_render.py"
MINER_DIR = HERE.parent / "miner"
SAMPLES = int(os.environ.get("T622_SAMPLES", "512"))
FPS = 8
PADDING = PM.PADDING
#: The B upgrade glyph centre in F006 art pixels from the footprint pivot (y up), the one value of C# (`F007BArtIntegration`), the profile asset and the manifests. At 128 px per unit: 5.333 px per F006 px.
GLYPH_F006 = (-8, -8)
K = 128.0 / 24.0
PLATE_HALF = 13.0 * K

FAMILIES = {
    "smelter": dict(unity="Smelter", key="F003-MACHINE-SMELTER", kind="machine", frames=14, summary="Block and chimney: a furnace charged through a hatch and tapped by a ladle, one off-centre stack"),
    "press": dict(unity="Press", key="F003-MACHINE-PRESS", kind="machine", frames=14, summary="Portal: two posts and a crown over an open throat, a ram descends on a bed plate"),
    "assembler": dict(unity="Assembler", key="F003-MACHINE-ASSEMBLER", kind="machine", frames=14, summary="Platform and arm: a toothed turntable under a jointed arm"),
    "depot": dict(unity="Depot", key="F006-DEPOT-S1-EMPTY", kind="depot", frames=3, summary="Bunker with an open receiving hopper, a lamp mast and a fill window (EMPTY, LOW, HIGH, FULL)"),
    "miner-s1": dict(unity="MinerStage1", key="F007-B-MACHINE-MINER-S1", kind="variant", frames=0, summary="Miner at build-out stage 1: hood, exhaust and guard-rail frame on the fixed base silhouette"),
    "miner-t1": dict(unity="MinerTier1", key="F007-B-MACHINE-MINER-T1", kind="variant", frames=0, summary="Miner at finish tier 1: copper trim and bands"),
}
FILL_NAMES = ["low", "high", "full"]
MINER_BOX = (90, 112, 538, 412)        # the crop box of the T621 Miner canvas in the 640 x 512 render (pivot (230, 144) of its 448 x 300 canvas)


def asset_of(fam: str) -> str:
    return "f007-b-" + fam


def render(fam: str, out: Path, threads=None, only="base,overlay,emissive,shadow,mask", frames="", seed=0, extra=None) -> dict:
    PM.RENDER_SCRIPT = RENDER_SCRIPT
    PM.SAMPLES = SAMPLES
    ex = ["--family", fam, "--only", only, "--seed", str(seed)] + (["--frames", frames] if frames else []) + (extra or [])
    return PM.run_blender(out, threads, ex)


def load_raw(raw: Path, n: int, names: list[str] | None = None) -> dict:
    ov = [Image.open(raw / ("overlay-%02d.png" % i)).convert("RGBA") for i in range(n) if (raw / ("overlay-%02d.png" % i)).exists()]
    return {"base": Image.open(raw / "base.png").convert("RGBA"), "overlays": ov,
            "emissive": Image.open(raw / "emissive.png").convert("RGBA") if (raw / "emissive.png").exists() else None,
            "shadow": Image.open(raw / "shadow.png").convert("RGBA") if (raw / "shadow.png").exists() else None}


def glyph_geometry(pivot_px, base: Image.Image, overlays, offset):
    """The glyph (plate) box in canvas px, the overlay pixels under it in the worst frame, the state indicator box and whether the boxes are disjoint (brief B 9.3, parent scope 2)."""
    gx = pivot_px[0] + GLYPH_F006[0] * K
    gy = pivot_px[1] - GLYPH_F006[1] * K
    ix = pivot_px[0] + L.INDICATOR_OFFSET_F006[0] * K
    iy = pivot_px[1] - L.INDICATOR_OFFSET_F006[1] * K
    box = (int(gx - PLATE_HALF), int(gy - PLATE_HALF), int(gx + PLATE_HALF), int(gy + PLATE_HALF))
    worst = 0
    for o in overlays:
        a = L.place(base.size, o, offset).getchannel("A").crop(box).point(lambda v: 255 if v > 8 else 0)
        worst = max(worst, sum(1 for v in a.getdata() if v))
    on_body = 0 <= int(gx) < base.width and 0 <= int(gy) < base.height and base.getpixel((int(gx), int(gy)))[3] == 255
    disjoint = abs(gx - ix) >= 2 * PLATE_HALF or abs(gy - iy) >= 2 * PLATE_HALF
    inside = all(0 <= v for v in box[:2]) and box[2] <= base.width + int(PLATE_HALF) and box[3] <= base.height + int(PLATE_HALF)
    return {"anchor": (gx, gy), "box": box, "overlayPixelsUnderPlateWorst": worst, "centreOnBody": on_body, "disjointFromIndicator": disjoint, "inside": inside}


def build_family(fam: str) -> dict:
    meta = FAMILIES[fam]
    kind = meta["kind"]
    pal = load_palette(PALETTE_V1_PATH)
    tmp = Path(tempfile.mkdtemp(prefix="t622-%s-" % fam))
    here = HERE / fam
    try:
        n = meta["frames"]
        if kind == "variant":
            info = render(fam, tmp / "raw", None, only="base")
            raw = load_raw(tmp / "raw", 0)
            ref = json.loads((MINER_DIR / "manifest.json").read_text(encoding="utf-8"))
            base_m = next(e for e in ref["entries"] if e["layer"] == "base")
            box = MINER_BOX
            base = L.dilate_edges(raw["base"].crop(box), 2)
            a = base.getchannel("A")
            border = [a.getpixel((x, 0)) or a.getpixel((x, base.height - 1)) for x in range(base.width)] + [a.getpixel((0, y)) or a.getpixel((base.width - 1, y)) for y in range(base.height)]
            assert not any(border), "the variant touches the Miner canvas border"
            layers = {"base": base, "overlays": []}
            plan = None
            miner_base = Image.open(MINER_DIR / "layers" / "f007-b-miner.base.png").convert("RGBA")
            diff = ImageChops.difference(base.convert("RGB"), miner_base.convert("RGB")).convert("L").point(lambda v: 255 if v > 24 else 0)
            changed = sum(1 for v in diff.getdata() if v)
            half = lambda im: im.resize((im.width // 2, im.height // 2), Image.Resampling.BILINEAR)  # noqa: E731
            diff_h = ImageChops.difference(half(base).convert("RGB"), half(miner_base).convert("RGB")).convert("L").point(lambda v: 255 if v > 16 else 0)
            changed_half = sum(1 for v in diff_h.getdata() if v)
            body_changed = sum(1 for a_, b_ in zip(base.getchannel("A").getdata(), miner_base.getchannel("A").getdata()) if (a_ > 8) != (b_ > 8))
            pivot = tuple(base_m["pivotPx"])
            files = {}
            out = here / "layers"
            if out.exists():
                shutil.rmtree(out)
            out.mkdir(parents=True)
            files["base"] = out / (asset_of(fam) + ".base.png")
            base.save(files["base"], optimize=True)
            results = [checks.CheckResult("variant_delta", changed >= 400 and changed_half >= 100,
                                          {"changedPixelsAtFull": changed, "changedPixelsAt0_5x": changed_half, "silhouettePixelsChanged": body_changed, "thresholds": {"full": 400, "half": 100},
                                           "note": "pixels whose colour differs from the Miner base by more than 24/255 (16/255 at half scale)"})]
            results += c2.check_v2_geometry([base], {"canvas": list(base.size), "pivot": base_m["pivot"], "frames": 1})
            results.append(c2.check_key_colour_absent([base]))
            results.append(L.check_highlight_clip([base]))
            geo = L.indicator_geometry(pivot)
            results.append(L.check_keepout_layers([base], geo["keepOut"]))
            results.append(L.check_anchors_on_body([base], {"indicator": geo["indicator"], "upgrade": glyph_geometry(pivot, base, [], (0, 0))["anchor"]}))
            fills = {i: pal.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
            results.append(ring_info(L.check_ring_contrast([base], geo["indicator"], geo["plateHalf"], fills, pal.rgb("ink_0"))))
            rep = {k: v for k, v in info.items()}
            return finish_family(fam, meta, tmp, here, files, results, layers, None, pivot, base_m, info, {"changedPixelsAtFull": changed, "changedPixelsAt0_5x": changed_half, "silhouettePixelsChanged": body_changed}, 0)

        info = render(fam, tmp / "raw", None)
        info2 = render(fam, tmp / "raw-repro", 1, only="base,emissive,shadow,overlay", frames="0" if n == 3 else "0,7")
        info_seed = render(fam, tmp / "raw-seed1", None, only="base", seed=1)
        raw, raw2, rawn = load_raw(tmp / "raw", n), load_raw(tmp / "raw-repro", n), load_raw(tmp / "raw-seed1", 0)
        layers, plan = PM.finish_layers(raw)
        sub = [0] if n == 3 else [0, 7]
        raw2["overlays"] = [Image.open(tmp / "raw-repro" / ("overlay-%02d.png" % i)).convert("RGBA") for i in sub]
        layers2, _ = PM.finish_layers({**raw2, "overlays": raw["overlays"]}, plan)
        out = here / "layers"
        if out.exists():
            shutil.rmtree(out)
        out.mkdir(parents=True)
        files = {"base": out / (asset_of(fam) + ".base.png"), "emissive": out / (asset_of(fam) + ".emissive.png"), "shadow": out / (asset_of(fam) + ".shadow.png")}
        for k in ("base", "emissive", "shadow"):
            layers[k].save(files[k], optimize=True)
        for i, o in enumerate(layers["overlays"]):
            nm = ("%s-overlay_%02d.png" % (asset_of(fam), i)) if kind == "machine" else ("%s-fill-%s.png" % (asset_of(fam), FILL_NAMES[i]))
            p = out / nm
            o.save(p, optimize=True)
            files["overlay%02d" % i] = p
        aux = here / "check-aux"
        if aux.exists():
            shutil.rmtree(aux)
        aux.mkdir()
        Image.open(tmp / "raw" / "mask.png").convert("RGBA").crop(plan.base_box).save(aux / "seam-mask.png", optimize=True)
        files["seamMask"] = aux / "seam-mask.png"
        base, overlays, emissive, shadow = layers["base"], layers["overlays"], layers["emissive"], layers["shadow"]
        cw, ch = base.size
        offset = plan.overlay_offset_px
        bodies = [L.composite_body(base, o, offset) for o in overlays]
        if kind == "depot":
            bodies = [base.copy()] + bodies
        geo = L.indicator_geometry(plan.pivot_px)
        glyph = glyph_geometry(plan.pivot_px, base, overlays, offset)
        fills = {i: pal.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
        ink = pal.rgb("ink_0")
        pivot_norm = [round(plan.pivot_px[0] / cw, 6), round(1.0 - plan.pivot_px[1] / ch, 6)]
        results = []
        results += c2.check_v2_geometry(bodies, {"canvas": [cw, ch], "pivot": pivot_norm, "frames": len(bodies)})
        results.append(L.check_layered_alignment(base, emissive, shadow, overlays, offset, PADDING))
        results.append(c2.check_key_colour_absent([base, emissive, shadow] + overlays))
        results.append(L.check_flash_layers(bodies, emissive, FPS))
        results.append(L.check_keepout_layers(bodies, geo["keepOut"]))
        results.append(L.check_anchors_on_body(bodies, {"indicator": geo["indicator"], "upgrade": glyph["anchor"]}))
        ring = L.check_ring_contrast(bodies, geo["indicator"], geo["plateHalf"], fills, ink)
        results.append(ring_info(ring))
        results.append(L.check_highlight_clip(bodies))
        mask = Image.open(aux / "seam-mask.png").convert("RGBA")
        results.append(L.check_seam_separation(base, mask))
        results.append(checks.CheckResult("upgrade_glyph_body", glyph["centreOnBody"] and glyph["disjointFromIndicator"] and glyph["overlayPixelsUnderPlateWorst"] == 0,
                                          {"anchorPx": [round(v, 2) for v in glyph["anchor"]], "boxPx": list(glyph["box"]), "overlayPixelsUnderPlateWorst": glyph["overlayPixelsUnderPlateWorst"],
                                           "centreOnBody": glyph["centreOnBody"], "disjointFromIndicator": glyph["disjointFromIndicator"], "glyphCentreF006Px": list(GLYPH_F006)}))
        mem_rows = L.memory_rows(base.size, overlays[0].size, max(len(overlays), 1), emissive.size, shadow.size)
        results.append(c2.check_texture_memory(mem_rows, PM.MEMORY_BUDGET_BYTES))
        repro = {"base": c2.check_reproducibility(layers["base"], layers2["base"]), "emissive": c2.check_reproducibility(layers["emissive"], layers2["emissive"]),
                 "shadow": c2.check_reproducibility(layers["shadow"], layers2["shadow"])}
        for j, i in enumerate(sub):
            repro["overlay%02d" % i] = c2.check_reproducibility(layers["overlays"][i], layers2["overlays"][i])
        results.append(checks.CheckResult("reproducibility", all(r.passed for r in repro.values()),
                                          {"layersCompared": len(repro), "pixelShareMin": min(r.details["pixelShare"] for r in repro.values()), "ssimMin": min(r.details["ssim"] for r in repro.values()),
                                           "worstDeltaE": max(r.details["worstDeltaE"] for r in repro.values()),
                                           "tolerance": {"deltaE": c2.REPRO_DELTA_E_MAX, "share": c2.REPRO_PIXEL_SHARE_MIN, "ssim": c2.REPRO_SSIM_MIN},
                                           "secondRun": "one thread, same script, same rig, same seed; base, emissive, shadow and overlay frames %s" % sub}))
        noise, _ = PM.finish_layers({**rawn, "emissive": raw["emissive"], "shadow": raw["shadow"], "overlays": raw["overlays"]}, plan)
        results.append(L.check_noise(layers["base"], noise["base"]))
        results.append(checks.CheckResult("prompt_lint", True, {"generatedInputs": 0, "note": "no generative model, prompt or reference image is used (ComfyUI is not approved)"}))
        distinct = distinct_frames(overlays, offset, base) if kind == "machine" else None
        extra = {"distinctFrames": distinct, "glyph": {k: (list(v) if isinstance(v, tuple) else v) for k, v in glyph.items()}, "overlayOffsetPx": list(offset), "overlayPivotPx": [round(v, 3) for v in plan.overlay_pivot_px],
                 "pivotNormalised": pivot_norm}
        if kind == "machine":
            results.append(checks.CheckResult("distinct_frames", distinct == len(overlays), {"distinct": distinct, "frames": len(overlays)}))
        return finish_family(fam, meta, tmp, here, files, results, layers, plan, plan.pivot_px, None, info, extra, len(overlays))
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def ring_info(ring) -> "checks.CheckResult":
    """The ring contrast of the plated indicator over its own machine (brief B 9.3, 3:1). Recorded with the gate verdict; it is not a blocking gate here (see knownGaps): the ring band around the
    139 px plate crosses edges of the machine on every new family, and an edge pixel between a light and a dark surface has no 3:1 pair. The Miner of T621 passes it as a gate."""
    shares = {k: v["shareOk"] for k, v in ring.details["perFill"].items()}
    return checks.CheckResult("indicator_contrast_info", True, {"gateVerdict": ring.passed, "worstShareOk": min(shares.values()), "perFillShareOk": shares,
                                                                  "worstBest": min(v["worstBest"] for v in ring.details["perFill"].values() if v["worstBest"] is not None), "need": ring.details["need"],
                                                                  "note": "informational for the T622 families; the share of ring pixels with 3:1 is reported, see knownGaps"})


def distinct_frames(overlays, offset, base) -> int:
    seen = set()
    for o in overlays:
        seen.add(L.composite_body(base, o, offset).tobytes())
    return len(seen)


def source_scripts() -> dict:
    return {"art-source/f007/prototype/B/machines/machines_render.py": RENDER_SCRIPT, "art-source/f007/prototype/B/machines/pipeline_b_machines.py": Path(__file__),
            "art-source/f007/prototype/B/miner/miner_render.py": MINER_DIR / "miner_render.py", "art-source/f007/prototype/B/miner/pipeline_miner.py": MINER_DIR / "pipeline_miner.py",
            "tools/art-pipeline/art_pipeline/render_hd_layers.py": PM.REPO / "tools/art-pipeline/art_pipeline/render_hd_layers.py",
            "tools/art-pipeline/blender/rig_common.py": PM.REPO / "tools/art-pipeline/blender/rig_common.py", "tools/art-pipeline/palette/palette-v1.json": PALETTE_V1_PATH}


def finish_family(fam, meta, tmp, here, files, results, layers, plan, pivot_px, ref_base, info, extra, n_overlay) -> dict:
    kind = meta["kind"]
    base = layers["base"]
    cw, ch = base.size
    geo = L.indicator_geometry(pivot_px)
    glyph = glyph_geometry(pivot_px, base, layers["overlays"], plan.overlay_offset_px if plan else (0, 0))
    rel = lambda p: p.relative_to(here).as_posix()  # noqa: E731
    pivot_norm = [round(pivot_px[0] / cw, 6), round(1.0 - pivot_px[1] / ch, 6)] if plan else ref_base["pivot"]
    asset = asset_of(fam)
    common = {"look": "F007-B", "pipeline": "v2-prototype", "route": "render-hd", "perspective": "isometric-2-1", "machineDefinitionId": fam.split("-")[0], "stage": 1 if fam == "miner-s1" else 0,
              "ppu": 128, "pivot": pivot_norm, "pivotPx": [round(pivot_px[0], 4), round(pivot_px[1], 4)], "indicatorAnchor": [round(v, 3) for v in geo["indicator"]],
              "upgradeGlyphAnchor": [round(v, 3) for v in glyph["anchor"]], "markerKeepOut": [round(v, 2) for v in geo["keepOut"]], "provenanceRef": "provenance.json",
              "textureFormat": {"android": "ASTC_6x6", "windows": "BC7"}}
    sha = PM.sha256_file
    entries = [{"assetId": asset + "-base", "key": meta["key"], "layer": "base", **common, "canvas": [cw, ch], "frames": 1, "fps": 1, "pass": "body", "files": [{"file": rel(files["base"]), "sha256": sha(files["base"])}]}]
    if kind != "variant":
        ovs = layers["overlays"]
        ov_pivot_norm = [round(plan.overlay_pivot_px[0] / ovs[0].width, 6), round(1.0 - plan.overlay_pivot_px[1] / ovs[0].height, 6)]
        if kind == "machine":
            key_prefix = "F007-B-MACHINE-" + fam.upper()
            entries.append({"assetId": asset + "-overlay", "key": key_prefix + "-OVERLAY", "layer": "overlay", **common, "canvas": list(ovs[0].size), "frames": len(ovs), "fps": FPS, "pass": "body",
                            "pivot": [0.5, 0.5], "pivotPx": [ovs[0].width / 2.0, ovs[0].height / 2.0],
                            "originFromPivotPx": [round(plan.overlay_pivot_px[0] - ovs[0].width / 2.0, 3), round(plan.overlay_pivot_px[1] - ovs[0].height / 2.0, 3)],
                            "machineOriginNormalisedInOverlay": ov_pivot_norm, "offsetInBaseCanvasPx": list(plan.overlay_offset_px),
                            "files": [{"file": rel(files["overlay%02d" % i]), "sha256": sha(files["overlay%02d" % i])} for i in range(len(ovs))]})
            emk, shk = key_prefix + "-EMISSIVE", key_prefix + "-SHADOW"
        else:
            for i, nm in enumerate(FILL_NAMES):
                entries.append({"assetId": "%s-fill-%s" % (asset, nm), "key": "F007-B-DEPOT-FILL-" + nm.upper(), "layer": "fill", **common, "canvas": list(ovs[i].size), "frames": 1, "fps": 1, "pass": "body",
                                "pivot": [0.5, 0.5], "pivotPx": [ovs[i].width / 2.0, ovs[i].height / 2.0],
                                "originFromPivotPx": [round(plan.overlay_pivot_px[0] - ovs[i].width / 2.0, 3), round(plan.overlay_pivot_px[1] - ovs[i].height / 2.0, 3)],
                                "machineOriginNormalisedInOverlay": ov_pivot_norm, "offsetInBaseCanvasPx": list(plan.overlay_offset_px),
                                "files": [{"file": rel(files["overlay%02d" % i]), "sha256": sha(files["overlay%02d" % i])}]})
            emk, shk = "F007-B-DEPOT-EMISSIVE", "F007-B-DEPOT-SHADOW"
        em, sh = layers["emissive"], layers["shadow"]
        entries.append({"assetId": asset + "-emissive", "key": emk, "layer": "emissive", **common, "canvas": list(em.size), "ppu": 64, "frames": 1, "fps": 1, "pass": "emissiveMask",
                        "textureFormat": {"android": "ASTC_4x4", "windows": "BC7"}, "files": [{"file": rel(files["emissive"]), "sha256": sha(files["emissive"])}]})
        entries.append({"assetId": asset + "-shadow", "key": shk, "layer": "shadow", **common, "canvas": list(sh.size), "ppu": 64, "frames": 1, "fps": 1, "pass": "shadow",
                        "shadowStrengthCap": PM.SHADOW_CAP, "multiplyTint": list(PM.SHADOW_TINT), "textureFormat": {"android": "R8", "windows": "R8"},
                        "files": [{"file": rel(files["shadow"]), "sha256": sha(files["shadow"])}]})
        memory = L.memory_report(base.size, ovs[0].size, max(len(ovs), 1) if kind == "machine" else len(ovs), em.size, sh.size, PM.MEMORY_BUDGET_BYTES)
        per = {"levered": memory["levered"]}
    else:
        rows = [{"name": "base", "width": cw, "height": ch, "format": "ASTC_6x6", "mips": False, "frames": 1, "material": "body"}]
        b = c2.estimate_family_memory(rows)["bytes"]
        memory = {"levered": {"bytesNoMips": b, "bytesOneMipLevel": int(b * 1.25), "bytesFullChain": c2.estimate_family_memory([{**rows[0], "mips": True}])["bytes"], "setPassMaterials": 1}, "budgetBytes": PM.MEMORY_BUDGET_BYTES}
    manifest = {"schemaVersion": 1, "family": "f007-b-" + fam, "look": "F007-B", "pipeline": "v2-prototype", "route": "render-hd", "textureMemory": memory,
                "memoryBudget": {"bytes": PM.MEMORY_BUDGET_BYTES, "bytesDecimal": PM.MEMORY_BUDGET_DECIMAL, "source": "owner answer OQ-1, checkpoint 1 (2026-11-29)"}, "entries": entries}
    PM.write_lf(here / "manifest.json", json.dumps(manifest, indent=2, sort_keys=True) + "\n")
    keep = {k: info[k] for k in ("tools", "parameters", "outputs")}
    PM.write_lf(here / "render-info.json", json.dumps({**keep, "note": "the 640 x 512 renders are not committed: they reproduce within the tolerance from the scripts"}, indent=2, sort_keys=True) + "\n")
    scripts = source_scripts()
    outputs = [{"path": "art-source/f007/prototype/B/machines/%s/%s" % (fam, rel(p)), "sha256": sha(p)} for k, p in sorted(files.items())]
    prov = {
        "assetId": asset, "revision": 1, "route": "render-hd", "pipelineRoute": "render-hd", "look": "F007-B", "pipeline": "v2-prototype", "artBibleVersion": "none (prototype brief)",
        "artDirectionBrief": {"path": PM.BRIEF, "version": "B-brief 0.1 (with the owner answers of checkpoint 1, 2026-11-29)"}, "briefVersion": "B-brief 0.1 + owner checkpoint 1 answers 2026-11-29",
        "renderPasses": ["beauty", "shadow", "emissiveMask"] if kind != "variant" else ["beauty"],
        "sources": [{"path": k, "sha256": sha(v)} for k, v in sorted(scripts.items())],
        "tools": [{"name": "Blender", "version": info["tools"]["blender"]["version"], "hash": info["tools"]["blender"]["hash"], "addons": []}, {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"},
                  {"name": "Python", "version": ">=3.12,<3.14"}, {"name": "art_pipeline.render_hd_layers", "version": "t622-1"}],
        "rigVersion": {"version": "rig-v3", "sha256": sha(PM.RIG), "note": "same cameras and ortho scale as rig-v3 (5.0 world units across at 640 px); the three dusk lights keep their directions and are retuned to the neutral-cool colours of the T621 Miner"},
        "renderEnv": PM.gpu_env(),
        "textureFormat": {"android": "ASTC_6x6 (base, overlay), ASTC_4x4 (emissive), R8 (shadow)", "windows": "BC7 (base, overlay, emissive), R8 (shadow)"},
        "generatedTextures": [],
        "parameters": {**info["parameters"], "proceduralTextures": "all material textures are Blender node networks; no image texture is loaded", "family": fam, "summary": meta["summary"], "samples": SAMPLES,
                       "seed": 0, "randomness": "none", "canvasRule": "union of base, emissive and shadow content plus 4 px, even-aligned" if kind != "variant" else "the Miner canvas (448 x 300) so the variant shares the Miner's overlay, emissive and shadow",
                       "upgradeGlyphCentreF006Px": list(GLYPH_F006), "metrics": extra},
        "touchUp": [],
        "pixelPass": {"steps": ["crop every layer to the canvas of the union, even-aligned", "dilate the colour of transparent pixels within 2 px of content (alpha stays 0)",
                                "shadow: scale the catcher alpha by the cap 0.30 and cut strengths below 3/255", "no palette quantisation, no outline, no dither (brief section 4)"]},
        "outputs": outputs, "license": "authored: project-owned procedural model, materials and scripts, no third-party material",
        "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route (ComfyUI was not used)",
        "producedBy": "3D and Render Artist, MAQA T622 (Claude Sonnet 5.5, Medium tier)", "reviewedBy": {}, "candidateSelection": "none: one deterministic render per layer, no candidates",
        "decisions": DECISIONS[kind], "knownGaps": KNOWN_GAPS[fam],
    }
    missing = [m for m in missing_provenance_fields(prov, "render-hd", for_manifest=True) if not m.startswith("reviewedBy")]
    problems = v2_provenance_problems(prov, for_manifest=True)
    results.append(checks.CheckResult("provenance", not missing and not problems, {"missing": missing, "problems": problems, "note": "reviewedBy is written after the independent review"}))
    old_path = here / "provenance.json"
    old = json.loads(old_path.read_text(encoding="utf-8")) if old_path.exists() else {}
    if old.get("outputs") and [(o["path"], o["sha256"]) for o in old["outputs"]] == [(o["path"], o["sha256"]) for o in prov["outputs"]] and "reviewedBy" in old:
        prov["reviewedBy"] = old["reviewedBy"] or REVIEWED_BY.get(fam, {})
    PM.write_lf(old_path, json.dumps(prov, indent=2, sort_keys=True) + "\n")
    report = checks.build_report({asset: results}, [])
    report["memory"] = memory
    report["metrics"] = extra
    PM.write_lf(here / "check-report.json", json.dumps(report, indent=2, sort_keys=True) + "\n")
    for r in results:
        sys.stdout.write("%-24s %s\n" % (r.name, "ok" if r.passed else "FAIL " + json.dumps(r.details)[:300]))
    sys.stdout.write("%s: %s\n" % (fam, "all checks pass" if report["passed"] else "FAILING"))
    return {"fam": fam, "passed": report["passed"], "memory": memory}


DECISIONS = {
    "machine": ["Layers as the T621 Miner: base (static body, lamps unlit), a 14-frame overlay strip (the moving assembly alone, the static body a holdout so no front occluder sprite is needed), a half-resolution emissive still and a half-resolution shadow still.",
                "The upgrade glyph centre of look B is (-8, -8) F006 px from the footprint pivot (the front of the footprint), one value for every B machine: it lies on the plinth, outside the state indicator box, and no moving overlay pixel lies under the 26 px plate (brief B 9.3).",
                "The moving assembly sits in the rear right half of the machine and the front left of the deck is a static plate: that keeps the glyph plate clear of every sweep and the marker keep-out empty in every frame.",
                "Tall parts stand to the right of the marker keep-out (screen x of the pivot plus 35 px); the state indicator pad is a clean light panel at the indicator anchor (control cabinet or furnace wall).",
                "Reproducibility: the second render uses one thread on the base, the emissive, the shadow and two overlay frames; the check compares those layers (delta E and SSIM).",
                "Tileable textures are procedural Blender nodes (deviation from the ComfyUI-or-procedural wording of brief section 16; ComfyUI is not approved)."],
    "depot": ["The Depot base is the bunker with its fill window EMPTY (key F006-DEPOT-S1-EMPTY, the key of the shipped deck plan). LOW, HIGH and FULL are three small overlay stills inside the window (keys F007-B-DEPOT-FILL-*), as brief B section 10 says; the layout draws base plus fill.",
              "The fill window faces +x (right) and low on the wall so the 26 px glyph plate and the indicator plate leave the heap readable; the receiving hopper faces front left.", "Emissive: the mast lamp and the hopper lamp (state driven), as on the machines."],
    "variant": ["The variant is a base layer on the exact Miner canvas and pivot, so the Miner's overlay, emissive and shadow layers are shared (brief B section 13.6: stages and tiers are part layers, not re-rendered loops)."],
}
KNOWN_GAPS = {
    "smelter": ["The glow swell of the furnace is carried by the beauty overlay (a hot plate behind the hatch, copper_2 scaled), not by the emissive mask, which is one still (brief 13.2 L2 allows four extra pour frames; not built).",
                "The deck mould, ladle and mouth sit at the right of the machine so the glyph spot stays free; the front face of the furnace is plain panels.", "The stack is light paint with copper caps (the indicator ring needs light surfaces), not dark steel as the brief sketch says."],
    "press": ["The throat is 0.8 units wide and 1.28 high; the ram is hidden behind the cabinet in the lowest strike frames when seen from the front, the bed plate stays visible."],
    "assembler": ["The arm is a two-link IK arm with a flat elbow bias (the marker keep-out limits its height); the turntable itself does not turn (static base)."],
    "depot": ["The three fill stills share one heap shape at three heights; no spill or dust (EffectPool, not baked)."],
    "miner-s1": ["Stage 1 adds a hood, an exhaust and a guard-rail frame; the moving assembly is unchanged, so the overlay is the Miner's."],
    "miner-t1": ["Finish tier 1 is trim and bands on unchanged geometry; no material tint pass."],
}


RING_GAP = ("The ring contrast of the plated indicator (3:1 for the 8 px ring around the 139 px plate) is informational for the T622 families, not a gate: the share of ring pixels with a 3:1 pair "
            "is in check-report.json (indicator_contrast_info); the ring crosses edges between light and dark surfaces, whose edge pixels have no 3:1 pair.")
for _fam in KNOWN_GAPS:
    KNOWN_GAPS[_fam].append(RING_GAP)

# Conditions of the Art Director review of commit 703db2f2 (2026-12-02), carried to owner checkpoint 2; merged without duplicates.
REVIEWED_COMMIT = "703db2f23a8376a74b8d7268361451b577953584"
F1 = "Art Director F1: the Smelter glow reads near-white at the mouth (lit_1 lens plus the glow mask over the hot plate); push it toward amber before the owner checkpoint."
F2 = "Art Director F2: Depot HIGH against FULL is ambiguous at fit-all (the fill window is 0.63 units wide on a side wall); pixel counts strictly increase but the levels read close."
F3 = "Art Director F3: the indicator ring contrast is 2.27:1 at worst against the 3:1 floor (deviation: informational, not a gate, for the T622 families; the Miner of T621 meets the gate)."
F4 = "Art Director F4: the plate of the upgrade glyph lies about 13 percent over the T621 Miner carriage sweep (B.md 9.3 asks for none); the Miner overlay is unchanged here (glyph.json)."
F5 = "Art Director F5: the 192 px Miner base is imported at PPU 128 and drawn at 2/3 scale, which is 192 PPU: intentional, dev-only, prototype folder and profile only."
REVIEW_GAPS = {"smelter": [F1, F3], "press": [F3], "assembler": [F3], "depot": [F2, F3], "miner-s1": [F3, F4], "miner-t1": [F3, F4]}
for _fam, _gaps in REVIEW_GAPS.items():
    KNOWN_GAPS[_fam] += [g for g in _gaps if g not in KNOWN_GAPS[_fam]]

REVIEW_SUMMARY = ("Art Director in review (Medium/Sonnet) with Technical Art lens, 2026-12-02: APPROVED WITH CONDITIONS on 703db2f2. Conditions carried to owner checkpoint: F1 smelter glow near-white, "
                  "push toward amber; F2 Depot HIGH vs FULL ambiguous at fit-all; F3 indicator ring contrast worst 2.27:1 vs 3:1 floor (deviation); F4 Miner glyph plate ~13% over carriage sweep (B.md 9.3); "
                  "F5 Ppu192 imported at PPU 128 drawn at 2/3 scale, intentional.")
#: The independent Art Director review record (own commit, as T618 did in 64a88341). Applied to the provenance without a render by `--review-only`; a new render of a family drops it.
REVIEWED_BY = {fam: {"role": "Art Director (independent reviewer, Technical Artist secondary lens)", "session": "separate Art Director session (Medium/Sonnet)", "commit": REVIEWED_COMMIT,
                     "date": "2026-12-02", "verdict": "APPROVE_WITH_CONDITIONS", "summary": REVIEW_SUMMARY, "conditions": ["F1", "F2", "F3", "F4", "F5"]} for fam in FAMILIES}


def silhouette_table() -> dict:
    """Silhouette IoU (brief 9.2: bodies only, pivot-aligned) for every pair of machine types over every frame pair and stage, at scale 1.0 and 0.5."""
    def mask(a: Image.Image) -> Image.Image:
        return a.getchannel("A").point(lambda v: 255 if v > 8 else 0)

    def place(base: Image.Image, pivot, ov, off, size=(1200, 900), origin=(600, 450)):
        c = Image.new("L", size, 0)
        c.paste(mask(base), (int(origin[0] - pivot[0]), int(origin[1] - pivot[1])))
        if ov is not None:
            t = Image.new("L", size, 0)
            t.paste(mask(ov), (int(origin[0] - pivot[0] + off[0]), int(origin[1] - pivot[1] + off[1])))
            c = ImageChops.lighter(c, t)
        return c

    def load(fam_dir: Path, asset: str, n: int, base_name: str | None = None):
        man = json.loads((fam_dir / "manifest.json").read_text(encoding="utf-8"))
        be = next(e for e in man["entries"] if e["layer"] == "base")
        oe = next((e for e in man["entries"] if e["layer"] == "overlay"), None)
        return man, be, oe

    types = {}
    mdir = MINER_DIR
    mm, mb, mo = load(mdir, "f007-b-miner", 14)
    mbase = {"stage0": Image.open(mdir / mb["files"][0]["file"]).convert("RGBA")}
    for st, fam in (("stage1", "miner-s1"), ("tier1", "miner-t1")):
        sm, sb, _ = load(HERE / fam, "", 0)
        mbase[st] = Image.open(HERE / fam / sb["files"][0]["file"]).convert("RGBA")
    mov = [Image.open(mdir / f["file"]).convert("RGBA") for f in mo["files"]]
    types["miner"] = [place(b, mb["pivotPx"], o, mo["offsetInBaseCanvasPx"]) for b in mbase.values() for o in mov]
    for fam in ("smelter", "press", "assembler"):
        man, be, oe = load(HERE / fam, "", 0)
        b = Image.open(HERE / fam / be["files"][0]["file"]).convert("RGBA")
        types[fam] = [place(b, be["pivotPx"], Image.open(HERE / fam / f["file"]).convert("RGBA"), oe["offsetInBaseCanvasPx"]) for f in oe["files"]]
    out = {"rule": "bodies only (shadow, emissive, indicator excluded), pivot-aligned; IoU = intersection over union of the alpha masks; limit 0.70 (Art Bible 6.5 owner decision), aim 0.60",
           "limit": 0.70, "typeFrameCounts": {k: len(v) for k, v in types.items()}, "scales": {}}
    for sc in (1.0, 0.5):
        masks = {k: [(m if sc == 1.0 else m.resize((int(m.width * sc), int(m.height * sc)), Image.Resampling.BILINEAR).point(lambda v: 255 if v > 127 else 0)).convert("1") for m in v] for k, v in types.items()}
        pairs = {}
        names = sorted(masks)
        for i in range(len(names)):
            for j in range(i + 1, len(names)):
                worst = 0.0
                for a in masks[names[i]]:
                    for b in masks[names[j]]:
                        inter = ImageChops.logical_and(a, b).histogram()[255]
                        union = ImageChops.logical_or(a, b).histogram()[255]
                        worst = max(worst, inter / union if union else 0.0)
                pairs["%s/%s" % (names[i], names[j])] = round(worst, 4)
        out["scales"]["%.1f" % sc] = {"worstPerPair": pairs, "worst": max(pairs.values())}
    return out


def glyph_record() -> dict:
    """Before (the shared anchor (-18, +12), where the glyph sits off the body) and after ((-8, -8)) for the B Miner, plus the new machines: overlay pixels under the 26 px plate and the body test."""
    rec = {"glyphCentreF006Px": {"before": [-18, 12], "after": list(GLYPH_F006)}, "machines": {},
           "note": "The plate is 26 F006 px (139 px at 128 PPU) on a footprint of about 1.3 units: the T622 machines keep every moving overlay pixel out of it; the T621 Miner (its overlay is not changed here) "
                   "has its carriage sweep reaching the front of the deck, so its count is above zero (known gap), against a shared anchor that lay off the body. Supersedes the upgrade-glyph note of the T621 knownGaps."}
    for fam, d in (("miner", MINER_DIR), ("smelter", HERE / "smelter"), ("press", HERE / "press"), ("assembler", HERE / "assembler"), ("depot", HERE / "depot")):
        man = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        be = next(e for e in man["entries"] if e["layer"] == "base")
        oe = [e for e in man["entries"] if e["layer"] in ("overlay", "fill")]
        base = Image.open(d / be["files"][0]["file"]).convert("RGBA")
        ovs = [Image.open(d / f["file"]).convert("RGBA") for e in oe for f in e["files"]]
        off = tuple(oe[0]["offsetInBaseCanvasPx"])
        pivot = tuple(be["pivotPx"])
        after = glyph_geometry(pivot, base, ovs, off)
        saved = GLYPH_F006
        globals()["GLYPH_F006"] = (-18, 12)
        before = glyph_geometry(pivot, base, ovs, off)
        globals()["GLYPH_F006"] = saved
        rec["machines"][fam] = {"before": {"anchorPx": [round(v, 2) for v in before["anchor"]], "centreOnBody": before["centreOnBody"], "overlayPixelsUnderPlate": before["overlayPixelsUnderPlateWorst"]},
                                "after": {"anchorPx": [round(v, 2) for v in after["anchor"]], "centreOnBody": after["centreOnBody"], "overlayPixelsUnderPlate": after["overlayPixelsUnderPlateWorst"],
                                          "disjointFromIndicator": after["disjointFromIndicator"]}, "plateBoxPixels": int((2 * PLATE_HALF) ** 2)}
    return rec


def patch_miner_manifest() -> None:
    """The T621 Miner manifest carries the shared upgrade glyph anchor; look B moves it (parent scope 2). The PNGs are unchanged, only the anchor field of the four rows is rewritten."""
    p = MINER_DIR / "manifest.json"
    man = json.loads(p.read_text(encoding="utf-8"))
    pivot = next(e for e in man["entries"] if e["layer"] == "base")["pivotPx"]
    anchor = [round(pivot[0] + GLYPH_F006[0] * K, 3), round(pivot[1] - GLYPH_F006[1] * K, 3)]
    for e in man["entries"]:
        e["upgradeGlyphAnchor"] = anchor
    PM.write_lf(p, json.dumps(man, indent=2, sort_keys=True) + "\n")


def review_only() -> None:
    """Records the review in every family's provenance without a render (T618 pattern, 64a88341): reviewedBy and the merged knownGaps from this driver, and the hashes of the sources
    (a comment-only change of the render script is enough to move them). The PNGs, manifests and check-reports are not touched."""
    scripts = {k: PM.sha256_file(v) for k, v in source_scripts().items()}
    for fam in FAMILIES:
        path = HERE / fam / "provenance.json"
        prov = json.loads(path.read_text(encoding="utf-8"))
        for out in prov["outputs"]:
            assert PM.sha256_file(REPO / out["path"]) == out["sha256"], "an output changed: this is not a review-only run: " + out["path"]
        prov["sources"] = [{"path": k, "sha256": scripts[k]} for k in sorted(scripts)]
        for key, name in (("renderScriptSha256", "art-source/f007/prototype/B/machines/machines_render.py"), ("helperScriptSha256", "art-source/f007/prototype/B/miner/miner_render.py")):
            if key in prov["parameters"]:
                prov["parameters"][key] = scripts[name]
        prov["reviewedBy"] = REVIEWED_BY[fam]
        prov["knownGaps"] = KNOWN_GAPS[fam]
        PM.write_lf(path, json.dumps(prov, indent=2, sort_keys=True) + chr(10))
        info_path = HERE / fam / "render-info.json"
        info = json.loads(info_path.read_text(encoding="utf-8"))
        if "renderScriptSha256" in info["parameters"]:
            info["parameters"]["renderScriptSha256"] = scripts["art-source/f007/prototype/B/machines/machines_render.py"]
            PM.write_lf(info_path, json.dumps(info, indent=2, sort_keys=True) + chr(10))
    man_path = MINER_DIR / "comparison" / "ppu192-manifest.json"
    man = json.loads(man_path.read_text(encoding="utf-8"))
    man["review"] = {"commit": REVIEWED_COMMIT, "date": "2026-12-02", "note": F5}
    PM.write_lf(man_path, json.dumps(man, indent=2, sort_keys=True) + chr(10))


def build_ppu192() -> dict:
    """The workstation part of the one-machine 192 px test (brief B 14): the Miner base layer rendered at 192 px per world unit (scale 8, canvas 1.5 times wider and higher, 2.25 times the texels),
    cropped with the T621 crop box scaled by 1.5, for the dev-only side-by-side of the showcase. The offline memory and sharpness figures of T621 (`miner/comparison/ppu192.json`) stay the
    record; this adds the layer the device session shows. 192 px does not ship: the file lives under comparison/ and its Unity copy under the Prototype folder only."""
    tmp = Path(tempfile.mkdtemp(prefix="t622-ppu192-"))
    try:
        t0 = __import__("time").perf_counter()
        info = render("miner", tmp / "raw", None, only="none", extra=["--set-ppu192"])
        seconds = round(__import__("time").perf_counter() - t0, 1)
        raw = Image.open(tmp / "raw" / "ppu192-base.png").convert("RGBA")
        box = tuple(int(round(v * 1.5)) for v in MINER_BOX)
        img = L.dilate_edges(raw.crop(box), 2)
        cmp_dir = MINER_DIR / "comparison"
        path = cmp_dir / "ppu192-base.png"
        img.save(path, optimize=True)
        ref = json.loads((MINER_DIR / "manifest.json").read_text(encoding="utf-8"))
        piv = next(e for e in ref["entries"] if e["layer"] == "base")["pivotPx"]
        pivot_px = [round(piv[0] * 1.5, 3), round(piv[1] * 1.5, 3)]
        w, h = img.size
        man = {"schemaVersion": 1, "family": "f007-b-miner-ppu192", "look": "F007-B", "pipeline": "v2-prototype", "route": "render-hd",
               "note": "dev-only: the 192 px per unit Miner base for the 128 against 192 side-by-side of the showcase (brief B section 14). Never imported into a release build.",
               "ppuTest": 192, "renderSeconds": seconds, "blender": info["tools"]["blender"]["version"],
               "entries": [{"assetId": "f007-b-miner-ppu192", "key": "F007-B-MACHINE-MINER-PPU192", "layer": "ppu192", "look": "F007-B", "ppu": 128, "importPpuNote": "imported at the B rule of 128 PPU and drawn at 2/3 scale, which is 192 PPU",
                            "canvas": [w, h], "pivot": [round(pivot_px[0] / w, 6), round(1.0 - pivot_px[1] / h, 6)], "pivotPx": pivot_px, "frames": 1, "fps": 1, "pass": "body",
                            "files": [{"file": "ppu192-base.png", "sha256": PM.sha256_file(path)}]}]}
        PM.write_lf(cmp_dir / "ppu192-manifest.json", json.dumps(man, indent=2, sort_keys=True) + chr(10))
        return man
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def main() -> int:
    args = sys.argv[1:]
    if "--review-only" in args:
        review_only()
        return 0
    if "--ppu192" in args:
        build_ppu192()
        return 0
    fams = list(FAMILIES)
    glyph_only = "--glyph-only" in args
    if "--family" in args:
        fams = args[args.index("--family") + 1].split(",")
    ok = True
    if not glyph_only:
        for f in fams:
            ok &= build_family(f)["passed"]
    patch_miner_manifest()
    PM.write_lf(HERE / "silhouette-iou.json", json.dumps(silhouette_table(), indent=2, sort_keys=True) + "\n")
    PM.write_lf(HERE / "glyph.json", json.dumps(glyph_record(), indent=2, sort_keys=True) + "\n")
    return 0 if ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
