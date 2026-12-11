"""F007 direction C, T628: the PIL-drawn environment art (sky, far silhouette, selection frame, lock labels and the effects) of the real world.

Direction C draws its 2D world from Blender renders at 96 PPU with bilinear filtering (brief C section 6). The pieces that are not 3D forms are drawn here, on the scripted route: a smooth
sky gradient, a flat far silhouette of low sheds, a selection frame and the lock labels in the UI tones, and the effect frames, which are the A effect drawings resampled by 2 (48 to
96 PPU) with a Lanczos filter on premultiplied alpha so that the soft edge matches the rendered machines. No random numbers: every sprite is a pure function of the palettes.
"""
from __future__ import annotations

import importlib.util
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
A_ENV = HERE.parent.parent / "A" / "environment"

_spec = importlib.util.spec_from_file_location("env_draw_a_for_c", A_ENV / "env_draw.py")
ea = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ea)

SCALE = 2.0  # 96 PPU over 48 PPU
SS = 4  # supersampling of the drawn shapes

SLOT_CANVAS = (240, 136)


def colour(name: str):
    return ea.C[name]


def resample(img: Image.Image, scale: float = SCALE) -> Image.Image:
    """Lanczos on premultiplied alpha (no dark fringe), back to straight alpha."""
    size = (max(1, round(img.width * scale)), max(1, round(img.height * scale)))
    pre = img.convert("RGBa").resize(size, Image.LANCZOS)
    out = pre.convert("RGBA")
    # the reserved key colour (0, 255, 0) never appears in art (QA-8): a resampled bright green pixel moves one step off it
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a > 0 and r <= 1 and g >= 254 and b <= 1:
                px[x, y] = (2, 252, 2, a)  # Chebyshev distance 3 from the key (T623 remediation S5: nothing within distance 1)
    return out


#: R1 (T655, owner pick "V2, but the lights of V1"): V1's dusk sky, an orange-to-mauve horizon over a mauve zenith, sampled from mockups/r1/R1-chosen-phoneP.png (top of the sky, the middle, the horizon).
R1_SKY_TOP = (56, 46, 72)
R1_SKY_MID = (190, 108, 98)
R1_SKY_HORIZON = (241, 153, 105)
#: the far skyline mass of R1: dark warm mauve (the mockup silhouette, 53, 36, 51), darker than the horizon and than the ground
R1_FAR = (50, 36, 52)


def sky_zenith() -> Image.Image:
    return Image.new("RGBA", (128, 128), R1_SKY_TOP + (255,))


def sky_band() -> Image.Image:
    """The horizon band (128 x 378, tileable horizontally): a smooth gradient from the R1 zenith mauve (top) through a rose to the orange horizon (bottom)."""
    img = Image.new("RGBA", (128, 378))
    for y in range(378):
        t = y / 377.0
        t = t * t * (3 - 2 * t)  # smoothstep: the zenith block above stays flat, the horizon tone settles
        a, b, u = (R1_SKY_TOP, R1_SKY_MID, t / 0.55) if t <= 0.55 else (R1_SKY_MID, R1_SKY_HORIZON, (t - 0.55) / 0.45)
        c = tuple(round(a[i] + (b[i] - a[i]) * u) for i in range(3)) + (255,)
        for x in range(128):
            img.putpixel((x, y), c)
    return img


#: (width, height, sawtooth teeth) of the far sheds, left to right; the widths sum to the 372 px tile so the silhouette repeats seamlessly
SHEDS = [(36, 33, 0), (48, 45, 4), (30, 27, 0), (52, 39, 4), (42, 30, 0), (48, 42, 4), (36, 24, 0), (30, 36, 0), (50, 28, 0)]


FOOT_ROWS = 14
FOOT_MUL = 0.62


