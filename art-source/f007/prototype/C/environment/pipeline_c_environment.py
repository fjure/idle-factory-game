"""F007 direction C, T628 driver: the environment, foundation, deposit and effect art of the real world.

Run from the repository root, after env_render_c.py has written the raw renders (see render-info.json for the exact command):

  uv run --frozen --offline --project tools/art-pipeline python art-source/f007/prototype/C/environment/pipeline_c_environment.py [--raw DIR] [family ...]

The 3D pieces (floor, ground, site patch, kerbs, walls, buttress, gantry, infrastructure, slot plates, deposits) are cropped from the Blender renders of env_render_c.py (route
render-hd, 96 PPU, one deterministic Cycles render per piece); the sky, the far silhouette, the selection frame, the lock labels and the effects come from env_draw_c.py (route
scripted). Per family the driver writes pixel/*.png, manifest.json, provenance.json and check-report.json under art-source/f007/prototype/C/environment/<family>/. `reviewedBy` stays empty
until the independent Art Director review (its own commit); it is carried over only while every output hash is unchanged.
"""
from __future__ import annotations

import hashlib
import json
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / "r1"))

from PIL import Image  # noqa: E402

import env_draw_c as db  # noqa: E402
import r1_environment as r1  # noqa: E402
from art_pipeline.pixel_pass import png_bytes  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields, v2_provenance_problems  # noqa: E402
from art_pipeline.render_hd import dilate_colour  # noqa: E402

BRIEF = "specs/007-stylized-industrial-visual-reboot/reviews/directions/C.md"
PPU = 96
RIG = REPO / "tools" / "art-pipeline" / "blender" / "rig-v3.blend"
ORIGIN = (576, 480)  # the render origin (the world origin of every piece) in the 1152 x 960 raw image

#: purpose lines of the cosmetic infrastructure (brief B section 11, World Bible sections 9 to 13; every row answers the trace test with "no")
INFRA_PURPOSES = {
    "F007-C-ENV-KERB-FRONT": ("I1, I7", "Marks the edge of the working deck and holds the plating; the guard rail posts stand on it", "runs along the boundary only"),
    "F007-C-ENV-KERB-SIDE": ("I1", "Marks the side edge of the working deck", "runs along the boundary only"),
    "F007-C-ENV-KERB-BACK": ("I1", "Marks the back edge of the deck while no wall stands", "runs along the boundary only"),
    "F007-C-ENV-WALL-BACK": ("I4", "The yard wall that bounds the site", "boundary, ends at the corners"),
    "F007-C-ENV-WALL-SIDE": ("I4", "The yard wall on a side of the site", "boundary, ends at the corners"),
    "F007-C-ENV-BUTTRESS": ("I4", "Braces the yard wall (a pilaster that rises above the coping)", "part of the wall"),
    "F007-C-ENV-WALL-CORNER": ("I4", "Closes the yard enclosure at the corner where the back wall meets a side wall (a corner pilaster)", "part of the wall"),
    "F007-C-ENV-CONDUIT": ("I3", "Carries site utilities along the yard wall", "wall-mounted, never meets two machines"),
    "F007-C-ENV-WALKWAY": ("I6", "Gives the crew access along the yard wall", "mounted on the wall"),
    "F007-C-ENV-TANK": ("I5", "Stores process water for the whole site", "stands on ground at the boundary, ends at ground"),
    "F007-C-ENV-RAIL": ("I7", "Keeps the crew off the deck edge", "posts on the deck rim, boundary only"),
    "F007-C-ENV-DRAIN": ("I8", "Takes rain and wash-down water off the deck", "in the ground along the boundary, ends at a grate"),
    "F007-C-ENV-GANTRY-UPRIGHT": ("I9", "Carries the overhead frame above the yard", "frame structure on the boundary ground"),
    "F007-C-ENV-GANTRY-TRUSS": ("I9", "Spans between the uprights", "frame structure, no run touches a machine"),
    "F007-C-ENV-GANTRY-LAMP": ("I10", "Lights the back of the yard and the wall from above the wall (a dark lens, no light source)", "a lamp is not a run"),
}

