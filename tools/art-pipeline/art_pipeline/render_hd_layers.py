"""Layered `render-hd` machines (F007 direction B, T621): a static base, an overlay strip for the moving assembly, and half-resolution emissive and shadow
layers that keep the base canvas rectangle and pivot (brief B sections 3, 5, 6, 7, 13 and 13.7; contracts/art-pipeline-v2.md).

`render_hd.py` post-processes equal-size passes of one frame. A layered machine has four layer kinds of different size, so this module adds, in the same
style (pure Python plus Pillow, every check returns a `CheckResult`):

- the crop plan: one canvas for base, emissive and shadow (the union of their content plus padding, aligned to even pixels so a half-resolution pixel
  covers exactly two by two canvas pixels), one pivot, and one separate canvas for the union of the overlay frames, with its offset to the base canvas;
- the shadow strength conversion (strength cap, content cut) and the premultiplied-edge fix for beauty layers;
- the checks that the equal-size contract could not state: alignment in canvas space after upsampling (OQ-5, section 13.7), emissive within the union of
  the base and every overlay frame, the marker keep-out, the indicator ring contrast, flash on the composite, noise from two seeds, and memory with the
  levered and the unlevered figure.
"""
from __future__ import annotations

import math
from dataclasses import dataclass

from PIL import Image

from . import checks_v2 as c2
from .checks import CheckResult, check_flash
from .color import contrast_ratio

HALF = 2
#: Strength values below this (of 255) are invisible in an 8-bit multiply and are cut, so the shadow does not grow the canvas with its faint tail.
SHADOW_CUT = 3
#: The F006 indicator geometry (CueAnchors.F006) at 128 px per world unit: art px at 24 per unit times 128 / 24.
SCALE_F006_TO_B = 128.0 / 24.0
INDICATOR_OFFSET_F006 = (20.0, 12.0)          # right, above the pivot
UPGRADE_OFFSET_F006 = (-18.0, 12.0)
PLATE_HALF_F006 = 13.0                         # 26 px plate
#: The marker keep-out boxes M1 and M2 (CueAnchors.KeepOutBox(1), (2)) in world units: x -0.6875..0.2708, y 0.9375..1.3958 above the pivot.
KEEPOUT_WORLD = (-0.6875, 0.2708, 0.9375, 1.3958)


def _alpha(img: Image.Image) -> Image.Image:
    return img.convert("RGBA").getchannel("A")


def union(boxes):
    boxes = [b for b in boxes if b]
    if not boxes:
        return None
    return (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))


def scaled_box(box, k):
    return (box[0] * k, box[1] * k, box[2] * k, box[3] * k)


# --- shadow, edges ------------------------------------------------------------------------------------------------

def shadow_layer(raw: Image.Image, cap: float, tint: tuple[int, int, int], cut: int = SHADOW_CUT) -> Image.Image:
    """The raw shadow-catcher render to the stored layer: alpha = strength (the raw alpha scaled so full shadow is `cap`, values under `cut` zeroed),
    RGB = the constant cool multiply tint (a material constant at runtime; kept in the PNG only so the layer is viewable)."""
    a = _alpha(raw).point(lambda v: 0 if round(v * cap) < cut else round(v * cap))
    out = Image.new("RGBA", raw.size, tuple(tint) + (0,))
    out.putalpha(a)
    return out


