"""F007 R1.1 mockups (T689): paint-overs of committed R1 engine captures.

Three variants on identical game situations:
  A  "Verfeinertes R1"                 refined R1 (materials, cues, cables, composition)
  B  "Lebendige Industriewelt"         living industrial world (belts with goods, loading yard)
  C  "Hochwertige Miniaturwelt"        high-quality industrial miniature (depth, light, growth, styled UI)

Scenes per variant: half build-out (emuP partial), full build-out (emuP dense),
machine card open (phoneP-card framing, world taken from emuP dense).

Pillow only; no generative model, no download, no GPU. Deterministic: run twice,
get byte-identical PNGs. Run from the repository root:

    python specs/007-stylized-industrial-visual-reboot/mockups/r1-1/tools/make_r1_1_mockups.py
"""
import colorsys
import json
import os
from PIL import Image, ImageChops, ImageDraw, ImageFilter

FEATURE = "specs/007-stylized-industrial-visual-reboot"
CAP = FEATURE + "/reviews/comparison-r1/"
OUT = FEATURE + "/mockups/r1-1/img"

SRC = {
    "half": "C-proposed-emuP-t100-partial",
    "full": "C-proposed-emuP-t100-dense",
    "card": "C-proposed-phoneP-card-t100-dense",
}
GREEN = (0, 255, 0)
NAVY = (31, 41, 55)

# Machine states visible in the captures (slot -> state); measured from the PNGs.
UPGRADE = {"half": [], "full": [2, 7]}
PROBLEM = {"half": [7], "full": [0, 1, 3, 9, 11]}
RUNNING = {"half": [0, 1, 5, 6], "full": [4, 5, 6, 8, 10]}
SELECTED_CARD_SLOT = 9  # the card text reads "Smelter - level 54"; slot 9 is a smelter

# Deck geometry in emuP source pixels (measured).
DECK_TOP, DECK_BOTTOM, RAIL_BOTTOM, ACTION_BAR = 656, 1604, 1676, 2261
VEIN_BOX = (40, 836, 192, 930)
VEIN_SHIFT = 42
DEPOT = (850, 1270, 1036, 1412)


# ----------------------------------------------------------------- helpers
def hsv(c):
    return colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)


def rgb(h, s, v):
    r, g, b = colorsys.hsv_to_rgb(h % 1.0, max(0, min(1, s)), max(0, min(1, v)))
    return (round(r * 255), round(g * 255), round(b * 255))


def noise(x, y, scale=2):
    x //= scale
    y //= scale
    n = (x * 73856093) ^ (y * 19349663) ^ 0x5bd1e995
    n = (n ^ (n >> 13)) * 1274126177
    return ((n >> 8) & 1023) / 1023.0 - 0.5


def mix(a, b, t):
    return tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def load_layout(name):
    with open(CAP + name + "-layout.json", encoding="utf-8") as f:
        return json.load(f)


def body_mask(name):
    """L image: 255 where a machine body is, from the capture's flat-albedo body mask."""
    m = Image.open(CAP + name + "-bodymask.png").convert("RGB")
    out = Image.new("L", m.size, 0)
    mp, op = m.load(), out.load()
    for y in range(m.size[1]):
        for x in range(m.size[0]):
            if mp[x, y] != GREEN:
                op[x, y] = 255
    return out, m


def glow(size, color, radius, strength):
    """RGBA radial glow sprite."""
    d = radius * 2
    g = Image.new("L", (d, d), 0)
    ImageDraw.Draw(g).ellipse((radius * 0.35, radius * 0.35, d - radius * 0.35, d - radius * 0.35), fill=255)
    g = g.filter(ImageFilter.GaussianBlur(radius * 0.32)).point(lambda p: int(p * strength))
    sprite = Image.new("RGBA", (d, d), color + (0,))
    sprite.putalpha(g)
    return sprite


def add_light(img, center, radius, color, strength, protect=None):
    """Additive warm light pool; protect (L mask) keeps machine bodies unlit."""
    x, y = center
    box = (int(x - radius), int(y - radius), int(x + radius), int(y + radius))
    region = img.crop(box)
    light = Image.new("RGB", region.size, color)
    g = Image.new("L", region.size, 0)
    ImageDraw.Draw(g).ellipse((radius * 0.3, radius * 0.45, radius * 1.7, radius * 1.55), fill=int(255 * strength))
    g = g.filter(ImageFilter.GaussianBlur(radius * 0.3))
    if protect is not None:
        g = ImageChops.multiply(g, ImageChops.invert(protect.crop(box)))
    lit = ImageChops.add(region, ImageChops.multiply(light, Image.merge("RGB", (g, g, g))))
    img.paste(lit, box)


# ----------------------------------------------------------------- R1.1 shared fixes
def remove_cables(img, body, layout, problem_slots):
    """Erase R1's 4-8 parallel orange trunk lines (outside machine bodies) and fill the floor."""
    W, H = img.size
    hsvimg = img.convert("HSV")
    hh, ss, vv = hsvimg.split()
    core = ImageChops.multiply(
        ImageChops.multiply(hh.point(lambda p: 255 if 8 <= p <= 42 else 0), ss.point(lambda p: 255 if p > 100 else 0)),
        vv.point(lambda p: 255 if p > 105 else 0))
    core = ImageChops.multiply(core, ImageChops.invert(body))
    band = Image.new("L", (W, H), 0)
    ImageDraw.Draw(band).rectangle((0, DECK_TOP, W, DECK_BOTTOM), fill=255)
    core = ImageChops.multiply(core, band)
    blocks = core.filter(ImageFilter.MinFilter(9)).filter(ImageFilter.MaxFilter(11))
    thin = ImageChops.subtract(core, blocks)
    mask = thin.filter(ImageFilter.MaxFilter(9))
    keep = Image.new("L", (W, H), 0)
    kd = ImageDraw.Draw(keep)
    for m in layout["machines"]:
        if m["slot"] in problem_slots:
            c = m["cell"]
            kd.rectangle((c["x"] + 131, c["y"] - 10, c["x"] + 200, c["y"] + 59), fill=255)
    mask = ImageChops.multiply(mask, ImageChops.invert(keep))
    fill_masked(img, mask)
    # second pass: anti-aliased leftovers in the old bundle area right of the grid
    hh, ss, vv = img.convert("HSV").split()
    rest = ImageChops.multiply(
        ImageChops.multiply(hh.point(lambda p: 255 if 6 <= p <= 44 else 0), ss.point(lambda p: 255 if p > 70 else 0)),
        vv.point(lambda p: 255 if p > 80 else 0))
    zone = Image.new("L", (W, H), 0)
    ImageDraw.Draw(zone).rectangle((760, 890, 1050, 1300), fill=255)
    rest = ImageChops.multiply(ImageChops.multiply(rest, zone), ImageChops.invert(body.filter(ImageFilter.MaxFilter(3))))
    rest = ImageChops.multiply(rest, ImageChops.invert(keep)).filter(ImageFilter.MaxFilter(5))
    mask = rest
    mask = ImageChops.multiply(mask, ImageChops.invert(body.filter(ImageFilter.MaxFilter(3))))
    mask = ImageChops.multiply(mask, ImageChops.invert(blocks.filter(ImageFilter.MaxFilter(5))))
    fill_masked(img, mask)


