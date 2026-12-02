"""F007 direction A, T619 driver: scripted environment, foundation, accent, effect and deposit art for the real world.

Run from the repository root:

  uv run --frozen --offline --project tools/art-pipeline python art-source/f007/prototype/A/environment/pipeline_a_environment.py [family ...]

Every sprite is drawn by env_draw.py from the A palette plus the environment palette extension (palette-f007-a-env.json), with hard pixels only and no random numbers (a
coordinate hash gives the speckle). Route "scripted". Per family the driver writes pixel/*.png, manifest.json, provenance.json and check-report.json under
art-source/f007/prototype/A/environment/<family>/. `reviewedBy` stays empty until the independent Art Director review (its own commit); it is carried over only while every output hash
is unchanged.
"""
from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
A_DIR = HERE.parent
REPO = HERE.parents[4]
sys.path.insert(0, str(REPO / "tools" / "art-pipeline"))
sys.path.insert(0, str(HERE))

from PIL import Image  # noqa: E402

import env_draw as ed  # noqa: E402
from art_pipeline.pixel_pass import png_bytes  # noqa: E402
from art_pipeline.provenance import missing_provenance_fields  # noqa: E402

BRIEF = "specs/007-stylized-industrial-visual-reboot/reviews/directions/A.md"
PPU = 48
FPS_MACHINE = 8
SLOT_PIVOT = (0.5, 30 / 128)  # (80, 30) of 160 x 128, the machine pivot at D48
PALETTE_IDS = {"id": "f007-a-prototype-palette", "version": "0.1.0"}

