"""Composes the stage mockup sheets for the owner from the renders of stages_blender.py. Usage: make_sheets.py <render_dir> <out_dir>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
src, out = Path(sys.argv[1]), Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=True)
def font(n, b=False): return ImageFont.truetype("segoeuib.ttf" if b else "segoeui.ttf", n)
INFO = {"A": ("Variante A: Anbauten", "Die Maschine bleibt gleich groß. Jede Stufe stellt etwas dazu."),
        "B": ("Variante B: Mitwachsen", "Dieselben Anbauten, und die Maschine selbst wird mit jeder Stufe höher und kräftiger."),
        "C": ("Variante C: Umbau", "Ab Level 25 bekommt die Maschine einen neuen Hauptkörper und sieht deutlich anders aus."),
        "D": ("Mischung aus B und C", "Die Maschine wächst mit jeder Stufe. Ab Level 25 kommt der neue Hauptkörper dazu.")}
STAGES = ("Start", "ab Level 10", "ab Level 25", "ab Level 50")
W, H, HEAD, LAB = 2000, 710, 130, 56
JOBS = [(v, ("miner", "smelter"), f"stufen-{v}.jpg") for v in INFO] + [("D", ("press", "assembler"), "stufen-D-2.jpg")]
for v, kinds, name in JOBS:
    title, sub = INFO[v]
    if not all((src / f"{k}-{v}.png").exists() for k in kinds):
        continue
    sheet = Image.new("RGB", (W, HEAD + LAB + 2 * H), "#201d22")
    d = ImageDraw.Draw(sheet)
    d.text((40, 18), title, font=font(48, True), fill="#f4ecdc")
    d.text((40, 80), sub, font=font(28), fill="#cfc4b2")
    for i, s in enumerate(STAGES):
        d.text((270 + i * 487, HEAD + 26), s, font=font(32, True), fill="#f2b45a", anchor="mm")
    for r, kind in enumerate(kinds):
        im = Image.open(src / f"{kind}-{v}.png").convert("RGB").crop((0, 0, 2000, 710))
        sheet.paste(im, (0, HEAD + LAB + r * H))
    sheet.save(out / name, quality=88)
