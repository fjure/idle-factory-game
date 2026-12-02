"""F007 direction A, T619: the drawing code of the environment sprites (D48, scripted pixel route, palette colours only).

Every function returns a PIL RGBA image of hard pixels (alpha 0 or 255) built from palette ids; nothing here is random (a fixed hash picks speckle positions), so a second run
is byte-identical. The driver `pipeline_a_environment.py` names, checks, packs and writes the outputs.
"""
from __future__ import annotations

import json
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
A_DIR = HERE.parent
BASE_PALETTE = A_DIR / "palette-f007-a.json"
ENV_PALETTE = HERE / "palette-f007-a-env.json"


def _hex(h: str):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


def load_colours() -> dict:
    """id -> (r, g, b) for the A palette plus the environment extension."""
    colours = {}
    for path in (BASE_PALETTE, ENV_PALETTE):
        doc = json.loads(path.read_text(encoding="utf-8"))
        for g in doc["groups"]:
            for c in g["colors"]:
                colours[c["id"]] = _hex(c["hex"])
    return colours


C = load_colours()


def col(name: str):
    return C[name] + (255,)


CLEAR = (0, 0, 0, 0)


def new(w: int, h: int, fill=None) -> Image.Image:
    return Image.new("RGBA", (w, h), CLEAR if fill is None else col(fill))


def hash2(x: int, y: int, salt: int = 0) -> int:
    h = (x * 73856093) ^ (y * 19349663) ^ (salt * 83492791)
    h = (h ^ (h >> 13)) * 1274126177 & 0xFFFFFFFF
    return (h ^ (h >> 16)) & 0xFFFFFFFF


def px(img: Image.Image, x: int, y: int, name: str):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), col(name))


def rect(img: Image.Image, x0: int, y0: int, x1: int, y1: int, name: str):
    """Inclusive rectangle."""
    ImageDraw.Draw(img).rectangle([x0, y0, x1, y1], fill=col(name))


def poly(img: Image.Image, pts, name: str):
    ImageDraw.Draw(img).polygon(pts, fill=col(name))


def line(img: Image.Image, x0, y0, x1, y1, name: str):
    ImageDraw.Draw(img).line([x0, y0, x1, y1], fill=col(name), width=1)