#: purpose lines of the cosmetic infrastructure (brief section 8; every row answers the trace test with "no")
INFRA_PURPOSES = {
    "F007-A-ENV-KERB-FRONT": ("1, 7", "Marks the edge of the working deck and holds the plating; the guard rail posts stand on it", "runs along the boundary only"),
    "F007-A-ENV-KERB-SIDE": ("1", "Marks the side edge of the working deck", "runs along the boundary only"),
    "F007-A-ENV-KERB-BACK": ("1", "Marks the back edge of the deck while no wall stands", "runs along the boundary only"),
    "F007-A-ENV-WALL-BACK": ("4", "The yard wall that bounds the site", "boundary, ends at the corners"),
    "F007-A-ENV-WALL-SIDE": ("4", "The yard wall on a side of the site", "boundary, ends at the corners"),
    "F007-A-ENV-BUTTRESS": ("4", "Braces the yard wall (a pilaster that rises above the coping)", "part of the wall"),
    "F007-A-ENV-CONDUIT": ("3", "Carries site utilities along the yard wall", "wall-mounted, never meets two machines"),
    "F007-A-ENV-WALKWAY": ("6", "Gives the crew access along the yard wall", "mounted on the wall"),
    "F007-A-ENV-TANK": ("5", "Stores process water for the whole site", "stands on ground at the boundary, ends at ground"),
    "F007-A-ENV-RAIL": ("7", "Keeps the crew off the deck edge", "posts on the deck rim, boundary only"),
    "F007-A-ENV-DRAIN": ("8", "Takes rain and wash-down water off the deck", "in the ground along the boundary, ends at a grate"),
    "F007-A-ENV-CONTAINERS": ("12", "Stores site spares", "sits on the ground at the boundary"),
    "F007-A-ENV-GANTRY-UPRIGHT": ("9", "Carries the overhead frame above the yard", "frame structure on the boundary ground"),
    "F007-A-ENV-GANTRY-TRUSS": ("9", "Spans between the uprights", "frame structure, no run touches a machine"),
    "F007-A-ENV-GANTRY-LAMP": ("10", "Lights the back of the yard and the wall from above the wall (baked ramp, no light source)", "a lamp is not a run"),
}


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def sha256_file(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def write_lf(path: Path, text: str) -> None:
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(text)


# entry: (assetId, key, frames [Image], fps, pivot (nx, ny from the bottom-left), aliases, extra)
def _e(asset, key, frames, fps=1, pivot=(0.5, 0.5), aliases=(), **extra):
    if isinstance(frames, Image.Image):
        frames = [frames]
    return {"assetId": asset, "key": key, "frames": list(frames), "fps": fps, "pivot": pivot, "aliases": list(aliases), "extra": extra}


def families() -> dict:
    d = ed
    fam = {}
    fam["floor"] = [
        _e("f007-a-env-floor", "F007-A-ENV-FLOOR", d.floor_field(), role="deck field tile, one lattice cell"),
        _e("f007-a-env-ground", "F007-A-ENV-GROUND", d.ground(), role="ground tile beyond the deck"),
        _e("f007-a-env-site-patch-t1", "F007-A-ENV-SITE-PATCH-T1", d.site_patch_t1(), role="finish tier 1 site patch, one cell"),
    ]
    fam["boundary"] = [
        _e("f007-a-env-kerb-front", "F007-A-ENV-KERB-FRONT", d.kerb_front(), pivot=(0.5, 1.0)),
        _e("f007-a-env-kerb-side", "F007-A-ENV-KERB-SIDE", d.kerb_side(), pivot=(0.5, 0.5)),
        _e("f007-a-env-kerb-back", "F007-A-ENV-KERB-BACK", d.kerb_back(), pivot=(0.5, 0.0)),
        _e("f007-a-env-wall-back", "F007-A-ENV-WALL-BACK", d.wall_back(), pivot=(0.5, 0.0)),
        _e("f007-a-env-wall-side", "F007-A-ENV-WALL-SIDE", d.wall_side(), pivot=(0.5, 0.5)),
        _e("f007-a-env-buttress", "F007-A-ENV-BUTTRESS", d.buttress(), pivot=(0.5, 0.0)),
        _e("f007-a-env-gantry-upright", "F007-A-ENV-GANTRY-UPRIGHT", d.gantry_upright(), pivot=(0.5, 0.0)),
        _e("f007-a-env-gantry-truss", "F007-A-ENV-GANTRY-TRUSS", d.gantry_truss(), pivot=(0.5, 0.5)),
        _e("f007-a-env-gantry-lamp", "F007-A-ENV-GANTRY-LAMP", d.gantry_lamp(), pivot=(0.5, 1.0)),
    ]
    fam["infra"] = [
        _e("f007-a-env-conduit", "F007-A-ENV-CONDUIT", d.infra_conduit(), pivot=(0.5, 0.5)),
        _e("f007-a-env-tank", "F007-A-ENV-TANK", d.infra_tank(), pivot=(0.5, 0.0)),
        _e("f007-a-env-walkway", "F007-A-ENV-WALKWAY", d.infra_walkway(), pivot=(0.5, 0.5)),
        _e("f007-a-env-rail", "F007-A-ENV-RAIL", d.infra_rail(), pivot=(0.5, 0.5)),
        _e("f007-a-env-drain", "F007-A-ENV-DRAIN", d.infra_drain(), pivot=(0.5, 0.5)),
        _e("f007-a-env-containers", "F007-A-ENV-CONTAINERS", d.infra_containers(), pivot=(0.5, 0.0)),
    ]
    fam["background"] = [
        _e("f007-a-env-sky-zenith", "F007-A-ENV-SKY-ZENITH", d.sky_zenith(), pivot=(0.5, 0.5)),
        _e("f007-a-env-sky-band", "F007-A-ENV-SKY-BAND", d.sky_band(), pivot=(0.5, 0.0)),
        _e("f007-a-env-silhouette", "F007-A-ENV-SILHOUETTE", d.silhouette(), pivot=(0.5, 0.0)),
    ]
    fam["slots"] = [
        _e("f007-a-slot-empty", "F003-SLOT-EMPTY", d.foundation_empty(), pivot=SLOT_PIVOT),
        _e("f007-a-slot-occupied", "F003-SLOT-OCCUPIED-BASE", d.foundation_occupied(), pivot=SLOT_PIVOT),
        _e("f007-a-slot-locked", "F003-SLOT-LOCKED-L2", d.foundation_locked(), pivot=SLOT_PIVOT,
           aliases=["F003-SLOT-LOCKED-L3", "F003-SLOT-LOCKED-L4", "F003-SLOT-LOCKED-L5"]),
        _e("f007-a-slot-selected", "F003-SLOT-SELECTED-FRAME", d.selection_frame(), pivot=SLOT_PIVOT),
    ] + [
        _e("f007-a-label-lock-l%d" % n, "F004-LABEL-LOCK-L%d" % n, d.lock_label(n), pivot=SLOT_PIVOT) for n in (2, 3, 4, 5)
    ]
    for machine in ("miner", "smelter", "press", "assembler"):
        fam["accent-" + machine] = [
            _e("f007-a-accent-" + machine, "F004-ACCENT-" + machine.upper(), d.accent_frames(machine), fps=FPS_MACHINE, pivot=SLOT_PIVOT,
               role="process effect of the " + machine + ", drawn on the machine's own clock only while it runs"),
        ]
    chip_pivot = (0.5, 24 / 68)
    fam["fx"] = [
        _e("f007-a-fx-pop", "F006-FX-COMPLETION-POP", d.fx_pop_frames(), fps=12, role="completion effect"),
        _e("f007-a-fx-glint", "F006-FX-UPGRADE-GLINT", d.fx_glint_frames(), fps=12),
        _e("f007-a-fx-spark", "F006-FX-SPARK", d.fx_spark_frames(), fps=8),
        _e("f007-a-fx-steam", "F006-FX-STEAM", d.fx_steam_frames(), fps=8, pivot=(0.5, 0.0)),
        _e("f007-a-fx-dust", "F006-FX-BUILD-DUST", d.fx_dust_frames(), fps=12),
        _e("f007-a-fx-highlight", "F006-FX-COMPLETION-HIGHLIGHT", d.fx_highlight()),
        _e("f007-a-fx-vein-chip", "F006-FX-VEIN-CHIP", d.vein_chip_frames(), fps=8, pivot=chip_pivot),
        _e("f007-a-deposit-s1", "F006-DEPOSIT-REST-S1", d.deposit(0), pivot=chip_pivot),
        _e("f007-a-deposit-s2", "F006-DEPOSIT-REST-S2", d.deposit(1), pivot=chip_pivot),
        _e("f007-a-deposit-s3", "F006-DEPOSIT-REST-S3", d.deposit(2), pivot=chip_pivot),
        _e("f007-a-deposit-highlight", "F006-DEPOSIT-HIGHLIGHT", d.deposit_highlight(), pivot=chip_pivot),
    ]
    return fam


FAMILIES = ["floor", "boundary", "infra", "background", "slots", "accent-miner", "accent-smelter", "accent-press", "accent-assembler", "fx"]
GROUP_PURPOSE = {
    "floor": "floors and the finish tier 1 site patch",
    "boundary": "foundation boundary: kerbs, yard walls, buttress, gantry (stage 3)",
    "infra": "cosmetic infrastructure with purpose lines",
    "background": "sky and far silhouette",
    "slots": "foundations (slot plates), selection frame and lock labels",
    "fx": "completion, upgrade, spark, steam, build dust, highlight, vein chip and deposit art",
}


def frame_name(asset: str, i: int) -> str:
    return "%s_%02d.png" % (asset, i)


def pivot_px_from_top(pivot, size):
    return [round(pivot[0] * size[0]), round(size[1] - pivot[1] * size[1])]


def build(family: str) -> int:
    entries = families()[family]
    out = HERE / family
    pix = out / "pixel"
    pix.mkdir(parents=True, exist_ok=True)
    for old in pix.glob("*.png"):
        old.unlink()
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
            outputs.append({"path": "art-source/f007/prototype/A/environment/%s/pixel/%s" % (family, name), "sha256": sha256_bytes(data)})
        row = {
            "assetId": e["assetId"],
            "key": e["key"],
            "look": "F007-A",
            "canvas": list(size),
            "pivot": [round(e["pivot"][0], 6), round(e["pivot"][1], 6)],
            "pivotPx": pivot_px_from_top(e["pivot"], size),
            "ppu": PPU,
            "fps": e["fps"],
            "frames": files,
            "aliases": e["aliases"],
            "palette": PALETTE_IDS,
            "perspective": "isometric-2-1",
            "pipeline": "v2-prototype",
            "provenanceRef": "provenance.json",
            "route": "scripted",
            "textureFormat": {"android": "RGBA32", "windows": "RGBA32"},
        }
        if e["key"] in INFRA_PURPOSES:
            nums, purpose, trace = INFRA_PURPOSES[e["key"]]
            row["briefItems"] = nums
            row["purpose"] = purpose
            row["traceTest"] = "no: " + trace
        row.update(e["extra"])
        rows.append(row)

    manifest = {"schemaVersion": 1, "family": "f007-a-env-" + family, "entries": rows}
    write_lf(out / "manifest.json", json.dumps(manifest, indent=2, sort_keys=True) + "\n")

    from env_checks import run_checks  # noqa: PLC0415

    report = run_checks(family, out, regenerate=lambda: families()[family])
    write_lf(out / "check-report.json", json.dumps(report, indent=2, sort_keys=True) + "\n")

    previous = out / "provenance.json"
    reviewed = {}
    if previous.exists():
        old = json.loads(previous.read_text(encoding="utf-8"))
        if {o["path"]: o["sha256"] for o in old.get("outputs", [])} == {o["path"]: o["sha256"] for o in outputs}:
            reviewed = old.get("reviewedBy", {})
    sources = []
    for rel in ("art-source/f007/prototype/A/environment/env_draw.py", "art-source/f007/prototype/A/environment/env_checks.py",
                "art-source/f007/prototype/A/environment/pipeline_a_environment.py", "art-source/f007/prototype/A/environment/palette-f007-a-env.json",
                "art-source/f007/prototype/A/palette-f007-a.json", "tools/art-pipeline/art_pipeline/pixel_pass.py"):
        sources.append({"path": rel, "sha256": sha256_file(REPO / rel)})
    prov = {
        "artBibleVersion": "none (prototype brief)",
        "artDirectionBrief": {"path": BRIEF, "version": "T616 brief with the owner answers of checkpoint 1 (2026-11-29, section 14.1), T619 sections 8 to 11"},
        "assetId": "f007-a-env-" + family,
        "briefVersion": "F007-A prototype brief (T616) + World Bible v0.3 sections 9 to 13",
        "candidateSelection": "none: one deterministic scripted drawing, no candidates, no seed",
        "generatedTextures": [],
        "knownGaps": KNOWN_GAPS[family],
        "license": "authored: project-owned scripted drawing, no third-party material",
        "look": "F007-A",
        "outputs": outputs,
        "parameters": {
            "canvases": {e["assetId"]: list(e["frames"][0].size) for e in entries},
            "density": "D48 (48 art px per world unit)",
            "purpose": GROUP_PURPOSE.get(family, "process effect on the machine's own clock"),
            "randomness": "none (coordinate hash for speckle)",
        },
        "pipeline": "v2-prototype",
        "pipelineRoute": "scripted",
        "pixelPass": {
            "paletteId": PALETTE_IDS["id"],
            "paletteVersion": PALETTE_IDS["version"],
            "steps": [
                "hard-pixel drawing with palette entries only (A palette plus palette-f007-a-env.json); no anti-aliasing, alpha is 0 or 255",
                "check: palette membership, alpha, canvas and pivot, mood anchors, infrastructure without lit tones, determinism (env_checks.py)",
            ],
        },
        "producedBy": "Asset Artist (scripted route) and Technical Artist, MAQA T619 (Claude Sonnet 5.5, Medium tier)",
        "reviewedBy": reviewed,
        "revision": 1,
        "rigVersion": {"version": "none: scripted route, no rig", "sha256": "0" * 64},
        "route": "scripted",
        "sources": sources,
        "textureFormat": {"android": "RGBA32", "windows": "RGBA32"},
        "tools": [
            {"name": "art-source/f007/prototype/A/environment/env_draw.py", "version": "t619-1"},
            {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"},
        ],
        "touchUp": [],
        "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on the scripted route",
    }
    missing = [m for m in missing_provenance_fields(prov, "scripted", for_manifest=True) if not m.startswith("reviewedBy")]
    if missing:
        raise SystemExit("provenance of %s misses %s" % (family, missing))
    write_lf(previous, json.dumps(prov, indent=2, sort_keys=True) + "\n")
    bad = [k for k, v in report["checks"].items() if not v["passed"]]
    print("%s: %d entries, %d files, checks %s" % (family, len(rows), len(outputs), "FAILED " + ",".join(bad) if bad else "ok"))
    return 1 if bad else 0


KNOWN_GAPS = {
    "floor": ["The site patch of finish tier 1 is one cell; where it sits is decided by SiteEnvironmentPlan, not by the art.", "The floor and ground tiles have no per-cell variation: the period equals the lattice pitch."],
    "boundary": ["The gantry uprights are one sprite per upright, not a multi-row mesh (owner checkpoint 3, G3 applies to direction C).", "Wall AO is not drawn: the wall is a flat face plus coping."],
    "infra": ["The depot housing vents and ladder rail (brief item 11) belong to the depot art and are not drawn here.", "The trunk-lane tone pairing is not confirmed: the dense pitch draws no trunk (brief section 8)."],
    "background": ["The silhouette repeats after 384 px, with no parallax."],
    "slots": ["One locked plate serves L2 to L5 (aliases); only the label differs."],
    "accent-miner": ["Process effect only: dust at the bit, drawn on the machine clock while running."],
    "accent-smelter": ["Process effect only: the stack plume, drawn on the machine clock while running."],
    "accent-press": ["Process effect only: sparks at the strike, drawn on the machine clock while running."],
    "accent-assembler": ["Process effect only: a tool-tip spark, drawn on the machine clock while running."],
    "fx": ["BRANCH-PIP is not drawn: the dense pitch draws no trunk or branch."],
}


def main(argv) -> int:
    names = argv[1:] or FAMILIES
    status = 0
    for name in names:
        if name not in FAMILIES:
            raise SystemExit("unknown family " + name)
        status |= build(name)
    return status


if __name__ == "__main__":
    raise SystemExit(main(sys.argv))
