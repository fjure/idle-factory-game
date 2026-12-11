"""F007 T653: R1 mockups ("C shapes and light, A colours").

Deterministic paint-over of committed C captures. No generator, no model, no GPU.

Inputs (committed):
  reviews/comparison/context/C-whole-site-context-stage2-dense.png  (whole site, C look)
  reviews/comparison/C-proposed-emuP-t100-dense.png                 (phone portrait HUD)
  reviews/comparison/C-proposed-phoneL640-t100-dense.png            (640 x 360 HUD)
  art-source/f007/prototype/A/palette-f007-a.json                  (A colours)

Outputs: mockups/r1/R1-V{1,2,3}-{phoneP,640x360}.png and R1-overview.png.

Run from the repository root:
  python specs/007-stylized-industrial-visual-reboot/mockups/r1/tools/make_r1_mockups.py

These are stills for a taste choice, not engine output. Machine pixels are found
by colour heuristics, so edges are approximate.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

FEATURE = "specs/007-stylized-industrial-visual-reboot"
CONTEXT = FEATURE + "/reviews/comparison/context/C-whole-site-context-stage2-dense.png"
HUD_P = FEATURE + "/reviews/comparison/C-proposed-emuP-t100-dense.png"
HUD_L = FEATURE + "/reviews/comparison/C-proposed-phoneL640-t100-dense.png"
PALETTE = "art-source/f007/prototype/A/palette-f007-a.json"
OUT = FEATURE + "/mockups/r1"


def hexrgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def load_palette():
    data = json.load(open(PALETTE, encoding="utf-8"))
    pal = {}
    for g in data["groups"]:
        for c in g["colors"]:
            pal[c["id"]] = hexrgb(c["hex"])
    return pal


P = load_palette()


def ramp(ids):
    return [P[i] if isinstance(i, str) else i for i in ids]


def lerp(a, b, t):
    return tuple(a[k] + (b[k] - a[k]) * t for k in range(3))


def grad(stops, t):
    t = 0.0 if t < 0 else 1.0 if t > 1 else t
    n = len(stops) - 1
    x = t * n
    i = min(int(x), n - 1)
    return lerp(stops[i], stops[i + 1], x - i)


def sat(c, f):
    y = 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]
    return tuple(y + (c[k] - y) * f for k in range(3))


def clamp(c):
    return tuple(max(0, min(255, int(round(v)))) for v in c)


def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


# ---------------------------------------------------------------- site layout
# Context capture coordinates (1280 x 960), measured on the committed frame.
COLS = [(463, 570), (587, 693), (711, 817)]
ROWS = [(452, 510), (548, 605), (642, 700), (740, 797)]
TYPES = [["miner", "smelter", "press"],
         ["assembler", "miner", "smelter"],
         ["press", "assembler", "miner"],
         [None, None, None]]
DEPOT = (840, 700, 944, 782)
ORE = (350, 448, 434, 500)
PLATE = (330, 330, 952, 915)
SKY_BOTTOM = 245

# Dense mixed states for the mockup (illustrative, like the T629 dense fixture).
STATES = {(0, 0): "missing", (0, 1): "full", (1, 0): "paused",
          (0, 2): "upgrade", (2, 2): "upgrade"}


def machine_region(r, c):
    x0, x1 = COLS[c]
    y0, y1 = ROWS[r]
    return (x0 - 8, y0 - 78, x1 + 8, y1 + 6)


def in_box(x, y, b):
    return b[0] <= x < b[2] and b[1] <= y < b[3]


# ---------------------------------------------------------------- variants
VARIANTS = {
    "V1": dict(
        name="closest to A",
        body_mix=0.75, body_sat=1.0,
        floor=ramp(["floor_0", "conc_0", "conc_1", "conc_2"]), floor_t=(55, 165),
        pad=ramp(["ink_1", "floor_0", "floor_1"]),
        ground=ramp(["ink_0", "ink_1", "brick_0"]),
        sky=[hexrgb("#2f2c4a"), hexrgb("#6a4a6e"), hexrgb("#c97a6a"), hexrgb("#f0b27a")],
        glow=0.55, key=(1.06, 1.0, 0.92)),
    "V2": dict(
        name="saturated",
        body_mix=0.92, body_sat=1.3,
        floor=ramp(["floor_0", "conc_1", "conc_2", "conc_3"]), floor_t=(55, 165),
        pad=ramp(["ink_1", "floor_0", "floor_1"]),
        ground=ramp(["ink_0", "ink_1", "brick_0"]),
        sky=[hexrgb("#2a2350"), hexrgb("#7a3f7a"), hexrgb("#e2725b"), hexrgb("#ffc070")],
        glow=0.8, key=(1.09, 1.0, 0.88)),
    "V3": dict(
        name="calm",
        body_mix=0.72, body_sat=1.0,
        floor=ramp(["ink_1", "floor_0", "floor_1", "floor_2"]), floor_t=(55, 165),
        pad=ramp(["ink_0", "ink_1", "floor_0"]),
        ground=ramp(["ink_0", "ink_0", "ink_1"]),
        sky=[hexrgb("#262640"), hexrgb("#4e3f60"), hexrgb("#9a6a6a"), hexrgb("#d49a72")],
        glow=0.5, key=(1.04, 1.0, 0.95)),
}
# T654 owner pick (2026-12-11): "V2 aber die Lichter von v1" -> V2 colours (machines,
# floor, pads, ground) with V1's light (key light, lamp glow, dusk sky).
VARIANTS["R1"] = dict(VARIANTS["V2"], name="owner pick: V2 colours, V1 light",
                      sky=VARIANTS["V1"]["sky"], glow=VARIANTS["V1"]["glow"], key=VARIANTS["V1"]["key"])

TYPE_RAMPS = {
    "miner": ramp(["copper_0", "copper_m0", "copper_1", "copper_m1", "copper_2", "copper_3"]),
    "smelter": ramp(["brick_0", "brick_m0", "brick_1", "brick_m1", "brick_2", "brick_3"]),
    "press": ramp(["steel_0", "steel_m0", "steel_1", "steel_m1", "steel_2", "steel_3"]),
    "assembler": ramp(["teal_0", "teal_m0", "teal_m1", "teal_m2", "teal_1"]),
}
STEEL = ramp(["ink_0", "steel_0", "steel_m0", "steel_1", "steel_m1", "steel_2", "steel_3"])
COPPER = ramp(["copper_0", "copper_m0", "copper_1", "copper_m1", "copper_2", "copper_3"])
ORE_RAMP = ramp(["ink_0", "res_ore_0", "res_ore_1", "amber_0"])
LIT = ramp(["amber_2", "lit_0", "lit_1"])


def is_floor_like(p):
    r, g, b = p
    y = lum(p)
    return r > 0 and b / max(r, 1) > 1.47 and 80 <= y <= 175


def is_pad_like(p):
    r, g, b = p
    return abs(r - 68) <= 7 and abs(g - 75) <= 7 and abs(b - 93) <= 9


def smooth_pad(p):
    """Lit pad under the key light: dim, blue, low contrast (not a machine face)."""
    y = lum(p)
    return 70 <= y <= 112 and 1.30 <= p[2] / max(p[0], 1) <= 1.47


def classify_and_recolour(src, v):
    w, h = src.size
    sp = src.load()
    out = Image.new("RGB", (w, h))
    op = out.load()
    machine = Image.new("L", (w, h), 0)
    mp = machine.load()
    emis = Image.new("L", (w, h), 0)
    ep = emis.load()
    regions = []
    for r in range(4):
        for c in range(3):
            if TYPES[r][c]:
                regions.append((machine_region(r, c), TYPES[r][c]))
    regions.append(((DEPOT[0] - 6, DEPOT[1] - 30, DEPOT[2] + 6, DEPOT[3] + 6), "depot"))
    pads = [(COLS[c][0], ROWS[r][0], COLS[c][1], ROWS[r][1]) for r in range(4) for c in range(3)]
    t0, t1 = v["floor_t"]
    # Machine candidates: not floor-coloured, inside a machine region, and either on
    # the pad or near an edge (the smooth lit-floor halo has no edges). Then close holes.
    edges = src.convert("L").filter(ImageFilter.FIND_EDGES).point(lambda a: 255 if a > 16 else 0)
    near = edges.filter(ImageFilter.MaxFilter(11)).load()
    cand = Image.new("L", (w, h), 0)
    cp = cand.load()
    for y in range(h):
        for x in range(w):
            p = sp[x, y]
            for b, kind in regions:
                if in_box(x, y, b):
                    on_pad = any(in_box(x, y, (pb[0] + 2, pb[1] - 4, pb[2] - 2, pb[3])) for pb in pads)
                    beside = kind != "depot" and not (b[0] + 10 <= x < b[2] - 10)
                    ratio = p[2] / max(p[0], 1)
                    halo = (beside and 98 <= lum(p) <= 150 and ratio >= 1.36) or                         (kind != "depot" and not on_pad and 112 <= lum(p) <= 142 and 1.38 <= ratio <= 1.47)
                    if not is_floor_like(p) and not is_pad_like(p) and not halo and near[x, y] and not (on_pad and smooth_pad(p)):
                        cp[x, y] = 255
                    break
    cand = cand.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    cp = cand.load()
    for y in range(h):
        skyrow = grad(v["sky"], min(1.0, y / SKY_BOTTOM))
        for x in range(w):
            p = sp[x, y]
            yl = lum(p)
            region = None
            for b, kind in regions:
                if in_box(x, y, b):
                    region = kind
                    break
            emissive = p[0] > 170 and p[0] > p[2] + 60
            if emissive:
                col = grad(LIT, (yl - 120) / 120)
                ep[x, y] = 255
                if region:
                    mp[x, y] = 255
            elif in_box(x, y, ORE):
                if yl < 85 or (p[0] > p[2]):
                    col = grad(ORE_RAMP, yl / 160)
                    mp[x, y] = 255
                else:
                    col = grad(v["floor"], (yl - t0) / (t1 - t0))
            elif region and cp[x, y]:
                mp[x, y] = 255
                t = (yl - 35) / 175
                reddish = p[0] > p[2] + 8 and p[0] > p[1] + 8
                if reddish:
                    col = grad(COPPER, t)
                elif region == "depot":
                    col = lerp(grad(STEEL, t), grad(TYPE_RAMPS["smelter"], t), 0.35)
                else:
                    col = lerp(grad(STEEL, t), grad(TYPE_RAMPS[region], t), v["body_mix"])
                col = sat(col, v["body_sat"])
            elif y < SKY_BOTTOM and not in_box(x, y, PLATE) or (y < 215 and abs(p[2] - p[0]) > 30 and yl > 90):
                # sky band (keep silhouettes darker)
                if yl < 95 and y > 205:
                    col = lerp(v["ground"][0], v["sky"][1], 0.35)
                else:
                    col = skyrow
            elif in_box(x, y, PLATE):
                if any(in_box(x, y, pb) for pb in pads) and yl < 88:
                    col = grad(v["pad"], (yl - 45) / 50)
                elif is_floor_like(p) or 80 <= yl <= 130:
                    col = grad(v["floor"], (yl - t0) / (t1 - t0))
                else:
                    col = grad(STEEL, (yl - 35) / 175)
            else:
                col = grad(v["ground"], (yl - 40) / 60)
            kx = v["key"]
            fx = 1.0 - 0.10 * (x / w) - 0.06 * (y / h)
            col = (col[0] * kx[0] * (fx + 0.04), col[1] * kx[1] * fx, col[2] * kx[2] * (fx + 0.02))
            op[x, y] = clamp(col)
    # lamp glow
    glow = emis.filter(ImageFilter.GaussianBlur(9))
    gp = glow.load()
    lit = P["lit_0"]
    for y in range(h):
        for x in range(w):
            a = gp[x, y] / 255.0 * v["glow"]
            if a > 0.01:
                o = op[x, y]
                op[x, y] = clamp(tuple(o[k] + lit[k] * a * 0.8 for k in range(3)))
    return out, machine


# ---------------------------------------------------------------- overlays
def draw_trunks(img, machine, scale=1.0):
    """One static trunk per machine to the depot, under the machines."""
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    dark = P["ink_0"] + (235,)
    flow = P["amber_1"] + (255,)
    gutters = [578, 702, 829]
    bus_y = 722
    depot_x = DEPOT[0] + 4
    k = 0
    for r in range(3):
        for c in range(3):
            if not TYPES[r][c]:
                continue
            off = (k % 3) * 5 - 5
            k += 1
            sx = COLS[c][1] + 2
            sy = (ROWS[r][0] + ROWS[r][1]) // 2 + off
            gx = gutters[c] + off
            pts = [(sx, sy), (gx, sy), (gx, bus_y + off if c < 2 else DEPOT[1] + 30 + off)]
            if c < 2:
                pts.append((depot_x, bus_y + off))
            else:
                pts.append((depot_x, DEPOT[1] + 30 + off))
            d.line(pts, fill=dark, width=5, joint="curve")
            d.line(pts, fill=flow, width=1, joint="curve")
    base = img.convert("RGBA")
    # keep machines on top: only paint where no machine pixel
    inv = machine.point(lambda a: 0 if a else 255)
    alpha = Image.composite(layer.getchannel("A"), Image.new("L", img.size, 0), inv)
    layer.putalpha(alpha)
    base.alpha_composite(layer)
    return base.convert("RGB")


def draw_build_here(img):
    d = ImageDraw.Draw(img)
    edge = P["plate_2"]
    for c in range(3):
        x0, x1 = COLS[c]
        y0, y1 = ROWS[3]
        x0 += 6; x1 -= 6; y0 += 5; y1 -= 5
        dash = 7
        for x in range(x0, x1, dash * 2):
            d.line([(x, y0), (min(x + dash, x1), y0)], fill=edge, width=2)
            d.line([(x, y1), (min(x + dash, x1), y1)], fill=edge, width=2)
        for y in range(y0, y1, dash * 2):
            d.line([(x0, y), (x0, min(y + dash, y1))], fill=edge, width=2)
            d.line([(x1, y), (x1, min(y + dash, y1))], fill=edge, width=2)
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
        d.line([(cx - 9, cy), (cx + 9, cy)], fill=edge, width=3)
        d.line([(cx, cy - 9), (cx, cy + 9)], fill=edge, width=3)
    return img


PLATES = {
    "missing": P["cue_alert"],
    "full": P["cue_warn"],
    "paused": P["cue_neutral"],
    "upgrade": hexrgb("#4a5266"),
}


def glyph(state, size):
    """Plate plus glyph, drawn at 4x and reduced. Returns RGBA."""
    s = size * 4
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    ink = P["ink_0"]
    rad = s // 5
    d.rounded_rectangle([0, 0, s - 1, s - 1], rad, fill=P["ink_0"])
    d.rounded_rectangle([s * 0.06, s * 0.06, s * 0.94, s * 0.94], rad * 0.8, fill=PLATES[state])
    u = s / 26.0
    if state == "missing":  # arrow down into an empty tray
        d.rectangle([11 * u, 5 * u, 15 * u, 13 * u], fill=ink)
        d.polygon([(7 * u, 12 * u), (19 * u, 12 * u), (13 * u, 18 * u)], fill=ink)
        d.rectangle([6 * u, 20 * u, 20 * u, 22 * u], fill=ink)
    elif state == "paused":
        d.rectangle([8 * u, 6 * u, 11 * u, 20 * u], fill=ink)
        d.rectangle([15 * u, 6 * u, 18 * u, 20 * u], fill=ink)
    elif state == "full":  # new storage-full: a crate filled to the lid, no arrow
        d.rectangle([5 * u, 6 * u, 21 * u, 8.5 * u], fill=ink)          # lid
        d.rectangle([6.5 * u, 10 * u, 19.5 * u, 21 * u], outline=ink, width=int(2 * u))
        d.rectangle([9 * u, 12.5 * u, 17 * u, 18.5 * u], fill=ink)      # full content
    elif state == "upgrade":  # calm chevron, light on a muted plate
        light = P["ui_text"]
        d.line([(7 * u, 16 * u), (13 * u, 9 * u), (19 * u, 16 * u)], fill=light, width=int(3 * u), joint="curve")
    return im.resize((size, size), Image.LANCZOS)


def place_indicators(img, tf, size):
    """tf maps context coords to frame coords. Anchor: top-right of the machine's pad."""
    base = img.convert("RGBA")
    for (r, c), state in STATES.items():
        sz = size if state != "upgrade" else int(size * 0.78)
        ax, ay = tf(COLS[c][1] - 4, ROWS[r][0] - 30)
        g = glyph(state, sz)
        base.alpha_composite(g, (int(ax - sz * 0.6), int(ay - sz * 0.5)))
    return base.convert("RGB")


