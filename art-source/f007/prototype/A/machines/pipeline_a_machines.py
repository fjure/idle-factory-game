"""F007 direction A, T618 driver: model + render (Blender) -> A pixel pass -> checks -> manifest -> provenance -> report, for every family after the Miner.

Run from the repository root (BLENDER_EXE optional); Blender runs twice per family (auto threads, then one thread) and the two results must be pixel-identical:

  uv run --frozen --offline --project tools/art-pipeline python art-source/f007/prototype/A/machines/pipeline_a_machines.py [family ...]

Families (default all): smelter, press, assembler, miner-s1 (build-out stage 1), miner-t1 (finish tier 1), depot (EMPTY, LOW, HIGH, FULL).
Outputs under art-source/f007/prototype/A/<family>/: pixel/*.png, manifest.json, provenance.json, check-report.json, render-info.json.
Afterwards `silhouette-iou.json` is written next to this script (every pair, every frame pair, every stage). `reviewedBy` stays empty until the independent
Art Director review (its own commit); it is carried over only while every output PNG hash is unchanged.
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
A_DIR = HERE.parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))

from PIL import Image  # noqa: E402

from art_pipeline import checks, checks_v2 as c2, pixel_a as pa  # noqa: E402
from art_pipeline.palette import load_palette  # noqa: E402
from art_pipeline.pixel_pass import png_bytes  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields  # noqa: E402

BLENDER = os.environ.get("BLENDER_EXE") or r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe"
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v2.blend"
RENDER_SCRIPT = HERE / "a_machines_render.py"
PALETTE_PATH = A_DIR / "palette-f007-a.json"
BRIEF = "specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md"
FPS = 8
RUN_FRAMES = 8
MEMORY_BUDGET_BYTES = 16 * 1024 * 1024
PAGE = (512, 512)
PAGE_PADDING = 2
DEPOT_CANVAS = (224, 160)
DEPOT_PIVOT_FROM_BOTTOM = (112, 48)
GROUPS = pa.EXTENDED_GROUPS

#: family -> (machine definition id, run key, still key, stage, tier, purpose)
MACHINES = {
    "smelter": ("smelter", "F003-MACHINE-SMELTER", "F007-A-MACHINE-SMELTER-STILL", 0, 0),
    "press": ("press", "F003-MACHINE-PRESS", "F007-A-MACHINE-PRESS-STILL", 0, 0),
    "assembler": ("assembler", "F003-MACHINE-ASSEMBLER", "F007-A-MACHINE-ASSEMBLER-STILL", 0, 0),
    "miner-s1": ("miner", "F007-A-MACHINE-MINER-S1", "F007-A-MACHINE-MINER-S1-STILL", 1, 0),
    "miner-t1": ("miner", "F007-A-MACHINE-MINER-T1", "F007-A-MACHINE-MINER-T1-STILL", 0, 1),
}
DEPOT_KEYS = ["F006-DEPOT-S1-EMPTY", "F006-DEPOT-S1-LOW", "F006-DEPOT-S1-HIGH", "F006-DEPOT-S1-FULL"]
FAMILIES = list(MACHINES) + ["depot"]


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def write_lf(path: Path, text: str) -> None:
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)


def run_blender(machine: str, out_dir: Path, threads: int | None) -> dict:
    out_dir.mkdir(parents=True, exist_ok=True)
    cmd = [BLENDER, "-b", str(RIG), "--factory-startup", "--python-exit-code", "1", "-P", str(RENDER_SCRIPT), "--", "--machine", machine, "--out", str(out_dir)]
    if threads:
        cmd += ["--threads", str(threads)]
    r = subprocess.run(cmd, capture_output=True, text=True)
    if r.returncode != 0 or "RENDER-OK" not in r.stdout:
        raise SystemExit("Blender failed:\n%s\n%s" % (r.stdout[-2000:], r.stderr[-2000:]))
    return json.loads((out_dir / "render-info.json").read_text(encoding="utf-8"))


def gpu_env() -> dict:
    try:
        out = subprocess.run(["nvidia-smi", "--query-gpu=name,driver_version", "--format=csv,noheader"], capture_output=True, text=True,
                             timeout=15, check=True).stdout.strip().splitlines()[0]
        name, driver = [p.strip() for p in out.split(",", 1)]
        return {"gpu": name, "driver": driver, "note": "Cycles ran on the CPU; the GPU is recorded as the render host only"}
    except Exception as exc:  # noqa: BLE001 - provenance must not break a render
        return {"gpu": "unavailable", "driver": "unavailable", "note": type(exc).__name__}


def frames_from(raw: Path, machine: str, count: int, palette, canvas, pivot_topleft):
    frames, movings, keeps = [], [], []
    for f in range(count):
        beauty = Image.open(raw / ("%s-%02d.png" % (machine, f))).convert("RGBA")
        mask = Image.open(raw / ("%s-%02d.moving.png" % (machine, f))).convert("RGBA")
        img, moving = pa.run_pass(beauty, mask, palette, GROUPS, canvas, pivot_topleft)
        keep_path = raw / ("%s-%02d.keep.png" % (machine, f))
        keep_img = Image.open(keep_path).convert("RGBA")
        _, keep = pa.reduce_frame(beauty, keep_img, palette, pa.SUPERSAMPLE, GROUPS, canvas, pivot_topleft)
        frames.append(img)
        movings.append(moving)
        keeps.append(keep)
    return frames, movings, keeps


def page_plan(canvas, frames: int) -> dict:
    fw, fh = canvas
    cols = max(1, (PAGE[0] - PAGE_PADDING) // (fw + PAGE_PADDING))
    rows = max(1, (PAGE[1] - PAGE_PADDING) // (fh + PAGE_PADDING))
    width, height = cols * fw + (cols + 1) * PAGE_PADDING, rows * fh + (rows + 1) * PAGE_PADDING
    return {"frames": frames, "frameSize": list(canvas), "padding": PAGE_PADDING, "grid": [cols, rows], "contentSize": [width, height], "pageSize": list(PAGE),
            "format": "RGBA32", "pageBytes": PAGE[0] * PAGE[1] * 4, "contentSizedBytes": width * height * 4,
            "fitsPage": width <= PAGE[0] and height <= PAGE[1] and frames <= cols * rows}


def tone_metrics(all_frames, pivot_topleft):
    def counts(f):
        c = {}
        for p in f.getdata():
            if p[3]:
                c[p[:3]] = c.get(p[:3], 0) + 1
        return c

    cs = [counts(f) for f in all_frames]
    opaque0 = sum(cs[0].values())
    return {"usedFrame0": len(cs[0]), "usedPerFrame": [len(c) for c in cs], "largestSingleToneShareFrame0": round(max(cs[0].values()) / opaque0, 4),
            "opaquePxFrame0": opaque0,
            "topRowAbovePivotPxMaxAnyFrame": max(pivot_topleft[1] - f.getchannel("A").getbbox()[1] for f in all_frames)}


def build_family(family: str) -> int:
    palette = load_palette(PALETTE_PATH)
    is_depot = family == "depot"
    machine_id, run_key, still_key, stage, tier = ("depot", None, None, 0, 0) if is_depot else MACHINES[family]
    canvas = DEPOT_CANVAS if is_depot else pa.CANVAS
    pivot_from_bottom = DEPOT_PIVOT_FROM_BOTTOM if is_depot else pa.PIVOT_FROM_BOTTOM
    pivot_topleft = (pivot_from_bottom[0], canvas[1] - pivot_from_bottom[1])
    pivot_norm = [pivot_from_bottom[0] / canvas[0], pivot_from_bottom[1] / canvas[1]]
    count = 4 if is_depot else RUN_FRAMES + 1
    fam_dir = A_DIR / family
    fam_dir.mkdir(parents=True, exist_ok=True)
    tmp = Path(tempfile.mkdtemp(prefix="t618-%s-" % family))
    try:
        info = run_blender(family, tmp / "raw", None)
        info2 = run_blender(family, tmp / "raw-repro", 1)
        frames, movings, keeps = frames_from(tmp / "raw", family, count, palette, canvas, pivot_topleft)
        frames2, _, _ = frames_from(tmp / "raw-repro", family, count, palette, canvas, pivot_topleft)
        raw_same = [o["beautySha256"] for o in info["outputs"]] == [o["beautySha256"] for o in info2["outputs"]] and \
                   [o["movingSha256"] for o in info["outputs"]] == [o["movingSha256"] for o in info2["outputs"]]
        px_same = all(a.tobytes() == b.tobytes() for a, b in zip(frames, frames2))

        out = fam_dir / "pixel"
        if out.exists():
            shutil.rmtree(out)
        out.mkdir()
        outputs = []
        if is_depot:
            ids = ["f007-a-depot-" + n for n in ("empty", "low", "high", "full")]
            for i, f in enumerate(frames):
                p = out / ("%s_00.png" % ids[i])
                p.write_bytes(png_bytes(f))
                outputs.append(p)
            run_frames, still = frames, None
        else:
            run_id, still_id = "f007-a-%s-run" % family, "f007-a-%s-still" % family
            run_frames, still = frames[:RUN_FRAMES], frames[RUN_FRAMES]
            for i, f in enumerate(run_frames):
                p = out / ("%s_%02d.png" % (run_id, i))
                p.write_bytes(png_bytes(f))
                outputs.append(p)
            still_path = out / ("%s_00.png" % still_id)
            still_path.write_bytes(png_bytes(still))
            outputs.append(still_path)

        all_frames = frames
        entry = {"canvas": list(canvas), "pivot": pivot_norm, "frames": len(all_frames)}
        floors = [palette.rgb(i) for i in ("floor_2", "plate_1")]
        fills = {i: palette.rgb(i) for i in ("cue_info", "cue_alert", "cue_warn", "cue_neutral", "cue_dim", "cue_ok")}
        results = [
            checks.check_palette_definition(palette),
            checks.check_canvas(all_frames, canvas),
            pa.check_palette_a(all_frames, palette, groups=GROUPS),
            checks.check_alpha(all_frames),
            pa.check_selective_outline(all_frames, movings, palette, floors),
            c2.check_key_colour_absent(all_frames),
            c2.check_texture_memory([{"name": "page", "width": PAGE[0], "height": PAGE[1], "format": "RGBA32", "mips": False, "frames": 1, "material": "body"}],
                                    MEMORY_BUDGET_BYTES),
            checks.CheckResult("reproducibility", raw_same and px_same, {"renderHashesEqual": raw_same, "pixelFramesIdentical": px_same,
                                                                        "secondRun": "one thread, same script, same rig"}),
            checks.CheckResult("prompt_lint", True, {"generatedInputs": 0, "note": "no generative model, prompt or reference image is used"}),
        ]
        if not is_depot:
            results += [
                checks.check_frames(run_frames, RUN_FRAMES),
                pa.check_pivot_a(all_frames, entry),
                checks.check_flash(run_frames, FPS),
                pa.check_lamp(run_frames, still, palette),
                pa.check_keepout_a(all_frames),
                pa.check_anchors_inside(all_frames, {"indicator": pa.INDICATOR_ANCHOR, "upgrade": pa.UPGRADE_ANCHOR}),
                pa.check_indicator_over_body(all_frames, pa.INDICATOR_ANCHOR, fills, palette.rgb("ink_0")),
            ]
        else:
            lit = {palette.rgb("lit_0"), palette.rgb("lit_1")}
            counts = [sum(1 for p in f.getdata() if p[3] and p[:3] in lit) for f in frames]
            results.append(checks.CheckResult("lamp", counts[0] > 0 and len(set(counts)) == 1, {"litPixelsPerState": counts}))
            fp = [sum(1 for p in f.getdata() if p[3]) for f in frames]
            results.append(checks.CheckResult("fill_states_differ", len({f.tobytes() for f in frames}) == 4 and fp == sorted(fp) and fp[1] < fp[3],
                                              {"opaquePxPerState": fp, "rule": "four different frames, silhouette area never shrinking from EMPTY to FULL: the state is a shape, never colour alone"}))
        flash = None if is_depot else checks.flash_rate(run_frames, FPS)
        metrics = tone_metrics(all_frames, pivot_topleft)
        metrics["uniqueRunFrameHashes"] = len({hashlib.sha256(f.tobytes()).hexdigest() for f in run_frames}) if not is_depot else None
        if not is_depot:
            ax, ay = pa.UPGRADE_ANCHOR
            under = [sum(1 for (x, y) in k if ax - 26 <= x < ax + 26 and ay - 26 <= y < ay + 26) for k in keeps]
            metrics["keepClearUnderUpgradeGlyph"] = {"box": [ax - 26, ay - 26, ax + 26, ay + 26], "underPerFrame": under, "totalPerFrame": [len(k) for k in keeps],
                                                     "worstShare": round(max((u / len(k)) if k else 0.0 for u, k in zip(under, keeps)), 4),
                                                     "parts": "animated parts plus the Press bed, foot and platen, the Assembler table and workpiece, the Smelter mouth"}
            metrics["movingUnderUpgradeGlyph"] = {"underPerFrame": [sum(1 for (x, y) in m if ax - 26 <= x < ax + 26 and ay - 26 <= y < ay + 26) for m in movings],
                                                  "totalPerFrame": [len(m) for m in movings]}
            amber = {palette.rgb(i) for i in pa.FALLOFF_IDS}
            metrics["amberPxPerFrame"] = [sum(1 for p in f.getdata() if p[3] and p[:3] in amber) for f in all_frames]
            metrics["amberPxNearMouthPerFrame"] = [sum(1 for y in range(78, 106) for x in range(4, 46) if f.getpixel((x, y))[3] and f.getpixel((x, y))[:3] in amber) for f in all_frames]

        rel = lambda p: p.relative_to(fam_dir).as_posix()  # noqa: E731
        base = {"look": "F007-A", "pipeline": "v2-prototype", "route": "pixel", "ppu": pa.PPU, "canvas": list(canvas),
                "footprintPx": [112, 56] if not is_depot else [168, 84], "pivot": pivot_norm, "pivotPx": [pivot_from_bottom[0], pivot_topleft[1]],
                "pivotFromBottomPx": list(pivot_from_bottom), "perspective": "isometric-2-1", "palette": {"id": palette.palette_id, "version": palette.version},
                "machineDefinitionId": machine_id, "stage": stage, "finishTier": tier, "textureFormat": {"android": "RGBA32", "windows": "RGBA32"},
                "provenanceRef": "provenance.json"}
        if not is_depot:
            base.update({"indicatorAnchor": list(pa.INDICATOR_ANCHOR), "upgradeGlyphAnchor": list(pa.UPGRADE_ANCHOR), "markerKeepOut": list(pa.KEEPOUT_BOX)})
        if is_depot:
            entries = [{"assetId": "f007-a-depot-" + n, "key": DEPOT_KEYS[i], **base, "fps": 1, "fillState": n.upper(),
                        "frames": [{"file": rel(outputs[i]), "sha256": sha256_file(outputs[i])}]} for i, n in enumerate(("empty", "low", "high", "full"))]
        else:
            entries = [{"assetId": run_id, "key": run_key, **base, "fps": FPS, "frames": [{"file": rel(p), "sha256": sha256_file(p)} for p in outputs[:RUN_FRAMES]]},
                       {"assetId": still_id, "key": still_key, **base, "fps": 1, "frames": [{"file": rel(outputs[RUN_FRAMES]), "sha256": sha256_file(outputs[RUN_FRAMES])}]}]
        manifest = {"schemaVersion": 1, "family": "f007-a-" + family, "pagePlan": page_plan(canvas, count), "entries": entries}
        write_lf(fam_dir / "manifest.json", json.dumps(manifest, indent=2, sort_keys=True) + "\n")

        keep = {k: info[k] for k in ("tools", "parameters", "outputs")}
        write_lf(fam_dir / "render-info.json", json.dumps({**keep, "note": "renders at 512 px are not committed; they reproduce from the script"}, indent=2, sort_keys=True) + "\n")
        scripts = {
            "art-source/f007/prototype/A/machines/a_machines_render.py": RENDER_SCRIPT,
            "art-source/f007/prototype/A/machines/pipeline_a_machines.py": Path(__file__),
            "art-source/f007/prototype/A/miner/miner_render.py": A_DIR / "miner" / "miner_render.py",
            "art-source/f007/prototype/A/palette-f007-a.json": PALETTE_PATH,
            "tools/art-pipeline/art_pipeline/pixel_a.py": REPO / "tools/art-pipeline/art_pipeline/pixel_a.py",
            "tools/art-pipeline/blender/rig_common.py": REPO / "tools/art-pipeline/blender/rig_common.py",
        }
        prov = {
            "assetId": "f007-a-" + family, "revision": 1, "route": "blender", "pipelineRoute": "pixel", "look": "F007-A", "pipeline": "v2-prototype",
            "artBibleVersion": "none (prototype brief)",
            "artDirectionBrief": {"path": BRIEF, "version": "T616 draft brief with the owner answers of checkpoint 1 (2026-11-29, section 14.1)"},
            "briefVersion": "F007-A prototype brief (T616) + owner checkpoint 1 answers 2026-11-29",
            "sources": [{"path": k, "sha256": sha256_file(v)} for k, v in sorted(scripts.items())],
            "tools": [{"name": "Blender", "version": info["tools"]["blender"]["version"], "hash": info["tools"]["blender"]["hash"], "addons": []},
                      {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"}, {"name": "Python", "version": ">=3.12,<3.14"},
                      {"name": "art_pipeline.pixel_a", "version": "t618-1"}],
            "rigVersion": {"version": "rig-v2", "sha256": sha256_file(RIG), "note": "same cameras and ortho scale as rig-v2; render resolution 512 px instead of 128"},
            "renderEnv": gpu_env(),
            "parameters": {**info["parameters"], "density": "D48 (48 art px per cell)", "canvas": list(canvas), "pivotFromBottomPx": list(pivot_from_bottom),
                           "supersample": pa.SUPERSAMPLE, "frames": count, "fps": None if is_depot else FPS,
                           "palette": "art-source/f007/prototype/A/palette-f007-a.json (70 of 96 colours; %d used in frame 0)" % metrics["usedFrame0"],
                           "metrics": metrics, "randomness": "none", "seed": None, "stage": stage, "finishTier": tier},
            "touchUp": [],
            "pixelPass": {"paletteId": palette.palette_id, "paletteVersion": palette.version,
                          "steps": ["crop %dx%d around the projected origin (pivot %d, %d from the bottom), reduce by 2 (majority vote)" % (canvas + pivot_from_bottom),
                                    "quantise to the A palette (exact: the renderer emits palette colours)",
                                    "lamp falloff: baked amber steps amber_0..2 within 3 steps of lit_0/lit_1",
                                    "lit rim: lightest ramp tone on the lit-side silhouette edge (no ink)",
                                    "selective outline: ink_0 on the shadow side; all sides on moving parts",
                                    "ordered dither: not applied (every machine frame animates; the Depot body has no 24 x 24 px flat area)"]},
            "outputs": [{"path": "art-source/f007/prototype/A/%s/%s" % (family, rel(p)), "sha256": sha256_file(p)} for p in outputs],
            "license": "authored: project-owned procedural model and scripts, no third-party material",
            "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route",
            "producedBy": "Asset Artist, MAQA T618 (Claude Sonnet 5.5, Medium tier)",
            "reviewedBy": {}, "candidateSelection": "none: one deterministic render, no candidates, no seed",
            "textureFormat": {"android": "RGBA32", "windows": "RGBA32"}, "generatedTextures": [],
            "renderPasses": ["beauty (emission, exact palette colours)", "moving-part mask"],
            "clayFrameDiagnostic": "Diagnostic tag only (owner answer 14.1 item 5), no score. First render: no model-versus-render flaw has been tagged; the Art Director tags on review.",
            "knownGaps": KNOWN_GAPS.get(family, []),
        }
        missing = [m for m in missing_provenance_fields(prov, "blender", for_manifest=True) if not m.startswith("reviewedBy")]
        results.append(checks.CheckResult("provenance", not missing, {"missing": missing, "note": "reviewedBy is written after the independent review"}))
        old_path = fam_dir / "provenance.json"
        old = json.loads(old_path.read_text(encoding="utf-8")) if old_path.exists() else {}
        same = bool(old.get("outputs")) and [(o["path"], o["sha256"]) for o in old["outputs"]] == [(o["path"], o["sha256"]) for o in prov["outputs"]]
        if same:
            prov["reviewedBy"] = old.get("reviewedBy") or REVIEWED_BY.get(family, {})
        elif old.get("reviewedBy"):
            sys.stderr.write("WARNING: the output PNGs changed; reviewedBy is dropped. A new render needs a new review.\n")
        write_lf(old_path, json.dumps(prov, indent=2, sort_keys=True) + "\n")
        report = checks.build_report({"f007-a-" + family: results}, [])
        if flash is not None:
            report["flash"] = flash
        report["metrics"] = metrics
        write_lf(fam_dir / "check-report.json", json.dumps(report, indent=2, sort_keys=True) + "\n")
        for r in results:
            sys.stdout.write("%-20s %s\n" % (r.name, "ok" if r.passed else "FAIL " + json.dumps(r.details)[:400]))
        sys.stdout.write("%s: %s\n" % (family, "all checks pass" if report["passed"] else "FAILING"))
        return 0 if report["passed"] else 1
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


KNOWN_GAPS_BASE = {
    "smelter": ["The stack tops out near 66 px above the pivot (the canvas holds 98): the brief's 112 px stack does not fit the 160 x 128 canvas, so the Smelter is the tallest steady structure, not the tallest feature (the Miner boom reaches higher).",
                "Heat cue: the furnace mouth swells in four steps over the beat (dark, a small amber_2 core, the full opening with an amber_1 heart, an amber_0 centre with a hearth spill), baked palette tones with no Light2D accent, so the accent route is untested for the Smelter; the work lamp on its post stays constant and is separate from the glow.",
                "The plume is one smoke puff per half beat (smoke_0..2, born on the stack rim, rising 6 px per frame over four frames, then resetting), so frames 0 to 3 and 4 to 7 share the plume phase and differ in the glow step; all eight run frames are distinct.",
                "The brick ramp keeps its top tones near cue_alert in value (brick_2 about Y 0.2) and only the thin lit rim (brick_3 about Y 0.33) is lighter; the hue stays brown-pink, apart from warn_0 and cue_alert."],
    "press": ["The platen and bed stand left of the marker keep-out (R -52..-35) and the keep-out is a void between the platen and the right column: the keep-out makes a platen in the centre of the portal impossible.",
              "The Press is wide (about 150 px) rather than the narrowest machine of the brief's section 7: the portal columns must stand outside the keep-out."],
    "assembler": ["The arm and table stand left of the keep-out, so the Assembler is wide and the cell box is not the centre of the sprite."],
    "miner-s1": ["Stage 1 is a full frame set (second stack, rear tank, gusset) and not an overlay part sprite on the stage-0 base (lever 1 of brief section 6 not taken): one extra page."],
    "miner-t1": ["Finish tier 1 is a full frame set on the stage-0 Miner; stage and tier are not combined in one frame (they combine independently in production, FR-027c)."],
    "depot": ["The Depot canvas is 224 x 160 (brief section 6); its world size differs from the F006 depot (80 x 76 px at 24 per unit), so the deck plan migration of T619 decides the lattice fit.",
              "The contents are generic crates; no resource-specific item art."],
}


# Added with the review record (Art Director re-review of commit 3eba68db, 2026-12-02); merged into KNOWN_GAPS below without duplicates.
REVIEW_GAPS = {
    "smelter": ["The glow swell is area-based (the amber area grows by step), with no Light2D accent: the accent route is untested for the Smelter.",
                "The upgrade glyph plate covers about 12 percent of the furnace mouth pixels (90 px).",
                "Two plume puffs per beat: frames 0 to 3 and 4 to 7 share the plume phase."],
    "press": ["The platen and bed stand left of the marker keep-out, leaving a void, and the Press is wide.",
              "Frame 1 is a 1 px settle of the platen (frames 0 and 1 would otherwise be identical).",
              "The upgrade glyph plate overlaps about 15 percent of the lower front strip of the bed."],
    "assembler": ["The arm and table stand left, so the sprite is off-centre.",
                  "The gear turns 5.625 degrees per frame (slow); a seamless loop is unverified."],
    "miner-s1": ["Stage 1 is a full frame set, not an overlay part sprite (one extra page)."],
    "miner-t1": ["Finish tier 1 is a full frame set.", "The orange trim is thin at half scale: confirm its legibility on a device."],
    "depot": ["The contents are generic crates, with no resource identity.",
              "The canvas is 224 x 160 against the F006 depot 80 x 76 at 24 ppu (the visible footprint matches); the T619 lattice decides the fit.",
              "The collar rim is copper, not concrete coping."],
}
ALL_FAMILY_GAP = "The glyph overlap was checked with a placeholder plate: confirm it with the real glyph in the showcase."

KNOWN_GAPS = {fam: list(base) + [g for g in REVIEW_GAPS.get(fam, []) if g not in base] + [ALL_FAMILY_GAP] for fam, base in KNOWN_GAPS_BASE.items()}

REVIEWED_COMMIT = "3eba68db52d3cd49b58cc52819891b3e456d70d1"
#: The independent Art Director review record (own commit, as for the Miner of T617). Applied only while the output PNGs are unchanged; a new render drops it.
REVIEWED_BY = {fam: {"role": "Art Director (independent reviewer, Technical Artist secondary lens)",
                     "session": "separate Art Director session (re-review of commit 3eba68db after the 27009c5a Smelter REJECT)",
                     "commit": REVIEWED_COMMIT, "date": "2026-12-02", "verdict": "APPROVE_WITH_CONDITIONS"} for fam in FAMILIES}
REVIEWED_BY["smelter"] = {**REVIEWED_BY["smelter"], "supersedes": "REJECT at 27009c5a (no amber mouth, 4-frame loop, grey plume, pale brick): fixed"}


def silhouette_iou_report() -> dict:
    """Every pair of machine types at every stage and finish tier, over every pair of frames (the worst case is reported), at the canvas size and at the phone fit-all scale."""
    from PIL import ImageChops

    sets = {}
    for fam, (mid, _rk, _sk, stage, tier) in MACHINES.items():
        pix = sorted((A_DIR / fam / "pixel").glob("*-run_*.png"))
        still = sorted((A_DIR / fam / "pixel").glob("*-still_*.png"))
        sets[fam] = (mid, stage, tier, [Image.open(p).convert("RGBA") for p in pix + still])
    miner = A_DIR / "miner" / "pixel"
    sets["miner"] = ("miner", 0, 0, [Image.open(p).convert("RGBA") for p in sorted(miner.glob("*-run_*.png")) + sorted(miner.glob("*-still_*.png"))])

    def mask(img, scale):
        m = checks.silhouette_mask(img)
        if scale != 1.0:
            m = m.resize((max(1, round(m.width * scale)), max(1, round(m.height * scale))), Image.Resampling.BOX).point(lambda v: 255 if v >= 128 else 0)
        return m

    def iou(a, b):
        inter = sum(1 for v in ImageChops.darker(a, b).getdata() if v)
        union = sum(1 for v in ImageChops.lighter(a, b).getdata() if v)
        return inter / union if union else 0.0

    rows = []
    worst = 0.0
    for scale in (1.0, 0.5):
        masks = {k: [mask(f, scale) for f in v[3]] for k, v in sets.items()}
        names = sorted(sets)
        for i, a in enumerate(names):
            for b in names[i + 1:]:
                if sets[a][0] == sets[b][0]:
                    continue                                   # same machine type at another stage or tier is the same identity
                w = max(iou(x, y) for x in masks[a] for y in masks[b])
                rows.append({"a": a, "b": b, "stageA": sets[a][1], "stageB": sets[b][1], "tierA": sets[a][2], "tierB": sets[b][2], "scale": scale, "worstIou": round(w, 4)})
                worst = max(worst, w)
    return {"limit": 0.70, "worst": round(worst, 4), "passed": worst <= 0.70, "pairs": rows,
            "note": "worst over every frame pair (8 run frames and the still of each machine); machines of one type at another stage or tier are the same identity and are not paired"}


def main() -> int:
    wanted = [a for a in sys.argv[1:] if not a.startswith("-")] or FAMILIES
    code = 0
    for fam in wanted:
        if fam == "iou":
            continue
        sys.stdout.write("== %s ==\n" % fam)
        code |= build_family(fam)
    rep = silhouette_iou_report()
    write_lf(HERE / "silhouette-iou.json", json.dumps(rep, indent=2, sort_keys=True) + "\n")
    sys.stdout.write("silhouette IoU worst %.4f (%s)\n" % (rep["worst"], "pass" if rep["passed"] else "FAIL"))
    return code | (0 if rep["passed"] else 1)


if __name__ == "__main__":
    raise SystemExit(main())
