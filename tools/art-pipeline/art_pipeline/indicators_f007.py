"""T611 (F007): scripted plated indicator glyph family for the in-world machine state indicator (FR-027b, R10).

Six sprites on one plate family (AD-1): the five non-running machine states (waiting, missing input, storage full, paused, inactive)
adapted from the S3 = b shapes of Feature 004 (`cues._GLYPHS`, Art Bible 8.1), and the upgrade-available glyph. Every sprite is a
26 x 26 art px rounded-square plate (24 px inner plus the 1 px `ink_0` outline of the pixel pass) in the reserved cue colour of its
state, with the glyph in `ink_0` (UX-3: glyph against plate, luminance contrast at least 3:1 in every direction).

Pure functions of (palette, source): no randomness, no clock, no absolute paths, so a rerun is byte-identical. The size rules (UX-1) are
the plate size (a plated glyph of at least 24 pt at `n_min` on every class: 26 art px is 26.0 pt on the 2.0 px/pt classes and 29.7 pt on
the 2.625 px/pt classes) and the stroke rule (strokes of at least 2 art px, measured by `thin_fraction`).

Run `python -m art_pipeline.indicators_f007` from `tools/art-pipeline` (or `uv run --frozen --offline python -m art_pipeline.indicators_f007`)
to rewrite `art-source/f007/prototype/indicators/`.
"""
from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

from PIL import Image

from . import cues
from . import pixel_pass as pp
from .color import contrast_ratio, luma, simulate_cvd
from .palette import PALETTE_V1_PATH, Palette, load_palette

SCRIPT_VERSION = "t611-1"
ART_BIBLE = "F004-PAB v1.1.0 (shapes); F007 prototype brief placeholder"
BRIEF = "F007-T611 indicator glyph family (specs/007-stylized-industrial-visual-reboot/research.md R10)"
PPU = 24

INNER = 24                 # plate interior, art px
SIZE = INNER + 2           # with the 1 px outline added by `pixel_pass.add_outline`
INK_ID = cues.INK_ID
MIN_STROKE_PX = 2          # UX-1: strokes of at least 2 art px
MIN_CONTRAST = 3.0         # UX-3: glyph against plate
DIRECTIONS = ("normal", "grayscale", "protanopia", "deuteranopia", "tritanopia")

# F007 sprite key -> (state, plate fill colour id, glyph name, glyph scale about the plate centre). The five state rows keep the F004
# fills and glyph scales (Art Bible 8.1); the upgrade glyph is new and uses the green state cue.
SPECS = {
    "F007-IND-WAITING": ("waiting", "cue_info", "hourglass_sand", 1.0),
    "F007-IND-MISSING-INPUT": ("missing-input", "cue_alert", "arrow", 1.0),
    "F007-IND-STORAGE-FULL": ("storage-full", "cue_warn", "stack", 1.0),
    "F007-IND-PAUSED": ("paused", "cue_neutral", "pause", 0.62),
    "F007-IND-INACTIVE": ("inactive", "cue_dim", "ring_dash", 0.7),
    "F007-IND-UPGRADE": ("upgrade", "cue_ok", "arrow_up", 1.0),
}

# The state rows in `MachineVisualState` order (without running): the badge precedence stays the single source of state (FR-027).
STATE_KEYS = tuple(k for k in SPECS if not k.endswith("UPGRADE"))
UPGRADE_KEY = "F007-IND-UPGRADE"

_GLYPHS = dict(cues._GLYPHS)
# Upgrade: a solid up-arrow (head and stem), no tray line, so it is not the missing-input arrow turned around; the fill (green) and the
# direction separate the two, and the plate family is shared (AD-1).
_GLYPHS["arrow_up"] = cues._union(
    cues._tri((0.5, 0.08), (0.84, 0.50), (0.16, 0.50)),
    cues._rect(0.38, 0.62, 0.46, 0.90),
)

SOURCE_FILES = ("cues.py", "indicators_f007.py")
DEFAULT_OUT = Path(__file__).resolve().parents[3] / "art-source" / "f007" / "prototype" / "indicators"


def asset_id(key: str) -> str:
    return key.lower()


def glyph_mask(key: str) -> list[list[bool]]:
    """The ink glyph alone on the INNER x INNER plate interior (True where the glyph is drawn)."""
    _state, _fill, glyph, scale = SPECS[key]
    return cues._sample(INNER, cues._scaled(_GLYPHS[glyph], scale))


def plate_mask() -> list[list[bool]]:
    return cues._sample(INNER, cues._BADGE_PLATE)


def raw_sprite(key: str, palette: Palette) -> Image.Image:
    _state, fill_id, _glyph, _scale = SPECS[key]
    return cues._paint(INNER, plate_mask(), glyph_mask(key), palette.rgb(fill_id), palette.rgb(INK_ID))


def build_sprite(key: str, palette: Palette) -> Image.Image:
    """The finished 26 x 26 RGBA sprite: plate, glyph, 1 px `ink_0` outline."""
    return pp.add_outline(raw_sprite(key, palette), palette.rgb(INK_ID))


def build_all(palette: Palette) -> dict[str, Image.Image]:
    return {key: build_sprite(key, palette) for key in SPECS}


# --- measurements -------------------------------------------------------------------------------------------------------