# ---------------------------------------------------------------- frames
def frame_portrait(site, hud):
    W, H = 1080, 2400
    top, bottom = 129, 2261
    s = 1.72
    cx, cy = 646, 622
    sw, sh = int(site.width * s), int(site.height * s)
    big = site.resize((sw, sh), Image.LANCZOS)
    ox = int(W / 2 - cx * s)
    oy = int((top + bottom) / 2 - cy * s)
    frame = Image.new("RGB", (W, H))
    # fill above with the top sky row, below with the bottom ground row
    toprow = big.crop((0, 0, sw, 1)).resize((sw, max(1, oy)))
    frame.paste(toprow.crop((-ox, 0, -ox + W, max(1, oy))), (0, 0))
    botrow = big.crop((0, sh - 1, sw, sh)).resize((sw, H))
    frame.paste(botrow.crop((-ox, 0, -ox + W, H)), (0, oy + sh))
    frame.paste(big, (ox, oy))
    tf = lambda x, y: (ox + x * s, oy + y * s)
    frame = place_indicators(frame, tf, 63)   # 24 pt at 2.63 px/pt
    frame.paste(hud.crop((0, 0, W, top)), (0, 0))
    frame.paste(hud.crop((0, bottom, W, H)), (0, bottom))
    frame.paste(hud.crop((838, 2089, 1069, 2250)), (838, 2089))
    return frame


