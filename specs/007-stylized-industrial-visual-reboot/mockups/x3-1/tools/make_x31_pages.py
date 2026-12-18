"""Build the X3.1 page assets from the Blender output of x31_blender.py.

  python make_x31_pages.py <raw_dir>

Writes into ../ (the x3-1 folder): img/plate-L{l}-E{e}.jpg, img/m-sNN-stS-E{e}.webp, img/pit-sNN.webp, the strips
(growth, stages, eras, zoom, before-after), u4.html (from u4v3.template.html with META injected) and provenance.json.
"""
import hashlib
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

RAW = sys.argv[1]
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, ".."))
IMG = os.path.join(OUT, "img")
os.makedirs(IMG, exist_ok=True)
FAMILY = ["smelter", "press", "miner", "assembler", "press", "miner", "smelter", "assembler", "miner", "press", "assembler", "smelter"]
SLOTS = [0, 4, 6, 8, 10, 12]
PLATE_W = 1440          # plates are written at full render width; the page scales them
meta = {e: json.load(open(os.path.join(RAW, f"meta-E{e}.json"))) for e in range(4)}
m0 = meta[0]
size = m0["size"]
prov = {"generator": "x31_blender.py (Blender 5.2.1 EEVEE, D2_LIGHT=B) + make_x31_pages.py", "license": "project-owned, generated",
        "sources": {}, "outputs": []}
for f in ("x31_blender.py", "make_x31_pages.py", "u4v3.template.html", "../../x3/tools/x3_blender.py", "../../x2/tools/x2_blender.py"):
    b = open(os.path.join(HERE, f), "rb").read().replace(b"\r\n", b"\n")
    prov["sources"][f] = hashlib.sha256(b).hexdigest()


def save(im, name, q=82):
    p = os.path.join(IMG, name)
    if name.endswith(".webp"):
        im.save(p, "WEBP", quality=q, method=6)
    else:
        im.convert("RGB").save(p, "JPEG", quality=q, optimize=True, progressive=True)
    prov["outputs"].append("img/" + name)


# ---- plates and layers
for e in range(4):
    for lv in range(1, 6):
        save(Image.open(os.path.join(RAW, f"plate-L{lv}-E{e}.png")), f"plate-L{lv}-E{e}.jpg", 80)
ATLAS = {}


def atlas(name, items):
    """Pack (key, image) tiles into one webp in shelf rows; returns {key: [x, y, w, h]} and the atlas size."""
    rects, x, y, rowh, W = {}, 0, 0, 0, 2600
    for k, im in items:
        if x + im.width > W:
            x, y, rowh = 0, y + rowh + 2, 0
        rects[k] = (x, y, im)
        x += im.width + 2
        rowh = max(rowh, im.height)
    A = Image.new("RGBA", (W, y + rowh), (0, 0, 0, 0))
    for k, (ax, ay, im) in rects.items():
        A.paste(im, (ax, ay))
    save(A, name, 86)
    return {"file": "img/" + name, "size": [A.width, A.height], "r": {k: [ax, ay, im.width, im.height] for k, (ax, ay, im) in rects.items()}}


for e in range(4):
    ATLAS[f"E{e}"] = atlas(f"atlas-E{e}.webp", [(k, Image.open(os.path.join(RAW, L["file"])).convert("RGBA")) for k, L in meta[e]["layers"].items()])
ATLAS["pits"] = atlas("atlas-pits.webp", [(k, Image.open(os.path.join(RAW, P["file"])).convert("RGBA")) for k, P in m0["pits"].items()])

cells = {int(k): v for k, v in m0["cells"].items()}
xs0 = min(c["cell"][0] for c in cells.values())
xs1 = max(c["cell"][2] for c in cells.values())
pad = (xs1 - xs0) * 0.10
META = {"size": size, "cells": {k: {"cell": v["cell"], "anchor": v["anchor"]} for k, v in cells.items()},
        "depot": m0["depot_rect"], "front_y": {int(k): v for k, v in m0["front_y"].items()}, "hall": [round(xs0 - pad, 1), round(xs1 + pad, 1)],
        "boxes": {f"E{e}": {k: v["box"] for k, v in meta[e]["layers"].items()} for e in range(4)},
        "pits": {int(k): v["box"] for k, v in m0["pits"].items()},
        "atlas": ATLAS,
        "mw": round(sorted(c["cell"][2] - c["cell"][0] for c in cells.values())[6], 1)}


def compose(lv, e, stage_of, built=None):
    im = Image.open(os.path.join(RAW, f"plate-L{lv}-E{e}.png")).convert("RGBA")
    for s in range(SLOTS[lv]):
        if built is not None and s not in built:
            P = m0["pits"][str(s)]
            im.alpha_composite(Image.open(os.path.join(RAW, P["file"])).convert("RGBA"), tuple(P["box"][:2]))
            continue
        L = meta[e]["layers"][f"{s}-{stage_of(s)}"]
        im.alpha_composite(Image.open(os.path.join(RAW, L["file"])).convert("RGBA"), tuple(L["box"][:2]))
    return im


def crop_level(im, lv, aspect=None):
    y0 = max(0, META["depot"][1] - size[1] * 0.16)
    y1 = min(size[1], META["front_y"][lv] + size[1] * 0.06)
    x0, x1 = META["hall"]
    if aspect:                                 # portrait phone window centred on the hall
        w = x1 - x0
        h = w * aspect
        return im.crop((int(x0), int(y0), int(x1), int(min(size[1], y0 + h))))
    return im.crop((int(x0 - 60), int(y0), int(x1 + 60), int(y1)))


try:
    FONT = ImageFont.truetype("C:/Windows/Fonts/bahnschrift.ttf", 30)
except OSError:
    FONT = ImageFont.load_default()


