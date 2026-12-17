"""F007 D2 Gate A (SPIKE ONLY): labelled comparison sheets from the Unity editor renders of D2SpikeBuilder.GateA.

  python art-source/f007/spike-d2/compose_gate_a.py

Reads specs/.../mockups/d2/unity-spike/gate-a/renders/*.png and metrics-editor.json, writes the sheets next to them:
  * sheet-light-ABCD.png: the four lighting studies at the proposed framing (identical camera, layout and stages).
  * sheet-framings-portrait.png: current vs proposed framings (light B) with the real R1 HUD strips composited, coverage and bay size in the label.
  * sheet-landscape.png: the landscape framing with the R1 landscape HUD.
  * sheet-local-light.png: V05 local light, light B: none, 4 point lights, decal pools, both.
  * sheet-blender-vs-unity.png: the Blender reference of each light (D2_LIGHT, same camera) next to the Unity render.
  * sheet-pixel-ABCD.png, sheet-pixel-local-light.png: the Pixel captures (pixel/*.png) when present.
The HUD strips are cut from the R1 dense captures (reviews/comparison-r1/C-proposed-emu{P,L}-t100-dense.png) at their layout rects.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(REPO, "specs", "007-stylized-industrial-visual-reboot", "mockups", "d2", "unity-spike", "gate-a")
REN = os.path.join(OUT, "renders")
R1 = os.path.join(REPO, "specs", "007-stylized-industrial-visual-reboot", "reviews", "comparison-r1")
PLATES = os.path.join(HERE, "export", "gate-a", "plates")
VARIANTS = json.load(open(os.path.join(HERE, "gate_a_variants.json"), encoding="utf-8"))
METRICS = {m["name"]: m for m in json.load(open(os.path.join(OUT, "metrics-editor.json"), encoding="utf-8"))["framings"]}
PROPOSED = VARIANTS["proposed"]
LAND = next(k for k, f in VARIANTS["framings"].items() if f.get("landscape"))


def ren(name):
    """A Unity render: the PNG GateA wrote, or the JPEG this script keeps in git (--jpeg)."""
    p = os.path.join(REN, name + ".png")
    return p if os.path.exists(p) else os.path.join(REN, name + ".jpg")


def font(size):
    for name in ("segoeuib.ttf", "arialbd.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def label(img, lines, size=26):
    d = ImageDraw.Draw(img)
    f = font(size)
    h = (size + 8) * len(lines) + 12
    d.rectangle((0, 0, img.width, h), fill=(16, 18, 24))
    for i, t in enumerate(lines):
        d.text((12, 8 + i * (size + 8)), t, fill=(240, 236, 226), font=f)
    return img


def with_hud(img, landscape):
    """Composites the R1 HUD strips (real captures) over a 1080 x 2400 / 2400 x 1080 render."""
    img = img.convert("RGB").copy()
    if landscape:
        cap = Image.open(os.path.join(R1, "C-proposed-emuL-t100-dense.png")).convert("RGB")
        for box in ((0, 0, 197, 1080), (2167, 0, 2400, 1080), (1925, 908, 2156, 1069)):
            img.paste(cap.crop(box), box[:2])
    else:
        cap = Image.open(os.path.join(R1, "C-proposed-emuP-t100-dense.png")).convert("RGB")
        for box in ((0, 0, 1080, 129), (0, 2261, 1080, 2400), (838, 2089, 1069, 2250)):
            img.paste(cap.crop(box), box[:2])
    return img


def frame_box(img, m, landscape):
    """Outlines the HUD-free world rect (dashed cyan) and the measured factory rect (amber)."""
    d = ImageDraw.Draw(img)
    free = (197, 0, 1925, 1080) if landscape else (0, 129, 1080, 2089)
    for x in range(free[0], free[2], 24):
        d.line((x, free[1] + 2, x + 12, free[1] + 2), fill=(90, 220, 230), width=4)
        d.line((x, free[3] - 3, x + 12, free[3] - 3), fill=(90, 220, 230), width=4)
    d.rectangle(tuple(m["factoryRectPx"]), outline=(255, 176, 60), width=4)
    return img


def tile(path, w, lines, size=22):
    im = Image.open(path).convert("RGB")
    im = im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)
    head = Image.new("RGB", (w, (size + 8) * len(lines) + 12))
    label(head, lines, size)
    out = Image.new("RGB", (w, head.height + im.height), (16, 18, 24))
    out.paste(head, (0, 0))
    out.paste(im, (0, head.height))
    return out


def row(tiles, title, gap=12):
    h = max(t.height for t in tiles)
    w = sum(t.width for t in tiles) + gap * (len(tiles) + 1)
    head = Image.new("RGB", (w, 52))
    label(head, [title], 30)
    out = Image.new("RGB", (w, 52 + h + gap * 2), (36, 38, 46))
    out.paste(head, (0, 0))
    x = gap
    for t in tiles:
        out.paste(t, (x, 52 + gap))
        x += t.width + gap
    return out


def numbers(m):
    return ["Fabrik: %.0f %% der HUD-freien Fläche, %.0f %% des Bildschirms" % (100 * m["coverageOfHudFreeRect"], 100 * m["coverageOfScreen"]),
            "Feld %.0f x %.0f pt%s" % (m["bayCellPt"][0], m["bayCellPt"][1], ", Rand beschnitten" if m["factoryClippedByHudOrEdge"] else "")]


def main():
    tmp = os.path.join(OUT, "_tmp")
    os.makedirs(tmp, exist_ok=True)
    names = sorted(v for v in VARIANTS["variants"])
    labels = {k: v["label"] for k, v in VARIANTS["variants"].items()}

    tiles = [tile(ren("%s-%s" % (PROPOSED, n)), 420, ["Licht " + labels[n], "Unity-Editor, Rahmen " + PROPOSED]) for n in names]
    row(tiles, "Gate A V01: Lichtstudien A / B / C und Referenz D, gleicher Rahmen, gleiches Layout, gleiche Stufen").save(os.path.join(OUT, "sheet-light-ABCD.png"))

    tiles = []
    for name, f in VARIANTS["framings"].items():
        if f.get("landscape"):
            continue
        m = METRICS[name]
        im = frame_box(with_hud(Image.open(ren("%s-B" % name)), False), m, False)
        p = os.path.join(tmp, "hud-%s.png" % name)
        im.save(p)
        tiles.append(tile(p, 400, [f["label"].replace(" (", "|(", 1).split("|")[0], "(" + f["label"].split("(", 1)[1]] + numbers(m), 16))
    row(tiles, "Gate A V02: Bildausschnitte hochkant (Licht B, echte R1-HUD-Leisten; Cyan = HUD-freie Fläche, Orange = Fabrik)").save(os.path.join(OUT, "sheet-framings-portrait.png"))

    m = METRICS[LAND]
    im = frame_box(with_hud(Image.open(ren("%s-B" % LAND)), True), m, True)
    p = os.path.join(tmp, "hud-%s.png" % LAND)
    im.save(p)
    row([tile(p, 1400, [VARIANTS["framings"][LAND]["label"] + ", Licht B, echte R1-HUD-Leisten (quer)"] + numbers(m), 24)],
        "Gate A V02: Querformat mit breiterer Platte").save(os.path.join(OUT, "sheet-landscape.png"))

    titles = {"": "ohne Lokallicht", "-lights": "4 Punktlichter", "-pools": "Decal-Pfützen", "-both": "beides"}
    tiles = [tile(ren("%s-B%s" % (PROPOSED, k)), 420, ["Licht B, " + t, "Rahmen " + PROPOSED]) for k, t in titles.items()]
    row(tiles, "Gate A V05: warmes Lokallicht an laufenden heißen Maschinen (Schmelze, Presse)").save(os.path.join(OUT, "sheet-local-light.png"))

    tiles = []
    for n in names:
        ref = os.path.join(PLATES, "%s-%s" % (PROPOSED, n), "d2-spike-blender-reference.png")
        if os.path.exists(ref):
            tiles.append(tile(ref, 300, ["Blender-Referenz " + n, "D2_LIGHT=" + n]))
            tiles.append(tile(ren("%s-%s" % (PROPOSED, n)), 300, ["Unity " + n, "gleiche Kamera"]))
    row(tiles, "Platte und Schlüssellicht passen zusammen: Blender-Referenz neben Unity-Render je Lichtstudie").save(os.path.join(OUT, "sheet-blender-vs-unity.png"))

    pix = os.path.join(OUT, "pixel")
    def pixf(name):
        p = os.path.join(pix, name + ".png")
        return p if os.path.exists(p) else os.path.join(pix, name + ".jpg")

    shots = [pixf("pixel-" + n) for n in names if os.path.exists(pixf("pixel-" + n))]
    if shots:
        tiles = [tile(s, 420, ["Pixel 11 Pro: " + labels[os.path.basename(s)[6:7]], "Rahmen " + PROPOSED + ", gleiche APK"]) for s in shots]
        row(tiles, "Gate A: Gerätebilder der Lichtstudien (Pixel 11 Pro, eine APK, Variante per Schalter)").save(os.path.join(OUT, "sheet-pixel-ABCD.png"))
    local = [(pixf("pixel-B" + k), t) for k, t in titles.items()]
    if all(os.path.exists(p) for p, _ in local):
        tiles = [tile(p, 420, ["Pixel 11 Pro: Licht B, " + t, "Rahmen " + PROPOSED]) for p, t in local]
        row(tiles, "Gate A V05 auf dem Gerät: Lokallicht an Schmelze und Presse (Pixel 11 Pro)").save(os.path.join(OUT, "sheet-pixel-local-light.png"))

    for f in os.listdir(tmp):
        os.remove(os.path.join(tmp, f))
    os.rmdir(tmp)
    if "--jpeg" in sys.argv:
        # the renders go into git as JPEG (quality 90): the sheets carry the labels, the full PNGs are reproducible with D2SpikeBuilder.GateA
        for f in sorted(os.listdir(REN)):
            if f.endswith(".png"):
                Image.open(os.path.join(REN, f)).convert("RGB").save(os.path.join(REN, f[:-4] + ".jpg"), quality=90)
                os.remove(os.path.join(REN, f))
    print("sheets written to", OUT)


main()
