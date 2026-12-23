"""F007 R1 (T655 remediation): the warm V2 ground, walls and pads of look C, and the lifted ore light band.

The owner picked "V2, but the lights of V1" (mockups/r1/README.md): V2's colours for the floor, pads and ground, V1's dusk sky. The deck itself is the lit-floor shader (`_DeckGain` of the floor
materials tints the unchanged floor tile); the unlit sprites are graded here. The grade is a pure function of the committed T628 pixels, no random numbers, no model:

* a tone map for a class of pieces: the display luma of a pixel (Rec. 709 weights on the sRGB bytes) selects a position t on a three-anchor ramp of display colours, `t = 0.5 + (luma - mid) / span`,
  so the structure of the render (panel seams, bolts, shading) stays and only the colour changes. Alpha is untouched; the colour of transparent pixels is graded too (no fringe);
* the ore pile keeps its own hues and only lifts its light band (a smooth gain on the lights, a small warm shift).

The ungraded T628 outputs of the graded pieces are kept in `r1/environment-src/<family>/` (byte copies, the input of this step), so that the step can run without the Blender raw renders; with
the raw renders present the driver crops them and applies the same function. The driver (`pipeline_c_environment.py`) calls `grade(asset_id, image)`.
"""
from __future__ import annotations

from PIL import Image

#: class -> (anchors t = 0, 0.5, 1 as display RGB, luma at t = 0.5, luma span that maps to t 0 .. 1)
CLASSES = {
    # the outer ground: warm dark earth (owner, 2026-12-22: warmer), kept above the void floor (Y 0.028) at every pixel
    "ground": ([(57, 45, 48), (69, 55, 56), (87, 71, 68)], 69.0, 36.0),
    # the finish tier 1 patch on the deck: the V2 warm grey-tan of the lit deck (about 118, 112, 113)
    "patch": ([(84, 79, 82), (120, 114, 114), (158, 150, 148)], 95.0, 120.0),
    # the yard wall, kerbs, buttress and corner pilaster: V2's warm brown, lighter than the ground (wall over ground at least 1.3:1)
    "structure": ([(68, 44, 46), (106, 68, 62), (160, 110, 92)], 97.0, 110.0),
    # cosmetic infrastructure and the gantry: darker warm metal, no bright warm tone (lamps and cues stay the only lit tones)
    "metal": ([(42, 33, 48), (72, 55, 64), (122, 94, 92)], 85.0, 130.0),
    # the slot plates (pads): dark and nearly neutral, so the machines separate from them by value and the build-here mark reads on them
    "pad": ([(36, 34, 44), (56, 54, 64), (88, 84, 94)], 74.0, 90.0),
}

#: asset id -> class; the ore deposits use `lift_ore`
ASSET_CLASS = {
    "f007-c-env-ground": "ground",
    "f007-c-env-site-patch-t1": "patch",
    "f007-c-env-kerb-front": "structure",
    "f007-c-env-kerb-side": "structure",
    "f007-c-env-kerb-back": "structure",
    "f007-c-env-wall-back": "structure",
    "f007-c-env-wall-side": "structure",
    "f007-c-env-buttress": "structure",
    "f007-c-env-wall-corner": "structure",
    "f007-c-env-gantry-upright": "metal",
    "f007-c-env-gantry-truss": "metal",
    "f007-c-env-gantry-lamp": "metal",
    "f007-c-env-conduit": "metal",
    "f007-c-env-tank": "metal",
    "f007-c-env-walkway": "metal",
    "f007-c-env-rail": "metal",
    "f007-c-env-drain": "metal",
    "f007-c-slot-empty": "pad",
    "f007-c-slot-occupied": "pad",
    "f007-c-slot-locked": "pad",
    "f007-c-deposit-s1": "ore",
    "f007-c-deposit-s2": "ore",
    "f007-c-deposit-s3": "ore",
}

#: the ore light band: gain on the lights (luma 52 to 112 smooth), and the warm shift on the same weight
ORE_GAIN = 0.40
ORE_RED = 0.05
ORE_BLUE = 0.07
ORE_LUMA = (52.0, 112.0)


def luma(r: int, g: int, b: int) -> float:
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def _smooth(x: float) -> float:
    x = min(1.0, max(0.0, x))
    return x * x * (3.0 - 2.0 * x)


def _ramp(anchors, t: float):
    t = min(1.0, max(0.0, t))
    a, b, u = (anchors[0], anchors[1], t * 2.0) if t <= 0.5 else (anchors[1], anchors[2], (t - 0.5) * 2.0)
    return tuple(int(round(a[i] + (b[i] - a[i]) * u)) for i in range(3))


def _lut(name: str):
    anchors, mid, span = CLASSES[name]
    return [_ramp(anchors, 0.5 + (v - mid) / span) for v in range(256)]


def lift_ore(img: Image.Image) -> Image.Image:
    out = img.convert("RGBA")
    data = []
    for r, g, b, a in out.getdata():
        s = _smooth((luma(r, g, b) - ORE_LUMA[0]) / (ORE_LUMA[1] - ORE_LUMA[0]))
        k = 1.0 + ORE_GAIN * s
        data.append((min(255, int(round(r * k * (1.0 + ORE_RED * s)))), min(255, int(round(g * k))), min(255, int(round(b * k * (1.0 - ORE_BLUE * s)))), a))
    out.putdata(data)
    return out


def grade(asset_id: str, img: Image.Image) -> Image.Image:
    """The R1 grade of one piece; a piece that is not graded is returned unchanged."""
    name = ASSET_CLASS.get(asset_id)
    if name is None:
        return img
    if name == "ore":
        return lift_ore(img)
    lut = _lut(name)
    out = img.convert("RGBA")
    out.putdata([lut[int(round(luma(r, g, b)))] + (a,) for r, g, b, a in out.getdata()])
    return out


def is_graded(asset_id: str) -> bool:
    return asset_id in ASSET_CLASS