def strip(tiles, labels, name, h=820, gap=16):
    ims = [t.resize((int(t.width * h / t.height), h), Image.LANCZOS) for t in tiles]
    W = sum(i.width for i in ims) + gap * (len(ims) - 1)
    out = Image.new("RGB", (W, h + 52), (42, 39, 48))
    x = 0
    d = ImageDraw.Draw(out)
    for i, lab in zip(ims, labels):
        out.paste(i.convert("RGB"), (x, 52))
        d.text((x + 6, 10), lab, fill=(236, 210, 138), font=FONT)
        x += i.width + gap
    save(out, name, 82)


mix = lambda s: [3, 1, 2, 0, 2, 3, 1, 2, 3, 0, 3, 2][s]          # noqa: E731
STAGE_BY_LEVEL = {1: lambda s: 0, 2: lambda s: [1, 0, 1, 0, 0, 1][s], 3: lambda s: min(2, mix(s)), 4: lambda s: min(2, mix(s)), 5: mix}
# growth: every level with all slots but the newest one built, era 1
strip([crop_level(compose(lv, 1, STAGE_BY_LEVEL[lv], built=set(range(SLOTS[lv] - 1))), lv) for lv in range(1, 6)],
      [f"Fabrikstufe {lv}" for lv in range(1, 6)], "strip-growth.jpg", h=900)
# eras: the same level-3 factory in all four eras
strip([crop_level(compose(3, e, STAGE_BY_LEVEL[3]), 3) for e in range(4)],
      ["Mechanik", "Elektrifizierung", "Automatisierung", "Präzision"], "strip-eras.jpg", h=900)
# stages: four machine families, stages 0..3, era 1, cut from the layers
rows = []
for slot in (2, 6, 9, 7):
    tiles = []
    for st in range(4):
        L = meta[1]["layers"][f"{slot}-{st}"]
        t = Image.open(os.path.join(RAW, L["file"])).convert("RGBA")
        bg = Image.new("RGBA", t.size, (88, 78, 68, 255))
        bg.alpha_composite(t)
        tiles.append(bg)
    rows.append(tiles)
TW = 300
grid = Image.new("RGB", (TW * 4 + 3 * 12 + 230, sum(int(max(t.height for t in r) * TW / max(t.width for t in r)) + 12 for r in rows) + 52), (42, 39, 48))
d = ImageDraw.Draw(grid)
for i, lab in enumerate(["Lv 1", "ab Lv 10", "ab Lv 25", "ab Lv 50"]):
    d.text((230 + i * (TW + 12) + 6, 10), lab, fill=(236, 210, 138), font=FONT)
y = 52
for slot, r in zip((2, 6, 9, 7), rows):
    sc = TW / max(t.width for t in r)
    hh = int(max(t.height for t in r) * sc)
    d.text((8, y + hh // 2 - 16), {"miner": "Förderanlage", "smelter": "Schmelzofen", "press": "Presse", "assembler": "Montage"}[FAMILY[slot]],
           fill=(241, 234, 216), font=FONT)
    for i, t in enumerate(r):
        tt = t.resize((int(t.width * sc), int(t.height * sc)), Image.LANCZOS)
        grid.paste(tt.convert("RGB"), (230 + i * (TW + 12), y + hh - tt.height))
    y += hh + 12
save(grid, "grid-stages.jpg", 84)
# adaptive camera: dense L5 era 2 at three zoom steps in a 20:9 phone window
dense = compose(5, 2, mix)
hx0, hx1 = META["hall"]
tiles, labels = [], []
cxs = [(c["cell"][0] + c["cell"][2]) / 2 for c in cells.values()]
cys = [(c["cell"][1] + c["cell"][3]) / 2 for c in cells.values()]


def window(z, cx, cy):
    w = META["mw"] / z
    h = w * 824 / 370
    return (int(cx - w / 2), int(cy - h / 2), int(cx + w / 2), int(cy + h / 2))


for z, lab in ((0.14, "weit (−)"), (0.28, "Standard"), (0.38, "nah (+)")):
    cx, cy = sum(cxs) / 12, sum(cys) / 12
    tiles.append(dense.crop(window(z, cx, cy)))
    labels.append(lab)
strip(tiles, labels, "strip-zoom.jpg", h=900)
# before/after: X3 K-C L5 against X3.1 at the same factory level, both in a 20:9 phone window
x3 = Image.open(os.path.normpath(os.path.join(OUT, "..", "x3", "img", "KC-L5-E1.jpg")))
x3w = x3.width
x3c = x3.crop((0, max(0, x3.height - int(x3w * 824 / 370)), x3w, x3.height))
d51 = compose(5, 1, mix)
strip([x3c, d51.crop(window(0.28, sum(cxs) / 12, sum(cys) / 12))], ["X3 (vorher)", "X3.1 Standard-Ansicht"], "strip-before-after.jpg", h=900)
# small and dense hero shots for the slice brief
save(crop_level(compose(1, 0, lambda s: 0, built={0, 1, 2}), 1), "hero-small.jpg", 84)
save(crop_level(compose(5, 2, mix), 5), "hero-dense.jpg", 84)

tpl = open(os.path.join(HERE, "u4v3.template.html"), encoding="utf-8").read()
assert tpl.count("/*META*/null") == 1
open(os.path.join(OUT, "u4.html"), "w", encoding="utf-8", newline="\n").write(tpl.replace("/*META*/null", json.dumps(META, separators=(",", ":"))))
json.dump(META, open(os.path.join(OUT, "meta.json"), "w"), indent=0)
prov["outputs"] += ["u4.html", "meta.json"]
json.dump(prov, open(os.path.join(OUT, "provenance.json"), "w"), indent=1)
print("ok", len(prov["outputs"]), "outputs; hall", META["hall"])
