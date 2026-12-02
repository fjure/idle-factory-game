"""Direction A pixel pass at density D48 (F007 T617; brief `reviews/directions/A.md` sections 2 to 4, 7, 9).

The F004 pixel pass (`pixel_pass.py`) is parameterised for D24, a 48-colour palette and a uniform `ink_0` outline. Direction A re-parameterises
it (contracts/art-pipeline-v2.md, `pixel` route): 160 x 128 canvas, the 96-colour prototype palette, 5 to 6 tone ramps, a SELECTIVE outline and a
limited ordered dither. This module holds those steps and the A-specific checks; the Miner driver is
`art-source/f007/prototype/A/miner/pipeline_miner.py`.

Steps, in this fixed order (deterministic, no randomness, no error diffusion):
  1. crop and reduce: the 512 px render is cropped around the projected origin (the one pivot) and reduced by 2 with a majority vote;
  2. quantise every opaque pixel to the A palette (exact, because the renderer emits palette colours);
  3. lamp falloff: baked amber glow steps around lit pixels (brief section 5, step 1);
  4. lit rim: a silhouette edge on the lit side (top, left) takes the lightest tone of its ramp instead of ink;
  5. selective outline: `ink_0` on the shadow side (right, bottom) only, and on all sides of a moving part.

The ordered dither of section 4 applies only to a static surface of at least 24 x 24 art px on a frame that does not animate. Every frame of a
machine loop animates and the Miner has no dither-eligible surface, so `ordered_dither` is provided for the environment families and is not
called for the Miner (recorded in its provenance).
"""
from __future__ import annotations

import math
from collections import Counter

from PIL import Image

from .checks import CheckResult
from .color import RGB, contrast_ratio, relative_luminance
from .palette import INK_GROUP, Palette
from .pixel_pass import ALPHA_CUTOFF, TRANSPARENT, nearest_palette_index

CANVAS = (160, 128)
#: The pivot in art px from the bottom-left: the F006 pivot (40, 15) at twice the density, a whole art pixel (rule P1).
PIVOT_FROM_BOTTOM = (80, 30)
PIVOT_TOPLEFT = (PIVOT_FROM_BOTTOM[0], CANVAS[1] - PIVOT_FROM_BOTTOM[1])
PIVOT_NORMALISED = (PIVOT_FROM_BOTTOM[0] / CANVAS[0], PIVOT_FROM_BOTTOM[1] / CANVAS[1])
SUPERSAMPLE = 2
PPU = 48
MAX_COLOURS_PER_SPRITE = 28          # brief section 3 (planning value)
INK_ID = "ink_0"

RAMPS = {
    "steel": ["steel_0", "steel_m0", "steel_1", "steel_m1", "steel_2", "steel_3"],
    "copper": ["copper_0", "copper_m0", "copper_1", "copper_m1", "copper_2", "copper_3"],
    # T618: the ramps of the Smelter (brick, 6 tones), the Assembler (teal enamel, 5) and the Depot (concrete, 5); brief section 3.
    "brick": ["brick_0", "brick_m0", "brick_1", "brick_m1", "brick_2", "brick_3"],
    "teal": ["teal_0", "teal_m0", "teal_m1", "teal_m2", "teal_1"],
    "concrete": ["conc_0", "conc_1", "conc_2", "conc_3", "conc_4"],
}
RIM_TONE = {"steel": "steel_3", "copper": "copper_3", "brick": "brick_3", "teal": "teal_1", "concrete": "conc_4"}
LIT_IDS = ("lit_0", "lit_1")
FALLOFF_IDS = ("amber_0", "amber_1", "amber_2")
#: Falloff radii in art px (Euclidean distance to the nearest lit pixel): one baked ramp step per ring.
FALLOFF_RADII = (1.5, 2.5, 3.5)
ALLOWED_GROUPS = {"machine", "ink", "ramp_steel", "ramp_copper", "amber_falloff"}
#: T618: the groups of the machines after the Miner. The Miner pass keeps `ALLOWED_GROUPS`, so its frames stay bit for bit what T617 reviewed.
EXTENDED_GROUPS = ALLOWED_GROUPS | {"ramp_brick", "ramp_teal", "ramp_concrete", "ramp_smoke"}

