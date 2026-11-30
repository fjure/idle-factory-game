"""F007 direction A, T617 driver: model + render (Blender) -> A pixel pass -> checks -> manifest -> provenance -> report.

Run from the repository root (BLENDER_EXE optional); Blender runs twice (auto threads, then one thread) and the two results must be pixel-identical:

  uv run --frozen --offline --project tools/art-pipeline python art-source/f007/prototype/A/miner/pipeline_miner.py

Outputs under art-source/f007/prototype/A/miner/:
  pixel/f007-a-miner-run_00..07.png   the 8-frame run loop (8 fps), frame 0 = lamps-on still = reduced-motion form
  pixel/f007-a-miner-still_00.png     the 9th frame: lamps-off body (a stopped machine)
  render-info.json                    Blender, rig and script hashes and the hashes of the 512 px renders (the renders themselves are not committed:
                                      they are reproduced bit for bit from miner_render.py and the palette)
  manifest.json, provenance.json, check-report.json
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

from art_pipeline import checks, checks_v2 as c2, pixel_a as pa  # noqa: E402
from art_pipeline.palette import load_palette  # noqa: E402
from art_pipeline.pixel_pass import png_bytes  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields  # noqa: E402

BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v2.blend"
RENDER_SCRIPT = HERE / "miner_render.py"
PALETTE_PATH = HERE.parent / "palette-f007-a.json"
BRIEF = "specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md"
RUN_ID, STILL_ID = "f007-a-miner-run", "f007-a-miner-still"
FRAMES, FPS = 8, 8
RUN_KEY, STILL_KEY = "F003-MACHINE-MINER", "F007-A-MACHINE-MINER-STILL"
MEMORY_BUDGET_BYTES = 16 * 1024 * 1024          # owner answer 2026-11-29, brief 14.1 item 1 ("16 MB"; the MiB reading is the larger one, both are reported)
MEMORY_BUDGET_DECIMAL = 16_000_000
PAGE = (512, 512)
PAGE_PADDING = 2


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def write_lf(path: Path, text: str) -> None:
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)


def run_blender(out_dir: Path, threads: int | None) -> dict:
    out_dir.mkdir(parents=True, exist_ok=True)
    cmd = [BLENDER, "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(RENDER_SCRIPT), "--", "--out", str(out_dir)]
    if threads:
        cmd += ["--threads", str(threads)]
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0 or "RENDER-OK" not in r.stdout:
        raise SystemExit("Blender failed:\n%s\n%s" % (r.stdout[-2000:], r.stderr[-2000:]))
    return json.loads((out_dir / "render-info.json").read_text(encoding="utf-8"))


def frames_from(raw: Path, palette) -> tuple[list[Image.Image], list[set]]:
    frames, movings = [], []
    for f in range(FRAMES + 1):
        beauty = Image.open(raw / ("miner-run-%02d.png" % f)).convert("RGBA")
        mask = Image.open(raw / ("miner-run-%02d.moving.png" % f)).convert("RGBA")
        img, moving = pa.run_pass(beauty, mask, palette)
        frames.append(img)
        movings.append(moving)
    return frames, movings


def gpu_env() -> dict:
    try:
        out = subprocess.run(["nvidia-smi", "--query-gpu=name,driver_version", "--format=csv,noheader"], capture_output=True, text=True,
                             timeout=15, check=True).stdout.strip().splitlines()[0]
        name, driver = [p.strip() for p in out.split(",", 1)]
        return {"gpu": name, "driver": driver, "note": "Cycles ran on the CPU; the GPU is recorded as the render host only"}
    except Exception as exc:  # noqa: BLE001 - provenance must not break a render
        return {"gpu": "unavailable", "driver": "unavailable", "note": type(exc).__name__}


def page_plan() -> dict:
    cols, rows = 3, 3
    fw, fh = pa.CANVAS
    width = cols * fw + (cols + 1) * PAGE_PADDING
    height = rows * fh + (rows + 1) * PAGE_PADDING
    return {
        "frames": FRAMES + 1, "frameSize": list(pa.CANVAS), "padding": PAGE_PADDING, "grid": [cols, rows],
        "contentSize": [width, height], "pageSize": list(PAGE), "format": "RGBA32",
        "pageBytes": PAGE[0] * PAGE[1] * 4, "contentSizedBytes": width * height * 4,
        "fitsPage": width <= PAGE[0] and height <= PAGE[1],
        "note": "one machine per page: 8 run frames plus the lamps-off still in the 9th slot (brief section 6)",
    }


def memory_report() -> dict:
    plan = page_plan()
    mib = 1024 * 1024
    return {
        "scopeNote": "Miner family as built (1 page) and the brief's A scope as planned (10 pages), derived; H until the M2 Android build report",
        "minerPageBytes": plan["pageBytes"], "minerPageMiB": plan["pageBytes"] / mib,
        "minerContentSizedBytes": plan["contentSizedBytes"], "minerContentSizedMiB": round(plan["contentSizedBytes"] / mib, 3),
        "budgetBytes": MEMORY_BUDGET_BYTES, "budgetBytesDecimal": MEMORY_BUDGET_DECIMAL,
        "minerShareOfBudget": round(plan["pageBytes"] / MEMORY_BUDGET_BYTES, 4),
        "plannedScopeUnleveredMiB": 10.0, "plannedScopeLeveredMiB": 9.0, "plannedScopeLeveredContentSizedMiB": 6.7,
        "plannedScopeWithinBudget": True,
    }


def main() -> int:
    palette = load_palette(PALETTE_PATH)
    tmp = Path(tempfile.mkdtemp(prefix="t617-miner-"))
    try:
        info = run_blender(tmp / "raw", None)
        info2 = run_blender(tmp / "raw-repro", 1)
        frames, movings = frames_from(tmp / "raw", palette)
        frames2, _ = frames_from(tmp / "raw-repro", palette)
        raw_same = [o["beautySha256"] for o in info["outputs"]] == [o["beautySha256"] for o in info2["outputs"]] and \
                   [o["movingSha256"] for o in info["outputs"]] == [o["movingSha256"] for o in info2["outputs"]]
        px_same = all(a.tobytes() == b.tobytes() for a, b in zip(frames, frames2))

        out = HERE / "pixel"
        if out.exists():
            shutil.rmtree(out)
        out.mkdir()
        run_frames, still = frames[:FRAMES], frames[FRAMES]
        outputs = []
        for i, f in enumerate(run_frames):
            p = out / ("%s_%02d.png" % (RUN_ID, i))
            p.write_bytes(png_bytes(f))
            outputs.append(p)
        still_path = out / ("%s_00.png" % STILL_ID)
        still_path.write_bytes(png_bytes(still))
        outputs.append(still_path)

        # ---- checks -----------------------------------------------------------------------------------------------
        entry = {"canvas": list(pa.CANVAS), "pivot": list(pa.PIVOT_NORMALISED), "frames": FRAMES}
        all_frames = run_frames + [still]
        floors = [palette.rgb(i) for i in ("floor_2", "plate_1")]
        fills = {i: palette.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
        results = [
            checks.check_palette_definition(palette),
            checks.check_canvas(all_frames, pa.CANVAS),
            checks.check_frames(run_frames, FRAMES),
            pa.check_pivot_a(all_frames, entry),
            pa.check_palette_a(all_frames, palette),
            checks.check_alpha(all_frames),
            pa.check_selective_outline(all_frames, movings, palette, floors),
            checks.check_flash(run_frames, FPS),
            pa.check_lamp(run_frames, still, palette),
            pa.check_keepout_a(all_frames),
            pa.check_anchors_inside(all_frames, {"indicator": pa.INDICATOR_ANCHOR, "upgrade": pa.UPGRADE_ANCHOR}),
            pa.check_indicator_over_body(all_frames, pa.INDICATOR_ANCHOR, fills, palette.rgb("ink_0")),
            c2.check_key_colour_absent(all_frames),
            c2.check_texture_memory([{"name": "page", "width": PAGE[0], "height": PAGE[1], "format": "RGBA32", "mips": False, "frames": 1,
                                      "material": "body"}], MEMORY_BUDGET_BYTES),
            checks.CheckResult("reproducibility", raw_same and px_same, {"renderHashesEqual": raw_same, "pixelFramesIdentical": px_same,
                                                                        "secondRun": "one thread, same script, same rig"}),
            checks.CheckResult("prompt_lint", True, {"generatedInputs": 0, "note": "no generative model, prompt or reference image is used"}),
        ]
        flash = checks.flash_rate(run_frames, FPS)

        # ---- metrics: colours per frame, the largest single-tone area, the worst plate contrast and the heights above the pivot
        def tone_counts(f):
            c = {}
            for p in f.getdata():
                if p[3]:
                    c[p[:3]] = c.get(p[:3], 0) + 1
            return c

        def top_row(f):
            bb = f.getchannel("A").getbbox()
            return bb[1]

        counts = [tone_counts(f) for f in all_frames]
        opaque0 = sum(counts[0].values())
        big = max(max(c.values()) for c in counts)
        contrast = next(r for r in results if r.name == "indicator_contrast").details["perFill"]
        metrics = {"usedFrame0": len(counts[0]), "usedPerFrame": [len(c) for c in counts],
                   "largestSingleToneAreaPx": max(counts[0].values()), "largestSingleToneShareFrame0": round(max(counts[0].values()) / opaque0, 4),
                   "largestSingleToneAreaPxAnyFrame": big, "opaquePxFrame0": opaque0,
                   "worstPlateContrast": min(v["worstBest"] for v in contrast.values()),
                   "topRowAbovePivotPxFrame0": pa.PIVOT_TOPLEFT[1] - top_row(all_frames[0]),
                   "topRowAbovePivotPxMaxAnyFrame": max(pa.PIVOT_TOPLEFT[1] - top_row(f) for f in all_frames)}

        # ---- manifest ------------------------------------------------------------------------------------------------
        rel = lambda p: p.relative_to(HERE).as_posix()  # noqa: E731
        base = {"look": "F007-A", "pipeline": "v2-prototype", "route": "pixel", "ppu": pa.PPU, "canvas": list(pa.CANVAS),
                "footprintPx": [112, 56], "pivot": list(pa.PIVOT_NORMALISED), "pivotPx": [pa.PIVOT_FROM_BOTTOM[0], CANVAS_TOP_LEFT_Y],
                "pivotFromBottomPx": list(pa.PIVOT_FROM_BOTTOM), "perspective": "isometric-2-1",
                "palette": {"id": palette.palette_id, "version": palette.version},
                "machineDefinitionId": "miner", "stage": 0, "textureFormat": {"android": "RGBA32", "windows": "RGBA32"},
                "indicatorAnchor": list(pa.INDICATOR_ANCHOR), "upgradeGlyphAnchor": list(pa.UPGRADE_ANCHOR),
                "markerKeepOut": list(pa.KEEPOUT_BOX), "provenanceRef": "provenance.json"}
        run_entry = {"assetId": RUN_ID, "key": RUN_KEY, **base, "fps": FPS,
                     "frames": [{"file": rel(p), "sha256": sha256_file(p)} for p in outputs[:FRAMES]]}
        still_entry = {"assetId": STILL_ID, "key": STILL_KEY, **base, "fps": 1, "frames": [{"file": rel(still_path), "sha256": sha256_file(still_path)}]}
        manifest = {"schemaVersion": 1, "family": "f007-a-machines", "pagePlan": page_plan(), "textureMemory": memory_report(),
                    "entries": [run_entry, still_entry]}
        write_lf(HERE / "manifest.json", json.dumps(manifest, indent=2, sort_keys=True) + "\n")

        # ---- render info and provenance ---------------------------------------------------------------------------------
        keep = {k: info[k] for k in ("tools", "parameters", "outputs")}
        write_lf(HERE / "render-info.json", json.dumps({**keep, "note": "renders at 512 px are not committed; they reproduce from the script"},
                                                       indent=2, sort_keys=True) + "\n")
        scripts = {
            "art-source/f007/prototype/A/miner/miner_render.py": RENDER_SCRIPT,
            "art-source/f007/prototype/A/miner/pipeline_miner.py": Path(__file__),
            "art-source/f007/prototype/A/palette-f007-a.json": PALETTE_PATH,
            "tools/art-pipeline/art_pipeline/pixel_a.py": REPO / "tools/art-pipeline/art_pipeline/pixel_a.py",
            "tools/art-pipeline/blender/rig_common.py": REPO / "tools/art-pipeline/blender/rig_common.py",
        }
        prov = {
            "assetId": "f007-a-miner", "revision": 1, "route": "blender", "pipelineRoute": "pixel",
            "look": "F007-A", "pipeline": "v2-prototype",
            "artBibleVersion": "none (prototype brief)",
            "artDirectionBrief": {"path": BRIEF, "version": "T616 draft brief with the owner answers of checkpoint 1 (2026-11-29, section 14.1)"},
            "briefVersion": "F007-A prototype brief (T616) + owner checkpoint 1 answers 2026-11-29",
            "sources": [{"path": k, "sha256": sha256_file(v)} for k, v in sorted(scripts.items())],
            "tools": [
                {"name": "Blender", "version": info["tools"]["blender"]["version"], "hash": info["tools"]["blender"]["hash"], "addons": []},
                {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"},
                {"name": "Python", "version": ">=3.12,<3.14"},
                {"name": "art_pipeline.pixel_a", "version": "t617-1"},
            ],
            "rigVersion": {"version": "rig-v2", "sha256": sha256_file(RIG), "note": "same cameras and ortho scale as rig-v2; render resolution 512 px instead of 128"},
            "renderEnv": gpu_env(),
            "parameters": {**info["parameters"], "density": "D48 (48 art px per cell)", "canvas": list(pa.CANVAS), "pivotFromBottomPx": list(pa.PIVOT_FROM_BOTTOM),
                           "supersample": pa.SUPERSAMPLE, "frames": FRAMES, "fps": FPS, "stillFrame": "lamps off, boom home, flutes at phase 0",
                           "palette": "art-source/f007/prototype/A/palette-f007-a.json (56 of 96 colours; %d used in frame 0)" % metrics["usedFrame0"],
                           "metrics": metrics,
                           "randomness": "none", "seed": None},
            "touchUp": [],
            "pixelPass": {"paletteId": palette.palette_id, "paletteVersion": palette.version,
                          "steps": ["crop 160 x 128 around the projected origin (pivot 80, 30 from the bottom), reduce by 2 (majority vote)",
                                    "quantise to the A palette (exact: the renderer emits palette colours)",
                                    "lamp falloff: baked amber steps amber_0..2 within 3.5 px of lit_0/lit_1",
                                    "lit rim: lightest ramp tone on the lit-side silhouette edge (no ink)",
                                    "selective outline: ink_0 on the shadow side; all sides on moving parts (boom, joints, drill)",
                                    "ordered dither: not applied (every frame animates; no flat area of 24 x 24 px, brief section 4)"]},
            "outputs": [{"path": "art-source/f007/prototype/A/miner/" + rel(p), "sha256": sha256_file(p)} for p in outputs],
            "license": "authored: project-owned procedural model and scripts, no third-party material",
            "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route",
            "producedBy": "Asset Artist, MAQA T617 (Claude Sonnet 5.5, Medium tier)",
            "reviewedBy": {},
            "candidateSelection": "none: one deterministic render, no candidates, no seed",
            "textureFormat": {"android": "RGBA32", "windows": "RGBA32"},
            "generatedTextures": [],
            "renderPasses": ["beauty (emission, exact palette colours)", "moving-part mask"],
            "clayFrameDiagnostic": "Diagnostic tag only (owner answer 14.1 item 5), no score. Remediation round after the Art Director review (F1-F4, F6): "
                                   "(F1) stack and cab out-scaled the boom: model flaw, fixed by a low cab and stub (stub cap top about 57 px, cab top about 49 px above the pivot, was 79) and a boom about 1.3x larger "
                                   "whose elbow reaches %d px; (F2) large flat planes: model flaw plus render flaw from the clamped tones, reduced by wall ribs, louvres, cab vent, "
                                   "arm ribs, a boom AO step and a rim on the stack cap (largest single tone %d%% of the sprite, was 45%%); right-wall AO stays unused because a darker "
                                   "tone fails the plate contrast; (F3) lamp read as a sticker: model flaw (now bolted to the cab by a bracket) and render flaw (glow now follows the faces "
                                   "by a 3-step walk instead of a circle); (F4) lamps-off lamp was a black octagon: render flaw, now a dim steel lamp with a lit rim." % (
                                       metrics["topRowAbovePivotPxMaxAnyFrame"], round(metrics["largestSingleToneShareFrame0"] * 100)),
            "decisions": [
                "Heights: the keep-out (screen x -33..+13 px, 45..67 px above the pivot) stays clear; the boom elbow stands left of it and reaches %d px above the pivot, the cab and "
                "stub stay at or below it, so the Miner is a low wedge with a large boom, not a stack machine (brief section 7). Section 9 keep-out wins over the rear-height figure."
                % metrics["topRowAbovePivotPxMaxAnyFrame"],
                "Dither: not applied to the Miner (brief section 4: no dither on a frame that animates, none on a machine's detail area).",
                "Beat: the lunge ramps up on frames 2-3 and peaks on frames 3-4 with 0.20 world units of travel (was 0.16); the brief section 7 peak on frames 2-3 is not met exactly. No spark or dust run was added.",
                "Boom ink stays on all sides while the boom moves (brief section 4); interior ink is limited to the moving part's overlap with the body.",
            ],
        }
        missing = [m for m in missing_provenance_fields(prov, "blender", for_manifest=True) if not m.startswith("reviewedBy")]
        results.append(checks.CheckResult("provenance", not missing, {"missing": missing, "note": "reviewedBy is written after the independent review"}))
        # The review and the known gaps belong to the exact pixels that were reviewed: carry them over only when every output PNG hash is unchanged.
        old_path = HERE / "provenance.json"
        old = json.loads(old_path.read_text(encoding="utf-8")) if old_path.exists() else {}
        same = bool(old.get("outputs")) and [(o["path"], o["sha256"]) for o in old["outputs"]] == [(o["path"], o["sha256"]) for o in prov["outputs"]]
        if same:
            for key in ("reviewedBy", "knownGaps"):
                if key in old:
                    prov[key] = old[key]
        elif old.get("reviewedBy"):
            sys.stderr.write("WARNING: the output PNGs changed; reviewedBy and knownGaps are dropped. A new render needs a new review." + chr(10))
        write_lf(HERE / "provenance.json", json.dumps(prov, indent=2, sort_keys=True) + "\n")
        report = checks.build_report({RUN_ID + "+still": results}, [])
        report["flash"] = flash
        report["colours"] = {"paletteColours": len(palette.colors), "usedFrame0": metrics["usedFrame0"]}
        report["metrics"] = metrics
        write_lf(HERE / "check-report.json", json.dumps(report, indent=2, sort_keys=True) + "\n")
        for r in results:
            sys.stdout.write("%-20s %s\n" % (r.name, "ok" if r.passed else "FAIL " + json.dumps(r.details)[:300]))
        sys.stdout.write("miner: %s\n" % ("all checks pass" if report["passed"] else "FAILING"))
        return 0 if report["passed"] else 1
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


CANVAS_TOP_LEFT_Y = pa.CANVAS[1] - pa.PIVOT_FROM_BOTTOM[1]

if __name__ == "__main__":
    raise SystemExit(main())
