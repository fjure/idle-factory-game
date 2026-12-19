"""F007 D2: owner sheets and phone views from the Blender concept renders.

Inputs: ../render/ (written by d2_blender.py: tiles/, scene-*.png and scene-*-layout.json) and the committed R1 Unity
captures in reviews/comparison-r1/ (only for the real HUD, the real warning plates and the real build/lock markers).
Every pixel of the world comes from the Blender concept render; HUD, plates and markers are pasted from the engine
captures, the upgrade plate is drawn as in the R1.1 round (24 pt). Pillow only, deterministic.
Run from the repository root after d2_blender.py (modes tiles, oldtiles, scenes).
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, ".."))
REN = os.path.join(ROOT, "render")
TIL = os.path.join(REN, "tiles")
OUT = os.path.join(ROOT, "img")
CAP = os.path.normpath(os.path.join(ROOT, "..", "..", "reviews", "comparison-r1"))
sys.path.insert(0, os.path.normpath(os.path.join(ROOT, "..", "r1-1", "tools")))
from make_r1_1_mockups import upgrade_plate  # noqa: E402

BG, INK, MUTED = (30, 27, 34), (236, 232, 226), (172, 166, 178)
GREEN, YELLOW, BLUE = (110, 210, 140), (240, 206, 110), (120, 180, 240)


def font(size, bold=False):
    for name in (("segoeuib.ttf" if bold else "segoeui.ttf"), "arial.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def tile(name, size):
    im = Image.open(os.path.join(TIL, name + ".png")).convert("RGBA")
    return im.resize((size, size), Image.LANCZOS)


def tag(d, xy, text, colour, size=20):
    f = font(size, True)
    x, y = xy
    w = d.textlength(text, font=f)
    d.rounded_rectangle((x, y, x + w + 20, y + size + 14), radius=8, fill=(20, 18, 26))
    d.text((x + 10, y + 5), text, font=f, fill=colour)


# ------------------------------------------------------------------ engine HUD and cue sources
def capture(name):
    return Image.open(os.path.join(CAP, name + ".png")).convert("RGB")


DENSE = capture("C-proposed-emuP-t100-dense")
PARTIAL = capture("C-proposed-emuP-t100-partial")
CARD = capture("C-proposed-phoneP-card-t100-dense")
CELL = {s: (217 + 210.12 * (s % 3), 835.67 + 162 * (s // 3)) for s in range(12)}


def plate(kind):
    """Real warning plate crops from the dense capture: red (missing input), amber (storage full), pause."""
    slot = {"red": 0, "amber": 3, "pause": 11}[kind]
    x, y = CELL[slot]
    box = (int(x + 132), int(y - 9), int(x + 197), int(y + 56))
    im = DENSE.crop(box).convert("RGBA")
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, im.width - 1, im.height - 1), radius=12, fill=255)
    im.putalpha(mask)
    return im


def marker(kind):
    """Real build-here '+' (light pixels only) and padlock badge from the partial capture."""
    if kind == "build":
        x, y = CELL[2]
        c = PARTIAL.crop((int(x + 60), int(y + 20), int(x + 150), int(y + 90))).convert("RGBA")
        px = c.load()
        for j in range(c.height):
            for i in range(c.width):
                r, g, b, _ = px[i, j]
                px[i, j] = (r, g, b, 255 if (r + g + b) / 3 > 175 else 0)
        return c
    x, y = CELL[9]
    c = PARTIAL.crop((int(x + 78), int(y + 33), int(x + 132), int(y + 87))).convert("RGBA")
    mask = Image.new("L", c.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, c.width - 1, c.height - 1), radius=9, fill=255)
    c.putalpha(mask)
    return c


SCENE_CUES = {
    "early": {"plates": {1: "red"}, "upgrade": [0], "hud": PARTIAL},
    "mid": {"plates": {1: "red", 5: "pause"}, "upgrade": [2, 4], "hud": PARTIAL},
    "full": {"plates": {0: "red", 1: "red", 3: "amber", 9: "amber", 11: "pause"}, "upgrade": [2, 7], "hud": DENSE},
}


def phone_view(name, with_hud=True):
    img = Image.open(os.path.join(REN, f"scene-{name}-world.png")).convert("RGB")
    lay = json.load(open(os.path.join(REN, f"scene-{name}-world-layout.json")))
    if not with_hud:
        return img
    cues = SCENE_CUES[name]
    d = ImageDraw.Draw(img)
    for s in lay["slots"]:
        x0, y0, x1, y1 = s["bay"]
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        if s["state"] in ("build", "locked"):
            m = marker(s["state"])
            img.paste(m, (int(cx - m.width / 2), int(cy - m.height / 2)), m)
    for s in lay["slots"]:
        px, py = s["plate"]
        if s["slot"] in cues["plates"]:
            p = plate(cues["plates"][s["slot"]])
            img.paste(p, (int(px - 10), int(py - 50)), p)
        elif s["slot"] in cues["upgrade"]:
            upgrade_plate(d, px + 22, py - 18, 63)
    hud = cues["hud"]
    img.paste(hud.crop((0, 0, 1080, 129)), (0, 0))
    img.paste(hud.crop((0, 2261, 1080, 2400)), (0, 2261))
    img.paste(hud.crop((838, 2089, 1069, 2250)), (838, 2089))
    return img


def card_view():
    img = Image.open(os.path.join(REN, "scene-full-card.png")).convert("RGB")
    lay = json.load(open(os.path.join(REN, "scene-full-card-layout.json")))
    d = ImageDraw.Draw(img)
    cues = SCENE_CUES["full"]
    sel = 8
    scale = 720 / 1080
    for s in lay["slots"]:
        px, py = s["plate"]
        if s["slot"] == sel:
            x0, y0, x1, y1 = s["bay"]
            d.rectangle((x0 - 3, y0 - 3, x1 + 3, y1 + 3), outline=(12, 16, 26), width=4)
            d.rectangle((x0 - 1, y0 - 1, x1 + 1, y1 + 1), outline=(80, 190, 255), width=3)
        if s["slot"] in cues["plates"]:
            p = plate(cues["plates"][s["slot"]])
            p = p.resize((int(p.width * scale * 1.15), int(p.height * scale * 1.15)), Image.LANCZOS)
            img.paste(p, (int(px - 6), int(py - 34)), p)
        elif s["slot"] in cues["upgrade"]:
            upgrade_plate(d, px + 15, py - 12, 48)
    img.paste(CARD.crop((0, 0, 720, 98)), (0, 0))
    img.paste(CARD.crop((0, 843, 720, 1280)), (0, 843))
    return img


# ------------------------------------------------------------------ sheets
KINDS = [("miner", "Bohrer (Miner)"), ("smelter", "Schmelze (Smelter)"), ("press", "Presse (Press)"),
         ("assembler", "Montage (Assembler)")]


def header(sheet, title, sub, label, colour):
    d = ImageDraw.Draw(sheet)
    d.text((28, 20), title, font=font(42, True), fill=INK)
    d.text((28, 76), sub, font=font(22), fill=MUTED)
    tag(d, (sheet.width - 30 - int(d.textlength(label, font=font(20, True))) - 20, 24), label, colour)
    return d


def old_vs_new():
    T = 300
    sheet = Image.new("RGB", (220 + 3 * (T + 20) + 40, 140 + 5 * (T + 40)), BG)
    d = header(sheet, "Bisherige und neue Maschinenformen", "Gleicher Maßstab, gleiche Kamera, gleiches Licht.",
               "Blender-Rendering", GREEN)
    for i, t in enumerate(("bisher (echtes Spielmodell)", "neu: Stufe 0", "neu: Stufe 3")):
        d.text((220 + i * (T + 20) + 10, 112), t, font=font(22, True), fill=INK)
    rows = KINDS + [("depot", "Lager (Depot)")]
    for r, (k, label) in enumerate(rows):
        y = 150 + r * (T + 40)
        d.multiline_text((24, y + T // 2 - 20), label.replace(" (", "\n("), font=font(22, True), fill=INK)
        names = ([f"old-{k}", f"{k}-s0-t1-run", f"{k}-s3-t1-run"] if k != "depot"
                 else ["old-depot-high", "depot-low-t1", "depot-full-t1"])
        for c, n in enumerate(names):
            x = 220 + c * (T + 20)
            d.rounded_rectangle((x, y, x + T, y + T), radius=14, fill=(46, 41, 54))
            im = tile(n, T)
            sheet.paste(im, (x, y), im)
    return sheet


def stages():
    T = 330
    sheet = Image.new("RGB", (240 + 4 * (T + 16) + 30, 160 + 4 * (T + 50) + 420), BG)
    d = header(sheet, "Die vier Ausbaustufen jeder Maschine",
               "Gleiche Grundfläche und gleicher Tippbereich; die Anlage wächst mit Level 10, 25 und 50 (kein Spielbonus).",
               "Blender-Rendering", GREEN)
    cols = ["Stufe 0 (Start)", "Stufe 1 (ab Level 10)", "Stufe 2 (ab Level 25)", "Stufe 3 (ab Level 50)"]
    for i, t in enumerate(cols):
        d.text((240 + i * (T + 16) + 10, 118), t, font=font(23, True), fill=INK)
    tris = json.load(open(os.path.join(TIL, "tris.json")))
    for r, (k, label) in enumerate(KINDS):
        y = 160 + r * (T + 50)
        d.multiline_text((24, y + T // 2 - 20), label.replace(" (", "\n("), font=font(24, True), fill=INK)
        for s in range(4):
            x = 240 + s * (T + 16)
            d.rounded_rectangle((x, y, x + T, y + T), radius=14, fill=(46, 41, 54))
            im = tile(f"{k}-s{s}-t1-run", T)
            sheet.paste(im, (x, y), im)
            d.text((x + 12, y + T + 6), f"{tris[f'{k}-s{s}-t1-run']} Dreiecke (Budget 3000)", font=font(17), fill=MUTED)
    y = 160 + 4 * (T + 50) + 10
    d.text((24, y), "Lager: der Füllstand entspricht genau dem Spielzustand (leer, niedrig, hoch, voll)", font=font(24, True), fill=INK)
    for i, f in enumerate(("empty", "low", "high", "full")):
        x = 240 + i * (T + 16)
        d.rounded_rectangle((x, y + 44, x + T, y + 44 + 300), radius=14, fill=(46, 41, 54))
        im = tile(f"depot-{f}-t1", 300)
        sheet.paste(im, (x + 15, y + 44), im)
        d.text((x + 12, y + 44 + 300 + 4), {"empty": "LEER", "low": "NIEDRIG", "high": "HOCH", "full": "VOLL (Warnung)"}[f]
               + f"  ·  {tris[f'depot-{f}-t1']} Dreiecke", font=font(18), fill=MUTED)
    return sheet


def prestige():
    T = 300
    sheet = Image.new("RGB", (240 + 4 * (T + 16) + 30, 170 + 5 * (T + 30)), BG)
    d = header(sheet, "Prestige-Ausführungen (gleiche Maschine, Stufe 3)",
               "Material, Verarbeitung und einzelne Bauteile ändern sich, nicht nur die Farbe. Ausführung bleibt nach einem Prestige erhalten.",
               "Blender-Rendering", GREEN)
    cols = ["0: Grundierung", "1: Lack", "2: Emaille, Messing", "3: Veredelt"]
    for i, t in enumerate(cols):
        d.text((240 + i * (T + 16) + 8, 122), t, font=font(20, True), fill=INK)
    for r, (k, label) in enumerate(KINDS):
        y = 160 + r * (T + 30)
        d.multiline_text((24, y + T // 2 - 20), label.replace(" (", "\n("), font=font(23, True), fill=INK)
        for t in range(4):
            x = 240 + t * (T + 16)
            d.rounded_rectangle((x, y, x + T, y + T), radius=14, fill=(46, 41, 54))
            im = tile(f"{k}-s3-t{t}-run", T)
            sheet.paste(im, (x, y), im)
    y = 160 + 4 * (T + 30)
    d.multiline_text((24, y + T // 2 - 20), "Lager\n(Depot)", font=font(23, True), fill=INK)
    for i, n in enumerate(("depot-full-t1", "depot-full-t3")):
        x = 240 + (1 + 2 * i) * (T + 16)
        d.rounded_rectangle((x, y, x + T, y + T), radius=14, fill=(46, 41, 54))
        im = tile(n, T)
        sheet.paste(im, (x, y), im)
    return sheet


def phone_size():
    """All stages at the real on-screen size of the full-build phone view (one bay = 225 px at 1080 px width)."""
    size = int(225 * 3.1 / 2.0)
    sheet = Image.new("RGB", (60 + 4 * (size + 10), 150 + 4 * (size + 10)), BG)
    d = header(sheet, "Stufen in echter Handygröße", "Auf dem Handy bei 100 % ansehen: so groß erscheinen die Maschinen im Spiel.",
               "Blender-Rendering", GREEN)
    for r, (k, label) in enumerate(KINDS):
        for s in range(4):
            im = tile(f"{k}-s{s}-t1-run", size)
            sheet.paste(im, (30 + s * (size + 10), 130 + r * (size + 10)), im)
    return sheet


def running_vs_stopped():
    T = 300
    sheet = Image.new("RGB", (240 + 2 * (T + 16) + 30, 160 + 4 * (T + 30)), BG)
    d = header(sheet, "Läuft gegen steht", "Stehende Anlagen: Arbeitslicht aus, Glut aus, Werkzeug in Ruhe.", "Blender-Rendering", GREEN)
    for i, t in enumerate(("läuft", "steht")):
        d.text((240 + i * (T + 16) + 10, 116), t, font=font(23, True), fill=INK)
    for r, (k, label) in enumerate(KINDS):
        y = 150 + r * (T + 30)
        d.multiline_text((24, y + T // 2 - 20), label.replace(" (", "\n("), font=font(23, True), fill=INK)
        for i, st in enumerate(("run", "stop")):
            x = 240 + i * (T + 16)
            d.rounded_rectangle((x, y, x + T, y + T), radius=14, fill=(46, 41, 54))
            im = tile(f"{k}-s3-t1-{st}", T)
            sheet.paste(im, (x, y), im)
    return sheet


def labelled(img, text, colour):
    d = ImageDraw.Draw(img)
    tag(d, (14, 140 if img.height > 1500 else 104), text, colour, 22 if img.height > 1500 else 16)
    return img


def growth_strip(views):
    w = 420
    h = int(w * 2400 / 1080)
    sheet = Image.new("RGB", (3 * (w + 24) + 24, h + 120), BG)
    d = ImageDraw.Draw(sheet)
    d.text((24, 18), "Die Fabrik wächst: früh, mittel, voll ausgebaut", font=font(36, True), fill=INK)
    for i, (n, label) in enumerate(views):
        x = 24 + i * (w + 24)
        sheet.paste(n.resize((w, h), Image.LANCZOS), (x, 100))
        d.text((x, 68), label, font=font(22, True), fill=YELLOW)
    return sheet


def main():
    os.makedirs(OUT, exist_ok=True)
    old_vs_new().save(os.path.join(OUT, "d2-machines-old-vs-new.png"), optimize=True)
    stages().save(os.path.join(OUT, "d2-stages.png"), optimize=True)
    prestige().save(os.path.join(OUT, "d2-prestige.png"), optimize=True)
    phone_size().save(os.path.join(OUT, "d2-stages-phone-size.png"), optimize=True)
    running_vs_stopped().save(os.path.join(OUT, "d2-running-vs-stopped.png"), optimize=True)
    lab = "Blender-Konzept · HUD, Warnschilder und Marker aus dem echten Spiel"
    views = {}
    for n in ("early", "mid", "full"):
        views[n] = labelled(phone_view(n), lab, GREEN)
        views[n].save(os.path.join(OUT, f"d2-{n}.png"), optimize=True)
    labelled(card_view(), "Blender-Konzept · Karte aus dem echten Spiel", GREEN).save(
        os.path.join(OUT, "d2-card.png"), optimize=True)
    labelled(phone_view("full", with_hud=False), "Blender-Konzept · ohne HUD und Warnschilder", GREEN).save(
        os.path.join(OUT, "d2-full-world-only.png"), optimize=True)
    growth_strip([(views["early"], "Früh: Fabrikstufe 1, 4 Plätze"), (views["mid"], "Mittel: Fabrikstufe 3, 8 Plätze"),
                  (views["full"], "Voll: 12 Plätze, Prestige-Ausführung 2")]).save(
        os.path.join(OUT, "d2-growth.png"), optimize=True)


if __name__ == "__main__":
    main()