#: The marker keep-out of look A at D48 (brief section 9, T617): the boxes of the markers M1 and M2 of the F006 geometry, which the F007 look keeps
#: (`CueAnchors.KeepOutBox(1)` and `(2)`, in world units: x -0.6875..0.2708, y 0.9375..1.3958 above the footprint pivot), at 48 art px per unit.
#: Pixel box of the 160 x 128 canvas, inclusive bounds: columns 47..92, rows 31..52 (rows count from the top).
KEEPOUT_BOX = (47, 31, 92, 52)
#: The plated indicator (26 px plate at 24 px per unit) is centred at (+20, +12) F006 px right of and above the pivot; the shared upgrade glyph at (-18, +12), which look A moves (see UPGRADE_ANCHOR).
INDICATOR_ANCHOR = (PIVOT_TOPLEFT[0] + 40, PIVOT_TOPLEFT[1] - 24)
#: T618 (checkpoint 2, finding 3): the upgrade glyph of look A sits at the front of the footprint. Its centre is (-16, +14) art px from the pivot in canvas coordinates (x right, y DOWN from
#: the top-left, so 14 px below the pivot row), i.e. (-8, -7) F006 px with y up as CueAnchors counts. It
#: does not cover the boom (the shared F006-derived anchor (-36, +24) put its 52 px plate over the boom and the drill motor). The same offset applies to every A machine.
UPGRADE_ANCHOR = (PIVOT_TOPLEFT[0] - 16, PIVOT_TOPLEFT[1] + 14)
#: WB section 13 stage-legibility step for a lit edge against what lies behind it.
RIM_CONTRAST_MIN = 1.3


def family_of(rgb: RGB, palette: Palette) -> str | None:
    pid = palette.id_of(rgb)
    for name, ramp in RAMPS.items():
        if pid in ramp:
            return name
    return None


# --- 1. crop, reduce ---------------------------------------------------------------------------------------------

def crop_box(render_px: int, k: int = SUPERSAMPLE, canvas: tuple[int, int] = CANVAS,
             pivot_topleft: tuple[int, int] = PIVOT_TOPLEFT) -> tuple[int, int, int, int]:
    """The crop window of the render: the camera looks at the world origin, so the origin projects to the render centre and is the pivot."""
    cx = cy = render_px // 2
    left, top = cx - pivot_topleft[0] * k, cy - pivot_topleft[1] * k
    return (left, top, left + canvas[0] * k, top + canvas[1] * k)


def reduce_frame(beauty: Image.Image, moving: Image.Image, palette: Palette, k: int = SUPERSAMPLE,
                 groups: set | None = None, canvas: tuple[int, int] = CANVAS,
                 pivot_topleft: tuple[int, int] = PIVOT_TOPLEFT) -> tuple[Image.Image, set]:
    """Crop to the canvas and reduce by k: a pixel is opaque when at least half of its k x k block is, and takes the most frequent palette colour
    of the block (ties to the smallest RGB). Returns the RGBA frame and the set of (x, y) pixels that belong to a moving part."""
    box = crop_box(beauty.width, k, canvas, pivot_topleft)
    b = beauty.convert("RGBA").crop(box)
    m = moving.convert("RGBA").crop(box)
    rgbs = palette.rgbs(set(ALLOWED_GROUPS if groups is None else groups))      # a blended edge pixel never snaps to a floor, resource or UI tone
    cache: dict[RGB, RGB] = {}

    def mapped(rgb: RGB) -> RGB:
        if rgb not in cache:
            cache[rgb] = rgbs[nearest_palette_index(rgb, rgbs)]
        return cache[rgb]

    w, h = canvas
    out = Image.new("RGBA", (w, h), TRANSPARENT)
    bp, mp, op = b.load(), m.load(), out.load()
    moving_set = set()
    need = (k * k + 1) // 2
    for y in range(h):
        for x in range(w):
            counts: Counter = Counter()
            mcount = 0
            for yy in range(y * k, y * k + k):
                for xx in range(x * k, x * k + k):
                    p = bp[xx, yy]
                    if p[3] >= ALPHA_CUTOFF:
                        counts[mapped((p[0], p[1], p[2]))] += 1
                        if mp[xx, yy][3] >= ALPHA_CUTOFF:
                            mcount += 1
            if sum(counts.values()) >= need:
                colour = min(counts.items(), key=lambda kv: (-kv[1], kv[0]))[0]
                op[x, y] = colour + (255,)
                if mcount >= need:
                    moving_set.add((x, y))
    return out, moving_set


# --- 3. lamp falloff -----------------------------------------------------------------------------------------------

