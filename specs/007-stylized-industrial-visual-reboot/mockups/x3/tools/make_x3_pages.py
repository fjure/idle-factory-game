"""Build the X3 owner-review images and the playable U4 v2 page from the raw renders.

usage: python make_x3_pages.py <raw_render_dir> <comfy_output_dir>
Writes x3/img/*.jpg, x3/u4.html (layouts injected) and x3/provenance.json. Deterministic for the same inputs.
"""
import hashlib
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

RAW, COMFY = sys.argv[1], sys.argv[2]
HERE = os.path.dirname(os.path.abspath(__file__))
X3 = os.path.dirname(HERE)
IMG = os.path.join(X3, "img")
os.makedirs(IMG, exist_ok=True)
try:
    FONT = ImageFont.truetype("bahnschrift.ttf", 30)
    FONT_S = ImageFont.truetype("bahnschrift.ttf", 22)
except OSError:
    FONT = FONT_S = ImageFont.load_default()
ERAS = ["Mechanik", "Elektrifizierung", "Automatisierung", "Präzision"]


def load(job, w=None):
    im = Image.open(os.path.join(RAW, job + ".png")).convert("RGB")
    if w:
        im = im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)
    return im


def strip(items, out, w=360, gap=14, head=64):
    ims = [(lab, load(j, w) if not isinstance(j, Image.Image) else j.resize((w, round(j.height * w / j.width)), Image.LANCZOS)) for lab, j in items]
    H = max(i.height for _, i in ims) + head
    c = Image.new("RGB", (len(ims) * (w + gap) - gap, H), "#2a2730")
    d = ImageDraw.Draw(c)
    for k, (lab, im) in enumerate(ims):
        x = k * (w + gap)
        c.paste(im, (x, head))
        t1, _, t2 = lab.partition("\n")
        d.text((x + 4, 4), t1, fill="#f1ead8", font=FONT)
        if t2:
            d.text((x + 4, 36), t2, fill="#b9b2a2", font=FONT_S)
    c.save(os.path.join(IMG, out), quality=84, optimize=True)


# ---- U4 v2 world images: 5 levels x 4 eras x (open | full)
for l in range(1, 6):
    for e in range(4):
        for f in ("", "-F"):
            j = f"KC-L{l}-E{e}{f}"
            load(j, 720).save(os.path.join(IMG, j + ".jpg"), quality=80, optimize=True)

# ---- review strips
strip([("KA Draufsicht\nwie X2, ganze Halle", "KA-L5-E1"), ("KB Nah, scrollt\nMaschinen 1,4× größer", "KB-L5-E1"),
       ("KC Miniatur-Schräg\nganze Halle, Tiefe", "KC-L5-E1")], "cameras.jpg")
strip([(f"Stufe {l}\n{n}", f"KC-L{l}-E1") for l, n in
       zip(range(1, 6), ("Werkstatt", "Werkstatt + Vordach", "Halle mit Kran", "+ Turm, Büro", "Werk mit Schlot"))], "growth.jpg", w=300)
strip([(f"{ERAS[e]}\nStufe 5", f"KC-L5-E{e}") for e in range(4)], "eras-l5.jpg", w=320)
strip([(f"{ERAS[e]}\nStufe 1", f"KC-L1-E{e}") for e in range(4)], "eras-l1.jpg", w=320)
strip([("Telefon 20:9", "KC-L3-E1"), ("Telefon 16:9", "KC-L3-E1-W1080x1920"), ("Tablet hochkant", "KC-L3-E1-W1600x2560")],
      "devices.jpg", w=330)

# ---- art-direction targets (ComfyUI img2img) next to their source render
prov = {"generator": "ComfyUI 0.43.0 (Comfy Desktop), local", "model": "Z-Image-Turbo bf16 (huggingface.co/Comfy-Org/z_image_turbo)",
        "license": "Apache-2.0 (Tongyi-MAI/Z-Image-Turbo model card)", "text_encoder": "qwen_3_4b", "vae": "ae",
        "workflow": "tools/zit_img2img.py (img2img: VAEEncode -> KSampler res_multistep 8 steps cfg 1 -> VAEDecode)",
        "use": "art-direction target only; not game output, not production art", "targets": []}
for job in ("KC-L5-E1", "KC-L1-E0", "KC-L5-E2", "KC-L5-E3", "KB-L5-E1"):
    tgt = Image.open(os.path.join(COMFY, f"x3t-{job}_00001_.png")).convert("RGB")
    tgt.save(os.path.join(IMG, f"target-{job}.jpg"), quality=86, optimize=True)
    strip([("Blender-Konzept\nehrlicher Spielblick", job), ("Zielbild\nMaterial und Detail", tgt)], f"pair-{job}.jpg", w=420)
    wf = json.load(open(os.path.join(HERE, "comfy", f"{job}.json"), encoding="utf-8"))
    src = os.path.join(RAW, "in", f"x3src-{job}.png")
    prov["targets"].append({"image": f"img/target-{job}.jpg", "source_render": f"x3_blender.py job {job} (D2_LIGHT=B), 720x1600",
                            "source_sha256": hashlib.sha256(open(src, "rb").read()).hexdigest(),
                            "seed": wf["9"]["inputs"]["seed"], "denoise": wf["9"]["inputs"]["denoise"],
                            "prompt": wf["6"]["inputs"]["text"], "workflow_json": f"tools/comfy/{job}.json"})
json.dump(prov, open(os.path.join(X3, "provenance.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)

# ---- U4 v2 with layouts (camera framing is per level; identical across eras and open/full)
lays = {}
for l in range(1, 6):
    j = json.load(open(os.path.join(RAW, f"KC-L{l}-E0-layout.json")))
    lays[f"L{l}"] = {"size": j["size"], "depot_rect": [round(v, 1) for v in j["depot_rect"]],
                     "slots": [{"slot": s["slot"], "cell": [round(v, 1) for v in s["cell"]], "anchor": [round(v, 1) for v in s["anchor"]]}
                               for s in j["slots"]],
                     "cell_width_px": round(j["cell_width_px"]["mean"], 1)}
tpl = open(os.path.join(HERE, "u4v2.template.html"), encoding="utf-8").read()
open(os.path.join(X3, "u4.html"), "w", encoding="utf-8").write(tpl.replace("/*LAYOUTS*/null", json.dumps(lays, separators=(",", ":"))))
print("ok", len(os.listdir(IMG)), "images")