def silhouette() -> Image.Image:
    """Anonymous far site mass (372 x 96, tileable horizontally, pivot at the bottom centre): flat dusk_far_0 low sheds with pitched and sawtooth roofs, no stacks, pylons or towers."""
    w, h = 372, 96
    mask = Image.new("L", (w * SS, h * SS), 0)
    d = ImageDraw.Draw(mask)
    x = 0
    for width, height, teeth in SHEDS:
        top = (h - height) * SS
        left, right = x * SS, (x + width) * SS
        if teeth:
            step = (right - left) // teeth
            pts = [(left, h * SS), (left, top + 8 * SS)]
            for i in range(teeth):
                pts.append((left + i * step, top + 8 * SS))
                pts.append((left + (i + 1) * step, top))
                pts.append((left + (i + 1) * step, top + 8 * SS))
            pts += [(right, top + 8 * SS), (right, h * SS)]
            d.polygon(pts, fill=255)
        else:
            ridge = 4 * SS
            d.polygon([(left, h * SS), (left, top + ridge), ((left + right) // 2, top), (right, top + ridge), (right, h * SS)], fill=255)
        x += width
    mask = mask.resize((w, h), Image.BOX)
    img = Image.new("RGBA", (w, h), R1_FAR + (0,))
    # a base haze row: the foot of the skyline is darker than the ground and the sky band, so the horizon reads as an edge and not as a seam (T623 remediation M2)
    foot = tuple(round(c * FOOT_MUL) for c in R1_FAR)
    px = img.load()
    for y in range(h - FOOT_ROWS, h):
        t = (y - (h - FOOT_ROWS)) / max(FOOT_ROWS - 1, 1)
        for x in range(w):
            base = R1_FAR
            px[x, y] = tuple(round(base[i] + (foot[i] - base[i]) * t) for i in range(3)) + (0,)
    img.putalpha(mask)
    return img


def selection_frame() -> Image.Image:
    """The selection frame on the 240 x 136 plate canvas: an ink keyline around a 4 px ui_accent line, fully inside the canvas."""
    w, h = SLOT_CANVAS
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for inset, name, width in ((2, "ink_0", 2), (4, "ui_accent", 3), (7, "ink_0", 2)):
        box = (inset * SS, inset * SS, (w - inset) * SS - 1, (h - inset) * SS - 1)
        d.rounded_rectangle(box, radius=6 * SS, outline=colour(name) + (255,), width=width * SS)
    return img.convert("RGBa").resize((w, h), Image.BOX).convert("RGBA")


TRUNK_CANVAS = (32, 8)

# The trunk line (T658, R1 mockup): a thin dark line with an amber core. One strip, stretched along its length and turned by the view; six rows are line, the outer rows are padding.
_TRUNK_ROWS = (
    None,
    (14, 18, 26),  # keyline
    (188, 116, 34),  # core edge
    (238, 164, 54),  # core
    (238, 164, 54),  # core
    (188, 116, 34),  # core edge
    (14, 18, 26),  # keyline
    None,
)


def trunk_strip() -> Image.Image:
    """The static trunk strip, 32 x 8 px at 96 PPU: 0.0625 world units of line, uniform along its length so that any stretch of it is seamless."""
    w, h = TRUNK_CANVAS
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()
    for y, rgb in enumerate(_TRUNK_ROWS):
        if rgb is None:
            continue
        for x in range(w):
            px[x, y] = rgb + (255,)
    return img


def _dashes(length: float, dash: float, gap: float) -> list[tuple[float, float]]:
    """Dashes along one edge, a dash at both ends: the count is the nearest to the wanted period, the dash length is stretched to fit."""
    n = max(2, round((length + gap) / (dash + gap)))
    d = (length - (n - 1) * gap) / n
    return [(i * (d + gap), i * (d + gap) + d) for i in range(n)]


def build_here() -> Image.Image:
    """
    The "build here" mark of an empty, unlocked location (T658, FR-025, UI/UX N4): a dashed rectangular outline with a plus sign in the middle, pale on a dark ink keyline, on the 240 x 136
    plate canvas. It differs from an occupied plate (no outline, a machine) and from a locked one (a solid lit slab with a lock label) by shape: a broken outline and a plus; and by value: thin pale
    strokes on the dark empty plate, never a lit surface.
    """
    w, h = SLOT_CANVAS
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    ink = colour("ink_0") + (255,)
    pale = (176, 204, 230, 255)
    x0, y0, x1, y1 = 30, 22, w - 30, h - 22
    dash, gap, line, keyline = 16.0, 10.0, 4.0, 2.0

    def stroke(a, b, width, rgba):
        d.line([(a[0] * SS, a[1] * SS), (b[0] * SS, b[1] * SS)], fill=rgba, width=round(width * SS))

    edges = (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0)))
    for pass_width, rgba in ((line + 2 * keyline, ink), (line, pale)):
        for (a, b) in edges:
            length = abs(b[0] - a[0]) + abs(b[1] - a[1])
            ux, uy = (b[0] - a[0]) / length, (b[1] - a[1]) / length
            for s, e in _dashes(length, dash, gap):
                p, q = (a[0] + ux * s, a[1] + uy * s), (a[0] + ux * e, a[1] + uy * e)
                # extend by half the keyline so the ink frames the dash ends too on the first pass
                grow = (pass_width - line) / 2
                stroke((p[0] - ux * grow, p[1] - uy * grow), (q[0] + ux * grow, q[1] + uy * grow), pass_width, rgba)
        # the plus
        cx, cy, arm, bar = w / 2, h / 2, 20.0, 8.0
        for (a, b) in (((cx - arm, cy), (cx + arm, cy)), ((cx, cy - arm), (cx, cy + arm))):
            grow = (pass_width - line) / 2 if pass_width != line else 0.0
            ux, uy = (b[0] - a[0]) / (2 * arm), (b[1] - a[1]) / (2 * arm)
            stroke((a[0] - ux * grow, a[1] - uy * grow), (b[0] + ux * grow, b[1] + uy * grow), bar + (pass_width - line), rgba)
    return img.convert("RGBa").resize((w, h), Image.BOX).convert("RGBA")


def lock_label(level: int) -> Image.Image:
    """The label of a locked location: the A padlock and digit drawing, cropped around the slab centre and resampled to the 240 x 136 plate canvas."""
    src = ea.lock_label(level)
    cx, cy = ea.SLAB_C
    crop = src.crop((cx - 60, cy - 34, cx + 60, cy + 34))
    return resample(crop)


def fx(name: str):
    """An effect of A resampled to 96 PPU: a frame list or one image."""
    fn = {
        "pop": ea.fx_pop_frames, "glint": ea.fx_glint_frames, "spark": ea.fx_spark_frames, "steam": ea.fx_steam_frames, "dust": ea.fx_dust_frames,
        "highlight": ea.fx_highlight, "vein-chip": ea.vein_chip_frames, "deposit-highlight": ea.deposit_highlight,
    }[name]
    out = fn()
    return [resample(f) for f in out] if isinstance(out, list) else resample(out)
