"""Build the F007-X2 review images from the raw Blender renders (Pillow only, deterministic).

usage: python make_x2_pages.py <render_dir>
Writes ../img/*.jpg (phone-sized copies and comparison strips) and ../u4.html (template + projected layouts).
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

R = sys.argv[1]
HERE = os.path.dirname(os.path.abspath(__file__))
X2 = os.path.normpath(os.path.join(HERE, ".."))
IMG = os.path.join(X2, "img")
os.makedirs(IMG, exist_ok=True)
FONT = None
for f in ("C:/Windows/Fonts/bahnschrift.ttf", "C:/Windows/Fonts/segoeui.ttf"):
    if os.path.exists(f):
        FONT = f
        break


def font(sz):
    return ImageFont.truetype(FONT, sz) if FONT else ImageFont.load_default()


def load(job):
    return Image.open(os.path.join(R, f"{job}.png")).convert("RGB")


def save(im, name, q=82):
    im.save(os.path.join(IMG, name), quality=q, optimize=True, progressive=True)


def phone_copy(job):
    im = load(job)
    w, h = im.size
    s = 720 / min(w, h) if w < h else 1600 / w
    save(im.resize((round(w * s), round(h * s)), Image.LANCZOS), f"{job}.jpg")


def strip(jobs, labels, name, w=360, title=None, sub=None):
    ims = [load(j) for j in jobs]
    h = round(ims[0].size[1] * w / ims[0].size[0])
    top = 70 if title else 0
    lab = 64
    pad = 12
    W = len(ims) * (w + pad) + pad
    sheet = Image.new("RGB", (W, top + h + lab + pad), (36, 32, 42))
    d = ImageDraw.Draw(sheet)
    if title:
        d.text((pad, 12), title, fill=(241, 234, 216), font=font(26))
        if sub:
            d.text((pad, 44), sub, fill=(185, 178, 162), font=font(16))
    for i, (im, l) in enumerate(zip(ims, labels)):
        x = pad + i * (w + pad)
        sheet.paste(im.resize((w, h), Image.LANCZOS), (x, top))
        lines = l.split("\n")
        d.text((x + 4, top + h + 8), lines[0], fill=(236, 210, 138), font=font(19))
        if len(lines) > 1:
            d.text((x + 4, top + h + 34), lines[1], fill=(200, 192, 176), font=font(15))
    save(sheet, name, q=84)


def main():
    jobs = [f[:-4] for f in os.listdir(R) if f.endswith(".png")]
    for j in jobs:
        phone_copy(j)
    strip(["A-L5-T1-P", "B-L5-T1-P", "C-L5-T1-P"],
          ["A Hof-Campus\nLager in der Mitte, Werkstätten ringsum", "B Hallenschiff (Empfehlung)\neine Halle, Lager als Kopfbau",
           "C Terrassenwerk\nLager als Torhaus vorne rechts"], "variants-portrait.jpg")
    strip(["A-L5-T1-L", "B-L5-T1-L", "C-L5-T1-L"], ["A Hof-Campus · quer", "B Hallenschiff · quer", "C Terrassenwerk · quer"],
          "variants-landscape.jpg", w=520)
    strip([f"B-L{i}-T1-P" for i in range(1, 6)],
          ["Stufe 1 · Werkstatt\n4 Plätze", "Stufe 2 · Fabrikhof\n6 Plätze", "Stufe 3 · Produktionswerk\n8 Plätze · Kran",
           "Stufe 4 · Industriekomplex\n10 Plätze · Schlot, Büro", "Stufe 5 · Großwerk\n12 Plätze · Hochregalturm"],
          "growth.jpg", w=300)
    strip([f"B-L1-T{t}-P" for t in range(4)],
          ["Ära 0 · Werkstatt\nZiegel, Holzständer", "Ära 1 · Stahlbau\nlackierter Stahl", "Ära 2 · Emaille\nTürkis, Messing, Glas",
           "Ära 3 · Gießerei\ndunkler Stahl, Stein, Licht"], "eras-level1.jpg", w=320)
    strip(["B-L5-T1-P", "B-L1-T2-P"], ["Vorher: Stufe 5 in Ära 1", "Nachher: Neugründung, Stufe 1 in Ära 2"], "reset.jpg", w=360)
    strip(["B-L5-T1-P", "B-L5-T3-P"], ["Stufe 5 · Ära 1", "Stufe 5 · Ära 3"], "eras-level5.jpg", w=360)
    lays = {}
    for j in ("B-L3-T1-P", "B-L5-T1-L"):
        lays[j] = json.load(open(os.path.join(R, f"{j}-layout.json")))
    t = open(os.path.join(HERE, "u4.template.html"), encoding="utf-8").read()
    t = t.replace("/*LAYOUTS*/null", json.dumps(lays, separators=(",", ":")))
    open(os.path.join(X2, "u4.html"), "w", encoding="utf-8").write(t)


main()