def thin_fraction(mask: list[list[bool]], width: int = MIN_STROKE_PX) -> float:
    """The share of glyph pixels that no fully drawn `width` x `width` block covers: pixels of a stroke thinner than `width`
    (the sharp tip of a triangle counts as thin, so a pure geometric tip raises the share a little; the test bounds it)."""
    h, w = len(mask), len(mask[0])
    covered = [[False] * w for _ in range(h)]
    for y in range(h - width + 1):
        for x in range(w - width + 1):
            if all(mask[y + dy][x + dx] for dy in range(width) for dx in range(width)):
                for dy in range(width):
                    for dx in range(width):
                        covered[y + dy][x + dx] = True
    total = sum(1 for row in mask for v in row if v)
    thin = sum(1 for y in range(h) for x in range(w) if mask[y][x] and not covered[y][x])
    return thin / total if total else 0.0


def ink_bbox(mask: list[list[bool]]) -> tuple[int, int, int, int]:
    xs = [x for row in mask for x, v in enumerate(row) if v]
    ys = [y for y, row in enumerate(mask) for v in row if v]
    return (min(xs), min(ys), max(xs) + 1, max(ys) + 1)


def _direction(rgb, direction: str):
    if direction == "normal":
        return rgb
    if direction == "grayscale":
        g = luma(rgb)
        return (g, g, g)
    return simulate_cvd(rgb, direction)


def contrast_in_direction(key: str, palette: Palette, direction: str) -> float:
    """WCAG contrast of the ink glyph against the plate fill, after the direction's colour transform (UX-3 'per direction')."""
    fill = palette.rgb(SPECS[key][1])
    ink = palette.rgb(INK_ID)
    return contrast_ratio(_direction(ink, direction), _direction(fill, direction))


def contrast_report(palette: Palette) -> dict[str, dict[str, float]]:
    return {key: {d: round(contrast_in_direction(key, palette, d), 3) for d in DIRECTIONS} for key in SPECS}


# --- provenance, manifest, output ----------------------------------------------------------------------------------------

def source_hashes() -> dict[str, str]:
    base = Path(__file__).resolve().parent
    out = {}
    for name in SOURCE_FILES:
        text = (base / name).read_text(encoding="utf-8").replace("\r\n", "\n")
        out[name] = hashlib.sha256(text.encode("utf-8")).hexdigest()
    return out


def _png_bytes(img: Image.Image) -> bytes:
    import io
    buf = io.BytesIO()
    img.save(buf, format="PNG", optimize=False)
    return buf.getvalue()


def _provenance(key: str, palette: Palette, png: bytes, relpath: str) -> dict:
    state, fill, glyph, scale = SPECS[key]
    return {
        "assetId": asset_id(key),
        "revision": 1,
        "route": "scripted",
        "sources": [{"path": "tools/art-pipeline/art_pipeline/%s" % n, "sha256": h} for n, h in sorted(source_hashes().items())],
        "tools": [{"name": "art_pipeline.indicators_f007", "version": SCRIPT_VERSION},
                  {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"},
                  {"name": "Python", "version": ">=3.12,<3.14"}],
        "parameters": {"key": key, "state": state, "fill": fill, "glyph": glyph, "glyphScale": scale, "innerPx": INNER,
                       "sizePx": SIZE, "plate": "rounded square, radius 0.22 (the S3 = b plate)", "ppu": PPU, "seed": None,
                       "randomness": "none", "scriptVersion": SCRIPT_VERSION},
        "touchUp": [],
        "pixelPass": {"steps": ["scripted drawing (unit-square predicates)", "add_outline(ink_0)"],
                      "paletteId": palette.palette_id, "paletteVersion": palette.version},
        "outputs": [{"path": relpath, "sha256": hashlib.sha256(png).hexdigest()}],
        "license": "authored: project-owned scripted drawing, no third-party material",
        "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on the scripted route",
        "producedBy": "Asset Artist (scripted route), MAQA T611",
        "reviewedBy": {},
        "candidateSelection": "none: a single deterministic render, no candidates, no seed",
        "artBibleVersion": ART_BIBLE,
        "briefVersion": BRIEF,
    }


def build_outputs(palette: Palette | None = None) -> dict[str, bytes]:
    """Every output file of the family as {path relative to the family directory: bytes}; a pure function of (palette, sources)."""
    palette = palette or load_palette(PALETTE_V1_PATH)
    files: dict[str, bytes] = {}
    manifest = []
    for key, img in build_all(palette).items():
        png = _png_bytes(img)
        rel = "%s/%s_00.png" % (asset_id(key), asset_id(key))
        files[rel] = png
        rec = _provenance(key, palette, png, "art-source/f007/prototype/indicators/" + rel)
        files["%s/provenance.json" % asset_id(key)] = (json.dumps(rec, indent=2, sort_keys=True) + "\n").encode("utf-8")
        state, fill, _g, _s = SPECS[key]
        manifest.append({"key": key, "assetId": asset_id(key), "state": state, "fill": fill, "file": rel, "widthPx": SIZE,
                         "heightPx": SIZE, "pivotPx": [SIZE // 2, SIZE // 2], "ppu": PPU})
    report = {"scriptVersion": SCRIPT_VERSION, "contrast": contrast_report(palette), "minContrast": MIN_CONTRAST,
              "minStrokePx": MIN_STROKE_PX,
              "thinFraction": {k: round(thin_fraction(glyph_mask(k)), 4) for k in SPECS}}
    files["manifest.json"] = (json.dumps({"family": "f007-indicators", "sprites": manifest}, indent=2, sort_keys=True) + "\n").encode("utf-8")
    files["check-report.json"] = (json.dumps(report, indent=2, sort_keys=True) + "\n").encode("utf-8")
    return files


def write_all(out_dir: Path | str = DEFAULT_OUT) -> list[str]:
    out = Path(out_dir)
    written = []
    for rel, data in sorted(build_outputs().items()):
        target = out / rel
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        written.append(rel)
    return written


if __name__ == "__main__":  # pragma: no cover
    destination = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_OUT
    for name in write_all(destination):
        print(name)
