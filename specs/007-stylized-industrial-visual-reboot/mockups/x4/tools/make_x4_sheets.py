"""F007-X4: labelled contact sheets from the raw Blender renders (Pillow only, deterministic).

  python make_x4_sheets.py <raw_dir> <out_dir>
Writes WebP sheets and WebP copies of the key single renders. Raw PNGs are intermediates and are not committed.
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

RAW, OUT = sys.argv[1], sys.argv[2]
os.makedirs(OUT, exist_ok=True)
BG, FG, SUB = (34, 30, 30), (240, 232, 218), (190, 176, 158)


def font(size):
    for f in ("C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"):
        if os.path.exists(f):
            return ImageFont.truetype(f, size)
    return ImageFont.load_default()


def load(name, scale=1.0):
    im = Image.open(os.path.join(RAW, name)).convert("RGB")
    if scale != 1.0:
        im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)
    return im


def grid(rows, cols, cells, title, out, scale=1.0, row_w=300, head_h=70):
    """cells[r][c] = file name; rows/cols = labels (str or (title, subtitle))."""
    first = load(cells[0][0], scale)
    cw, ch = first.size
    W, H = row_w + cw * len(cols), 90 + head_h + ch * len(rows)
    sheet = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    d.text((24, 22), title, fill=FG, font=font(40))
    for c, lab in enumerate(cols):
        t, s = lab if isinstance(lab, tuple) else (lab, "")
        d.text((row_w + c * cw + 16, 92), t, fill=FG, font=font(28))
        d.text((row_w + c * cw + 16, 126), s, fill=SUB, font=font(20))
    for r, lab in enumerate(rows):
        t, s = lab if isinstance(lab, tuple) else (lab, "")
        y = 90 + head_h + r * ch
        d.text((20, y + ch // 2 - 34), t, fill=FG, font=font(28))
        d.text((20, y + ch // 2 + 4), s, fill=SUB, font=font(20))
        for c in range(len(cols)):
            if cells[r][c]:
                sheet.paste(load(cells[r][c], scale), (row_w + c * cw, y))
            d.rectangle([row_w + c * cw, y, row_w + (c + 1) * cw - 1, y + ch - 1], outline=BG, width=3)
    sheet.save(os.path.join(OUT, out), "WEBP", quality=88, method=6)


SH = [("X3 toon", "committed D2 shader"), ("Refined toon", "3 soft-edged bands"), ("Soft stylized", "wrap + sky/ground + rim"),
      ("Stylized PBR", "rough/metal, AO, wear")]
SK = ["x3", "toon", "soft", "pbr"]
ROWS = [("X3 geometry", "X3 light"), ("X3 geometry", "new warm soft light"), ("X4 geometry", "X3 light"),
        ("X4 geometry", "new warm soft light")]
RK = [("x3", "old"), ("x3", "new"), ("x4", "old"), ("x4", "new")]
grid(ROWS, SH, [[f"m-{g}-{l}-{s}.png" for s in SK] for g, l in RK],
     "X4 diagnosis matrix: geometry x light x shading (same camera, same framing)", "matrix-full.webp", scale=0.6)

# isolation ladders: one factor at a time, two orders
grid([("Light first", "then shading, then geometry"), ("Geometry first", "then light, then shading")],
     [("1", ""), ("2", ""), ("3", ""), ("4", "")],
     [["m-x3-old-x3.png", "m-x3-new-x3.png", "m-x3-new-soft.png", "m-x4-new-soft.png"],
      ["m-x3-old-x3.png", "m-x4-old-x3.png", "m-x4-new-x3.png", "m-x4-new-soft.png"]],
     "Isolation ladder: X3 as is -> one change per step -> X4", "ladder.webp", scale=0.6)
sheet = Image.open(os.path.join(OUT, "ladder.webp"))
d = ImageDraw.Draw(sheet)
cw = round(900 * 0.6)
for r, labs in enumerate((("X3 as is", "+ new light", "+ soft shading", "+ X4 geometry"),
                          ("X3 as is", "+ X4 geometry", "+ new light", "+ soft shading"))):
    for c, t in enumerate(labs):
        y = 160 + r * round(640 * 0.6) + 10
        d.rectangle([300 + c * cw + 8, y, 300 + c * cw + 8 + 230, y + 36], fill=(20, 18, 18))
        d.text((300 + c * cw + 16, y + 4), t, fill=FG, font=font(24))
sheet.save(os.path.join(OUT, "ladder.webp"), "WEBP", quality=88, method=6)

for kind in ("miner", "smelter"):
    grid([(kind.capitalize(), "1080x1350 close-up")], [("X3 (now)", "X3 light, X3 toon"), ("X4", "refined toon"), ("X4", "soft stylized"),
                                                     ("X4", "stylized PBR")],
         [[f"close-{kind}-x3-old-x3.png", f"close-{kind}-x4-new-toon.png", f"close-{kind}-x4-new-soft.png",
           f"close-{kind}-x4-new-pbr.png"]], f"{kind.capitalize()} close-up: X3 vs X4 in three render styles",
         f"close-{kind}-styles.webp", scale=0.5)
grid([("Slice", "1080x2400 phone frame")], [("Before: X3", "X3 light, X3 toon"), ("After: X4", "refined toon"),
                                            ("After: X4", "soft stylized"), ("After: X4", "stylized PBR")],
     [["phone-before-x3.png", "phone-after-x4-toon.png", "phone-after-x4-soft.png", "phone-after-x4-pbr.png"]],
     "Phone scale (X3.1 camera language, machine about 28 % of the width)", "phone-styles.webp", scale=0.45)
grid([("Slice close", "1080x1350")], [("Before: X3", ""), ("After: X4", "refined toon"), ("After: X4", "soft stylized"),
                                      ("After: X4", "stylized PBR")],
     [["slice-close-before-x3.png", "slice-close-after-x4-toon.png", "slice-close-after-x4-soft.png",
       "slice-close-after-x4-pbr.png"]], "Slice close-up: X3 vs X4", "slice-close-styles.webp", scale=0.5)
grid([("Cross-checks", "")], [("X4 geometry", "X3 light + X3 toon"), ("X3 geometry", "new light + soft"),
                              ("Before: X3", "as is"), ("After: X4", "soft stylized")],
     [["phone-x4-oldlight-x3toon.png", "phone-x3-newlight-soft.png", "phone-before-x3.png", "phone-after-x4-soft.png"]],
     "Phone scale: which change carries the improvement?", "phone-crosscheck.webp", scale=0.45)

# single key images as WebP
for f in sorted(os.listdir(RAW)):
    if f.endswith(".png") and (f.startswith(("phone-", "close-", "slice-close-"))):
        Image.open(os.path.join(RAW, f)).convert("RGB").save(os.path.join(OUT, f[:-4] + ".webp"), "WEBP", quality=90, method=6)
