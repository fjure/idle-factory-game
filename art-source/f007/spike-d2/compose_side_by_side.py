"""F007 D2 Unity spike: side-by-side sheets, D2 Blender concept tiles next to the Unity spike renders.

Usage: python compose_side_by_side.py
Reads  specs/.../mockups/d2/render/tiles/*.png (Blender concept, D2 tile frame)
       specs/.../mockups/d2/unity-spike/tiles/*.png (Unity editor render, same frame)
       art-source/f007/spike-d2/export/plate/d2-spike-blender-reference.png and the Unity portrait render
Writes specs/.../mockups/d2/unity-spike/side-by-side-*.png, and from unity-spike/phone-size/ the Unity-only sheets unity-depot-fill-phone.png,
       unity-motion-phases.png and unity-grid-states.png
"""
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
D2 = os.path.join(ROOT, "specs", "007-stylized-industrial-visual-reboot", "mockups", "d2")
BLENDER_TILES = os.path.join(D2, "render", "tiles")
SPIKE = os.path.join(D2, "unity-spike")
UNITY_TILES = os.path.join(SPIKE, "tiles")
PLATE_REF = os.path.join(ROOT, "art-source", "f007", "spike-d2", "export", "plate", "d2-spike-blender-reference.png")

BG = (58, 54, 62)
INK = (240, 232, 220)
LEFT = "Blender-Konzept (D2)"
RIGHT = "Unity-Rendering (Spike)"


def font(size):
    for name in ("segoeui.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def on_bg(path, size):
    im = Image.open(path).convert("RGBA")
    if im.size != size:
        im = im.resize(size, Image.LANCZOS)
    bg = Image.new("RGBA", size, BG + (255,))
    bg.alpha_composite(im)
    return bg.convert("RGB")


def tile_sheet(names, out, cell=320):
    f, fs = font(22), font(18)
    head = 40
    w = 2 * cell + 30
    h = head + len(names) * (cell + 34)
    sheet = Image.new("RGB", (w, h), (32, 30, 36))
    d = ImageDraw.Draw(sheet)
    d.text((10, 8), LEFT, font=f, fill=INK)
    d.text((cell + 20, 8), RIGHT, font=f, fill=INK)
    y = head
    for n in names:
        b = os.path.join(BLENDER_TILES, n + ".png")
        u = os.path.join(UNITY_TILES, n + ".png")
        if os.path.exists(b):
            sheet.paste(on_bg(b, (cell, cell)), (10, y))
        if os.path.exists(u):
            sheet.paste(on_bg(u, (cell, cell)), (cell + 20, y))
        d.text((10, y + cell + 6), n, font=fs, fill=INK)
        y += cell + 34
    sheet.save(out)
    print("wrote", out)


def scene_pair(out):
    u = os.path.join(SPIKE, "unity-scene-portrait-1080x2400.png")
    a = Image.open(PLATE_REF).convert("RGB").resize((540, 1200), Image.LANCZOS)
    b = Image.open(u).convert("RGB").resize((540, 1200), Image.LANCZOS)
    f = font(26)
    sheet = Image.new("RGB", (540 * 2 + 30, 1200 + 50), (32, 30, 36))
    sheet.paste(a, (10, 45))
    sheet.paste(b, (540 + 20, 45))
    d = ImageDraw.Draw(sheet)
    d.text((10, 10), LEFT, font=f, fill=INK)
    d.text((560, 10), RIGHT, font=f, fill=INK)
    sheet.save(out)
    print("wrote", out)


def strip(paths, labels, out, title, cell_w):
    """A row of Unity captures at phone density (no resampling unless wider than cell_w), each with its label."""
    f, fs = font(22), font(18)
    ims = [Image.open(p).convert("RGB") for p in paths]
    scale = min(1.0, cell_w / ims[0].width)
    ims = [im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS) if scale < 1 else im for im in ims]
    w = sum(im.width for im in ims) + 10 * (len(ims) + 1)
    h = 40 + ims[0].height + 34
    sheet = Image.new("RGB", (w, h), (32, 30, 36))
    d = ImageDraw.Draw(sheet)
    d.text((10, 8), title, font=f, fill=INK)
    x = 10
    for im, lab in zip(ims, labels):
        sheet.paste(im, (x, 40))
        d.text((x, 40 + im.height + 6), lab, font=fs, fill=INK)
        x += im.width + 10
    sheet.save(out)
    print("wrote", out)