# name -> (raw file, crop box in the raw image (x0, y0, x1, y1), pivot point in the raw image or a named pivot (nx, ny from the bottom-left))
CROPS = {
    "floor": ("floor", (436, 372, 716, 588), (0.5, 0.5)),
    "ground": ("ground", (436, 372, 716, 588), (0.5, 0.5)),
    "site-patch": ("site-patch", (436, 369, 716, 585), (0.5, 0.5)),
    "kerb-front": ("kerb-front", (576, 479, 856, 509), (0.5, 1.0)),
    "kerb-side": ("kerb-side", (570, 372, 582, 588), (0.5, 0.5)),
    "kerb-back": ("kerb-back", (576, 468, 856, 480), (0.5, 0.0)),
    "wall-back": ("wall-back", (576, 348, 856, 480), (0.5, 0.0)),
    "wall-side": ("wall-side", (552, 299, 600, 575), ORIGIN),
    "buttress": ("buttress", (552, 340, 600, 490), (0.5, 0.0)),
    "wall-corner": ("wall-corner", (546, 330, 606, 500), (0.5, 0.0)),
    "conduit": ("conduit", (576, 453, 856, 495), (0.5, 0.5)),
    "walkway": ("walkway", (576, 459, 856, 501), (0.5, 0.5)),
    "tank": ("tank", (492, 298, 660, 522), (0.5, 0.0)),
    "rail": ("rail", (576, 456, 856, 483), (0.5, 0.5)),
    "drain": ("drain", (576, 466, 856, 494), (0.5, 0.5)),
    "gantry-upright": ("gantry-upright", (546, 129, 606, 495), (0.5, 0.0)),
    "gantry-truss": ("gantry-truss", (576, 450, 856, 510), (0.5, 0.5)),
    "gantry-lamp": ("gantry-lamp", (558, 478, 594, 519), (0.5, 1.0)),
    "slot-empty": ("slot-empty", (456, 412, 696, 548), (0.5, 0.5)),
    "slot-occupied": ("slot-occupied", (456, 412, 696, 548), (0.5, 0.5)),
    "slot-locked": ("slot-locked", (456, 412, 696, 548), (0.5, 0.5)),
    "deposit-s1": ("deposit-s1", (480, 392, 672, 528), ORIGIN),
    "deposit-s2": ("deposit-s2", (480, 392, 672, 528), ORIGIN),
    "deposit-s3": ("deposit-s3", (480, 392, 672, 528), ORIGIN),
}

RAW_DIR = REPO / "test-results" / "t628-raw"
#: the ungraded T628 outputs of the pieces the R1 grade changes (T655): the input of the grade when the raw renders are not at hand
R1_SRC = HERE.parent / "r1" / "environment-src"


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def write_lf(path: Path, text: str) -> None:
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)


def crop_piece(name: str, asset: str) -> tuple[Image.Image, tuple[float, float]]:
    """The cropped T628 render of a piece. Without the raw renders (they are not committed) the committed ungraded outputs stand in: the input copy of a graded piece (r1/environment-src), or the
    committed pixel file of a piece that no step changes."""
    raw, box, pivot = CROPS[name]
    raw_file = RAW_DIR / (raw + ".png")
    w, h = box[2] - box[0], box[3] - box[1]
    if raw_file.exists():
        out = Image.open(raw_file).convert("RGBA").crop(box)
        if out.getchannel("A").getbbox() is None:
            raise SystemExit("the crop of %s is empty" % name)
        out = dilate_colour(out, 2)
    else:
        stored = next(iter(sorted(R1_SRC.glob("*/%s_00.png" % asset))), None) if r1.is_graded(asset) else None
        stored = stored or next(iter(sorted(HERE.glob("*/pixel/%s_00.png" % asset))), None)
        if stored is None:
            raise SystemExit("neither the raw render of %s nor a committed output exists" % name)
        out = Image.open(stored).convert("RGBA")
        assert out.size == (w, h), (asset, out.size, (w, h))
    if pivot == ORIGIN:
        px, py = ORIGIN[0] - box[0], ORIGIN[1] - box[1]
        pivot = (px / w, (h - py) / h)
    return out, pivot


def _e(asset, key, frames, fps=1, pivot=(0.5, 0.5), aliases=(), **extra):
    if isinstance(frames, Image.Image):
        frames = [frames]
    return {"assetId": asset, "key": key, "frames": list(frames), "fps": fps, "pivot": pivot, "aliases": list(aliases), "extra": extra}


def piece(asset, key, name, **extra):
    img, pivot = crop_piece(name, asset)
    return _e(asset, key, r1.grade(asset, img), pivot=pivot, **extra)