def lamp_falloff(img: Image.Image, palette: Palette) -> Image.Image:
    """Baked amber glow (brief section 5, step 1) that follows the faces: a breadth-first walk over adjacent opaque, non-ink pixels from the lit pixels
    (4-neighbour steps), at most 3 steps. Step 1 takes `amber_0`, step 2 `amber_1`, step 3 `amber_2`, so the warm lift lies on the hull, cab and bracket
    next to the lamp and does not jump across a gap as a circle would. The sprite is complete without any Light2D."""
    lit = {palette.rgb(i) for i in LIT_IDS}
    ink = {c.rgb for c in palette.colors_in(INK_GROUP)}
    w, h = img.size
    px = img.load()
    out = img.copy()
    op = out.load()
    rings = [palette.rgb(i) for i in FALLOFF_IDS]
    frontier = [(x, y) for y in range(h) for x in range(w) if px[x, y][3] and px[x, y][:3] in lit]
    seen = set(frontier)
    for ring in rings:
        nxt = []
        for x, y in frontier:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if (nx, ny) in seen or not (0 <= nx < w and 0 <= ny < h):
                    continue
                p = px[nx, ny]
                if p[3] != 255 or p[:3] in ink or p[:3] in lit:
                    continue
                seen.add((nx, ny))
                op[nx, ny] = ring + (255,)
                nxt.append((nx, ny))
        frontier = nxt
    return out


# --- 4. lit rim and 5. selective outline ------------------------------------------------------------------------------

def lit_rim(img: Image.Image, moving: set, palette: Palette) -> Image.Image:
    """A silhouette edge on the lit side (the pixel above or to the left is transparent) takes the lightest tone of its ramp: the edge differs
    from what lies behind it by a value step instead of ink (brief section 4). A moving part keeps ink instead (see `selective_outline`)."""
    w, h = img.size
    px = img.load()
    out = img.copy()
    op = out.load()
    for y in range(h):
        for x in range(w):
            if px[x, y][3] != 255 or (x, y) in moving:
                continue
            fam = family_of(px[x, y][:3], palette)
            if fam is None:
                continue
            left_open = x == 0 or px[x - 1, y][3] == 0
            up_open = y == 0 or px[x, y - 1][3] == 0
            if left_open or up_open:
                op[x, y] = palette.rgb(RIM_TONE[fam]) + (255,)
    return out