def fill_masked(img, mask, reach=48):
    px, mp = img.load(), mask.load()
    W, H = img.size
    todo = [(x, y) for y in range(DECK_TOP, DECK_BOTTOM) for x in range(W) if mp[x, y]]
    src = img.copy().load()
    for x, y in todo:
        best = None
        for dx, dy in ((0, 1), (1, 0)):
            a = b = None
            for k in range(1, reach):
                if a is None:
                    xa, ya = x - dx * k, y - dy * k
                    if 0 <= xa < W and 0 <= ya < H and not mp[xa, ya]:
                        a = (k, src[xa, ya])
                if b is None:
                    xb, yb = x + dx * k, y + dy * k
                    if 0 <= xb < W and 0 <= yb < H and not mp[xb, yb]:
                        b = (k, src[xb, yb])
                if a and b:
                    break
            if a and b:
                gap = a[0] + b[0]
                if best is None or gap < best[0]:
                    best = (gap, mix(a[1], b[1], a[0] / gap))
        if best:
            px[x, y] = best[1]


def reduce_beige(img, body):
    """Q3: the beige 2x2 loading area becomes deck-grey; markings are drawn later."""
    px, bp = img.load(), body.load()
    for y in range(1118, 1302):
        for x in range(840, 1050):
            if bp[x, y]:
                continue
            h, s, v = hsv(px[x, y])
            if 0.03 < h < 0.12 and 0.14 < s < 0.45 and v > 0.42:
                px[x, y] = rgb(0.93, 0.045, v * 0.74)


def recolor_materials(img, body, flat, layout, strength=1.0):
    """f / section 2: cool steel, dark rough iron, muted copper, teal paint with bare-metal edges."""
    px, fp, bp = img.load(), flat.load(), body.load()
    W, H = img.size
    for m in layout["machines"]:
        b = m["body"]
        kind = m["machine"]
        x0, y0 = int(b["x"]) - 2, int(b["y"]) - 2
        x1, y1 = int(b["x"] + b["w"]) + 2, int(b["y"] + b["h"]) + 2
        for y in range(max(0, y0), min(H, y1)):
            for x in range(max(0, x0), min(W, x1)):
                if not bp[x, y]:
                    continue
                fh, fs, fv = hsv(fp[x, y])
                h, s, v = hsv(px[x, y])
                top_edge = y >= 3 and not bp[x, y - 3]
                if 0.36 < fh < 0.53 and fs > 0.3:  # teal paint
                    edge = any(not (0.36 < hsv(fp[x + dx, y + dy])[0] < 0.53) or fp[x + dx, y + dy] == GREEN
                               for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2))
                               if 0 <= x + dx < W and 0 <= y + dy < H)
                    if edge:
                        px[x, y] = rgb(0.585, 0.07, min(0.88, v * 1.22 + 0.04))
                    else:
                        px[x, y] = rgb(h, s * (1 - 0.2 * strength), v * 0.98)
                elif 0.02 < fh < 0.15 and fs > 0.4 and fv > 0.55:  # copper / orange
                    ns = max(0.5, min(0.6, s * (1 - 0.22 * strength)))
                    wear = 0.06 if (noise(x, y, 3) > 0.42 and top_edge) else 0.0
                    px[x, y] = rgb(0.072, ns - wear, v * (1 - 0.13 * strength) + wear)
                elif fs < 0.36 and kind == "smelter":  # iron
                    nv = v * (1 - 0.22 * strength) * (1 + 0.14 * noise(x, y, 2))
                    px[x, y] = rgb(0.06, 0.11, nv)
                elif fs < 0.36:  # steel
                    ns = 0.12 if fv > 0.5 else 0.15
                    px[x, y] = rgb(0.588, ns * strength + s * (1 - strength), v * 1.02)
                if top_edge and fs < 0.36:
                    h2, s2, v2 = hsv(px[x, y])
                    px[x, y] = rgb(h2, s2, min(1, v2 * (1 + 0.18 * strength)))


def contact_shadows(img, body, layout, opacity=0.4):
    W, H = img.size
    sh = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(sh)
    for m in layout["machines"]:
        b = m["body"]
        cx, by = b["x"] + b["w"] / 2 + 6, b["y"] + b["h"] - 12
        d.ellipse((cx - b["w"] * 0.52, by - 16, cx + b["w"] * 0.52, by + 18), fill=int(255 * opacity))
    sh = sh.filter(ImageFilter.GaussianBlur(9))
    sh = ImageChops.multiply(sh, ImageChops.invert(body))
    dark = Image.new("RGB", (W, H), (14, 12, 16))
    img.paste(Image.composite(dark, img, sh))


def upgrade_plate(d, cx, cy, size):
    """b / section 3: full 24 pt plate, light rim, calm slate fill, white chevron."""
    r = size / 2
    s = size / 63.0
    d.rounded_rectangle((cx - r - 2 * s, cy - r - 2 * s, cx + r + 2 * s, cy + r + 2 * s), radius=11 * s, fill=(11, 18, 32))
    d.rounded_rectangle((cx - r, cy - r, cx + r, cy + r), radius=9 * s, fill=(216, 222, 232))
    d.rounded_rectangle((cx - r + 4 * s, cy - r + 4 * s, cx + r - 4 * s, cy + r - 4 * s), radius=6 * s, fill=(60, 70, 88))
    w = 21 * s
    pts = [(cx - w, cy + 8 * s), (cx, cy - 11 * s), (cx + w, cy + 8 * s)]
    d.line(pts, fill=(244, 246, 250), width=max(3, int(7 * s)), joint="curve")