def families() -> dict:
    d = db
    fam = {}
    fam["floor"] = [
        piece("f007-c-env-floor", "F007-C-ENV-FLOOR", "floor", role="deck field tile, one lattice cell"),
        piece("f007-c-env-ground", "F007-C-ENV-GROUND", "ground", role="ground tile beyond the deck (gravel and concrete: a different surface from the steel deck, no panel seams)"),
        piece("f007-c-env-site-patch-t1", "F007-C-ENV-SITE-PATCH-T1", "site-patch", role="finish tier 1 site patch, one cell", purpose="Reinforced hardstanding for the depot approach: a framed steel-rimmed pad laid on the deck grid", traceTest="no: a framed pad on the deck, no run enters or leaves it"),
    ]
    fam["boundary"] = [
        piece("f007-c-env-kerb-front", "F007-C-ENV-KERB-FRONT", "kerb-front"),
        piece("f007-c-env-kerb-side", "F007-C-ENV-KERB-SIDE", "kerb-side"),
        piece("f007-c-env-kerb-back", "F007-C-ENV-KERB-BACK", "kerb-back"),
        piece("f007-c-env-wall-back", "F007-C-ENV-WALL-BACK", "wall-back"),
        piece("f007-c-env-wall-side", "F007-C-ENV-WALL-SIDE", "wall-side", role="one wall segment per lattice row; the footprint of a segment is one row, the wall rises above it"),
        piece("f007-c-env-buttress", "F007-C-ENV-BUTTRESS", "buttress"),
        piece("f007-c-env-wall-corner", "F007-C-ENV-WALL-CORNER", "wall-corner", role="the corner pilaster where the back wall meets a side wall"),
        piece("f007-c-env-gantry-upright", "F007-C-ENV-GANTRY-UPRIGHT", "gantry-upright"),
        piece("f007-c-env-gantry-truss", "F007-C-ENV-GANTRY-TRUSS", "gantry-truss"),
        piece("f007-c-env-gantry-lamp", "F007-C-ENV-GANTRY-LAMP", "gantry-lamp"),
    ]
    fam["infra"] = [
        piece("f007-c-env-conduit", "F007-C-ENV-CONDUIT", "conduit"),
        piece("f007-c-env-tank", "F007-C-ENV-TANK", "tank"),
        piece("f007-c-env-walkway", "F007-C-ENV-WALKWAY", "walkway"),
        piece("f007-c-env-rail", "F007-C-ENV-RAIL", "rail"),
        piece("f007-c-env-drain", "F007-C-ENV-DRAIN", "drain"),
    ]
    fam["background"] = [
        _e("f007-c-env-sky-zenith", "F007-C-ENV-SKY-ZENITH", d.sky_zenith(), pivot=(0.5, 0.5)),
        _e("f007-c-env-sky-band", "F007-C-ENV-SKY-BAND", d.sky_band(), pivot=(0.5, 0.0)),
        _e("f007-c-env-silhouette", "F007-C-ENV-SILHOUETTE", d.silhouette(), pivot=(0.5, 0.0)),
    ]
    fam["slots"] = [
        piece("f007-c-slot-empty", "F003-SLOT-EMPTY", "slot-empty"),
        piece("f007-c-slot-occupied", "F003-SLOT-OCCUPIED-BASE", "slot-occupied"),
        piece("f007-c-slot-locked", "F003-SLOT-LOCKED-L2", "slot-locked", aliases=["F003-SLOT-LOCKED-L3", "F003-SLOT-LOCKED-L4", "F003-SLOT-LOCKED-L5"]),
    ]
    fam["marks"] = [_e("f007-c-slot-selected", "F003-SLOT-SELECTED-FRAME", d.selection_frame(), pivot=(0.5, 0.5))] + [
        _e("f007-c-label-lock-l%d" % n, "F004-LABEL-LOCK-L%d" % n, d.lock_label(n), pivot=(0.5, 0.5)) for n in (2, 3, 4, 5)
    ] + [
        _e("f007-c-build-here", "F007-C-BUILD-HERE", d.build_here(), pivot=(0.5, 0.5), role="the mark of an empty unlocked location: a dashed outline with a plus sign (T658, FR-025)"),
        _e("f007-c-trunk", "F007-C-TRUNK", d.trunk_strip(), pivot=(0.5, 0.5), role="the static trunk line from a machine to the depot, stretched and turned by the view (T658, FR-023)"),
    ]
    chip_pivot = (0.5, 24 / 68)
    fam["deposits"] = [
        piece("f007-c-deposit-s1", "F006-DEPOSIT-REST-S1", "deposit-s1"),
        piece("f007-c-deposit-s2", "F006-DEPOSIT-REST-S2", "deposit-s2"),
        piece("f007-c-deposit-s3", "F006-DEPOSIT-REST-S3", "deposit-s3"),
    ]
    fam["fx"] = [
        _e("f007-c-fx-pop", "F006-FX-COMPLETION-POP", d.fx("pop"), fps=12, role="completion effect"),
        _e("f007-c-fx-glint", "F006-FX-UPGRADE-GLINT", d.fx("glint"), fps=12),
        _e("f007-c-fx-spark", "F006-FX-SPARK", d.fx("spark"), fps=8),
        _e("f007-c-fx-steam", "F006-FX-STEAM", d.fx("steam"), fps=8, pivot=(0.5, 0.0)),
        _e("f007-c-fx-dust", "F006-FX-BUILD-DUST", d.fx("dust"), fps=12),
        _e("f007-c-fx-highlight", "F006-FX-COMPLETION-HIGHLIGHT", d.fx("highlight")),
        _e("f007-c-fx-vein-chip", "F006-FX-VEIN-CHIP", d.fx("vein-chip"), fps=8, pivot=chip_pivot),
        _e("f007-c-deposit-highlight", "F006-DEPOSIT-HIGHLIGHT", d.fx("deposit-highlight"), pivot=chip_pivot),
    ]
    return fam


