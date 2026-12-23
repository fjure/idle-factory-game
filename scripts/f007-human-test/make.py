"""Builds the page for the human tests of F007 (SC-002, SC-003, SC-005, SC-008, SC-009) from the acceptance pictures of the game.

Usage: uv run --no-project --with pillow --with numpy --with imageio-ffmpeg python scripts/f007-human-test/make.py <captures> <out.html>
<captures> is the folder that F007AcceptanceCaptureTests writes (portrait-*, trial-*). The page is one file, works without a network and sends nothing; the tester copies the result at the end.
"""
import base64, csv, io, json, random, subprocess, sys, tempfile
from pathlib import Path
import imageio_ffmpeg
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools/art-pipeline/trials/f007"))
import f007_trials as trials  # the colour filters of the earlier trials

rng = random.Random(20261223)
TYPES = {"miner": "Förderer", "smelter": "Schmelzofen", "press": "Presse", "assembler": "Montagemaschine"}


def uri(img, quality=86, kind="JPEG"):
    b = io.BytesIO(); img.save(b, kind, quality=quality, optimize=True)
    return f"data:image/{kind.lower()};base64," + base64.b64encode(b.getvalue()).decode()


def silhouette(kind, level, height):
    a = np.asarray(Image.open(SRC / f"portrait-{kind}-{level}.png").convert("RGB")).astype(int)
    b = np.asarray(Image.open(SRC / f"portrait-{kind}-{level}-base.png").convert("RGB")).astype(int)
    m = Image.fromarray(((np.abs(a - b).max(2) > 14) * 255).astype("uint8")).filter(ImageFilter.MedianFilter(7))
    m = m.crop(m.getbbox())
    m = m.resize((max(1, m.width * height // m.height), height), Image.LANCZOS)
    tile = Image.new("L", (150, 150), 225); tile.paste(35, ((150 - m.width) // 2, 140 - m.height), m)
    return tile.convert("RGB")


def film(folder):
    with tempfile.TemporaryDirectory() as t:
        out = Path(t) / "f.mp4"
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-v", "error", "-y", "-framerate", "30", "-i", str(folder / "f%03d.jpg"), "-vf", "scale=540:-2", "-c:v", "libx264", "-crf", "27", "-preset", "slow", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(out)], check=True)
        return "data:video/mp4;base64," + base64.b64encode(out.read_bytes()).decode()


# 1 Shapes: ten per type, the four build-out stages at the sizes of a phone, a small phone and a tablet.
shapes = []
for kind in TYPES:
    combos = [(l, h) for h in (110, 84, 130) for l in (1, 10, 25, 50)][:10]
    shapes += [{"img": uri(silhouette(kind, l, h)), "key": kind, "level": l} for l, h in combos]
rng.shuffle(shapes)
reference = {k: uri(Image.open(SRC / f"portrait-{k}-1.png").convert("RGB").resize((300, 300 * Image.open(SRC / f"portrait-{k}-1.png").height // Image.open(SRC / f"portrait-{k}-1.png").width))) for k in TYPES}

# 2 Materials: the prompts of the last agent round, cut again from the current picture of the same scene.
REGIONS = [((455, 680, 24, 34), "steel"), ((727, 572, 20, 18), "steel"), ((302, 765, 16, 10), "steel"), ((502, 1013, 16, 10), "steel"), ((533, 580, 14, 30), "iron"),
           ((733, 822, 14, 28), "iron"), ((528, 654, 30, 22), "iron"), ((722, 912, 40, 28), "iron"), ((385, 743, 20, 16), "copper"), ((590, 990, 20, 16), "copper")]  # x, y, w, h in level-50.png


def material(box):
    x, y, w, h = box
    frame = Image.open(SRC / "level-50.png").convert("RGB")
    k = min(500 // w, 500 // h)
    sheet = Image.new("RGB", (1100, 900), (128, 128, 128))
    sheet.paste(frame.crop((x, y, x + w, y + h)).resize((w * k, h * k), Image.NEAREST), (20, 20))
    d = ImageDraw.Draw(frame)
    d.rectangle((x - 5, y - 5, x + w + 4, y + h + 4), outline=(0, 0, 0), width=2)
    d.rectangle((x - 3, y - 3, x + w + 2, y + h + 2), outline=(255, 255, 255), width=2)
    sheet.paste(frame.crop((0, 300, 1080, 2000)).resize((540, 850), Image.LANCZOS), (545, 20))
    return sheet


materials = [{"img": uri(material(b)), "key": k} for b, k in REGIONS]
rng.shuffle(materials)

# 3 and 4: what every machine of the four factories really did.
scenes = {}
for folder in sorted(SRC.glob("trial-*/key.csv")):
    name = folder.parent.name[6:]
    scenes[name] = [{k: v for k, v in r.items()} for r in csv.DictReader(open(folder, encoding="utf-8"), delimiter=";")]


def state(r):
    works, sign = int(r["works %"]), r["sign"].lower()
    if works >= 97 and int(r["sign %"]) == 0: return "works"
    if works > 3: return "short"
    return "off" if "inactive" in sign else "full" if "full" in sign else "input"


states = []
pools = {}
for name, rows in scenes.items():
    shot = Image.open(SRC / f"trial-{name}.png").convert("RGB")
    for r in rows:
        x, y, u = float(r["x"]), float(r["y"]), float(r["scale"])
        pools.setdefault(state(r), []).append((shot, (int(x - 1.5 * u), int(y - 2.1 * u), int(x + 1.5 * u), int(y + 1.0 * u)), name, r["slot"]))
for mode in trials.FILTERS + ["colour"]:
    for key in ("works", "input", "full", "off"):
        for shot, box, name, slot in rng.sample(pools[key], 2):
            tile = shot.crop(box).resize((300, 311), Image.LANCZOS)
            states.append({"img": uri(tile if mode == "colour" else trials.filtered(tile, mode), 88), "key": key, "mode": mode})
rng.shuffle(states)

films, questions = {}, []
for name, rows in scenes.items():
    films[name] = film(SRC / f"trial-{name}")
    for r in rows:
        questions.append({"film": name, "slot": int(r["slot"]), "x": float(r["x"]) / 1080 * 100, "y": (float(r["y"]) - (2400 - 560 - 1460)) / 1460 * 100, "u": float(r["scale"]) / 1080 * 100, "key": state(r), "works": int(r["works %"])})
picked = []
for key, count in (("works", 4), ("short", 6), ("input", 3), ("full", 2), ("off", 2)):
    pool = [q for q in questions if q["key"] == key]
    picked += rng.sample(pool, min(count, len(pool)))
rng.shuffle(picked)
glance = []
for name, rows in scenes.items():
    if name == "short": continue  # a machine that works in bursts has no right answer in a still picture
    shot = Image.open(SRC / f"trial-{name}.png").convert("RGB").crop((0, 560, 1080, 1960)).resize((540, 700), Image.LANCZOS)
    for flip in range(1):
        glance.append({"img": uri(shot), "stopped": [int(r["slot"]) for r in rows if state(r) in ("input", "full", "off")], "skip": [int(r["slot"]) for r in rows if state(r) == "short"],
                       "spots": [[float(r["x"]) / 1080 * 100, (float(r["y"]) - 560) / 1400 * 100, float(r["scale"]) / 1080 * 100] for r in rows]})

data = dict(types=TYPES, reference=reference, shapes=shapes, materials=materials, states=states, films=films, moving=picked, glance=glance,
            overview=[uri(Image.open(SRC / f).convert("RGB").resize((420, 420 * Image.open(SRC / f).height // Image.open(SRC / f).width), Image.LANCZOS)) for f in ("start.png", "mixed.png", "level-50.png", "level-50-1080x1920.png", "level-50-1536x2048.png", "large-text-card.png")])
html = (Path(__file__).parent / "page.html").read_text("utf-8").replace("/*DATA*/null", json.dumps(data))
OUT.write_text(html, "utf-8", newline="\n")
print(f"{OUT}: {OUT.stat().st_size / 1e6:.1f} MB, {len(shapes)} shapes, {len(materials)} materials, {len(states)} states, {len(picked)} films, {len(glance)} glances", {k: len(v) for k, v in pools.items()})
