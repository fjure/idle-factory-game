"""F007 direction C, T628: the PIL-drawn environment art (sky, far silhouette, selection frame, lock labels and the effects) of the real world.

Direction C draws its 2D world from Blender renders at 96 PPU with bilinear filtering (brief C section 6). The pieces that are not 3D forms are drawn here, on the scripted route: a smooth
sky gradient, a flat far silhouette of low sheds, a selection frame and the lock labels in the UI tones, and the effect frames, which are the A effect drawings resampled by 2 (48 to
96 PPU) with a Lanczos filter on premultiplied alpha so that the soft edge matches the rendered machines. No random numbers: every sprite is a pure function of the palettes.
"""
from __future__ import annotations

import importlib.util
import math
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


#: the calm warm deck of the final look (owner, 2026-12-22: "etwas waermer und ruhiger"): one tile per lattice cell at the row pitch 3.6 (2.9166667 x 3.6 units at 96 PPU, 3.6 rounds to 346 px)
FLOOR_SIZE = (280, 346)
FLOOR_TONE = (136, 128, 116)
#: whole periods over the tile in x and y, amplitude and phase of each wave of the soft mottling (whole periods, so the tile repeats without a seam)
FLOOR_WAVES = ((1, 1, 0.011, 0.3), (2, -1, 0.010, 1.7), (1, -3, 0.009, 2.9), (3, 2, 0.008, 4.1), (-2, 4, 0.007, 5.2), (5, 1, 0.006, 0.9), (4, -5, 0.005, 3.3), (7, 6, 0.004, 2.2), (-9, 8, 0.004, 1.1))