FAMILIES = ["floor", "boundary", "infra", "background", "slots", "marks", "deposits", "fx"]
RENDER_FAMILIES = {"floor", "boundary", "infra", "slots", "deposits"}
GROUP_PURPOSE = {
    "floor": "floors and the finish tier 1 site patch",
    "boundary": "foundation boundary: kerbs, yard walls, buttress, gantry (stage 2)",
    "infra": "cosmetic infrastructure with purpose lines",
    "background": "sky and far silhouette",
    "slots": "foundations (slot plates)",
    "marks": "selection frame, lock labels, the build-here mark and the trunk line",
    "deposits": "the ore vein at rest, three stages",
    "fx": "completion, upgrade, spark, steam, build dust, highlight, vein chip and deposit highlight",
}

KNOWN_GAPS = {
    "floor": ["The site patch of finish tier 1 is one cell; where it sits is decided by SiteEnvironmentPlan, not by the art.",
              "The floor and ground tiles have no per-cell variation: the period equals the lattice pitch (2.9166667 x 2.25 world units).",
              "The site patch corners show the dark gap tone of the base box for about 1 pixel."],
    "boundary": ["The gantry uprights are one sprite per upright, not a multi-row mesh.", "The side wall is one segment per lattice row; the segments overlap on screen by the wall height and are ordered front to back.",
                 "The lamp lens is dark glass: no light source, no glow (the lamp lights of C are the dev pool of the C look, not part of this art)."],
    "infra": ["There is no containers piece in C (not in the C purpose list).", "The depot housing vents and ladder rail (brief item 11) belong to the depot art and are not drawn here."],
    "background": ["The silhouette repeats after 372 px, with no parallax.", "The sky band is a smooth gradient, not a banded ramp; the zenith block is one flat tone."],
    "slots": ["One locked plate serves L2 to L5 (aliases); only the label differs.", "The plates are screen-aligned rectangles under the isometric machines, like the floor plates; the machine footprint is a diamond inside the rectangle."],
    "marks": ["The selection frame is a rounded rectangle on the plate canvas, not a diamond.", "The lock labels are the A drawings resampled by 2.",
              "The build-here mark is a screen-aligned dashed rectangle on the plate canvas, like the plate.", "The trunk strip is one 32 x 8 px line; the view stretches it per segment and turns it for the vertical runs."],
    "deposits": ["The vein rocks are scattered by fixed tables (no random numbers); S1 to S3 differ by count and height."],
    "fx": ["The effect frames are the A drawings resampled by 2 with a Lanczos filter: they keep the A pixel structure at a soft edge (a deviation from a native C effect set).",
           "There is no accent loop per machine: the layered overlay and emissive mask carry the process in C."],
}


def frame_name(asset: str, i: int) -> str:
    return "%s_%02d.png" % (asset, i)


def pivot_px_from_top(pivot, size):
    return [round(pivot[0] * size[0], 3), round(size[1] - pivot[1] * size[1], 3)]


