"""D2 v1 (first round, img/v1/) vs D2 refined (render/): one comparison sheet. Pillow only, deterministic."""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
D2 = os.path.dirname(HERE)
BG = (30, 28, 36)


def font(sz, bold=False):
    for f in (("segoeuib.ttf" if bold else "segoeui.ttf"), "arial.ttf"):
        try:
            return ImageFont.truetype(os.path.join("C:/Windows/Fonts", f), sz)
        except OSError:
            pass
    return ImageFont.load_default()


def fit(im, w, h):
    im = im.convert("RGBA")
    s = min(w / im.width, h / im.height)
    return im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS)


def tile(path, size, crop=None):
    im = Image.open(path).convert("RGBA")
    if crop:
        im = im.crop(crop)
    return fit(im, size, size)


W = 1700
sheet = Image.new("RGB", (W, 2140), BG)
d = ImageDraw.Draw(sheet)
d.text((30, 20), "D2 bisher und D2 überarbeitet", font=font(40, True), fill=(240, 236, 228))
d.text((30, 72), "Links die erste D2-Fassung, rechts die Überarbeitung nach deinem Feedback. Beides ist ein Blender-Rendering.",
       font=font(22), fill=(190, 186, 200))
tag = "Blender-Rendering"
tw = d.textlength(tag, font=font(20, True))
d.rounded_rectangle((W - tw - 50, 22, W - 24, 58), 8, fill=(20, 40, 32))
d.text((W - tw - 37, 27), tag, font=font(20, True), fill=(120, 220, 150))
# row 1: full world views
y = 120
for i, (lab, p) in enumerate((("bisher: voller Ausbau", os.path.join(D2, "img/v1/d2-full-world-only.png")),
                             ("überarbeitet: voller Ausbau", os.path.join(D2, "render/scene-full-world.png")))):
    im = fit(Image.open(p), 800, 1240)
    x = 30 + i * 840
    d.text((x, y), lab, font=font(26, True), fill=(240, 236, 228))
    sheet.paste(im, (x, y + 40), im)
# row 2: depot and presses, before vs after
y = 1420
d.text((30, y), "Lager und Presse (Stufe 3)", font=font(26, True), fill=(240, 236, 228))
pairs = (("Lager bisher", os.path.join(D2, "img/v1/depot-full-t1.png")),
         ("Lager neu", os.path.join(D2, "render/tiles/depot-full-t1.png")),
         ("Presse Stufe 2 neu", os.path.join(D2, "render/tiles/press-s2-t1-run.png")),
         ("Presse Stufe 3 neu", os.path.join(D2, "render/tiles/press-s3-t1-run.png")))
for i, (lab, p) in enumerate(pairs):
    x = 30 + i * 415
    d.rounded_rectangle((x, y + 40, x + 400, y + 440), 14, fill=(42, 40, 52))
    im = tile(p, 380)
    sheet.paste(im, (x + 10, y + 50), im)
    d.text((x + 10, y + 450), lab, font=font(22), fill=(200, 196, 210))
d.text((30, y + 500), "Neu: Kontaktschatten und Materialstruktur, Hitze an der Schmelze, massivere Pressenstufen, "
       "Lager als automatische Hochregalanlage,", font=font(21), fill=(190, 186, 200))
d.text((30, y + 532), "wachsende Fundamente und Gebäude, ein abwechslungsreicher unterer Bereich mit Tiefe, "
       "ein neuer Himmelsverlauf.", font=font(21), fill=(190, 186, 200))
sheet = sheet.crop((0, 0, W, y + 590))
sheet.save(os.path.join(D2, "img/d2-v1-vs-v2.png"), optimize=True)
