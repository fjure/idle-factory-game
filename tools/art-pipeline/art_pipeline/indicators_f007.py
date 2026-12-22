"""T611, T656 (F007): scripted plated indicator glyph family for the in-world machine state indicator (FR-027b, R10).

Six sprites on one plate family (AD-1): the five non-running machine states (waiting, missing input, storage full, paused, inactive)
adapted from the S3 = b shapes of Feature 004 (`cues._GLYPHS`, Art Bible 8.1), and the upgrade-available glyph. Every sprite is a
26 x 26 art px rounded-square plate (24 px inner plus the 1 px `ink_0` outline of the pixel pass). The five state plates use the reserved
cue colour of their state with the glyph in `ink_0`; the upgrade chevron (R1, T656, brief 6.2) is a calm light chevron on the muted
`plate_0` plate (UX-3: glyph against plate, luminance contrast at least 3:1 in every direction, the chevron included). The storage-full
glyph (T656, decision condition 3) is a crate filled to the lid with no arrow, so it cannot be mistaken for the chevron.

Screen size (FR-029, decision condition 1): the manifest records the on-screen size of each sprite in points, 24 for every plate
(the chevron too: same size and glyph contrast as every plate, but a thin muted rim, so it stays calm; owner 2026-12-22). The engine holds that size fixed against zoom (`MachineIndicatorView`); the sprite art is authored once at 26 art px.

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

SCRIPT_VERSION = "f007-final-2"
ART_BIBLE = "F004-PAB v1.1.0 (shapes); F007 prototype brief placeholder"
BRIEF = ("F007-T611/T656 indicator glyph family (specs/007-stylized-industrial-visual-reboot/research.md R10; reviews/direction-brief.md 6.2; "
         "mockups/r1/README.md)")
PPU = 24

INNER = 24                 # plate interior, art px
SIZE = INNER + 2           # with the 1 px outline added by `pixel_pass.add_outline`
INK_ID = cues.INK_ID
MIN_STROKE_PX = 2          # UX-1: strokes of at least 2 art px
MIN_CONTRAST = 3.0         # UX-3: glyph against plate
TARGET_POINTS = 24.0       # FR-029, decision condition 1: the plated glyph is 24 pt on screen at every zoom and class
UPGRADE_SIZE_RATIO = 1.0   # the chevron plate is as large as a state plate: the 24 pt floor holds for it too (FR-029, final look)
RIM_PX = 1                 # the thin muted rim of the chevron plate inside the ink outline: it parts the plate from dark steel without shining (owner 2026-12-22: calmer)
RIM_ID = "plate_2"
DIRECTIONS = ("normal", "grayscale", "protanopia", "deuteranopia", "tritanopia")

# F007 sprite key -> (state, plate fill colour id, glyph name, glyph scale about the plate centre, glyph colour id). The five state rows keep the F004
# fills and glyph scales (Art Bible 8.1) except storage full, whose glyph is the new crate (T656); the upgrade chevron sits on the muted `plate_0`
# plate in the light `ui_text` colour (R1 mockup: "light on a muted plate"), so it is less saturated than every problem plate.
SPECS = {
    "F007-IND-WAITING": ("waiting", "cue_info", "hourglass_sand", 1.0, INK_ID),
    "F007-IND-MISSING-INPUT": ("missing-input", "cue_alert", "arrow", 1.0, INK_ID),
    "F007-IND-STORAGE-FULL": ("storage-full", "cue_warn", "crate", 1.0, INK_ID),
    "F007-IND-PAUSED": ("paused", "cue_neutral", "pause", 0.62, INK_ID),
    "F007-IND-INACTIVE": ("inactive", "cue_dim", "ring_dash", 0.7, INK_ID),
    "F007-IND-UPGRADE": ("upgrade", "plate_0", "chevron", 1.0, "ui_text"),
}

# The state rows in `MachineVisualState` order (without running): the badge precedence stays the single source of state (FR-027).
STATE_KEYS = tuple(k for k in SPECS if not k.endswith("UPGRADE"))
UPGRADE_KEY = "F007-IND-UPGRADE"
# The problem plates: a saturated plate wins attention (brief 6.2); the chevron plate must be calmer than both.
PROBLEM_KEYS = ("F007-IND-MISSING-INPUT", "F007-IND-STORAGE-FULL")


def _segment(p, q, width):
    """A round-capped stroke from p to q of the given width, as a unit-square predicate."""
    (x0, y0), (x1, y1) = p, q
    dx, dy = x1 - x0, y1 - y0
    length2 = dx * dx + dy * dy
    half2 = (width / 2.0) ** 2

    def inside(u, v):
        t = max(0.0, min(1.0, ((u - x0) * dx + (v - y0) * dy) / length2))
        return (u - (x0 + t * dx)) ** 2 + (v - (y0 + t * dy)) ** 2 <= half2
    return inside


_GLYPHS = dict(cues._GLYPHS)
# Storage full (T656, decision condition 3): a crate filled to the lid. A wide lid bar, a solid body with one slot, and no arrow of any kind, so
# it is not the upward chevron or the downward missing-input arrow in a different colour (finding b of the F007 trials).
_GLYPHS["crate"] = cues._union(
    cues._rect(0.14, 0.86, 0.16, 0.30),
    cues._minus(cues._rect(0.22, 0.78, 0.37, 0.86), cues._rect(0.40, 0.60, 0.46, 0.55)),
)
# Upgrade (T656): a calm open chevron (two 3 px strokes), not the solid arrow of the first family.
_GLYPHS["chevron"] = cues._union(
    _segment((0.20, 0.64), (0.50, 0.36), 0.13),
    _segment((0.50, 0.36), (0.80, 0.64), 0.13),
)

SOURCE_FILES = ("cues.py", "indicators_f007.py")
DEFAULT_OUT = Path(__file__).resolve().parents[3] / "art-source" / "f007" / "prototype" / "indicators"


def asset_id(key: str) -> str:
    return key.lower()


def glyph_mask(key: str) -> list[list[bool]]:
    """The ink glyph alone on the INNER x INNER plate interior (True where the glyph is drawn)."""
    _state, _fill, glyph, scale, _glyph_colour = SPECS[key]
    return cues._sample(INNER, cues._scaled(_GLYPHS[glyph], scale))


def plate_mask() -> list[list[bool]]:
    return cues._sample(INNER, cues._BADGE_PLATE)


def raw_sprite(key: str, palette: Palette) -> Image.Image:
    _state, fill_id, _glyph, _scale, glyph_colour_id = SPECS[key]
    return cues._paint(INNER, plate_mask(), glyph_mask(key), palette.rgb(fill_id), palette.rgb(glyph_colour_id))


def build_sprite(key: str, palette: Palette) -> Image.Image:
    """The finished 26 x 26 RGBA sprite: plate, glyph (in its glyph colour), 1 px `ink_0` outline."""
    sprite = raw_sprite(key, palette)
    if key == UPGRADE_KEY:
        _paint_rim(sprite, palette.rgb(RIM_ID))
    return pp.add_outline(sprite, palette.rgb(INK_ID))


def _paint_rim(sprite: Image.Image, colour) -> None:
    """Paints the outer `RIM_PX` rings of the plate in `colour`."""
    plate = plate_mask()
    solid = lambda x, y: 0 <= x < INNER and 0 <= y < INNER and plate[y][x]
    for y in range(INNER):
        for x in range(INNER):
            if plate[y][x] and not all(solid(x + dx, y + dy) for dy in range(-RIM_PX, RIM_PX + 1) for dx in range(-RIM_PX, RIM_PX + 1) if abs(dx) + abs(dy) <= RIM_PX):
                sprite.putpixel((x, y), tuple(colour) + (255,))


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
    glyph = palette.rgb(SPECS[key][4])
    return contrast_ratio(_direction(glyph, direction), _direction(fill, direction))


def saturation(rgb) -> float:
    """HSV saturation of a colour, 0 to 1."""
    high, low = max(rgb), min(rgb)
    return 0.0 if high == 0 else (high - low) / high


def screen_points(key: str) -> float:
    """The on-screen size of the plate in points that the engine holds fixed (FR-029): 24 for every plate."""
    return round(TARGET_POINTS * (UPGRADE_SIZE_RATIO if key == UPGRADE_KEY else 1.0), 2)


def glyph_iou(a: str, b: str) -> float:
    """Intersection over union of two glyph ink masks on the plate grid."""
    ma, mb = glyph_mask(a), glyph_mask(b)
    inter = sum(1 for y in range(INNER) for x in range(INNER) if ma[y][x] and mb[y][x])
    union = sum(1 for y in range(INNER) for x in range(INNER) if ma[y][x] or mb[y][x])
    return inter / union if union else 0.0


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
    state, fill, glyph, scale, glyph_colour = SPECS[key]
    return {
        "assetId": asset_id(key),
        "revision": 1,
        "route": "scripted",
        "sources": [{"path": "tools/art-pipeline/art_pipeline/%s" % n, "sha256": h} for n, h in sorted(source_hashes().items())],
        "tools": [{"name": "art_pipeline.indicators_f007", "version": SCRIPT_VERSION},
                  {"name": "Pillow", "version": "11.3.0 (pinned in tools/art-pipeline/pyproject.toml)"},
                  {"name": "Python", "version": ">=3.12,<3.14"}],
        "parameters": {"key": key, "state": state, "fill": fill, "glyph": glyph, "glyphColour": glyph_colour, "glyphScale": scale,
                       "screenPoints": screen_points(key), "innerPx": INNER,
                       "sizePx": SIZE, "plate": "rounded square, radius 0.22 (the S3 = b plate)", "ppu": PPU, "seed": None,
                       "randomness": "none", "scriptVersion": SCRIPT_VERSION},
        "touchUp": [],
        "pixelPass": {"steps": ["scripted drawing (unit-square predicates)", "add_outline(ink_0)"],
                      "paletteId": palette.palette_id, "paletteVersion": palette.version},
        "outputs": [{"path": relpath, "sha256": hashlib.sha256(png).hexdigest()}],
        "license": "authored: project-owned scripted drawing, no third-party material",
        "trainingDataNote": "not applicable: no generative model, LoRA or training data is used on the scripted route",
        "producedBy": "Asset Artist (scripted route), MAQA T611, T656",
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
        state, fill, _g, _s, glyph_colour = SPECS[key]
        manifest.append({"key": key, "assetId": asset_id(key), "state": state, "fill": fill, "glyphColour": glyph_colour, "file": rel,
                         "widthPx": SIZE, "heightPx": SIZE, "pivotPx": [SIZE // 2, SIZE // 2], "ppu": PPU, "screenPoints": screen_points(key)})
    report = {"scriptVersion": SCRIPT_VERSION, "contrast": contrast_report(palette), "minContrast": MIN_CONTRAST,
              "minStrokePx": MIN_STROKE_PX,
              "thinFraction": {k: round(thin_fraction(glyph_mask(k)), 4) for k in SPECS},
              "plateSaturation": {k: round(saturation(palette.rgb(SPECS[k][1])), 3) for k in SPECS},
              "storageFullVsUpgradeIou": round(glyph_iou("F007-IND-STORAGE-FULL", UPGRADE_KEY), 4)}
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