def draw_upgrades(img, layout, slots):
    d = ImageDraw.Draw(img)
    for m in layout["machines"]:
        if m["slot"] in slots:
            c = m["cell"]
            upgrade_plate(d, c["x"] + 123 + 24, c["y"] + 27 + 24, 63)


def move_vein(img):
    x0, y0, x1, y1 = VEIN_BOX
    patch = img.crop(VEIN_BOX)
    hp = patch.convert("HSV")
    m = Image.new("L", patch.size, 0)
    pp, mp, hpp = patch.load(), m.load(), hp.load()
    for y in range(patch.size[1]):
        for x in range(patch.size[0]):
            h, s, v = hpp[x, y]
            if v < 92 or (s > 90 and 5 < h < 40):
                mp[x, y] = 255
    m = m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(5))
    floor = img.crop((x0, y0 - 160, x1, y1 - 160))
    img.paste(floor, (x0, y0))
    img.paste(patch, (x0 + VEIN_SHIFT, y0), m)


def cable(d, pts, scale=1.0):
    w = max(3, round(5 * scale))
    d.line(pts, fill=(42, 34, 32), width=w + 2 * max(1, round(scale)), joint="curve")
    d.line(pts, fill=(133, 101, 80), width=w, joint="curve")


def cable_runs(layout, occupied):
    """Two main runs (rows 0-1 and rows 2-3) with short stubs, into the depot (Q2: 2-3 runs)."""
    cells = {m["slot"]: m["cell"] for m in layout["machines"]}
    run1, run2, xr = 966, 1292, 948
    segs = [[(250, run1), (xr, run1), (xr, DEPOT[1] + 6)], [(250, run2), (DEPOT[0] + 8, run2)]]
    for slot in occupied:
        c = cells.get(slot)
        if c is None:
            continue
        cx = c["x"] + 105
        row = int(round((c["y"] - 835.67) / 162))
        if row == 0:
            segs.append([(cx, c["y"] + 96), (cx, run1)])
        elif row == 1:
            segs.append([(cx, c["y"] + 8), (cx, run1)])
        elif row == 2:
            segs.append([(cx, c["y"] + 96), (cx, run2)])
        else:
            segs.append([(cx, c["y"] + 8), (cx, run2)])
    return segs


def draw_under_bodies(img, body, painter):
    """Paint on a copy, then keep machine bodies on top (cables run under the machines)."""
    layer = img.copy()
    painter(ImageDraw.Draw(layer), layer)
    img.paste(Image.composite(img, layer, body))


# ----------------------------------------------------------------- variant-specific world art
def floor_markings(img, strong=False):
    """Q3: subtle industrial markings where the beige area was (hatch at ~35 % opacity)."""
    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    x0, y0, x1, y1 = 858, 1128, 1046, 1268
    a = 110 if strong else 90
    for k in range(-200, 260, 22):
        d.line([(x0 + k, y1), (x0 + k + 40, y1 - 40)], fill=(222, 176, 64, a), width=9)
    stripe = Image.new("L", img.size, 0)
    sd = ImageDraw.Draw(stripe)
    sd.rectangle((x0, y0, x1, y1), outline=255, width=12)
    ov.putalpha(ImageChops.multiply(ov.getchannel("A"), stripe))
    d2 = ImageDraw.Draw(ov)
    img.paste(Image.alpha_composite(img.convert("RGBA"), ov).convert("RGB"))


def extend_deck(img, to_y):
    """A / C: the factory floor continues below row 4 instead of an empty mauve field."""
    band = img.crop((0, 1438, img.size[0], DECK_BOTTOM))
    rail = img.crop((0, DECK_BOTTOM, img.size[0], RAIL_BOTTOM))
    y = DECK_BOTTOM
    while y < to_y:
        img.paste(band, (0, y))
        y += band.size[1]
    img.paste(rail, (0, to_y))
    ground = img.crop((0, RAIL_BOTTOM + 30, img.size[0], RAIL_BOTTOM + 31)).resize((img.size[0], 400))
    img.paste(ground, (0, to_y + rail.size[1]))


def walkway(img, y):
    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    for yy in (y, y + 74):
        d.rectangle((60, yy, 1030, yy + 7), fill=(214, 178, 82, 92))
    for x in range(110, 1000, 150):
        d.polygon([(x, y + 26), (x + 34, y + 37), (x, y + 48)], fill=(226, 222, 210, 54))
    img.paste(Image.alpha_composite(img.convert("RGBA"), ov).convert("RGB"))


