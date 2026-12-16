"""F007 D2 Unity spike: side-by-side sheets, D2 Blender concept tiles next to the Unity spike renders.

Usage: python compose_side_by_side.py
Reads  specs/.../mockups/d2/render/tiles/*.png (Blender concept, D2 tile frame)
       specs/.../mockups/d2/unity-spike/tiles/*.png (Unity editor render, same frame)
       art-source/f007/spike-d2/export/plate/d2-spike-blender-reference.png and the Unity portrait render
Writes specs/.../mockups/d2/unity-spike/side-by-side-*.png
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


if __name__ == "__main__":
    stages = [f"{m}-{s}-t1-run" for m in ("miner", "smelter", "press", "assembler") for s in ("s0", "s3")]
    tile_sheet(stages[:4], os.path.join(SPIKE, "side-by-side-miner-smelter.png"))
    tile_sheet(stages[4:], os.path.join(SPIKE, "side-by-side-press-assembler.png"))
    tile_sheet(["miner-s3-t0-run", "miner-s3-t3-run", "depot-low-t1", "depot-full-t1"],
               os.path.join(SPIKE, "side-by-side-tiers-depot.png"))
    scene_pair(os.path.join(SPIKE, "side-by-side-scene-portrait.png"))