def selective_outline(img: Image.Image, moving: set, palette: Palette) -> Image.Image:
    """`ink_0` is drawn outside the silhouette on the shadow side only: a transparent pixel whose left or upper neighbour is opaque becomes ink.
    A moving part keeps ink on all sides (a transparent pixel next to a moving pixel becomes ink), and where a moving part overlaps the body its
    edge pixels become ink, so the part is not lost against the body while it moves."""
    ink = palette.rgb(INK_ID) + (255,)
    w, h = img.size
    px = img.load()
    out = img.copy()
    op = out.load()

    def opaque(x: int, y: int) -> bool:
        return 0 <= x < w and 0 <= y < h and px[x, y][3] == 255

    for y in range(h):
        for x in range(w):
            if px[x, y][3]:
                continue
            shadow = opaque(x - 1, y) or opaque(x, y - 1)
            around_moving = any((x + dx, y + dy) in moving for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if shadow or around_moving:
                op[x, y] = ink
    for (x, y) in moving:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if opaque(nx, ny) and (nx, ny) not in moving:
                op[x, y] = ink
                break
    return out


def run_pass(beauty: Image.Image, moving_mask: Image.Image, palette: Palette, groups: set | None = None,
             canvas: tuple[int, int] = CANVAS, pivot_topleft: tuple[int, int] = PIVOT_TOPLEFT) -> tuple[Image.Image, set]:
    """The A pass for one frame. Returns the finished frame and the moving-part pixel set (before outlining). `groups`, `canvas` and
    `pivot_topleft` default to the Miner's (T617); the later machines pass `EXTENDED_GROUPS`, and the Depot its own canvas."""
    frame, moving = reduce_frame(beauty, moving_mask, palette, SUPERSAMPLE, groups, canvas, pivot_topleft)
    frame = lamp_falloff(frame, palette)
    frame = lit_rim(frame, moving, palette)
    frame = selective_outline(frame, moving, palette)
    return frame, moving


# --- limited ordered dither (not used by the Miner, see the module docstring) ---------------------------------------

BAYER2 = ((0, 2), (3, 1))


def ordered_dither(img: Image.Image, region: tuple[int, int, int, int], dark: RGB, light: RGB, level: int) -> Image.Image:
    """Fixed 2 x 2 Bayer pattern in sprite space over `region` (left, top, right, bottom, exclusive), blending the two ADJACENT tones `dark` and
    `light` of one ramp. `level` 0..4 is the number of light cells per 2 x 2 block. The pattern is anchored to the sprite, so it does not swim."""
    out = img.copy()
    px = out.load()
    left, top, right, bottom = region
    if (right - left) < 24 or (bottom - top) < 24:
        raise ValueError("ordered dither needs a flat area of at least 24 x 24 art px")
    for y in range(top, bottom):
        for x in range(left, right):
            if px[x, y][3] == 255 and px[x, y][:3] in (dark, light):
                px[x, y] = (light if BAYER2[y % 2][x % 2] < level else dark) + (255,)
    return out


# --- checks ------------------------------------------------------------------------------------------------------------

def _boundary_flags(px, w: int, h: int, x: int, y: int):
    """(right_open, down_open, left_open, up_open) of an opaque pixel, counting the canvas edge as open."""
    def o(xx, yy):
        return not (0 <= xx < w and 0 <= yy < h) or px[xx, yy][3] == 0
    return o(x + 1, y), o(x, y + 1), o(x - 1, y), o(x, y - 1)


def check_selective_outline(frames: list[Image.Image], moving_sets: list[set], palette: Palette,
                            floor_rgbs: list[RGB]) -> CheckResult:
    """Selective outline (brief section 4):
    (a) every silhouette edge on the shadow side (open to the right or below) is `ink_0`;
    (b) a lit-side edge (open above or to the left only) is not ink unless it belongs to a moving part, and a non-moving ramp pixel there carries
        the lightest tone of its ramp, which reaches the 1.3:1 step over every `floor_rgbs` tone (WB section 13);
    (c) the outline is selective, not uniform: some lit-side edge pixels exist and carry no ink;
    (d) nothing touches the canvas edge (a clipped outline would be a missing outline)."""
    ink = palette.rgb(INK_ID)
    bad = []
    lit_edge_total = 0
    worst_rim = None
    w, h = frames[0].size
    for i, (f, moving) in enumerate(zip(frames, moving_sets)):
        px = f.load()
        problems = {"shadowEdgeNotInk": 0, "litEdgeInk": 0, "litEdgeNotRim": 0, "touchesCanvasEdge": 0}
        for y in range(h):
            for x in range(w):
                p = px[x, y]
                if p[3] != 255:
                    continue
                if x in (0, w - 1) or y in (0, h - 1):
                    problems["touchesCanvasEdge"] += 1
                right, down, left, up = _boundary_flags(px, w, h, x, y)
                if (right or down) and p[:3] != ink:
                    problems["shadowEdgeNotInk"] += 1
                elif (left or up) and not (right or down):
                    if p[:3] == ink:
                        if (x, y) not in moving and not any((x + dx, y + dy) in moving for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                            problems["litEdgeInk"] += 1
                    elif (x, y) not in moving:
                        lit_edge_total += 1
                        fam = family_of(p[:3], palette)
                        if fam is not None:
                            if p[:3] != palette.rgb(RIM_TONE[fam]):
                                problems["litEdgeNotRim"] += 1
                            for fr in floor_rgbs:
                                r = contrast_ratio(p[:3], fr)
                                worst_rim = r if worst_rim is None else min(worst_rim, r)
        if any(problems.values()):
            bad.append({"frame": i, **problems})
    rim_ok = worst_rim is None or worst_rim >= RIM_CONTRAST_MIN
    selective = lit_edge_total > 0
    return CheckResult("selective_outline", not bad and rim_ok and selective, {
        "badFrames": bad, "litEdgePixels": lit_edge_total, "worstRimContrast": None if worst_rim is None else round(worst_rim, 3),
        "rimContrastMin": RIM_CONTRAST_MIN})


def check_palette_a(frames: list[Image.Image], palette: Palette, max_per_sprite: int = MAX_COLOURS_PER_SPRITE,
                    groups: set | None = None) -> CheckResult:
    """Every opaque pixel is an A palette colour from an allowed group (no state-cue or resource tone in a material), at most 28 colours per sprite."""
    from .checks import check_palette
    base = check_palette(frames, palette, allowed_groups=set(ALLOWED_GROUPS if groups is None else groups))
    per_sprite = []
    for i, f in enumerate(frames):
        used = {p[:3] for p in f.getdata() if p[3]}
        per_sprite.append(len(used))
    ok = base.passed and max(per_sprite) <= max_per_sprite and len(palette.colors) <= palette.cap
    return CheckResult("palette_a", ok, {**base.details, "coloursPerSprite": per_sprite, "perSpriteLimit": max_per_sprite,
                                          "paletteColours": len(palette.colors), "paletteCap": palette.cap})


def check_pivot_a(frames: list[Image.Image], entry: dict) -> CheckResult:
    """The pivot is the F006 pivot at D48, a whole art pixel, identical for every frame."""
    cw, ch = entry["canvas"]
    px, py = entry["pivot"][0] * cw, entry["pivot"][1] * ch
    integral = abs(px - round(px)) < 1e-3 and abs(py - round(py)) < 1e-3
    expected = tuple(round(v, 6) for v in PIVOT_NORMALISED)
    same = tuple(round(v, 6) for v in entry["pivot"]) == expected
    return CheckResult("pivot", integral and same and tuple(entry["canvas"]) == CANVAS,
                       {"pivotPx": [round(px, 4), round(py, 4)], "expectedNormalised": list(expected), "integral": integral})


def check_keepout_a(frames: list[Image.Image], box: tuple[int, int, int, int] = KEEPOUT_BOX) -> CheckResult:
    """No opaque pixel of any frame inside the marker keep-out of look A (inclusive pixel bounds, rows from the top)."""
    x0, y0, x1, y1 = box
    bad = []
    for i, f in enumerate(frames):
        px = f.load()
        hits = [(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1) if px[x, y][3]]
        if hits:
            bad.append({"frame": i, "pixels": len(hits), "first": list(hits[0])})
    return CheckResult("marker_keepout", not bad, {"box": list(box), "badFrames": bad})


def check_anchors_inside(frames: list[Image.Image], anchors: dict[str, tuple[int, int]]) -> CheckResult:
    """The indicator anchor (and the upgrade glyph anchor) lies on an opaque body pixel in every frame (brief section 9)."""
    bad = []
    for i, f in enumerate(frames):
        px = f.load()
        for name, (x, y) in anchors.items():
            if not (0 <= x < f.width and 0 <= y < f.height) or px[x, y][3] != 255:
                bad.append({"frame": i, "anchor": name, "at": [x, y]})
    return CheckResult("indicator_anchor", not bad, {"anchors": {k: list(v) for k, v in anchors.items()}, "bad": bad})


def check_indicator_over_body(frames: list[Image.Image], anchor: tuple[int, int], fills: dict[str, RGB], outline: RGB,
                              half: int = 26, band: int = 3, need: float = 3.0) -> CheckResult:
    """The plated indicator (a 26 px plate at 24 px per unit, 52 art px at D48) is drawn over the machine and hides the pixels under it, so the contrast
    that counts is at its perimeter: for every opaque machine pixel in the `band` px ring just outside the plate box, the plate fill or the plate
    outline (`ink_0`) reaches `need`:1 ("3:1 fill or outline", contract art-pipeline-v2). Measured per fill; the share and the worst value are reported."""
    results = {}
    for name, fill in fills.items():
        total = ok = 0
        worst = float("inf")
        for f in frames:
            px = f.load()
            for y in range(max(0, anchor[1] - half - band), min(f.height, anchor[1] + half + band)):
                for x in range(max(0, anchor[0] - half - band), min(f.width, anchor[0] + half + band)):
                    if abs(x - anchor[0]) < half and abs(y - anchor[1]) < half:
                        continue                      # under the plate: hidden
                    p = px[x, y]
                    if p[3] != 255:
                        continue
                    total += 1
                    best = max(contrast_ratio(fill, p[:3]), contrast_ratio(outline, p[:3]))
                    worst = min(worst, best)
                    ok += best >= need
        results[name] = {"pixels": total, "shareOk": round(ok / total, 4) if total else 1.0, "worstBest": round(worst, 3) if total else None}
    passed = all(r["shareOk"] >= 1.0 for r in results.values())
    return CheckResult("indicator_contrast", passed, {"need": need, "plateHalfPx": half, "bandPx": band, "perFill": results})


def check_lamp(frames: list[Image.Image], still: Image.Image, palette: Palette) -> CheckResult:
    """Every run-loop frame carries the same constant lamp (brief section 7: the lamp stays on and constant), frame 0 is the lamps-on still, and
    the 9th frame (lamps off) has no lit pixel."""
    lit = {palette.rgb(i) for i in LIT_IDS}

    def count(img):
        return sum(1 for p in img.getdata() if p[3] and p[:3] in lit)

    counts = [count(f) for f in frames]
    still_count = count(still)
    ok = counts and counts[0] > 0 and len(set(counts)) == 1 and still_count == 0
    return CheckResult("lamp", bool(ok), {"litPixelsPerFrame": counts, "stillLitPixels": still_count})


def luminance_range(frames: list[Image.Image]) -> float:
    """Largest mean relative-luminance change between consecutive frames over the pixels opaque in both (informative; the flash check owns the pass)."""
    from .checks import luminance_change
    n = len(frames)
    return max(luminance_change(frames[i], frames[(i + 1) % n]) for i in range(n))


def relative_luminance_of(rgb: RGB) -> float:
    return relative_luminance(rgb)