def floor_tile() -> Image.Image:
    """The deck: broad stone slabs, two by two per cell, with a soft joint and a faint mottling. No rivets and no hard line, so nothing on the floor competes with a machine."""
    w, h = FLOOR_SIZE
    img = Image.new("RGBA", FLOOR_SIZE)
    px = img.load()
    for y in range(h):
        for x in range(w):
            k = 1.0 + sum(a * math.cos(2 * math.pi * (fx * x / w + fy * y / h) + p) for fx, fy, a, p in FLOOR_WAVES)
            dx, dy = min(x % (w // 2), w // 2 - x % (w // 2)), min(y % (h // 2), h // 2 - y % (h // 2))
            joint = min(dx, dy)
            if joint < 3:
                k *= 0.86 + 0.045 * joint
            elif joint < 7:
                k *= 1.0 + 0.006 * (7 - joint)
            px[x, y] = tuple(min(255, int(round(c * k))) for c in FLOOR_TONE) + (255,)
    return img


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


#: the marks that lie on a building pad are squares; the view turns them into the plane of the pad (owner, 2026-12-22: machines and pads stand three-quarter)
PAD_FRAME_SIZE = 236
PAD_MARK_SIZE = 190


def selection_frame() -> Image.Image:
    """The selection frame around a pad: a thin closed line with four strong corners, ui_accent on an ink keyline, so it stays visible on the deck, on a light machine and on a dark one."""
    n = PAD_FRAME_SIZE
    img = Image.new("RGBA", (n * SS, n * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    accent, ink = colour("ui_accent") + (255,), colour("ink_0") + (255,)

    def bar(x0, y0, x1, y1, grow, rgba):
        d.rectangle(((x0 - grow) * SS, (y0 - grow) * SS, (x1 + grow) * SS - 1, (y1 + grow) * SS - 1), fill=rgba)

    lo, hi, thin, thick, arm = 5, n - 5, 4, 12, 66
    for grow, rgba in ((3, ink), (0, accent)):
        for a in (lo, hi - thin):
            bar(lo, a, hi, a + thin, grow, rgba)
            bar(a, lo, a + thin, hi, grow, rgba)
        for x in (lo, hi - thick):
            for y in (lo, hi - thick):
                left, top = x == lo, y == lo
                bar(lo if left else hi - arm, y, lo + arm if left else hi, y + thick, grow, rgba)
                bar(x, lo if top else hi - arm, x + thick, lo + arm if top else hi, grow, rgba)
    return img.convert("RGBa").resize((n, n), Image.BOX).convert("RGBA")


def marker_plate() -> Image.Image:
    """The plate under the icon of a world warning (a shortage, a full store): the dark plate of the indicator family with the warning colour as its rim."""
    n = 64
    img = Image.new("RGBA", (n * SS, n * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for inset, rgba in ((0, colour("ink_0") + (255,)), (3, colour("cue_alert") + (255,)), (9, (38, 44, 58, 255))):
        d.rounded_rectangle((inset * SS, inset * SS, (n - inset) * SS - 1, (n - inset) * SS - 1), radius=(12 - inset // 2) * SS, fill=rgba)
    return img.convert("RGBa").resize((n, n), Image.BOX).convert("RGBA")


def _dashes(length: float, dash: float, gap: float) -> list[tuple[float, float]]:
    """Dashes along one edge, a dash at both ends: the count is the nearest to the wanted period, the dash length is stretched to fit."""
    n = max(2, round((length + gap) / (dash + gap)))
    d = (length - (n - 1) * gap) / n
    return [(i * (d + gap), i * (d + gap) + d) for i in range(n)]


def build_here() -> Image.Image:
    """
    The "build here" mark of an empty, unlocked location (T658, FR-025, UI/UX N4): a dashed rectangular outline with a plus sign in the middle, pale on a dark ink keyline, on a square that
    lies on the pad. It differs from an occupied plate (no outline, a machine) and from a locked one (a solid lit slab with a lock label) by shape: a broken outline and a plus; and by value: thin pale
    strokes on the dark empty plate, never a lit surface.
    """
    w = h = PAD_MARK_SIZE
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    ink = colour("ink_0") + (255,)
    pale = (176, 204, 230, 255)
    x0, y0, x1, y1 = 10, 10, w - 10, h - 10
    dash, gap, line, keyline = 22.0, 14.0, 5.0, 2.5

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
        cx, cy, arm, bar = w / 2, h / 2, 34.0, 11.0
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


#: the corners of a building pad on screen at 96 PPU, relative to its centre (F007SceneWirer.MachineView: elevation 38, yaw 208, scale 0.88, half pad 1.28)
PAD_CORNERS = ((-146.2, 27.5), (-44.7, -90.0), (146.2, -27.5), (44.7, 90.0))
PAD_RING_CANVAS = (344, 216)


def pad_ring(size: float, width: float, rgba) -> Image.Image:
    """One outline in the shape of a building pad with a soft outer edge; size 1 is the rim of the pad."""
    w, h = PAD_RING_CANVAS
    img = Image.new("RGBA", (w * SS, h * SS), rgba[:3] + (0,))
    d = ImageDraw.Draw(img)
    points = [((w / 2 + x * size) * SS, (h / 2 + y * size) * SS) for x, y in PAD_CORNERS]
    for grow, alpha in ((6.0, 0.18), (3.0, 0.4), (0.0, 1.0)):
        layer = Image.new("RGBA", img.size, rgba[:3] + (0,))
        ImageDraw.Draw(layer).line(points + points[:2], fill=rgba[:3] + (round(rgba[3] * alpha),), width=round((width + grow) * SS), joint="curve")
        img = Image.alpha_composite(img, layer)
    return img.convert("RGBa").resize((w, h), Image.BOX).convert("RGBA")


def fx_pad_pop() -> list[Image.Image]:
    """The completion effect: a warm ring that leaves the rim of the pad and fades, so it never lies over the machine's body (owner, 2026-12-22: machines stay the focus)."""
    return [pad_ring(1.0 + 0.02 * i, 3.5 - 0.35 * i, (255, 206, 110, a)) for i, a in enumerate((150, 230, 190, 130, 75, 30))]


def fx(name: str):
    """An effect frame list or one image: the pad rings are drawn here, every other effect is the one of A resampled to 96 PPU."""
    if name == "pop":
        return fx_pad_pop()
    if name == "highlight":
        return pad_ring(1.03, 4.0, (214, 230, 246, 255))
    fn = {
        "glint": ea.fx_glint_frames, "spark": ea.fx_spark_frames, "steam": ea.fx_steam_frames, "dust": ea.fx_dust_frames,
        "vein-chip": ea.vein_chip_frames, "deposit-highlight": ea.deposit_highlight,
    }[name]
    out = fn()
    return [resample(f) for f in out] if isinstance(out, list) else resample(out)