def crate(d, x, y, w, h, top, front, depth=None):
    depth = depth or int(h * 0.45)
    d.rectangle((x, y - depth, x + w, y), fill=top)
    d.rectangle((x, y, x + w, y + h), fill=front)
    d.line([(x, y), (x + w, y)], fill=mix(top, (255, 255, 255), 0.25), width=2)
    d.rectangle((x, y - depth, x + w, y + h), outline=(30, 24, 22), width=2)
    d.line([(x + 3, y + h // 2), (x + w - 3, y + h // 2)], fill=mix(front, (0, 0, 0), 0.25), width=2)


def pallet_stack(d, x, y, cols, rows, scale=1.0, wood=(150, 108, 70)):
    w, h = int(46 * scale), int(30 * scale)
    d.rectangle((x - 4, y + rows * 0 + h + 2, x + cols * (w + 4), y + h + 12), fill=(112, 84, 58))
    for r in range(rows):
        for c in range(cols):
            crate(d, x + c * (w + 4), y - r * (h + int(h * 0.45)), w, h,
                  mix(wood, (255, 230, 190), 0.22), mix(wood, (0, 0, 0), 0.12))


def loading_yard(img):
    """B: lower area as a loading yard: brick deck face, rail with a goods wagon, dock, pipe rack."""
    W = img.size[0]
    d = ImageDraw.Draw(img)
    # deck front face (brick) under the rail
    d.rectangle((0, RAIL_BOTTOM, W, RAIL_BOTTOM + 92), fill=(92, 56, 50))
    for row, yy in enumerate(range(RAIL_BOTTOM, RAIL_BOTTOM + 92, 18)):
        d.line([(0, yy), (W, yy)], fill=(62, 40, 38), width=3)
        off = 0 if row % 2 else 30
        for xx in range(off, W, 60):
            d.line([(xx, yy), (xx, yy + 18)], fill=(62, 40, 38), width=3)
    d.rectangle((0, RAIL_BOTTOM + 92, W, RAIL_BOTTOM + 104), fill=(38, 30, 34))
    # yard floor (dark concrete with joints)
    d.rectangle((0, RAIL_BOTTOM + 104, W, ACTION_BAR + 200), fill=(84, 78, 84))
    px = img.load()
    for y in range(RAIL_BOTTOM + 104, ACTION_BAR + 40):
        for x in range(0, W):
            n = noise(x, y, 3) * 7
            c = px[x, y]
            px[x, y] = (int(c[0] + n), int(c[1] + n), int(c[2] + n))
    for xx in range(0, W, 180):
        d.line([(xx, RAIL_BOTTOM + 104), (xx, ACTION_BAR + 40)], fill=(70, 64, 70), width=3)
    # rail track
    ty = 1930
    for xx in range(-10, W, 26):
        d.rectangle((xx, ty - 6, xx + 12, ty + 40), fill=(70, 52, 44))
    for yy in (ty, ty + 30):
        d.rectangle((0, yy, W, yy + 6), fill=(150, 158, 170))
        d.line([(0, yy + 6), (W, yy + 6)], fill=(46, 46, 54), width=2)
    # flat wagon with goods
    wx, wy = 150, ty - 26
    d.rectangle((wx, wy, wx + 430, wy + 30), fill=(64, 70, 82))
    d.rectangle((wx, wy - 10, wx + 430, wy), fill=(104, 112, 126))
    for k in (40, 120, 310, 390):
        d.ellipse((wx + k - 16, wy + 18, wx + k + 16, wy + 50), fill=(36, 36, 42), outline=(120, 126, 136), width=3)
    pallet_stack(d, wx + 20, wy - 52, 3, 2, 0.9)
    for i in range(5):  # copper bars
        bx = wx + 210 + i * 34
        d.rectangle((bx, wy - 34, bx + 28, wy - 12), fill=(150, 104, 74), outline=(60, 40, 30), width=2)
        d.rectangle((bx, wy - 40, bx + 28, wy - 34), fill=(178, 132, 98))
    # loading dock under the depot with stacked crates
    d.rectangle((700, RAIL_BOTTOM + 104, W, RAIL_BOTTOM + 190), fill=(126, 120, 118))
    d.rectangle((700, RAIL_BOTTOM + 190, W, RAIL_BOTTOM + 210), fill=(70, 64, 66))
    for xx in range(700, W, 28):
        d.polygon([(xx, RAIL_BOTTOM + 190), (xx + 14, RAIL_BOTTOM + 190), (xx + 4, RAIL_BOTTOM + 210), (xx - 10, RAIL_BOTTOM + 210)],
                  fill=(206, 168, 70))
    pallet_stack(d, 730, RAIL_BOTTOM + 128, 2, 2, 0.85)
    pallet_stack(d, 880, RAIL_BOTTOM + 128, 3, 1, 0.85)
    # pipe rack near the bottom
    py = 2120
    for xx in range(40, W, 240):
        d.rectangle((xx, py - 10, xx + 14, py + 120), fill=(58, 60, 70))
    d.rectangle((0, py, W, py + 22), fill=(120, 92, 74))
    d.line([(0, py + 4), (W, py + 4)], fill=(150, 118, 95), width=3)
    d.rectangle((0, py + 40, W, py + 58), fill=(118, 126, 138))
    d.line([(0, py + 43), (W, py + 43)], fill=(160, 168, 180), width=2)
    # warm wall lamps on the brick face
    for lx in (200, 540, 880):
        d.rectangle((lx - 10, RAIL_BOTTOM + 28, lx + 10, RAIL_BOTTOM + 44), fill=(255, 214, 150))
    for lx in (200, 540, 880):
        add_light(img, (lx, RAIL_BOTTOM + 70), 110, (255, 176, 100), 0.30)


def belts(img, body, layout, occupied, scale=1.0):
    """B: the two main runs become slim belts carrying goods to the depot (machine -> depot only, FR-024)."""
    segs = cable_runs(layout, occupied)

    def paint(d, layer):
        for seg in segs[:2]:
            d.line(seg, fill=(30, 28, 32), width=22, joint="curve")
            d.line(seg, fill=(112, 120, 132), width=18, joint="curve")
            d.line(seg, fill=(52, 48, 52), width=12, joint="curve")
        for seg in segs[2:]:
            cable(d, seg, scale)
        # goods on the belts
        kinds = [((72, 68, 74), (44, 40, 46)), ((168, 116, 84), (96, 64, 46)), ((150, 158, 170), (86, 92, 104))]
        k = 0
        for (xa, ya), (xb, yb) in [(segs[0][0], segs[0][1]), (segs[0][1], segs[0][2]), (segs[1][0], segs[1][1])]:
            length = abs(xb - xa) + abs(yb - ya)
            t = 30
            while t < length - 20:
                f = t / length
                x, y = xa + (xb - xa) * f, ya + (yb - ya) * f
                top, front = kinds[k % 3]
                d.rectangle((x - 11, y - 13, x + 11, y - 4), fill=top, outline=(28, 24, 26))
                d.rectangle((x - 11, y - 4, x + 11, y + 6), fill=front, outline=(28, 24, 26))
                k += 1
                t += 64 + (k * 37) % 50

    draw_under_bodies(img, body, paint)


def floor_cables(img, body, layout, occupied, channel=False):
    segs = cable_runs(layout, occupied)

    def paint(d, layer):
        if channel:  # C: cables lie in a recessed floor channel with clamps
            for seg in segs[:2]:
                d.line(seg, fill=(54, 50, 56), width=17, joint="curve")
                d.line(seg, fill=(84, 80, 86), width=13, joint="curve")
        for seg in segs:
            cable(d, seg)
        if channel:
            for seg in segs[:2]:
                for (xa, ya), (xb, yb) in zip(seg, seg[1:]):
                    length = abs(xb - xa) + abs(yb - ya)
                    for t in range(40, int(length), 80):
                        f = t / length
                        x, y = xa + (xb - xa) * f, ya + (yb - ya) * f
                        if ya == yb:
                            d.rectangle((x - 3, y - 9, x + 3, y + 9), fill=(150, 156, 166))
                        else:
                            d.rectangle((x - 9, y - 3, x + 9, y + 3), fill=(150, 156, 166))

    draw_under_bodies(img, body, paint)


def backdrop_depth(img):
    """C: haze and a slight blur on the backdrop so the factory floor reads nearer."""
    box = (0, 132, img.size[0], DECK_TOP)
    region = img.crop(box).filter(ImageFilter.GaussianBlur(1.6))
    haze = Image.new("RGB", region.size, (150, 104, 112))
    region = Image.blend(region, haze, 0.16)
    img.paste(region, box)


def lit_windows(img, count):
    """C (growth): the backdrop shows more lit windows as the factory grows (idea D in small)."""
    d = ImageDraw.Draw(img)
    spots = [(70 + (i * 97) % 960, 420 + (i * 53) % 60) for i in range(24)]
    for x, y in spots[:count]:
        d.rectangle((x, y, x + 12, y + 9), fill=(255, 196, 120))
    for x, y in spots[:count]:
        add_light(img, (x + 6, y + 4), 22, (255, 170, 90), 0.18)


def storage_yard(img, fullness):
    """C (idea C in small): crates next to the depot follow the store fill."""
    d = ImageDraw.Draw(img)
    stacks = [(862, 1500), (924, 1500), (986, 1500)]
    n = max(1, round(fullness * len(stacks)))
    for x, y in stacks[:n]:
        pallet_stack(d, x, y, 1, 2 if fullness > 0.6 else 1, 1.1)


def foreground_beam(img):
    """C: an out-of-focus steel beam in the foreground frames the scene (depth)."""
    W = img.size[0]
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    y = ACTION_BAR - 150
    d.rectangle((0, y, W, y + 150), fill=(40, 34, 40, 255))
    d.rectangle((0, y, W, y + 16), fill=(92, 80, 84, 255))
    for x in range(30, W, 120):
        d.ellipse((x, y + 30, x + 14, y + 44), fill=(120, 106, 100, 255))
    layer = layer.filter(ImageFilter.GaussianBlur(5))
    img.paste(Image.alpha_composite(img.convert("RGBA"), layer).convert("RGB"))


def plaques(img, layout, slots):
    """C (growth): a small brass plaque on fully built machines (FR-027a stage 3)."""
    d = ImageDraw.Draw(img)
    for m in layout["machines"]:
        if m["slot"] in slots:
            b = m["body"]
            x, y = b["x"] + b["w"] * 0.18, b["y"] + b["h"] - 40
            d.rectangle((x, y, x + 20, y + 11), fill=(196, 150, 70), outline=(70, 50, 24), width=2)



# ----------------------------------------------------------------- variant D "Living Industrial Diorama"
PAD = (15, 9, 195, 109)        # pad rect relative to the cell origin (emuP px, measured)
ROW_Y = [835.67 + 162 * r for r in range(4)]
COL_X = [216.99 + 210.12 * c for c in range(3)]
LOCKED = {"half": [8, 9, 10, 11], "full": []}
BUILD_HERE = {"half": [2, 3, 4], "full": []}


def concrete(img, box, base, amp=5, scale=3):
    d = ImageDraw.Draw(img)
    d.rectangle(box, fill=base)
    px = img.load()
    x0, y0, x1, y1 = [int(v) for v in box]
    for y in range(max(0, y0), min(img.size[1], y1)):
        for x in range(max(0, x0), min(img.size[0], x1)):
            n = int(noise(x, y, scale) * amp * 2)
            c = px[x, y]
            px[x, y] = (c[0] + n, c[1] + n, c[2] + n)


SLAB = (205, 818, 853, 1452)   # one raised slab under the 3x4 grid (emuP px)


def slab(img, body, rows_poured, formwork_rows, snapshot, state):
    """D: one continuous raised foundation; each location is a recessed bay with expansion joints."""
    def paint(d, layer):
        x0, y0, x1, y1 = SLAB
        last = max(rows_poured)
        yb = int(ROW_Y[last] + 130)
        concrete(layer, (x0, y0, x1, yb), (124, 120, 122), 4)
        d.rectangle((x0, yb, x1, yb + 18), fill=(84, 80, 84))                 # front face (-20 % V)
        d.rectangle((x0, yb - 3, x1, yb + 1), fill=(170, 176, 186))           # steel nosing
        d.rectangle((x0, y0, x0 + 4, yb), fill=(150, 154, 162))
        for r in formwork_rows:                                               # next row: formwork, not yet poured
            fy0, fy1 = ROW_Y[r] - 10, ROW_Y[r] + 124
            d.rectangle((x0, fy0, x1, fy1), fill=(86, 78, 72))
            for xx in range(x0, x1, 16):
                d.line([(xx, fy0), (xx, fy1)], fill=(104, 92, 80), width=2)
            d.rectangle((x0, fy0, x1, fy1), outline=(138, 106, 70), width=7)
        for r in rows_poured:                                                 # expansion joints
            for c in (1, 2):
                jx = COL_X[c] + 2
                d.rectangle((jx - 2, ROW_Y[r] - 12, jx + 2, ROW_Y[r] + 124), fill=(92, 88, 92))
        for slot in range(12):
            r, c = slot // 3, slot % 3
            if r not in rows_poured and r not in formwork_rows:
                continue
            cx, cy = COL_X[c], ROW_Y[r]
            box = (cx + PAD[0], cy + PAD[1], cx + PAD[2], cy + PAD[3])
            if slot in LOCKED[state] or slot in BUILD_HERE[state]:
                layer.paste(snapshot.crop(tuple(int(v) for v in box)), (int(box[0]), int(box[1])))
            else:                                                             # recessed machine bay
                d.rectangle(box, fill=(56, 54, 60))
                d.rectangle((box[0], box[1], box[2], box[1] + 5), fill=(36, 35, 40))
                d.rectangle((box[0], box[1], box[0] + 5, box[3]), fill=(40, 39, 44))
                d.line([(box[0], box[3]), (box[2], box[3])], fill=(150, 146, 148), width=2)
        # covered utility channels in the two row gaps that carry the runs, plus the spine to the depot
        for gy in (ROW_Y[0] + 126, ROW_Y[2] + 126):
            if any(r in rows_poured for r in (0, 2)) and gy < yb:
                d.rectangle((x0 + 30, gy, x1, gy + 14), fill=(70, 70, 76))
                for xx in range(x0 + 30, x1, 7):
                    d.line([(xx, gy + 2), (xx, gy + 12)], fill=(98, 100, 108), width=2)
        d.rectangle((x1 - 4, ROW_Y[0] + 126, x1 + 12, DEPOT[1] + 10), fill=(70, 70, 76))
        for yy in range(int(ROW_Y[0] + 128), DEPOT[1] + 10, 7):
            d.line([(x1 - 2, yy), (x1 + 10, yy)], fill=(98, 100, 108), width=2)
        for slot in range(12):                                                # short stubs: bay -> channel
            r, c = slot // 3, slot % 3
            if r in rows_poured and slot not in LOCKED[state] and slot not in BUILD_HERE[state]:
                sx = COL_X[c] + 105
                ya, yb2 = (ROW_Y[r] + 109, ROW_Y[r] + 127) if r in (0, 2) else (ROW_Y[r] - 22, ROW_Y[r] + 9)
                d.rectangle((sx - 5, ya, sx + 5, yb2), fill=(70, 70, 76))
                d.line([(sx, ya), (sx, yb2)], fill=(122, 94, 74), width=3)
    draw_under_bodies(img, body, paint)


def edge_walkway(img, body, yb):
    """D: maintenance walkway with railing around the left and the front edge of the slab only."""
    def paint(d, layer):
        x0, y0, x1, _ = SLAB
        d.rectangle((x0 - 58, y0, x0 - 2, yb + 70), fill=(100, 104, 112))
        d.rectangle((x0 - 58, yb + 20, x1, yb + 70), fill=(100, 104, 112))
        for xx in range(x0 - 58, x1, 9):
            d.line([(xx, yb + 22), (xx, yb + 68)], fill=(86, 90, 98), width=2)
        for yy in range(y0, yb + 20, 9):
            d.line([(x0 - 56, yy), (x0 - 4, yy)], fill=(86, 90, 98), width=2)
        d.rectangle((x0 - 62, y0, x0 - 56, yb + 74), fill=(150, 156, 166))     # railing, left
        d.rectangle((x0 - 62, yb + 66, x1, yb + 72), fill=(150, 156, 166))     # railing, front
        for xx in range(x0 - 60, x1, 60):
            d.rectangle((xx, yb + 50, xx + 4, yb + 72), fill=(124, 130, 140))
        for yy in range(y0, yb + 60, 60):
            d.rectangle((x0 - 62, yy, x0 - 56, yy + 4), fill=(124, 130, 140))
    draw_under_bodies(img, body, paint)


def pipe_bridge(img, body, cols):
    """D: pipe bridge and tank along the back wall only, behind row 1 (no links between machines)."""
    def paint(d, layer):
        y = 712
        xe = SLAB[0] + 216 * cols if cols < 3 else 1046
        for k in range(cols + 1):
            px_ = SLAB[0] + 6 + 216 * k if k < 3 else 1040
            d.rectangle((px_ - 5, y - 12, px_ + 5, SLAB[1]), fill=(66, 70, 80))
        d.rectangle((SLAB[0], y - 12, xe, y - 4), fill=(78, 82, 92))
        d.rectangle((SLAB[0], y + 2, xe, y + 14), fill=(118, 126, 138))
        d.line([(SLAB[0], y + 4), (xe, y + 4)], fill=(156, 164, 176), width=2)
        d.rectangle((SLAB[0], y + 20, xe, y + 30), fill=(122, 94, 74))
        if cols == 3:
            d.rectangle((960, y - 70, 1040, y + 40), fill=(96, 100, 110))            # tank
            d.ellipse((960, y - 84, 1040, y - 58), fill=(122, 128, 138))
            d.rectangle((960, y - 40, 1040, y - 34), fill=(70, 74, 84))
    draw_under_bodies(img, body, paint)


def light_mast(img, body, base, lit, height=170):
    """D: site masts; baked pool only (none of the 4 real lamps), dimmer than machine work lamps."""
    x, y = base

    def paint(d, layer):
        d.rectangle((x - 9, y - 4, x + 9, y + 6), fill=(60, 62, 70))
        d.rectangle((x - 3, y - height, x + 3, y), fill=(72, 76, 86))
        d.rectangle((x - 15, y - height - 9, x + 15, y - height + 2), fill=(56, 58, 66))
        d.rectangle((x - 11, y - height + 2, x + 11, y - height + 6),
                    fill=(250, 212, 156) if lit else (90, 88, 84))
    draw_under_bodies(img, body, paint)
    if lit:
        add_light(img, (x + 20, y + 10), 150, (255, 176, 104), 0.10, body)


def storage_bay(img, fullness):
    """D: depot apron; pallets beside the depot follow the depot fill states (EMPTY/LOW/HIGH/FULL)."""
    d = ImageDraw.Draw(img)
    concrete(img, (868, 990, 1046, 1450), (110, 106, 108), 4)
    d.rectangle((868, 1450, 1046, 1468), fill=(76, 72, 76))
    d.rectangle((868, 1447, 1046, 1450), fill=(170, 176, 186))
    for k in range(0, 180, 24):
        d.polygon([(868 + k, 1240), (880 + k, 1240), (872 + k, 1252), (860 + k, 1252)], fill=(186, 160, 84))
    slots = [(878, 1040), (936, 1040), (994, 1040), (878, 1140), (936, 1140), (994, 1140)]
    n = round(fullness * len(slots))
    for i, (x, y) in enumerate(slots):
        if i < n:
            pallet_stack(d, x, y, 1, 2, 0.8)
        else:
            d.rectangle((x - 2, y + 28, x + 38, y + 36), fill=(112, 84, 58))
    # fixed jib hoist at the apron corner (allowed: no vehicle)
    d.rectangle((1030, 1000, 1038, 1180), fill=(72, 76, 86))
    d.rectangle((960, 994, 1040, 1002), fill=(72, 76, 86))
    d.line([(966, 1002), (966, 1060)], fill=(40, 40, 46), width=2)
    d.rectangle((958, 1060, 974, 1070), fill=(150, 120, 60))


def terrace(img):
    """D: lower terrace in front of the deck, one layer nearer and calmer (-25 % V, -30 % S); no vehicles."""
    W = img.size[0]
    d = ImageDraw.Draw(img)
    concrete(img, (0, RAIL_BOTTOM, W, RAIL_BOTTOM + 90), (66, 64, 72), 4)          # retaining wall
    for x in range(0, W, 140):
        d.rectangle((x, RAIL_BOTTOM, x + 8, RAIL_BOTTOM + 90), fill=(54, 52, 60))
    d.rectangle((0, RAIL_BOTTOM + 90, W, RAIL_BOTTOM + 100), fill=(34, 32, 38))
    concrete(img, (0, RAIL_BOTTOM + 100, W, ACTION_BAR + 120), (58, 56, 62), 3)    # terrace floor
    for x in range(0, W, 210):
        d.line([(x, RAIL_BOTTOM + 100), (x, ACTION_BAR + 60)], fill=(50, 48, 54), width=3)
    # pallet store on the terrace (left and middle; the Mine button corner stays empty)
    for i, x in enumerate((90, 180, 270, 430, 520)):
        pallet_stack(d, x, 1830 + (i % 2) * 6, 1, 2 if i % 3 else 1, 0.8, wood=(126, 96, 70))
    d.rectangle((70, 1900, 620, 1905), fill=(150, 132, 80))
    # cable drum and pipe stack: industrial props, muted
    d.ellipse((660, 1800, 720, 1860), fill=(88, 70, 58), outline=(52, 42, 36), width=4)
    d.ellipse((678, 1818, 702, 1842), fill=(60, 48, 40))
    for k in range(4):
        d.ellipse((80 + k * 34, 1960, 112 + k * 34, 1992), fill=(98, 104, 116), outline=(58, 62, 72), width=3)
    for lx in (170, 470):
        d.rectangle((lx - 8, RAIL_BOTTOM + 30, lx + 8, RAIL_BOTTOM + 40), fill=(240, 204, 150))
        add_light(img, (lx, RAIL_BOTTOM + 70), 90, (255, 176, 100), 0.12)


def haze(img):
    box = (0, 132, img.size[0], DECK_TOP)
    region = img.crop(box)
    img.paste(Image.blend(region, Image.new("RGB", region.size, (150, 104, 112)), 0.14), box)


def process_world_d(state, img, body, layout, occupied):
    snapshot = img.copy()
    rows_poured = [0, 1, 2] if state == "half" else [0, 1, 2, 3]
    formwork = [3] if state == "half" else []
    slab(img, body, rows_poured, formwork, snapshot, state)
    yb = int(ROW_Y[3] + 130)
    edge_walkway(img, body, yb)
    pipe_bridge(img, body, 2 if state == "half" else 3)
    storage_bay(img, 0.34 if state == "half" else 0.99)
    terrace(img)
    haze(img)
    masts = [((150, 840), True), ((150, yb + 64), True), ((1056, 1460), state == "full"), ((850, yb + 64), state == "full")]
    for base, lit in masts:
        light_mast(img, body, base, lit)
    for m in layout["machines"]:
        if m["slot"] in RUNNING[state]:
            b = m["body"]
            add_light(img, (b["x"] + b["w"] / 2, b["y"] + b["h"] - 10), 110, (255, 178, 104), 0.12, body)


# ----------------------------------------------------------------- scene assembly
def process_world(state, variant):
    name = SRC[state]
    img = Image.open(CAP + name + ".png").convert("RGB")
    capture = img.copy()
    layout = load_layout(name)
    body, flat = body_mask(name)
    occupied = [m["slot"] for m in layout["machines"]]
    reduce_beige(img, body)
    remove_cables(img, body, layout, PROBLEM[state])
    move_vein(img)
    contact_shadows(img, body, layout, 0.48 if variant in ("C", "D") else 0.4)
    recolor_materials(img, body, flat, layout, 1.15 if variant in ("C", "D") else 1.0)
    if variant == "D":
        process_world_d(state, img, body, layout, occupied)
        draw_upgrades(img, layout, UPGRADE[state])
        restore_plates(img, capture, layout, state)
        return img, layout
    if variant == "B":
        belts(img, body, layout, occupied)
    else:
        floor_cables(img, body, layout, occupied, channel=(variant == "C"))
    floor_markings(img, strong=(variant == "C"))
    if variant == "A":
        extend_deck(img, 2240)
        walkway(img, 1700)
    elif variant == "B":
        loading_yard(img)
    else:
        extend_deck(img, 2240)
        walkway(img, 1760)
        storage_yard(img, 0.5 if state == "half" else 0.99)
        backdrop_depth(img)
        lit_windows(img, 5 if state == "half" else 16)
        for m in layout["machines"]:
            if m["slot"] in RUNNING[state if state != "card" else "full"]:
                b = m["body"]
                add_light(img, (b["x"] + b["w"] / 2, b["y"] + b["h"] - 10), 120, (255, 178, 104), 0.16, body)
        if state == "full":
            plaques(img, layout, [1, 4, 7, 10])
        foreground_beam(img)
    draw_upgrades(img, layout, UPGRADE[state])
    restore_plates(img, capture, layout, state)
    return img, layout


def restore_plates(img, capture, layout, state):
    """Problem plates are never repainted: paste them back from the engine capture."""
    for m in layout["machines"]:
        if m["slot"] in PROBLEM[state]:
            c = m["cell"]
            box = (int(c["x"] + 132), int(c["y"] - 9), int(c["x"] + 197), int(c["y"] + 56))
            img.paste(capture.crop(box), box)


def place_world(world, scale, pivot, target, size, top_fill):
    """Camera: scale the processed world about pivot and put the pivot at target (screen px)."""
    W, H = size
    canvas = Image.new("RGB", size, top_fill)
    sw, sh = round(world.size[0] * scale), round(world.size[1] * scale)
    scaled = world.resize((sw, sh), Image.LANCZOS)
    ox, oy = round(target[0] - pivot[0] * scale), round(target[1] - pivot[1] * scale)
    canvas.paste(scaled, (ox, oy))
    if oy > 0:  # revealed sky above: continue the top sky colour
        canvas.paste(Image.new("RGB", (W, oy), scaled.getpixel((sw // 2, 2))), (0, 0))
    return canvas


def paste_ui(canvas, original, layout, names):
    for r in layout["uiRects"]:
        if r["name"] in names:
            box = (int(r["x"]), int(r["y"]), int(r["x"] + r["w"]), int(r["y"] + r["h"]))
            canvas.paste(original.crop(box), box)


def selection_ring(img, layout, slot, scale):
    d = ImageDraw.Draw(img)
    for m in layout["machines"]:
        if m["slot"] == slot:
            c = m["cell"]
            d.rounded_rectangle((c["x"] + 14, c["y"] + 8, c["x"] + 196, c["y"] + 112), radius=8,
                                outline=(70, 170, 250), width=max(4, round(5 / scale)))


def industrial_ui(img, regions):
    """C (idea E in small): HUD panels as dark brushed metal with brass trim; cyan accents become brass."""
    px = img.load()
    for box in regions:
        x0, y0, x1, y1 = box
        for y in range(y0, y1):
            for x in range(x0, x1):
                c = px[x, y]
                if abs(c[0] - NAVY[0]) < 14 and abs(c[1] - NAVY[1]) < 14 and abs(c[2] - NAVY[2]) < 16:
                    n = int(noise(x * 7, y, 1) * 6)
                    px[x, y] = (50 + n, 46 + n, 48 + n)
                else:
                    h, s, v = hsv(c)
                    if 0.5 < h < 0.6 and s > 0.45 and v > 0.5:
                        px[x, y] = rgb(0.105, 0.62, v * 0.86)
        d = ImageDraw.Draw(img)
        d.rectangle((x0 + 1, y0 + 1, x1 - 2, y1 - 2), outline=(168, 128, 70), width=3)
        for rx, ry in ((x0 + 10, y0 + 10), (x1 - 18, y0 + 10), (x0 + 10, y1 - 18), (x1 - 18, y1 - 18)):
            d.ellipse((rx, ry, rx + 8, ry + 8), fill=(196, 160, 100), outline=(80, 60, 34))


def ui_box(layout, name, pad=0):
    for r in layout["uiRects"]:
        if r["name"] == name:
            return (int(r["x"]) - pad, int(r["y"]) - pad, int(r["x"] + r["w"]) + pad, int(r["y"] + r["h"]) + pad)
    raise KeyError(name)


# Camera per scene (source emuP px -> screen px). Half: zoom 1.12 (machine area x1.25 -> about 2.1x F006);
# full: zoom 1.05; card: emuP world at 2/3 scale x1.04, centred above the card.
CAMERA = {
    "half": dict(scale=1.12, pivot=(562, 1010), target=(540, 1000)),
    "full": dict(scale=1.05, pivot=(562, 1075), target=(540, 1095)),
}


def render(state, variant):
    if state in ("half", "full"):
        original = Image.open(CAP + SRC[state] + ".png").convert("RGB")
        world, layout = process_world(state, variant)
        cam = CAMERA[state]
        canvas = place_world(world, cam["scale"], cam["pivot"], cam["target"], original.size, (56, 46, 72))
        paste_ui(canvas, original, layout, ["top-strip", "action-bar", "factory-ore-vein"])
        if variant == "C":
            industrial_ui(canvas, [ui_box(layout, "top-strip"), ui_box(layout, "action-bar"),
                                   ui_box(layout, "factory-ore-vein")])
        return canvas.resize((720, 1600), Image.LANCZOS)
    # card open: world from the full build-out, card UI from the real card capture
    card = Image.open(CAP + SRC["card"] + ".png").convert("RGB")
    card_layout = load_layout(SRC["card"])
    world, layout = process_world("full", variant)
    keep = world.copy()
    selection_ring(world, layout, SELECTED_CARD_SLOT, 0.7)
    for m in layout["machines"]:
        if m["slot"] == SELECTED_CARD_SLOT:
            c = m["cell"]
            box = (int(c["x"] + 131), int(c["y"] - 10), int(c["x"] + 200), int(c["y"] + 59))
            world.paste(keep.crop(box), box)
    scale = (2 / 3) * 1.04
    canvas = place_world(world, scale, (562, 1075), (360, 492), card.size, (56, 46, 72))
    paste_ui(canvas, card, card_layout, ["top-strip", "machine-card", "action-bar"])
    if variant == "C":
        industrial_ui(canvas, [ui_box(card_layout, "top-strip"), ui_box(card_layout, "machine-card"),
                               ui_box(card_layout, "action-bar")])
    return canvas


def before(state):
    img = Image.open(CAP + SRC[state] + ".png").convert("RGB")
    return img if state == "card" else img.resize((720, 1600), Image.LANCZOS)


def detail_sheet():
    """Close-ups for the owner: cables + warning, upgrade plate, materials (R1 against A)."""
    r1 = Image.open(CAP + SRC["full"] + ".png").convert("RGB")
    a, _ = process_world("full", "A")
    crops = [(560, 820, 980, 1240), (330, 1040, 650, 1300), (200, 700, 560, 1060)]
    tiles = []
    for box in crops:
        w, h = box[2] - box[0], box[3] - box[1]
        k = 420 / w
        size = (420, round(h * k))
        tiles.append((r1.crop(box).resize(size, Image.LANCZOS), a.crop(box).resize(size, Image.LANCZOS)))
    H = sum(t[0].size[1] for t in tiles) + 20 * (len(tiles) - 1)
    sheet = Image.new("RGB", (860, H), (246, 244, 239))
    y = 0
    for t0, t1 in tiles:
        sheet.paste(t0, (0, y))
        sheet.paste(t1, (440, y))
        y += t0.size[1] + 20
    return sheet


def main():
    os.makedirs(OUT, exist_ok=True)
    for state in ("half", "full", "card"):
        before(state).save(f"{OUT}/R1-{state}.png", optimize=True)
        for variant in ("A", "B", "C", "D"):
            render(state, variant).save(f"{OUT}/{variant}-{state}.png", optimize=True)
            print("wrote", variant, state)
    detail_sheet().save(f"{OUT}/detail-R1-vs-A.png", optimize=True)


if __name__ == "__main__":
    main()