def iso_line(img: Image.Image, x: int, y: int, length: int, name: str, rising: bool = True):
    """A 2:1 line: `length` px along x, one px of y per two px of x."""
    for i in range(length):
        yy = y - (i // 2 if rising else -(i // 2))
        px(img, x + i, yy, name)


def paste(dst: Image.Image, src: Image.Image, x: int, y: int):
    dst.alpha_composite(src, (x, y))


# ---------------------------------------------------------------------------------------------------------------------
# slabs and boxes (2:1 isometric, light from the upper left: top lit, left mid, right dark)
# ---------------------------------------------------------------------------------------------------------------------

def diamond_pts(cx, cy, hw, hh):
    return [(cx, cy - hh), (cx + hw, cy), (cx, cy + hh), (cx - hw, cy)]


def slab(img, cx, cy, hw, hh, thick, top, left, right, rim=None, ink="ink_0"):
    """A slab whose top diamond is centred at (cx, cy); the faces drop `thick` px. Selective ink: shadow side only; lit rim on the two upper edges."""
    poly(img, [(cx - hw, cy), (cx, cy + hh), (cx, cy + hh + thick), (cx - hw, cy + thick)], left)
    poly(img, [(cx, cy + hh), (cx + hw, cy), (cx + hw, cy + thick), (cx, cy + hh + thick)], right)
    poly(img, diamond_pts(cx, cy, hw, hh), top)
    if rim:
        iso_line(img, cx - hw + 1, cy - 1, hw, rim)
        iso_line(img, cx + 1, cy - hh, hw - 1, rim, rising=False)
    if ink:
        iso_line(img, cx - hw, cy + thick + 1, hw, ink, rising=False)
        iso_line(img, cx, cy + hh + thick, hw, ink, rising=True)
        line(img, cx + hw, cy, cx + hw, cy + thick, ink)


def box(img, cx, base_y, hw, hh, height, top, left, right, rim=None, ink="ink_0"):
    """A box standing on the ground: the base diamond is centred at (cx, base_y); it rises `height` px."""
    poly(img, [(cx - hw, base_y), (cx, base_y + hh), (cx, base_y + hh - height), (cx - hw, base_y - height)], left)
    poly(img, [(cx, base_y + hh), (cx + hw, base_y), (cx + hw, base_y - height), (cx, base_y + hh - height)], right)
    poly(img, diamond_pts(cx, base_y - height, hw, hh), top)
    if rim:
        iso_line(img, cx - hw + 1, base_y - height - 1, hw, rim)
        iso_line(img, cx + 1, base_y - height - hh, hw - 1, rim, rising=False)
    if ink:
        iso_line(img, cx - hw, base_y, hw, ink, rising=False)
        iso_line(img, cx, base_y + hh, hw, ink, rising=True)
        line(img, cx + hw, base_y, cx + hw, base_y - height, ink)


# ---------------------------------------------------------------------------------------------------------------------
# floors and ground (140 x 92 cell tiles)
# ---------------------------------------------------------------------------------------------------------------------

CELL = (140, 92)


def floor_field() -> Image.Image:
    """The deck field: floor_2 with short broken plating seams (floor_s0 shadow, floor_s1 lit edge), never a line through the cell centre (brief section 8, item 2)."""
    img = new(*CELL, fill="floor_2")
    seams = [(10, 22, 18), (30, 14, 14), (96, 20, 16), (112, 34, 12), (16, 62, 14), (44, 76, 18), (88, 70, 14), (108, 56, 16), (62, 8, 10), (72, 84, 12)]
    for x, y, n in seams:
        iso_line(img, x, y, n, "floor_s0")
        iso_line(img, x, y - 1, n, "floor_s1")
    for y in range(CELL[1]):
        for x in range(CELL[0]):
            r = hash2(x, y, 7) % 97
            if r == 0:
                px(img, x, y, "floor_s0")
            elif r == 1:
                px(img, x, y, "floor_s1")
    # a few rivet pairs at the seam ends
    for x, y in [(8, 24), (30, 28), (96, 36), (108, 74), (62, 10)]:
        px(img, x, y, "floor_s1")
        px(img, x + 3, y + 1, "floor_s1")
    return img


def ground() -> Image.Image:
    """Ground beyond the deck: the same family one step darker (floor_1) with sparse floor_2 speckle; never darker than floor_1 (WB section 9 void floor)."""
    img = new(*CELL, fill="floor_1")
    for y in range(CELL[1]):
        for x in range(CELL[0]):
            r = hash2(x, y, 3) % 53
            if r < 3:
                px(img, x, y, "floor_2")
            elif r == 3:
                px(img, x, y, "floor_s0")
    for x, y, n in [(14, 18, 10), (80, 30, 12), (40, 66, 8), (110, 74, 10)]:
        iso_line(img, x, y, n, "floor_2")
    return img


# ---------------------------------------------------------------------------------------------------------------------
# slot layers (160 x 128 canvas, pivot (80, 30) from the bottom, i.e. (80, 98) from the top)
# ---------------------------------------------------------------------------------------------------------------------

CANVAS = (160, 128)
PIVOT_TOP = (80, 98)
SLAB_C = (80, 90)  # top diamond centre
SLAB_HW, SLAB_HH, SLAB_T = 68, 34, 4


def foundation_occupied() -> Image.Image:
    img = new(*CANVAS)
    slab(img, *SLAB_C, SLAB_HW, SLAB_HH, SLAB_T, "plate_1", "plate_0", "steel_0", rim="plate_2")
    # a raised pad under the machine, bolt corners and a dashed edge strip in the field tone
    poly(img, diamond_pts(80, 90, 56, 28), "plate_0")
    poly(img, diamond_pts(80, 90, 52, 26), "plate_1")
    for dx, dy in [(-60, 0), (60, 0), (0, -30), (0, 30)]:
        px(img, 80 + dx, 90 + dy, "plate_2")
        px(img, 80 + dx + 1, 90 + dy, "steel_1")
    return img


def foundation_empty() -> Image.Image:
    """An available location: the slab top in the field tone with a dashed plate_0 outline and four ink corner brackets, so it reads as ground waiting for a machine."""
    img = new(*CANVAS)
    slab(img, *SLAB_C, SLAB_HW, SLAB_HH, SLAB_T, "floor_2", "floor_1", "floor_0", rim="plate_0")
    cx, cy = SLAB_C
    # dashed outline: every second 6 px stretch of the inner diamond
    for i in range(0, 50, 12):
        iso_line(img, cx - 60 + i, cy - 2 - i // 2 + 0, 6, "plate_0")
    for i in range(0, 50, 12):
        iso_line(img, cx + 8 + i, cy - 28 + i // 2, 6, "plate_0", rising=False)
    for i in range(0, 50, 12):
        iso_line(img, cx - 60 + i, cy + 2 + i // 2, 6, "plate_0", rising=False)
    for i in range(0, 50, 12):
        iso_line(img, cx + 8 + i, cy + 28 - i // 2, 6, "plate_0")
    for dx, dy in [(-50, 0), (50, 0), (0, -25), (0, 25)]:
        px(img, cx + dx, cy + dy, "ink_1")
        px(img, cx + dx + 1, cy + dy, "ink_1")
    return img


def foundation_locked() -> Image.Image:
    """A locked location: a dim slab with a diagonal hatch (floor_0 on floor_1); the padlock and the level digit are the label layer."""
    img = new(*CANVAS)
    slab(img, *SLAB_C, SLAB_HW, SLAB_HH, SLAB_T, "floor_1", "floor_0", "ink_1", rim="floor_2")
    cx, cy = SLAB_C
    mask = new(*CANVAS)
    poly(mask, diamond_pts(cx, cy, SLAB_HW - 3, SLAB_HH - 2), "ink_1")
    for y in range(CANVAS[1]):
        for x in range(CANVAS[0]):
            if mask.getpixel((x, y))[3] and (x + 2 * y) % 12 in (0, 1):
                img.putpixel((x, y), col("floor_0"))
    return img


FONT = {
    "2": ["11110", "00001", "00001", "01110", "10000", "10000", "11111"],
    "3": ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
    "4": ["10010", "10010", "10010", "11111", "00010", "00010", "00010"],
    "5": ["11111", "10000", "10000", "11110", "00001", "00001", "11110"],
}


def lock_label(level: int) -> Image.Image:
    """The world label of a locked location: a padlock above its unlock level, on a ui_panel plate with a ui_line border (12 pt cap height at the digit scale 3)."""
    img = new(*CANVAS)
    cx, cy = SLAB_C
    rect(img, cx - 17, cy - 22, cx + 17, cy + 17, "ui_line")
    rect(img, cx - 16, cy - 21, cx + 16, cy + 16, "ui_panel")
    # padlock: shackle (ui_text arc) and body
    for x in range(cx - 4, cx + 5):
        px(img, x, cy - 17, "ui_text")
    for y in range(cy - 16, cy - 11):
        px(img, cx - 4, y, "ui_text")
        px(img, cx - 3, y, "ui_text")
        px(img, cx + 3, y, "ui_text")
        px(img, cx + 4, y, "ui_text")
    rect(img, cx - 7, cy - 11, cx + 7, cy - 3, "ui_text")
    rect(img, cx - 1, cy - 9, cx + 1, cy - 6, "ui_panel")
    # digit at scale 2 (10 x 14 px)
    glyph = FONT[str(level)]
    x0, y0 = cx - 5, cy
    for gy, row in enumerate(glyph):
        for gx, bit in enumerate(row):
            if bit == "1":
                rect(img, x0 + gx * 2, y0 + gy * 2 - 0, x0 + gx * 2 + 1, y0 + gy * 2 + 1, "ui_text")
    return img


def selection_frame() -> Image.Image:
    """The selection frame: a 2 px ui_accent diamond outline around the slab with an ink keyline, fully inside the canvas."""
    img = new(*CANVAS)
    cx, cy = SLAB_C
    pts = diamond_pts(cx, cy - 2, 76, 38)
    ImageDraw.Draw(img).polygon(pts, outline=col("ink_0"))
    inner = diamond_pts(cx, cy - 2, 74, 37)
    ImageDraw.Draw(img).polygon(inner, outline=col("ui_accent"))
    inner2 = diamond_pts(cx, cy - 2, 72, 36)
    ImageDraw.Draw(img).polygon(inner2, outline=col("ui_accent"))
    inner3 = diamond_pts(cx, cy - 2, 70, 35)
    ImageDraw.Draw(img).polygon(inner3, outline=col("ink_0"))
    return img


# ---------------------------------------------------------------------------------------------------------------------
# accents: the process effect of each running machine type (8 frames on the machine's own clock, 160 x 128 canvas)
# ---------------------------------------------------------------------------------------------------------------------

def _puff(img, x, y, r, tones):
    """A round puff of radius r drawn as stacked rows (hard pixels)."""
    for dy in range(-r, r + 1):
        w = int((r * r - dy * dy) ** 0.5)
        for dx in range(-w, w + 1):
            t = tones[0] if (dx + dy < -r // 2) else tones[1] if dx + dy < r // 2 else tones[2]
            px(img, x + dx, y + dy, t)


def accent_frames(machine: str):
    frames = []
    for f in range(8):
        img = new(*CANVAS)
        if machine == "miner":
            # dust off the drill tip at about (28, 90): two puffs that rise, drift left and fade (smaller, then gone)
            for k in range(2):
                age = (f + 4 * k) % 8
                if age < 6:
                    r = 2 + (age // 2)
                    _puff(img, 28 - age, 90 - age * 2, r, ("smoke_2", "smoke_1", "smoke_0"))
            if f in (2, 3):
                for dx, dy in [(-6, 4), (5, 2), (-2, 8)]:
                    px(img, 26 + dx, 92 + dy, "res_ore_1")
        elif machine == "smelter":
            # a steam plume rising from the stack at about (143, 30): a column of puffs climbing to the top of the canvas
            for k in range(3):
                age = (f + 3 * k) % 8
                r = 3 + age // 2
                _puff(img, 143 + (age // 3) * (1 if k % 2 else -1), 26 - age * 3, r, ("smoke_2", "smoke_1", "smoke_0"))
        elif machine == "press":
            # sparks off the die at about (82, 85) on the stroke frames 3 and 4; at most one visible burst per loop (flash limit)
            if f in (3, 4):
                n = 6 if f == 3 else 4
                for i in range(n):
                    dx = [-10, -6, -2, 3, 7, 11][i] * (1 if f == 3 else 2) // 1
                    dy = [-4, -9, -12, -11, -8, -3][i] * (1 if f == 3 else 2) // 1
                    px(img, 82 + dx, 85 + dy, "lit_0" if f == 3 else "amber_1")
                    if f == 3:
                        px(img, 82 + dx, 85 + dy + 1, "amber_0")
        elif machine == "assembler":
            # a small spark at the cutter at about (108, 95) on frames 2 and 5, and a light dust of swarf
            if f in (2, 5):
                for dx, dy in [(0, 0), (2, -2), (-2, -3), (4, 1), (-3, 2)]:
                    px(img, 108 + dx, 95 + dy, "lit_0" if f == 2 else "amber_1")
            if f in (3, 6):
                for dx, dy in [(1, -5), (-3, -7), (3, -8)]:
                    px(img, 108 + dx, 95 + dy, "steel_3")
        frames.append(img)
    return frames


# ---------------------------------------------------------------------------------------------------------------------
# boundary: kerb, walls, gantry
# ---------------------------------------------------------------------------------------------------------------------

def kerb_front() -> Image.Image:
    """The front face of the deck slab (140 x 16, pivot at the top centre): lit plate_2 top lip, plate_0 face with seam studs, ink on the foot."""
    img = new(140, 16)
    rect(img, 0, 0, 139, 1, "plate_2")
    rect(img, 0, 2, 139, 12, "plate_0")
    rect(img, 0, 13, 139, 14, "steel_0")
    rect(img, 0, 15, 139, 15, "ink_0")
    for x in range(17, 140, 35):
        rect(img, x, 4, x + 1, 9, "plate_1")
        px(img, x, 4, "plate_2")
    return img


def kerb_side() -> Image.Image:
    """The side lip of the deck slab (8 x 92): a plate_2 lip with a plate_0 band; placed on the left and right of the deck."""
    img = new(8, 92)
    rect(img, 0, 0, 1, 91, "plate_2")
    rect(img, 2, 0, 6, 91, "plate_0")
    rect(img, 7, 0, 7, 91, "ink_0")
    return img


def kerb_back() -> Image.Image:
    """The back lip of the deck (140 x 8, pivot at the bottom centre) used while no wall stands."""
    img = new(140, 8)
    rect(img, 0, 0, 139, 1, "plate_2")
    rect(img, 0, 2, 139, 5, "plate_1")
    rect(img, 0, 6, 139, 7, "steel_0")
    return img


def wall_back() -> Image.Image:
    """The yard wall along the back (140 x 72, pivot at the bottom centre): conc_1 face, a lit conc_3 coping with an ink line under it, panel joints and a conc_0 foot."""
    img = new(140, 72)
    rect(img, 0, 0, 139, 71, "conc_1")
    rect(img, 0, 0, 139, 2, "conc_3")
    rect(img, 0, 3, 139, 3, "ink_0")
    rect(img, 0, 66, 139, 71, "conc_0")
    for y in (24, 46):
        rect(img, 0, y, 139, y, "conc_0")
        rect(img, 0, y + 1, 139, y + 1, "conc_2")
    rect(img, 0, 4, 0, 65, "conc_0")
    rect(img, 69, 4, 70, 65, "conc_0")
    for y in range(6, 64, 3):
        for x in (3, 66, 73, 136):
            px(img, x, y, "conc_2")
    return img


def wall_side() -> Image.Image:
    """The yard wall along a side (20 x 92): the same concrete seen edge on, with the coping on the outer edge."""
    img = new(20, 92)
    rect(img, 0, 0, 19, 91, "conc_1")
    rect(img, 0, 0, 3, 91, "conc_3")
    rect(img, 4, 0, 4, 91, "ink_0")
    rect(img, 15, 0, 19, 91, "conc_0")
    for y in range(8, 92, 23):
        rect(img, 5, y, 14, y, "conc_0")
    return img


def buttress() -> Image.Image:
    """A wall pilaster (24 x 78, pivot at the bottom centre): a vertical shaft with a lit left edge and a dark right edge, a projecting cap that stands above the wall coping (the wall is 72 high) and a wider plinth."""
    img = new(24, 78)
    # shaft: 16 wide, centred
    rect(img, 4, 8, 19, 75, "conc_1")
    rect(img, 4, 8, 5, 75, "conc_3")
    rect(img, 18, 8, 19, 75, "conc_0")
    rect(img, 4, 8, 4, 75, "conc_3")
    for y in (28, 50):
        rect(img, 6, y, 17, y, "conc_0")
        rect(img, 6, y + 1, 17, y + 1, "conc_2")
    # cap: a slab wider than the shaft with an ink line under it
    rect(img, 1, 0, 22, 5, "conc_2")
    rect(img, 1, 0, 22, 1, "conc_3")
    rect(img, 1, 6, 22, 6, "ink_0")
    rect(img, 1, 2, 1, 5, "conc_3")
    rect(img, 22, 2, 22, 5, "conc_0")
    # plinth
    rect(img, 1, 70, 22, 77, "conc_0")
    rect(img, 1, 70, 22, 71, "conc_2")
    return img


def gantry_upright() -> Image.Image:
    """A gantry upright (24 x 200, pivot at the bottom centre): a steel_0 lattice column with a continuous steel_3/steel_2 lit edge on the upper left and ink on the right."""
    img = new(24, 200)
    rect(img, 2, 0, 21, 191, "steel_0")
    rect(img, 2, 0, 3, 191, "steel_3")
    rect(img, 4, 0, 4, 191, "steel_2")
    rect(img, 21, 0, 21, 191, "ink_0")
    for y in range(8, 188, 24):
        line(img, 5, y, 20, y + 20, "steel_1")
        line(img, 20, y, 5, y + 20, "steel_1")
        rect(img, 5, y + 20, 20, y + 21, "steel_1")
    rect(img, 0, 192, 23, 199, "steel_1")
    rect(img, 0, 192, 23, 193, "steel_2")
    rect(img, 0, 199, 23, 199, "ink_0")
    return img


def gantry_truss() -> Image.Image:
    """A truss span (140 x 28, tileable, pivot at the centre): top and bottom chords with diagonals; the lit steel_3 edge is continuous along the top."""
    img = new(140, 28)
    rect(img, 0, 0, 139, 1, "steel_3")
    rect(img, 0, 2, 139, 4, "steel_0")
    rect(img, 0, 23, 139, 25, "steel_0")
    rect(img, 0, 26, 139, 27, "ink_0")
    for x in range(0, 140, 28):
        line(img, x, 5, x + 14, 22, "steel_1")
        line(img, x + 28, 5, x + 14, 22, "steel_1")
        rect(img, x, 5, x, 22, "steel_1")
    return img


def gantry_lamp() -> Image.Image:
    """A baked crossbeam lamp (24 x 28, pivot at the top centre): steel housing, a lit core and amber falloff steps (palette-baked, no light source)."""
    img = new(24, 28)
    rect(img, 8, 0, 15, 3, "steel_1")
    rect(img, 6, 4, 17, 7, "steel_0")
    rect(img, 6, 4, 17, 4, "steel_2")
    poly(img, diamond_pts(12, 17, 11, 9), "amber_2")
    poly(img, diamond_pts(12, 17, 8, 7), "amber_1")
    poly(img, diamond_pts(12, 17, 6, 5), "amber_0")
    poly(img, diamond_pts(12, 17, 4, 3), "lit_0")
    poly(img, diamond_pts(12, 17, 2, 2), "lit_1")
    return img


# ---------------------------------------------------------------------------------------------------------------------
# infrastructure (cosmetic vocabulary: no lit tones, no arrows, no flow marks, thinner and a different tone family from the trunk lane steel_1)
# ---------------------------------------------------------------------------------------------------------------------

def infra_conduit() -> Image.Image:
    """A wall conduit bundle (140 x 40, pivot at the bottom centre): three thin dim_1 tubes on brackets; one end rises to the wall top, one ends in the ground."""
    img = new(140, 40)
    for k, y in enumerate((12, 17, 22)):
        rect(img, 0, y, 139, y + 2, "dim_1")
        rect(img, 0, y, 139, y, "steel_1")
        rect(img, 0, y + 2, 139, y + 2, "dim_0")
    for x in range(8, 140, 35):
        rect(img, x, 9, x + 3, 27, "dim_0")
        rect(img, x, 9, x, 27, "steel_1")
    rect(img, 130, 12, 133, 39, "dim_1")  # the drop into the ground
    rect(img, 130, 12, 130, 39, "steel_1")
    rect(img, 133, 12, 133, 39, "dim_0")
    rect(img, 6, 0, 9, 12, "dim_1")  # the rise to the wall top
    rect(img, 6, 0, 6, 12, "steel_1")
    rect(img, 9, 0, 9, 12, "dim_0")
    return img


def infra_tank() -> Image.Image:
    """The process-water tank on a stand (80 x 112, pivot at the bottom centre): a conc_2 barrel on four steel_0 legs with ribs and one drop pipe to the ground."""
    img = new(80, 112)
    cx = 40
    for y in (96, 100):  # legs and cross brace
        rect(img, 10, y, 14, 111, "steel_0")
        rect(img, 65, y, 69, 111, "steel_0")
    rect(img, 26, 96, 30, 111, "steel_0")
    rect(img, 49, 96, 53, 111, "steel_0")
    rect(img, 10, 104, 69, 105, "steel_1")
    # barrel: a cylinder drawn as a body with an elliptical top
    rect(img, 8, 34, 71, 94, "conc_2")
    rect(img, 8, 34, 15, 94, "conc_3")
    rect(img, 64, 34, 71, 94, "conc_1")
    rect(img, 70, 34, 71, 94, "conc_0")
    poly(img, diamond_pts(cx, 34, 32, 12), "conc_3")
    poly(img, diamond_pts(cx, 34, 28, 10), "conc_2")
    poly(img, [(8, 94), (cx, 106), (72, 94), (72, 95), (cx, 107), (8, 95)], "conc_1")
    for y in (50, 66, 82):
        rect(img, 8, y, 71, y, "conc_1")
        rect(img, 8, y + 1, 71, y + 1, "conc_3")
    rect(img, 38, 106, 41, 111, "dim_1")  # the drop pipe into the ground
    rect(img, 4, 111, 75, 111, "ink_0")
    return img


def infra_walkway() -> Image.Image:
    """A wall-side walkway and rail (140 x 40, pivot at the bottom centre): a steel_0 grating deck on wall brackets under a thin steel_1 rail with posts."""
    img = new(140, 40)
    rect(img, 0, 30, 139, 33, "steel_0")
    rect(img, 0, 30, 139, 30, "steel_2")
    for x in range(0, 140, 6):
        rect(img, x, 34, x + 1, 36, "steel_1")
    rect(img, 0, 37, 139, 37, "ink_0")
    for x in range(4, 140, 35):
        rect(img, x, 6, x + 1, 29, "steel_1")
    rect(img, 0, 6, 139, 7, "steel_1")
    rect(img, 0, 6, 139, 6, "steel_2")
    for x in range(12, 140, 70):
        rect(img, x, 34, x + 2, 39, "steel_0")  # brackets to the wall
    return img


def infra_rail() -> Image.Image:
    """The deck-edge guard rail (140 x 14, pivot at the bottom centre): posts and a top rail in steel_1, no gate."""
    img = new(140, 14)
    rect(img, 0, 2, 139, 3, "steel_1")
    rect(img, 0, 2, 139, 2, "steel_2")
    for x in range(2, 140, 23):
        rect(img, x, 2, x + 1, 13, "steel_0")
        rect(img, x, 2, x, 13, "steel_2")
    rect(img, 0, 8, 139, 8, "steel_0")
    return img


def infra_drain() -> Image.Image:
    """The drainage channel (140 x 14, pivot at the centre): a recess in the ground with grate bars, ending at a grate at the right end."""
    img = new(140, 14)
    rect(img, 0, 3, 139, 10, "floor_0")
    rect(img, 0, 3, 139, 3, "floor_s0")
    rect(img, 0, 10, 139, 10, "floor_2")
    for x in range(110, 138, 4):
        rect(img, x, 4, x + 1, 9, "dim_1")
    rect(img, 108, 3, 139, 3, "dim_0")
    return img


def infra_containers() -> Image.Image:
    """A container stack (120 x 92, pivot at the bottom centre): three corrugated boxes in dim and steel tones, shapes unlike the Ore, Bar, Plate and Gear sprites."""
    img = new(120, 92)
    for cx, base, height, tone in [(36, 74, 22, "dim_1"), (84, 80, 22, "steel_0"), (60, 62, 22, "dim_1")]:
        box(img, cx, base - 6, 32, 16, height, "steel_1" if tone != "steel_0" else "steel_2", tone, "dim_0", rim="steel_3")
        for i in range(-24, 24, 8):
            x = cx + i
            line(img, x, base - 6 - height + 4, x, base - 6 - 2, "dim_0")
    return img


# ---------------------------------------------------------------------------------------------------------------------
# background
# ---------------------------------------------------------------------------------------------------------------------

BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
SKY_STEPS = ["dusk_sky_0", "dusk_sky_s1", "dusk_sky_s2", "dusk_sky_s3", "dusk_sky_s4", "dusk_sky_1"]


def sky_zenith() -> Image.Image:
    return new(128, 128, fill="dusk_sky_0")


def sky_band() -> Image.Image:
    """The horizon band (128 x 288, tileable horizontally): six tones from dusk_sky_0 (top) to dusk_sky_1 (bottom), 48 px each, with an 8 px ordered-dither blend between steps."""
    img = new(128, 288)
    for y in range(288):
        step, within = divmod(y, 48)
        for x in range(128):
            name = SKY_STEPS[step]
            if within >= 40 and step < 5:
                threshold = (within - 40) * 2 + 1  # 1..15 across the 8 px blend
                name = SKY_STEPS[step + 1] if BAYER4[y % 4][x % 4] < threshold else name
            img.putpixel((x, y), col(name))
    return img


def silhouette() -> Image.Image:
    """Anonymous far site mass (384 x 96, tileable horizontally, pivot at the bottom centre): flat dusk_far_0 blocks, sheds with low pitched roofs and no stacks, pylons or towers; unlit, no lamps, no signs."""
    img = new(384, 96)
    d = "dusk_far_0"
    blocks = [(0, 40, 36), (30, 24, 28), (58, 52, 44), (100, 32, 30), (130, 18, 20), (150, 60, 36), (186, 38, 26), (212, 70, 40), (252, 30, 34), (286, 46, 24), (310, 56, 42), (352, 34, 32)]
    for x, h, w in blocks:
        rect(img, x, 96 - h, min(383, x + w - 1), 95, d)
    for x, w in [(100, 30), (252, 34)]:
        poly(img, [(x, 96 - 32), (x + w // 2, 96 - 42), (x + w, 96 - 32)], d)
    # the left and right edges meet at the same height so a repeat has no step
    rect(img, 0, 96 - 36, 4, 95, d)
    rect(img, 379, 96 - 36, 383, 95, d)
    return img


# ---------------------------------------------------------------------------------------------------------------------
# deposit (the ore vein, 96 x 68, pivot (48, 24) from the bottom) and its effects
# ---------------------------------------------------------------------------------------------------------------------

def _vein(extra=0, highlight=False) -> Image.Image:
    img = new(96, 68)
    cx, cy = 48, 44
    poly(img, diamond_pts(cx, cy + 4, 44, 22), "floor_1")
    for dx, dy, r, t in [(-20, 2, 12, "res_ore_0"), (6, -4, 16, "res_ore_0"), (22, 4, 10, "res_ore_0"), (-4, 10, 9, "res_ore_0")]:
        for yy in range(-r // 2, r // 2 + 1):
            w = int(max(0.0, r * r / 4 - yy * yy) ** 0.5 * 1.8)
            for xx in range(-w, w + 1):
                px(img, cx + dx + xx, cy + dy + yy, "res_ore_1" if (xx - yy) < -r // 3 else t)
    for x, y in [(30, 34), (52, 30), (66, 44), (44, 48), (36, 46)]:
        px(img, x, y, "copper_3")
        px(img, x + 1, y, "res_ore_1")
    if extra >= 1:
        rect(img, 8, 36, 11, 58, "steel_0")
        rect(img, 8, 36, 9, 58, "steel_2")
    if extra >= 2:
        rect(img, 84, 36, 87, 58, "steel_0")
        rect(img, 84, 36, 85, 58, "steel_2")
        rect(img, 8, 36, 87, 37, "steel_1")
    if highlight:
        ImageDraw.Draw(img).polygon(diamond_pts(cx, cy + 4, 46, 23), outline=col("cue_neutral"))
        ImageDraw.Draw(img).polygon(diamond_pts(cx, cy + 4, 45, 22), outline=col("cue_neutral"))
    return img


def deposit(stage: int) -> Image.Image:
    return _vein(extra=stage)


def deposit_highlight() -> Image.Image:
    return _vein(highlight=True)


def vein_chip_frames():
    frames = []
    for f in range(6):
        img = new(96, 68)
        for i in range(5):
            x = 40 + (i - 2) * 6 + f * (i - 2) * 2
            y = 34 - int(10 * (1 - ((f - 2.5) / 2.5) ** 2)) - i % 2 * 3
            if 0 <= f <= 5:
                rect(img, x, y, x + 1, y + 1, "res_ore_1" if i % 2 else "copper_3")
        frames.append(img)
    return frames


# ---------------------------------------------------------------------------------------------------------------------
# effects of the F006 FX family at D48
# ---------------------------------------------------------------------------------------------------------------------

def fx_pop_frames():
    """CompletionPop (136 x 72, pivot at the centre): a diamond ring that expands over six frames in lit_1/lit_0/steel_3, the first frame bright, the last faint."""
    frames = []
    tones = ["lit_1", "lit_0", "lit_0", "steel_3", "steel_2", "steel_1"]
    for f in range(6):
        img = new(136, 72)
        r = 14 + f * 10
        d = ImageDraw.Draw(img)
        d.polygon(diamond_pts(68, 36, r, r // 2), outline=col(tones[f]))
        if f < 4:
            d.polygon(diamond_pts(68, 36, r - 1, (r - 1) // 2), outline=col(tones[f]))
        frames.append(img)
    return frames


def fx_glint_frames():
    frames = []
    for f in range(6):
        img = new(48, 48)
        r = [3, 8, 12, 10, 6, 3][f]
        for i in range(-r, r + 1):
            px(img, 24 + i, 24, "lit_1" if abs(i) < r // 2 else "lit_0")
            px(img, 24, 24 + i, "lit_1" if abs(i) < r // 2 else "lit_0")
        if f in (1, 2, 3):
            for i in range(-r // 2, r // 2 + 1):
                px(img, 24 + i, 24 + i, "steel_3")
                px(img, 24 + i, 24 - i, "steel_3")
        frames.append(img)
    return frames


def fx_spark_frames():
    frames = []
    for f in range(6):
        img = new(40, 32)
        n = [3, 6, 6, 4, 2, 1][f]
        for i in range(n):
            dx = [-3, 4, -8, 9, -12, 13][i] * (1 + f // 2)
            dy = [-2, -5, -4, -8, -6, -10][i] * (1 + f // 3)
            px(img, 20 + dx // 2, 16 + dy // 2, "lit_0" if f < 3 else "amber_1")
        frames.append(img)
    return frames


def fx_steam_frames():
    frames = []
    for f in range(6):
        img = new(48, 64)
        for k in range(2):
            age = (f + 3 * k) % 6
            _puff(img, 24 + (3 if k else -3), 60 - age * 9, 3 + age, ("smoke_2", "smoke_1", "smoke_0"))
        frames.append(img)
    return frames


def fx_dust_frames():
    frames = []
    for f in range(6):
        img = new(96, 56)
        r = 5 + f * 3
        for i, dx in enumerate((-18, 0, 18)):
            _puff(img, 48 + dx * (1 + f // 3), 36 - f, max(2, r - 2 * (i % 2)), ("conc_3", "conc_2", "conc_1"))
        frames.append(img)
    return frames


def fx_highlight() -> Image.Image:
    """CompletionHighlight (136 x 72, one frame, pivot at the centre): a static steel_3 diamond outline around the foundation."""
    img = new(136, 72)
    d = ImageDraw.Draw(img)
    d.polygon(diamond_pts(68, 36, 68, 35), outline=col("steel_3"))
    d.polygon(diamond_pts(68, 36, 66, 34), outline=col("steel_3"))
    return img


# ---------------------------------------------------------------------------------------------------------------------
# site patch of finish tier 1 (140 x 92, one cell, pivot at the centre)
# ---------------------------------------------------------------------------------------------------------------------

def site_patch_t1() -> Image.Image:
    """The finish tier 1 site patch: a new plating bay with a plate_2 trim border, rivet rows and a conc_3 brace along the edge. It adds structure and trim only: no sign, no lamp, no run."""
    img = new(*CELL)
    cx, cy = 70, 46
    slab(img, cx, cy, 64, 32, 5, "plate_1", "plate_0", "steel_0", rim="plate_2")
    poly(img, diamond_pts(cx, cy, 52, 26), "plate_0")
    poly(img, diamond_pts(cx, cy, 50, 25), "plate_1")
    for i in range(-3, 4):
        for j in (-1, 0, 1):
            px(img, cx + i * 12, cy + j * 8 + (i % 2), "plate_2")
    iso_line(img, cx - 48, cy - 1, 40, "conc_3")
    iso_line(img, cx - 48, cy, 40, "conc_1")
    return img