def frame_640(site, hud):
    W, H = 640, 360
    wx0, wx1, wy0, wy1 = 76, 550, 0, 294
    s = 0.69
    cx, cy = 647, 592
    sw, sh = int(site.width * s), int(site.height * s)
    small = site.resize((sw, sh), Image.LANCZOS)
    ox = int((wx0 + wx1) / 2 - cx * s)
    oy = int((wy0 + wy1) / 2 - cy * s)
    frame = Image.new("RGB", (W, H))
    frame.paste(small, (ox, oy))
    tf = lambda x, y: (ox + x * s, oy + y * s)
    frame = place_indicators(frame, tf, 24)   # 24 pt at 1.0 px/pt
    frame.paste(hud.crop((0, 0, wx0, H)), (0, 0))
    frame.paste(hud.crop((wx1, 0, W, H)), (wx1, 0))
    frame.paste(hud.crop((458, 294, 546, 356)), (458, 294))
    return frame


def overview(frames, names):
    """Side-by-side sheet of the three portrait frames with a 640 inset each."""
    pw, ph = 540, 1200
    W = pw * 3 + 40 * 4
    H = ph + 60 + 360 + 80
    sheet = Image.new("RGB", (W, H), (24, 24, 30))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype("arial.ttf", 34)
    except OSError:
        font = ImageFont.load_default()
    for i, (p, l) in enumerate(frames):
        x = 40 + i * (pw + 40)
        d.text((x, 12), names[i], fill=(240, 240, 240), font=font)
        sheet.paste(p.resize((pw, ph), Image.LANCZOS), (x, 60))
        sheet.paste(l.resize((pw, int(360 * pw / 640)), Image.LANCZOS), (x, 60 + ph + 40))
    return sheet


def main():
    if not os.path.exists(CONTEXT):
        sys.exit("run from the repository root")
    src = Image.open(CONTEXT).convert("RGB")
    hud_p = Image.open(HUD_P).convert("RGB")
    hud_l = Image.open(HUD_L).convert("RGB")
    frames, names = [], []
    for key, v in VARIANTS.items():
        site, machine = classify_and_recolour(src, v)
        site = draw_trunks(site, machine)
        site = draw_build_here(site)
        p = frame_portrait(site, hud_p)
        l = frame_640(site, hud_l)
        stem = "R1-chosen" if key == "R1" else f"R1-{key}"
        p.save(f"{OUT}/{stem}-phoneP.png", optimize=True)
        l.save(f"{OUT}/{stem}-640x360.png", optimize=True)
        frames.append((p, l))
        names.append(f"{key}: {v['name']}")
        print("wrote", key)
    overview(frames[:3], names[:3]).save(f"{OUT}/R1-overview.png", optimize=True)
    print("wrote overview")


if __name__ == "__main__":
    main()