def build(family: str) -> int:
    entries = families()[family]
    out = HERE / family
    pix = out / "pixel"
    pix.mkdir(parents=True, exist_ok=True)
    for old in pix.glob("*.png"):
        old.unlink()
    render = family in RENDER_FAMILIES
    rows = []
    outputs = []
    for e in entries:
        frames = e["frames"]
        size = frames[0].size
        files = []
        for i, im in enumerate(frames):
            assert im.size == size
            data = png_bytes(im)
            name = frame_name(e["assetId"], i)
            (pix / name).write_bytes(data)
            files.append({"file": "pixel/" + name, "sha256": sha256_bytes(data)})
            outputs.append({"path": "art-source/f007/prototype/C/environment/%s/pixel/%s" % (family, name), "sha256": sha256_bytes(data)})
        row = {
            "assetId": e["assetId"],
            "key": e["key"],
            "look": "F007-C",
            "canvas": list(size),
            "pivot": [round(e["pivot"][0], 6), round(e["pivot"][1], 6)],
            "pivotPx": pivot_px_from_top(e["pivot"], size),
            "ppu": PPU,
            "fps": e["fps"],
            "frames": files,
            "aliases": e["aliases"],
            "perspective": "isometric-2-1",
            "pipeline": "v2-prototype",
            "provenanceRef": "provenance.json",
            "route": "render-hd" if render else "scripted",
            "textureFormat": {"android": "ASTC_6x6", "windows": "BC7"} if render else {"android": "RGBA32", "windows": "RGBA32"},
        }
        if e["key"] in INFRA_PURPOSES:
            nums, purpose, trace = INFRA_PURPOSES[e["key"]]
            row["briefItems"] = nums
            row["purpose"] = purpose
            row["traceTest"] = "no: " + trace
        row.update(e["extra"])
        rows.append(row)

    manifest = {"schemaVersion": 1, "family": "f007-c-env-" + family, "entries": rows}
    write_lf(out / "manifest.json", json.dumps(manifest, indent=2, sort_keys=True) + "\n")

    from env_checks_c import run_checks  # noqa: PLC0415

    report = run_checks(family, out, regenerate=lambda: families()[family])
    write_lf(out / "check-report.json", json.dumps(report, indent=2, sort_keys=True) + "\n")

    previous = out / "provenance.json"
    reviewed = {}
    if previous.exists():
        old = json.loads(previous.read_text(encoding="utf-8"))
        if {o["path"]: o["sha256"] for o in old.get("outputs", [])} == {o["path"]: o["sha256"] for o in outputs}:
            reviewed = old.get("reviewedBy", {})

    base_sources = ["art-source/f007/prototype/C/environment/env_checks_c.py", "art-source/f007/prototype/C/environment/pipeline_c_environment.py", "tools/art-pipeline/art_pipeline/pixel_pass.py"]
    if render:
        info_file = RAW_DIR / "render-info.json"
        if not info_file.exists():  # no raw renders at hand: the committed record of the T628 render stays
            info = json.loads((out / "render-info.json").read_text(encoding="utf-8"))
            info.pop("note", None)
        else:
            info = json.loads(info_file.read_text(encoding="utf-8"))
        write_lf(out / "render-info.json", json.dumps({**info, "note": "the 1152 x 960 renders are not committed: they reproduce from env_render_c.py with the command in this file's parameters"}, indent=2, sort_keys=True) + "\n")
        base_sources += ["art-source/f007/prototype/C/environment/env_render_c.py", "art-source/f007/prototype/B/miner/miner_render.py", "tools/art-pipeline/art_pipeline/render_hd.py",
                         "art-source/f007/prototype/C/r1/r1_environment.py"]
    else:
        base_sources += ["art-source/f007/prototype/C/environment/env_draw_c.py", "art-source/f007/prototype/A/environment/env_draw.py", "art-source/f007/prototype/A/environment/palette-f007-a-env.json",
                         "art-source/f007/prototype/A/palette-f007-a.json"]
    sources = [{"path": rel, "sha256": sha256_file(REPO / rel)} for rel in base_sources]
    route = "render-hd" if render else "scripted"
    prov = {
        "artBibleVersion": "none (prototype brief)",
        "artDirectionBrief": {"path": BRIEF, "version": "C-brief 0.1 with the owner answers of checkpoint 1 (2026-11-29), T628 sections"},
        "assetId": "f007-c-env-" + family,
        "briefVersion": "F007-C prototype brief (T616) + World Bible v0.3 sections 9 to 13",
        "candidateSelection": "none: one deterministic render or drawing per piece, no candidates",
        "generatedTextures": [],
        "knownGaps": KNOWN_GAPS[family],
        "license": "authored: project-owned procedural model, materials and scripts, no third-party material",
        "look": "F007-C",
        "outputs": outputs,
        "parameters": {
            "canvases": {e["assetId"]: list(e["frames"][0].size) for e in entries},
            "density": "D96 (96 art px per world unit)",
            "purpose": GROUP_PURPOSE[family],
            "randomness": "none",
        },
        "pipeline": "v2-prototype",
        "pipelineRoute": route,
        "pixelPass": {
            "steps": (["crop the raw render to the canvas of the piece (fixed boxes in pipeline_c_environment.py CROPS, the origin of the render is the origin of the piece)",
                       "dilate the colour of transparent pixels within 2 px of content (alpha stays 0)", "no palette quantisation, no outline, no dither (brief section 4)"]
                      if render else ["scripted drawing or A resampling with a Lanczos filter on premultiplied alpha", "check: canvas and pivot, mood anchors, void floor, determinism (env_checks_c.py)"]),
        },
        "producedBy": "3D and Render Artist and Technical Artist, MAQA T628 (Claude Sonnet 5.5, Medium tier)",
        "reviewedBy": reviewed,
        "revision": 1,
        "rigVersion": {"version": "rig-v3" if render else "none: scripted route, no rig", "sha256": sha256_file(RIG) if render else "0" * 64},
        "route": route,
        "sources": sources,
        "textureFormat": {"android": "ASTC_6x6", "windows": "BC7"} if render else {"android": "RGBA32", "windows": "RGBA32"},
        "tools": [{"name": "art-source/f007/prototype/C/environment/" + ("env_render_c.py" if render else "env_draw_c.py"), "version": "t628-1"},
                  {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"}],
        "touchUp": [],
        "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on this route",
    }
    graded = [e["assetId"] for e in entries if r1.is_graded(e["assetId"])]
    if render and graded:
        # T655 (R1): the pieces below are graded after the T628 crop; the ungraded T628 outputs are the input copies in r1/environment-src
        prov["pixelPass"]["steps"].append("R1 grade (T655, r1_environment.py): tone-map the display luma onto the V2 warm ramp of the piece class (ore: lift the light band); alpha untouched, no palette quantisation")
        prov["r1Grade"] = {"task": "T655", "assets": graded, "function": "art-source/f007/prototype/C/r1/r1_environment.py",
                           "input": "art-source/f007/prototype/C/r1/environment-src (byte copies of the T628 outputs)", "reviewPending": not reviewed,
                           "reason": "owner pick of the R1 mockup (V2 colours for the ground, walls and pads), reviews/directions/C.md section 20"}
    if family == "floor":
        prov["parameters"]["purposeLines"] = {"f007-c-env-site-patch-t1": "Reinforced hardstanding for the depot approach (finish tier 1): a framed steel-rimmed pad laid on the deck grid, no run enters or leaves it"}
    if render:
        prov["renderPasses"] = ["beauty"]
        prov["tools"].insert(0, {"name": "Blender", "version": info["tools"]["blender"]["version"], "hash": info["tools"]["blender"]["hash"], "addons": []})
        prov["parameters"]["render"] = {k: v for k, v in info["parameters"].items() if k not in ("parts",)}
    missing = [m for m in missing_provenance_fields(prov, route, for_manifest=True) if not m.startswith("reviewedBy")]
    problems = v2_provenance_problems(prov, for_manifest=True) if render else []
    if missing or problems:
        raise SystemExit("provenance of %s misses %s %s" % (family, missing, problems))
    write_lf(previous, json.dumps(prov, indent=2, sort_keys=True) + "\n")
    bad = [k for k, v in report["checks"].items() if not v["passed"]]
    print("%s: %d entries, %d files, checks %s" % (family, len(rows), len(outputs), "FAILED " + ",".join(bad) if bad else "ok"))
    return 1 if bad else 0


def main(argv) -> int:
    global RAW_DIR
    args = argv[1:]
    if "--raw" in args:
        i = args.index("--raw")
        RAW_DIR = Path(args[i + 1]).resolve()
        del args[i:i + 2]
    names = args or FAMILIES
    status = 0
    for name in names:
        if name not in FAMILIES:
            raise SystemExit("unknown family " + name)
        status |= build(name)
    return status


if __name__ == "__main__":
    raise SystemExit(main(sys.argv))
