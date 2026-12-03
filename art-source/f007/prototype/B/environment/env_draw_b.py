"""F007 direction B, T623: the PIL-drawn environment art (sky, far silhouette, selection frame, lock labels and the effects) of the real world.

Direction B draws its world from Blender renders at 128 PPU with bilinear filtering (brief B section 4). The pieces that are not 3D forms are drawn here, on the scripted route: a smooth
sky gradient, a flat far silhouette of low sheds, a selection frame and the lock labels in the UI tones, and the effect frames, which are the A effect drawings resampled by 8/3 (48 to
128 PPU) with a Lanczos filter on premultiplied alpha so that the soft edge matches the rendered machines. No random numbers: every sprite is a pure function of the palettes.
"""
from __future__ import annotations

import importlib.util
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
A_ENV = HERE.parent.parent / "A" / "environment"

_spec = importlib.util.spec_from_file_location("env_draw_a_for_b", A_ENV / "env_draw.py")
ea = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(ea)

SCALE = 8.0 / 3.0  # 128 PPU over 48 PPU
SS = 4  # supersampling of the drawn shapes

SLOT_CANVAS = (288, 176)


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


def sky_zenith() -> Image.Image:
    return Image.new("RGBA", (128, 128), colour("dusk_sky_0") + (255,))


def sky_band() -> Image.Image:
    """The horizon band (128 x 504, tileable horizontally): a smooth gradient from dusk_sky_0 (top) to dusk_sky_1 (bottom)."""
    top, bottom = colour("dusk_sky_0"), colour("dusk_sky_1")
    img = Image.new("RGBA", (128, 504))
    for y in range(504):
        t = y / 503.0
        t = t * t * (3 - 2 * t)  # smoothstep: the zenith block above stays flat, the horizon tone settles
        c = tuple(round(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,)
        for x in range(128):
            img.putpixel((x, y), c)
    return img


#: (width, height, sawtooth teeth) of the far sheds, left to right; the widths sum to the 496 px tile so the silhouette repeats seamlessly
SHEDS = [(48, 44, 0), (64, 60, 4), (40, 36, 0), (72, 52, 4), (56, 40, 0), (64, 56, 4), (48, 32, 0), (40, 48, 0), (64, 38, 4)]


FOOT_ROWS = 18
FOOT_MUL = 0.62


def silhouette() -> Image.Image:
    """Anonymous far site mass (496 x 128, tileable horizontally, pivot at the bottom centre): flat dusk_far_0 low sheds with pitched and sawtooth roofs, no stacks, pylons or towers."""
    w, h = 496, 128
    mask = Image.new("L", (w * SS, h * SS), 0)
    d = ImageDraw.Draw(mask)
    x = 0
    for width, height, teeth in SHEDS:
        top = (h - height) * SS
        left, right = x * SS, (x + width) * SS
        if teeth:
            step = (right - left) // teeth
            pts = [(left, h * SS), (left, top + 10 * SS)]
            for i in range(teeth):
                pts.append((left + i * step, top + 10 * SS))
                pts.append((left + (i + 1) * step, top))
                pts.append((left + (i + 1) * step, top + 10 * SS))
            pts += [(right, top + 10 * SS), (right, h * SS)]
            d.polygon(pts, fill=255)
        else:
            ridge = 5 * SS
            d.polygon([(left, h * SS), (left, top + ridge), ((left + right) // 2, top), (right, top + ridge), (right, h * SS)], fill=255)
        x += width
    mask = mask.resize((w, h), Image.BOX)
    img = Image.new("RGBA", (w, h), colour("dusk_far_0") + (0,))
    # a base haze row: the foot of the skyline is darker than the ground and the sky band, so the horizon reads as an edge and not as a seam (T623 remediation M2)
    foot = tuple(round(c * FOOT_MUL) for c in colour("dusk_far_0"))
    px = img.load()
    for y in range(h - FOOT_ROWS, h):
        t = (y - (h - FOOT_ROWS)) / max(FOOT_ROWS - 1, 1)
        for x in range(w):
            base = colour("dusk_far_0")
            px[x, y] = tuple(round(base[i] + (foot[i] - base[i]) * t) for i in range(3)) + (0,)
    img.putalpha(mask)
    return img


def selection_frame() -> Image.Image:
    """The selection frame on the 288 x 176 plate canvas: an ink keyline around a 4 px ui_accent line, fully inside the canvas."""
    w, h = SLOT_CANVAS
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for inset, name, width in ((3, "ink_0", 2), (5, "ui_accent", 4), (9, "ink_0", 2)):
        box = (inset * SS, inset * SS, (w - inset) * SS - 1, (h - inset) * SS - 1)
        d.rounded_rectangle(box, radius=8 * SS, outline=colour(name) + (255,), width=width * SS)
    return img.convert("RGBa").resize((w, h), Image.BOX).convert("RGBA")


def lock_label(level: int) -> Image.Image:
    """The label of a locked location: the A padlock and digit drawing, cropped around the slab centre and resampled to the 288 x 176 plate canvas."""
    src = ea.lock_label(level)
    cx, cy = ea.SLAB_C
    crop = src.crop((cx - 54, cy - 33, cx + 54, cy + 33))
    return resample(crop)


def fx(name: str):
    """An effect of A resampled to 128 PPU: a frame list or one image."""
    fn = {
        "pop": ea.fx_pop_frames, "glint": ea.fx_glint_frames, "spark": ea.fx_spark_frames, "steam": ea.fx_steam_frames, "dust": ea.fx_dust_frames,
        "highlight": ea.fx_highlight, "vein-chip": ea.vein_chip_frames, "deposit-highlight": ea.deposit_highlight,
    }[name]
    out = fn()
    return [resample(f) for f in out] if isinstance(out, list) else resample(out)