def grid(rows, out, title):
    """Rows of strips stacked: rows = [(row label, [paths], [labels])]."""
    parts = []
    for lab, paths, labels in rows:
        tmp = out + "." + lab + ".tmp.png"
        strip(paths, labels, tmp, lab, 400)
        parts.append(Image.open(tmp).convert("RGB"))
        os.remove(tmp)
    f = font(24)
    w = max(p.width for p in parts)
    sheet = Image.new("RGB", (w, 44 + sum(p.height for p in parts)), (32, 30, 36))
    ImageDraw.Draw(sheet).text((10, 8), title, font=f, fill=INK)
    y = 44
    for p in parts:
        sheet.paste(p, (0, y))
        y += p.height
    sheet.save(out)
    print("wrote", out)


def grid_states(out):
    """The front of the hall from the Unity portrait at phone pixels: occupied, free (dashed) and locked bays (tarp + padlock cue), all runtime overlays."""
    u = Image.open(os.path.join(SPIKE, "unity-scene-portrait-1080x2400.png")).convert("RGB").crop((60, 1060, 900, 1640))
    f, fs = font(24), font(18)
    sheet = Image.new("RGB", (u.width + 20, u.height + 84), (32, 30, 36))
    sheet.paste(u, (10, 44))
    d = ImageDraw.Draw(sheet)
    d.text((10, 8), RIGHT + ": Bay-Zustände als Laufzeit-Overlays", font=f, fill=INK)
    d.text((10, 44 + u.height + 8), "belegt (Maschine + Sockel)  |  frei (Grube, gestrichelt)  |  gesperrt (Plane + Vorhängeschloss)", font=fs, fill=INK)
    sheet.save(out)
    print("wrote", out)


if __name__ == "__main__":
    phone = os.path.join(SPIKE, "phone-size")
    if os.path.isdir(phone):
        fills = ("empty", "low", "high", "full")
        strip([os.path.join(phone, "depot-%s.png" % f) for f in fills], ["EMPTY", "LOW", "HIGH", "FULL"],
              os.path.join(SPIKE, "unity-depot-fill-phone.png"), RIGHT + ": Depot-Füllstand (Handy-Pixel)", 360)
        grid([(k, [os.path.join(phone, "motion-%s-s3-f%d.png" % (k, f)) for f in (0, 33, 67)], ["Phase 0", "Phase 1/3", "Phase 2/3"])
              for k in ("press", "assembler", "miner")], os.path.join(SPIKE, "unity-motion-phases.png"), RIGHT + ": Bewegung in drei Phasen (Handy-Pixel)")
        grid_states(os.path.join(SPIKE, "unity-grid-states.png"))
    stages = [f"{m}-{s}-t1-run" for m in ("miner", "smelter", "press", "assembler") for s in ("s0", "s3")]
    tile_sheet(stages[:4], os.path.join(SPIKE, "side-by-side-miner-smelter.png"))
    tile_sheet(stages[4:], os.path.join(SPIKE, "side-by-side-press-assembler.png"))
    tile_sheet(["miner-s3-t0-run", "miner-s3-t3-run", "depot-low-t1", "depot-full-t1"],
               os.path.join(SPIKE, "side-by-side-tiers-depot.png"))
    scene_pair(os.path.join(SPIKE, "side-by-side-scene-portrait.png"))