def dilate_edges(img: Image.Image, radius: int = 2) -> Image.Image:
    """Colour of fully transparent pixels within `radius` px of content = the mean of their filled neighbours (alpha stays 0), so bilinear filtering and
    mips do not bleed black (TA-7). Same rule as render_hd.dilate_colour, restricted to the pixels near content for speed."""
    img = img.convert("RGBA")
    w, h = img.size
    px = img.load()
    filled = [[px[x, y][3] > 0 for x in range(w)] for y in range(h)]
    for _ in range(radius):
        updates = []
        for y in range(h):
            for x in range(w):
                if filled[y][x]:
                    continue
                acc = [0, 0, 0]
                n = 0
                for dy in (-1, 0, 1):
                    yy = y + dy
                    if yy < 0 or yy >= h:
                        continue
                    for dx in (-1, 0, 1):
                        xx = x + dx
                        if 0 <= xx < w and filled[yy][xx]:
                            p = px[xx, yy]
                            acc[0] += p[0]
                            acc[1] += p[1]
                            acc[2] += p[2]
                            n += 1
                if n:
                    updates.append((x, y, (acc[0] // n, acc[1] // n, acc[2] // n, 0)))
        for x, y, v in updates:
            px[x, y] = v
            filled[y][x] = True
    return img


# --- crop plan ---------------------------------------------------------------------------------------------------

@dataclass
class CropPlan:
    base_box: tuple[int, int, int, int]            # crop box in the raw 128 px render (even left/top/right/bottom)
    pivot_px: tuple[float, float]                  # the projected origin in the base canvas, top-left origin
    overlay_box: tuple[int, int, int, int]         # crop box of the overlay frames in the raw render
    overlay_pivot_px: tuple[float, float]          # the same origin in the overlay canvas (may lie outside it)
    overlay_offset_px: tuple[int, int]             # top-left of the overlay canvas inside the base canvas (may be negative)
    padding: int

    @property
    def canvas(self):
        return (self.base_box[2] - self.base_box[0], self.base_box[3] - self.base_box[1])

    @property
    def overlay_canvas(self):
        return (self.overlay_box[2] - self.overlay_box[0], self.overlay_box[3] - self.overlay_box[1])


def plan_crops(base_raw: Image.Image, emissive_raw: Image.Image, shadow_layer_raw: Image.Image, overlays_raw: list[Image.Image], padding: int = 4) -> CropPlan:
    """base_raw and the overlays are `render px` canvases at 128 px per unit; emissive and shadow are half that size. The origin projects to the centre
    of the render. All boxes are returned in 128 px units of the raw render."""
    boxes = [_alpha(base_raw).getbbox(), scaled_box(_alpha(emissive_raw).getbbox() or (0, 0, 0, 0), HALF) if _alpha(emissive_raw).getbbox() else None,
             scaled_box(_alpha(shadow_layer_raw).getbbox(), HALF) if _alpha(shadow_layer_raw).getbbox() else None]
    u = union(boxes)
    if u is None:
        raise ValueError("no layer has content")
    x0, y0 = (u[0] - padding) // 2 * 2, (u[1] - padding) // 2 * 2
    x1, y1 = -(-(u[2] + padding) // 2) * 2, -(-(u[3] + padding) // 2) * 2
    centre = (base_raw.width / 2.0, base_raw.height / 2.0)
    ov = union([_alpha(o).getbbox() for o in overlays_raw])
    if ov is None:
        raise ValueError("no overlay has content")
    o0, o1 = (ov[0] - padding, ov[1] - padding), (ov[2] + padding, ov[3] + padding)
    return CropPlan((x0, y0, x1, y1), (centre[0] - x0, centre[1] - y0), (o0[0], o0[1], o1[0], o1[1]), (centre[0] - o0[0], centre[1] - o0[1]),
                    (o0[0] - x0, o0[1] - y0), padding)


# --- compositing -------------------------------------------------------------------------------------------------

def place(base_size: tuple[int, int], layer: Image.Image, offset: tuple[int, int]) -> Image.Image:
    """The layer pasted into a transparent canvas of the base size at `offset` (clipped), for composites and for the checks in canvas space."""
    out = Image.new("RGBA", base_size, (0, 0, 0, 0))
    out.paste(layer.convert("RGBA"), offset)
    return out


def composite_body(base: Image.Image, overlay: Image.Image, offset: tuple[int, int]) -> Image.Image:
    return Image.alpha_composite(base.convert("RGBA"), place(base.size, overlay, offset))


def upsample(layer: Image.Image, size: tuple[int, int]) -> Image.Image:
    return layer.convert("RGBA").resize(size, Image.Resampling.BILINEAR)


def composite_lit(body: Image.Image, emissive: Image.Image, gain: float = 1.0) -> Image.Image:
    return c2.composite_additive(body, upsample(emissive, body.size), gain)


# --- checks ------------------------------------------------------------------------------------------------------

def check_layered_alignment(base: Image.Image, emissive: Image.Image, shadow: Image.Image, overlays: list[Image.Image], overlay_offset: tuple[int, int],
                            padding: int, alpha_tol: int = 2) -> CheckResult:
    """OQ-5 / section 13.7: (1) emissive and shadow are exactly half the base canvas (the same rectangle and pivot, only the pixels per unit differ); (2) the union
    of base, emissive and shadow content, compared in canvas space, is the canvas minus padding (within one pixel for the half-resolution rounding), so no
    layer was trimmed on its own; (3) the emissive layer lies within the union of the base and every overlay frame (a half-resolution pixel may touch the
    boundary of its 2 x 2 block: compared against the block maximum); (4) every overlay frame lies inside its own canvas with the padding kept."""
    problems = []
    cw, ch = base.size
    if emissive.size != (cw // HALF, ch // HALF) or cw % HALF or ch % HALF:
        problems.append("emissive %s is not half of the base canvas %s" % (list(emissive.size), [cw, ch]))
    if shadow.size != (cw // HALF, ch // HALF):
        problems.append("shadow %s is not half of the base canvas %s" % (list(shadow.size), [cw, ch]))
    if not problems:
        boxes = [_alpha(base).getbbox()]
        for layer in (emissive, shadow):
            b = _alpha(layer).getbbox()
            boxes.append(scaled_box(b, HALF) if b else None)
        u = union(boxes)
        want = (padding, padding, cw - padding, ch - padding)
        if u is None or any(abs(a - b) > 1 for a, b in zip(u, want)):
            problems.append("union bbox %s is not the canvas %s minus padding %d" % (list(u) if u else None, [cw, ch], padding))
    leaked = 0
    if emissive.size == (cw // HALF, ch // HALF):
        beauty = _alpha(base)
        for o in overlays:
            placed = place(base.size, o, overlay_offset).getchannel("A")
            beauty = _max_alpha(beauty, placed)
        block_max = _block_max(beauty)
        e, b = _alpha(emissive).load(), block_max.load()
        for y in range(emissive.height):
            for x in range(emissive.width):
                if e[x, y] > b[x, y] + alpha_tol:
                    leaked += 1
        if leaked:
            problems.append("%d emissive pixels lie outside the union of the beauty layers" % leaked)
    for i, o in enumerate(overlays):
        box = _alpha(o).getbbox()
        if box is None or box[0] < padding or box[1] < padding or box[2] > o.width - padding or box[3] > o.height - padding:
            problems.append("overlay %d content %s touches the overlay canvas edge %s" % (i, list(box) if box else None, list(o.size)))
    return CheckResult("layer_alignment", not problems, {"problems": problems, "emissiveOutsideBeauty": leaked, "alphaTolerance": alpha_tol,
                                                         "canvas": [cw, ch], "overlayOffset": list(overlay_offset)})


def _max_alpha(a: Image.Image, b: Image.Image) -> Image.Image:
    from PIL import ImageChops
    return ImageChops.lighter(a, b)


def _block_max(alpha: Image.Image) -> Image.Image:
    from PIL import ImageFilter
    w, h = alpha.size
    m = alpha.filter(ImageFilter.MaxFilter(3))               # a 3 x 3 maximum covers the 2 x 2 block and the half-pixel footprint of a bilinear upsample
    return m.resize((w // HALF, h // HALF), Image.Resampling.NEAREST)


def indicator_geometry(pivot_px: tuple[float, float]) -> dict:
    """Anchor centres, plate half size and keep-out box in canvas px (top-left origin) from the F006 constants scaled to 128 px per unit."""
    k = SCALE_F006_TO_B
    px, py = pivot_px
    ind = (px + INDICATOR_OFFSET_F006[0] * k, py - INDICATOR_OFFSET_F006[1] * k)
    upg = (px + UPGRADE_OFFSET_F006[0] * k, py - UPGRADE_OFFSET_F006[1] * k)
    x0, x1, y0, y1 = KEEPOUT_WORLD
    keep = (px + x0 * 128.0, py - y1 * 128.0, px + x1 * 128.0, py - y0 * 128.0)
    return {"indicator": ind, "upgrade": upg, "plateHalf": PLATE_HALF_F006 * k, "keepOut": keep}


def check_keepout_layers(frames: list[Image.Image], box: tuple[float, float, float, float]) -> CheckResult:
    """No pixel with alpha above a hair inside the marker keep-out box, in any composite frame (the markers stay fully visible, brief section 9.3)."""
    x0, y0, x1, y1 = (int(math.floor(box[0])), int(math.floor(box[1])), int(math.ceil(box[2])), int(math.ceil(box[3])))
    bad = []
    for i, f in enumerate(frames):
        px = f.load()
        hits = [(x, y) for y in range(max(0, y0), min(f.height, y1)) for x in range(max(0, x0), min(f.width, x1)) if px[x, y][3] > 8]
        if hits:
            bad.append({"frame": i, "pixels": len(hits), "first": list(hits[0])})
    return CheckResult("marker_keepout", not bad, {"boxPx": [x0, y0, x1, y1], "badFrames": bad})


def check_anchors_on_body(frames: list[Image.Image], anchors: dict[str, tuple[float, float]]) -> CheckResult:
    bad = []
    for i, f in enumerate(frames):
        for name, (x, y) in anchors.items():
            if not (0 <= int(x) < f.width and 0 <= int(y) < f.height) or f.getpixel((int(x), int(y)))[3] != 255:
                bad.append({"frame": i, "anchor": name, "at": [round(x, 2), round(y, 2)]})
    return CheckResult("indicator_anchor", not bad, {"anchors": {k: [round(v[0], 2), round(v[1], 2)] for k, v in anchors.items()}, "bad": bad})


def check_ring_contrast(frames: list[Image.Image], anchor: tuple[float, float], half: float, fills: dict[str, tuple[int, int, int]], outline: tuple[int, int, int],
                        band: int = 8, need: float = c2.CONTRAST_NONTEXT) -> CheckResult:
    """The plated indicator hides the pixels under it, so the contrast that counts is the ring `band` px wide just outside the plate box: for every opaque
    (alpha 255) machine pixel there, the plate fill or the plate outline reaches `need`:1 ("3:1 fill or outline", contract). Measured per fill and over all
    frames; the share and the worst value are reported (the value is the best of fill and outline at the worst pixel)."""
    out = {}
    cx, cy = anchor
    for name, fill in fills.items():
        total = ok = 0
        worst = float("inf")
        worst_at = None
        for fi, f in enumerate(frames):
            px = f.load()
            for y in range(max(0, int(cy - half - band)), min(f.height, int(cy + half + band) + 1)):
                for x in range(max(0, int(cx - half - band)), min(f.width, int(cx + half + band) + 1)):
                    if abs(x + 0.5 - cx) < half and abs(y + 0.5 - cy) < half:
                        continue
                    p = px[x, y]
                    if p[3] != 255:
                        continue
                    total += 1
                    best = max(contrast_ratio(fill, p[:3]), contrast_ratio(outline, p[:3]))
                    if best < worst:
                        worst, worst_at = best, [fi, x, y]
                    ok += best >= need
        out[name] = {"pixels": total, "shareOk": round(ok / total, 4) if total else 1.0, "worstBest": round(worst, 3) if total else None, "worstAt": worst_at}
    passed = all(r["shareOk"] >= 1.0 for r in out.values())
    return CheckResult("indicator_contrast", passed, {"need": need, "plateHalfPx": round(half, 2), "bandPx": band, "perFill": out})


def check_flash_layers(bodies: list[Image.Image], emissive: Image.Image, fps: int) -> CheckResult:
    """Flash on the body plus emissive composite of every loop frame (the emissive layer is one still, so it adds the same light to every frame)."""
    r = check_flash([composite_lit(b, emissive) for b in bodies], fps)
    return CheckResult("flash", r.passed, r.details)


def check_noise(a: Image.Image, b: Image.Image, max_de: float = c2.REPRO_DELTA_E_MAX, min_share: float = c2.REPRO_PIXEL_SHARE_MIN) -> CheckResult:
    """The noise metric of brief section 2 (the sample count is raised until it passes): two renders that differ only in the Cycles seed must agree within
    delta E `max_de` on `min_share` of the covered pixels. A pass means the noise is below the reproducibility tolerance, not that it is zero."""
    d = c2.delta_e_share(a, b, max_de)
    return CheckResult("noise", (not d["sizeMismatch"]) and d["share"] >= min_share,
                       {"deltaEMax": max_de, "pixelShareMin": min_share, "pixelShare": round(d["share"], 6), "worstDeltaE": d["maxDeltaE"], "coveredPixels": d["pixels"]})


# --- memory -------------------------------------------------------------------------------------------------------

def memory_rows(base_size, overlay_size, overlay_frames, emissive_size, shadow_size, mips=False) -> list[dict]:
    return [
        {"name": "base", "width": base_size[0], "height": base_size[1], "format": "ASTC_6x6", "mips": mips, "frames": 1, "material": "body"},
        {"name": "overlay", "width": overlay_size[0], "height": overlay_size[1], "format": "ASTC_6x6", "mips": mips, "frames": overlay_frames, "material": "body"},
        {"name": "emissive", "width": emissive_size[0], "height": emissive_size[1], "format": "ASTC_4x4", "mips": mips, "frames": 1, "material": "emissive-additive"},
        {"name": "shadow", "width": shadow_size[0], "height": shadow_size[1], "format": "R8", "mips": mips, "frames": 1, "material": "shadow-multiply"},
    ]


def unlevered_rows(base_size, frames, mips=False) -> list[dict]:
    """The R05 basis for one machine at `frames` frames (brief section 13.3): every frame a full canvas in ASTC 6x6, a full-resolution emissive strip in
    ASTC 6x6 and one full-resolution R8 shadow still. No overlay, no half resolution (levers L1 to L4 off)."""
    return [
        {"name": "beauty-frames", "width": base_size[0], "height": base_size[1], "format": "ASTC_6x6", "mips": mips, "frames": frames, "material": "body"},
        {"name": "emissive-frames", "width": base_size[0], "height": base_size[1], "format": "ASTC_6x6", "mips": mips, "frames": frames, "material": "emissive-additive"},
        {"name": "shadow", "width": base_size[0], "height": base_size[1], "format": "R8", "mips": mips, "frames": 1, "material": "shadow-multiply"},
    ]


def memory_report(base_size, overlay_size, overlay_frames, emissive_size, shadow_size, budget: int) -> dict:
    """Levered (as built) and unlevered (R05 basis) texture memory of the machine, no mips, one mip level (+25 %) and a full chain (+33 %), and the share of `budget`."""
    out = {}
    for label, rows_fn in (("levered", lambda m: memory_rows(base_size, overlay_size, overlay_frames, emissive_size, shadow_size, m)),
                           ("unlevered", lambda m: unlevered_rows(base_size, overlay_frames, m))):
        plain = c2.estimate_family_memory(rows_fn(False))["bytes"]
        chain = c2.estimate_family_memory(rows_fn(True))["bytes"]
        out[label] = {"bytesNoMips": plain, "bytesOneMipLevel": int(math.ceil(plain * 1.25)), "bytesFullChain": chain,
                      "shareOfBudgetNoMips": round(plain / budget, 4), "setPassMaterials": c2.estimate_family_memory(rows_fn(False))["setPassMaterials"]}
    out["budgetBytes"] = budget
    return out


def shelf_pack(sizes: list[tuple[int, int]], page: int = 512, padding: int = 2) -> dict:
    """A shelf-packer upper bound of the Sprite Atlas v2 page count for rectangular canvases (Unity's tight packing may do better): pages of `page` x `page`,
    sorted by height, `padding` px between and around. Reports the pages and their RGBA32-equivalent bytes (the unit of the 1 MiB page rule)."""
    items = sorted(((w + padding, h + padding) for w, h in sizes), key=lambda s: -s[1])
    pages: list[list[tuple[int, int, int]]] = []          # per page: shelves as (y, height, used width)
    for w, h in items:
        if w + padding > page or h + padding > page:
            raise ValueError("sprite %dx%d does not fit a %d px page" % (w - padding, h - padding, page))
        placed = False
        for shelves in pages:
            for i, (y, sh, used) in enumerate(shelves):
                if h <= sh and used + w + padding <= page:
                    shelves[i] = (y, sh, used + w)
                    placed = True
                    break
            if placed:
                break
            y_next = shelves[-1][0] + shelves[-1][1]
            if y_next + h + padding <= page:
                shelves.append((y_next, h, padding + w))
                placed = True
                break
        if not placed:
            pages.append([(padding, h, padding + w)])
    return {"pages": len(pages), "pageSize": page, "bytesRgba32PerPage": page * page * 4, "bytesRgba32": len(pages) * page * page * 4}


# --- highlight clipping and hull / plate separation (Art Director round 1) ---------------------------------------------

CLIP_LEVEL = 250
CLIP_SHARE_MAX = 0.02
SEAM_SCALE = 0.43
SEAM_BAND = 2
SEAM_RATIO_MIN = 1.5


def clipped_share(img: Image.Image, level: int = CLIP_LEVEL) -> float:
    """Share of the colour channels of the fully opaque pixels that lie above `level` of 255 (Standard view transform, sRGB)."""
    px = img.convert("RGBA").load()
    total = clip = 0
    for y in range(img.height):
        for x in range(img.width):
            p = px[x, y]
            if p[3] == 255:
                total += 3
                clip += (p[0] > level) + (p[1] > level) + (p[2] > level)
    return clip / total if total else 0.0


def check_highlight_clip(frames: list[Image.Image], limit: float = CLIP_SHARE_MAX) -> CheckResult:
    """No more than `limit` of the opaque channels above 250/255 in any composite frame (a washed-out render clips its lit planes)."""
    shares = [clipped_share(f) for f in frames]
    worst = max(shares) if shares else 0.0
    return CheckResult("highlight_clip", worst <= limit, {"level": CLIP_LEVEL, "limit": limit, "worstShare": round(worst, 5), "baseShare": round(shares[0], 5) if shares else None})


def _rel_lum(r: float, g: float, b: float) -> float:
    def lin(c):
        c /= 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return 0.2126 * lin(r) + 0.7152 * lin(g) + 0.0722 * lin(b)


def check_seam_separation(body: Image.Image, mask: Image.Image, scale: float = SEAM_SCALE, band: int = SEAM_BAND, need: float = SEAM_RATIO_MIN) -> CheckResult:
    """The machine must separate from its plate at 1x: on a thumbnail at `scale` (the phone fit-all planning scale, 0.43), the mean relative luminance of the hull
    pixels within `band` thumbnail px of the plate and of the plate pixels within `band` px of the hull differ by at least `need`:1 ((hi + 0.05) / (lo + 0.05)).
    `mask` has the size of `body`: red = hull, blue = plate (green is the reserved capture key) (anything else is neither); edges are area-averaged and classified by the larger share (above 0.5)."""
    tw, th = max(1, round(body.width * scale)), max(1, round(body.height * scale))
    b = body.convert("RGBA")
    pre = Image.new("RGBA", b.size)
    bp, pp = b.load(), pre.load()
    for y in range(b.height):
        for x in range(b.width):
            r, g, bl, a = bp[x, y]
            pp[x, y] = (r * a // 255, g * a // 255, bl * a // 255, a)
    t = pre.resize((tw, th), Image.Resampling.BOX)
    m = mask.convert("RGBA").resize((tw, th), Image.Resampling.BOX)
    tp, mp = t.load(), m.load()
    hull, plate = set(), set()
    for y in range(th):
        for x in range(tw):
            if tp[x, y][3] < 128:
                continue
            r, bl = mp[x, y][0], mp[x, y][2]
            if r > 127 and r >= bl:
                hull.add((x, y))
            elif bl > 127:
                plate.add((x, y))

    def near(pt, group):
        for dy in range(-band, band + 1):
            for dx in range(-band, band + 1):
                if (pt[0] + dx, pt[1] + dy) in group:
                    return True
        return False

    def mean_lum(points):
        if not points:
            return None
        acc = 0.0
        for (x, y) in points:
            r, g, bl, a = tp[x, y]
            acc += _rel_lum(r * 255 / a, g * 255 / a, bl * 255 / a)
        return acc / len(points)

    hull_seam = [p for p in hull if near(p, plate)]
    plate_seam = [p for p in plate if near(p, hull)]
    lh, lp = mean_lum(hull_seam), mean_lum(plate_seam)
    if lh is None or lp is None:
        return CheckResult("seam_separation", False, {"problem": "no hull / plate seam found", "hullPixels": len(hull), "platePixels": len(plate)})
    ratio = (max(lh, lp) + 0.05) / (min(lh, lp) + 0.05)
    return CheckResult("seam_separation", ratio >= need, {"thumbnail": [tw, th], "scale": scale, "bandPx": band, "need": need, "ratio": round(ratio, 3),
                                                        "hullSeamMeanLum": round(lh, 4), "plateSeamMeanLum": round(lp, 4), "hullSeamPixels": len(hull_seam),
                                                        "plateSeamPixels": len(plate_seam)})
