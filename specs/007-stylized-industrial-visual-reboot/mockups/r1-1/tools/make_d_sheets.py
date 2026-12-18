"""F007 variant D sheets: machine stages, machine detail and the R1/A/B/C/D comparison.

Inputs: the Blender renders of the real game meshes in ../img/blender/ (render_machines_blender.py, then cropped to
the alpha bounding box and fitted into 420 px) and the D, A, B, C and R1 images written by make_r1_1_mockups.py.
Stage 1 of the Miner and its finish tier 1 are real game models. Every other stage is a Pillow paint-over concept
drawn on top of the real stage-0 render. Pillow only, deterministic. Run from the repository root after
make_r1_1_mockups.py.
"""
import os

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
IMG = os.path.normpath(os.path.join(HERE, "..", "img"))
BL = os.path.join(IMG, "blender")
BG = (52, 46, 58)
INK = (236, 232, 226)
MUTED = (170, 164, 176)
STEEL, STEEL_D, RAIL = (150, 158, 170), (92, 98, 110), (196, 200, 208)
COPPER, LAMP, BRASS = (170, 110, 72), (255, 216, 150), (186, 156, 84)


def font(size, bold=False):
    for name in (("segoeuib.ttf" if bold else "segoeui.ttf"), "arial.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def tile(name, box=300):
    im = Image.open(os.path.join(BL, f"blender-{name}.png")).convert("RGBA")
    im.thumbnail((box - 40, box - 60))
    t = Image.new("RGBA", (box, box), BG + (255,))
    t.alpha_composite(im, ((box - im.width) // 2, box - im.height - 24))
    return t, ((box - im.width) // 2, box - im.height - 24, (box + im.width) // 2, box - 24)


# Stage additions per machine, drawn in tile coordinates relative to the model's bounding box (x0, y0, x1, y1).
def lamp_mast(d, x, yb, h):
    d.rectangle((x - 3, yb - h, x + 3, yb), fill=STEEL_D)
    d.rectangle((x - 12, yb - h - 8, x + 12, yb - h), fill=(60, 62, 70))
    d.rectangle((x - 9, yb - h, x + 9, yb - h + 4), fill=LAMP)


def railing(d, x0, x1, y, h=22):
    d.line([(x0, y - h), (x1, y - h - (x1 - x0) // 2)], fill=RAIL, width=3)
    for k in range(0, x1 - x0 + 1, 22):
        d.line([(x0 + k, y - k // 2), (x0 + k, y - h - k // 2)], fill=RAIL, width=2)


def platform(d, x0, x1, y):
    d.polygon([(x0, y), (x1, y - (x1 - x0) // 2), (x1 + 18, y - (x1 - x0) // 2 + 9), (x0 + 18, y + 9)], fill=STEEL)
    d.polygon([(x0, y), (x0 + 18, y + 9), (x0 + 18, y + 15), (x0, y + 6)], fill=STEEL_D)


def plaque(d, x, y):
    d.rectangle((x, y, x + 26, y + 14), fill=BRASS, outline=(120, 96, 50), width=2)


def stack(d, x, yb, h, w=10):
    d.rectangle((x - w // 2, yb - h, x + w // 2, yb), fill=(80, 84, 94))
    d.rectangle((x - w // 2 - 3, yb - h - 6, x + w // 2 + 3, yb - h), fill=(110, 114, 124))


def hopper(d, x, y, w=40):
    d.polygon([(x - w // 2, y), (x + w // 2, y), (x + w // 6, y + w // 2), (x - w // 6, y + w // 2)], fill=COPPER)
    d.rectangle((x - w // 2, y - 6, x + w // 2, y), fill=(130, 84, 56))


def cylinders(d, x0, x1, y0, h):
    for x in (x0, x1):
        d.rectangle((x - 6, y0, x + 6, y0 + h), fill=STEEL)
        d.rectangle((x - 3, y0 + h, x + 3, y0 + h + 14), fill=RAIL)


ADD = {
    "smelter": [
        lambda d, b: hopper(d, b[2] + 12, b[1] + 70),
        lambda d, b: (stack(d, b[0] - 8, b[1] + 110, 70), d.rectangle((b[0] - 22, b[1] + 120, b[0] - 4, b[3] - 40), fill=STEEL_D)),
        lambda d, b: (platform(d, b[0] - 20, b[2] + 10, b[3] - 70), railing(d, b[0] - 20, b[2] + 10, b[3] - 70), plaque(d, b[0] + 10, b[3] - 40)),
    ],
    "press": [
        lambda d, b: (d.ellipse((b[2] - 6, b[1] + 70, b[2] + 34, b[1] + 110), outline=STEEL, width=6), d.ellipse((b[2] + 8, b[1] + 84, b[2] + 20, b[1] + 96), fill=STEEL_D)),
        lambda d, b: (cylinders(d, b[0] + 30, b[2] - 30, b[1] + 6, 34), d.rectangle((b[0] + 18, b[1], b[2] - 18, b[1] + 10), fill=STEEL_D)),
        lambda d, b: (railing(d, b[0] - 24, b[0] + 40, b[3] - 4), lamp_mast(d, b[2] + 28, b[3] - 10, 120), plaque(d, b[0] + 40, b[3] - 50)),
    ],
    "assembler": [
        lambda d, b: (d.rectangle((b[0] + 60, b[1] + 40, b[0] + 74, b[1] + 80), fill=STEEL_D), d.rectangle((b[0] + 54, b[1] + 80, b[0] + 80, b[1] + 92), fill=COPPER)),
        lambda d, b: [d.rectangle((b[2] + 4, b[3] - 110 + k * 22, b[2] + 40, b[3] - 104 + k * 22), fill=STEEL) for k in range(4)],
        lambda d, b: (d.rectangle((b[0] + 10, b[1] - 18, b[2] - 10, b[1] - 10), fill=STEEL_D), d.rectangle((b[0] + 30, b[1] - 10, b[2] - 30, b[1] - 6), fill=LAMP), plaque(d, b[0] + 20, b[3] - 40)),
    ],
    "miner": [
        None,  # stage 1 is the real model miner-s1
        lambda d, b: (hopper(d, b[2] - 10, b[3] - 110, 46), d.line([(b[0] + 40, b[3] - 40), (b[0] + 120, b[1] + 30)], fill=STEEL_D, width=4)),
        lambda d, b: (platform(d, b[0] + 70, b[2] - 40, b[3] - 70), railing(d, b[0] + 70, b[2] - 40, b[3] - 70), lamp_mast(d, b[0] + 30, b[3] - 20, 130)),
    ],
}


def stage_sheet():
    box, head, lab = 300, 140, 64
    machines = ["miner", "smelter", "press", "assembler"]
    names = {"miner": "Bohrer (Miner)", "smelter": "Schmelze (Smelter)", "press": "Presse (Press)", "assembler": "Montage\n(Assembler)"}
    cols = ["Stufe 0\nheute im Spiel", "Stufe 1\nab Level 10", "Stufe 2\nab Level 25", "Stufe 3\nab Level 50", "Prestige-Ausführung\n(Finish-Stufe 1)"]
    W, H = 220 + box * 5, head + (box + lab) * 4 + 90
    sheet = Image.new("RGB", (W, H), (30, 27, 34))
    d = ImageDraw.Draw(sheet)
    d.text((24, 20), "Variante D: Ausbaustufen pro Maschine", font=font(40, True), fill=INK)
    d.text((24, 72), "Grün umrandet = echtes Spielmodell (Blender-Render, nicht Unity).  Gelb umrandet = gemaltes Konzept auf dem echten Modell.",
           font=font(22), fill=MUTED)
    for c, t in enumerate(cols):
        d.multiline_text((220 + c * box + 16, head - 6), t, font=font(20, True), fill=INK, spacing=2)
    for r, m in enumerate(machines):
        y = head + 54 + r * (box + lab)
        d.multiline_text((18, y + box // 2 - 14), names[m], font=font(22, True), fill=INK)
        base, b = tile(m)
        for c in range(5):
            x = 220 + c * box
            real = c == 0 or (m == "miner" and c in (1, 4))
            if m == "miner" and c == 1:
                t, _ = tile("miner-s1")
            elif m == "miner" and c == 4:
                t, _ = tile("miner-t1")
            else:
                t = base.copy()
                td = ImageDraw.Draw(t)
                if 1 <= c <= 3:
                    for k in range(1, c + 1):
                        f = ADD[m][k - 1]
                        if f is None:
                            continue
                        f(td, b)
                elif c == 4:
                    for k in range(1, 4):
                        f = ADD[m][k - 1]
                        if f is not None:
                            f(td, b)
                    px = t.load()
                    for yy in range(t.height):
                        for xx in range(t.width):
                            p = px[xx, yy]
                            if p[:3] != BG and p[0] > p[2] + 25:
                                px[xx, yy] = (min(255, p[0] + 10), min(255, p[1] + 18), max(0, p[2] - 6), p[3])
                    plaque(td, b[0] + 4, b[1] + 6)
            sheet.paste(t.convert("RGB"), (x, y))
            d.rectangle((x + 4, y + 4, x + box - 5, y + box - 5), outline=(90, 200, 120) if real else (230, 190, 70), width=4)
            d.text((x + 14, y + box + 4), "echtes Modell" if real else "Konzept (gemalt)", font=font(18),
                   fill=(120, 220, 150) if real else (240, 206, 110))
    d.text((24, H - 70), "Ausbau ändert nur das Aussehen: gleiche Grundfläche, gleicher Tippbereich, kein Spielbonus. "
           "Prestige-Ausführung = bessere Verarbeitung (Lack, Messing, Verkleidung), nicht nur Farbe.", font=font(20), fill=MUTED)
    return sheet


def detail_sheet():
    full = Image.open(os.path.join(IMG, "D-full.png")).convert("RGB")
    r1 = Image.open(os.path.join(IMG, "R1-full.png")).convert("RGB")
    crop = (150, 470, 600, 830)
    W = 1500
    sheet = Image.new("RGB", (W, 1090), (30, 27, 34))
    d = ImageDraw.Draw(sheet)
    d.text((24, 18), "Variante D aus der Nähe: Fundament, Buchten, Kabelkanal, Laufsteg", font=font(36, True), fill=INK)
    for i, (im, label) in enumerate(((r1, "R1 heute (echte Unity-Aufnahme)"), (full, "D (übermalt, kein Unity-Bild)"))):
        c = im.crop(crop).resize((int((crop[2] - crop[0]) * 1.6), int((crop[3] - crop[1]) * 1.6)), Image.LANCZOS)
        sheet.paste(c, (24 + i * 740, 110))
        d.text((24 + i * 740, 76), label, font=font(22, True), fill=INK)
    y = 110 + int((crop[3] - crop[1]) * 1.6) + 30
    d.text((24, y), "Echte Spielmodelle (Blender-Render der Spiel-Dateien, Licht und Farben angenähert, nicht Unity)",
           font=font(22, True), fill=INK)
    for i, m in enumerate(["miner", "smelter", "press", "assembler", "depot-full"]):
        t, _ = tile(m, 280)
        sheet.paste(t.convert("RGB"), (24 + i * 292, y + 40))
    return sheet


def compare_sheet():
    names = [("R1", "R1 heute"), ("A", "A verfeinert"), ("B", "B lebendig"), ("C", "C Miniatur"), ("D", "D Diorama (neu)")]
    w, h = 432, 960
    sheet = Image.new("RGB", (w * 5 + 24 * 6, h + 140), (30, 27, 34))
    d = ImageDraw.Draw(sheet)
    d.text((24, 16), "Voller Ausbau im Vergleich (alle übermalt aus derselben echten R1-Aufnahme)", font=font(32, True), fill=INK)
    for i, (k, label) in enumerate(names):
        im = Image.open(os.path.join(IMG, f"{k}-full.png")).convert("RGB").resize((w, h), Image.LANCZOS)
        x = 24 + i * (w + 24)
        sheet.paste(im, (x, 110))
        d.text((x, 70), label, font=font(26, True), fill=(240, 206, 110) if k == "D" else INK)
        if k == "D":
            d.rectangle((x - 6, 104, x + w + 5, 110 + h + 5), outline=(240, 206, 110), width=5)
    return sheet


def main():
    stage_sheet().save(os.path.join(IMG, "D-stages.png"), optimize=True)
    detail_sheet().save(os.path.join(IMG, "D-detail.png"), optimize=True)
    compare_sheet().save(os.path.join(IMG, "compare-full-R1-A-B-C-D.png"), optimize=True)


if __name__ == "__main__":
    main()
