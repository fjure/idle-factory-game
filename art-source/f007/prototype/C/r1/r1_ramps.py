"""F007 R1 (T655): the colour ramps of look C, rebuilt from A's per-material palette ramps ("C shapes and light, A colours", owner pick of 2026-12-11: V2 colours, V1 light).

Pure Python, deterministic, no Blender, no generative model. Reads the swatch atlas of the T626 Miner (its committed export) to know the albedo of each ramp row, reads the A palette copy next to this
file (`palette-f007-a.json`, byte-equal to `art-source/f007/prototype/A/palette-f007-a.json`, kept here so that the cleanup T666 can remove the rest of A) and writes, to `export/`:

  * `f007-c-r1-base-ramp.png`, `-miner-`, `-smelter-`, `-assembler-`: 4 x 5 linear textures (columns shade, mid, light, sheen; rows steel, copper, concrete, cast iron, glass; A = rim weight), the same layout
    as the T626 ramp, so the meshes keep their UV1 rows. The base ramp is used by the Press and the Depot (cool steel); the Miner ramp turns the steel row into A's copper and lifts the copper accents one
    step (the Miner family is copper, as in A); the Smelter ramp turns the concrete row into A's brick (the furnace body); the Assembler ramp turns the steel row into A's teal enamel (the painted plate);
  * `r1-ramps.json`: every band as the display colour it is meant to show, the multiplier the shader applies to the swatch and the rim weight;
  * `manifest.json`: the sha256 of every written file and of the inputs.

Semantics. The toon shader multiplies the swatch albedo by the band value. The R1 band value is the target colour divided by the albedo of the row's reference swatch, so a reference swatch shows exactly the target colour in
that band and the other swatches of the row (darker paint, lighter bare edge) keep their relative value. A multiplier above 1 is stored divided by `GAIN` (the shader property `_RampGain`, 2.0 in the R1 materials).
The project is in Gamma colour space, so every number here is a display value (sRGB bytes), as in `F007CToon.shader`.

Run from the repository root: `python art-source/f007/prototype/C/r1/r1_ramps.py` (writes `export/`) or with `--check` (compares the files on disk with a fresh generation, exit 1 on a difference).
"""
import hashlib
import json
import struct
import sys
import zlib
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[4]
PALETTE = HERE / "palette-f007-a.json"
MINER_EXPORT = HERE.parent / "miner" / "export"
OUT = HERE / "export"

GAIN = 2.0
ROWS = ("steel", "copper", "concrete", "castiron", "glass")
BANDS = ("shade", "mid", "light", "sheen")
# swatch order of the T626 Miner (nodes.json swatches.order): base swatch of material i is index 2 i on the 8 x 4 atlas.
SWATCH_ORDER = ("paint", "paint_dk", "paint_dkk", "paint_lt", "bare", "copper", "oxide", "concrete", "rock", "rock_lt", "cast", "ink", "lens")
# ramp row -> the material whose base swatch is the reference albedo of the row
REFERENCE_MATERIAL = {"steel": "paint", "copper": "copper", "concrete": "concrete", "castiron": "cast", "glass": "lens"}

# The A ramp each band takes (palette ids of palette-f007-a.json). Saturation factors push the chromatic ramps towards V2 ("strong, saturated, wide palette"; the mockup used 1.3 on the bodies).
A_RAMPS = {
    "steel": (("steel_0", "steel_1", "steel_2", "steel_3"), 1.10, 0.55),
    "copper": (("copper_0", "copper_1", "copper_2", "copper_3"), 1.25, 0.70),
    "brick": (("brick_0", "brick_1", "brick_2", "brick_3"), 1.35, 0.60),
    "teal": (("teal_0", "teal_m0", "teal_m2", "teal_1"), 1.15, 0.55),
    "copper_hi": (("copper_1", "copper_2", "copper_3", "copper_3"), 1.25, 0.70),
    "concrete": (("conc_1", "conc_2", "conc_3", "conc_4"), 1.0, 0.25),
    "glass": (("dim_0", "dim_0", "dim_1", "dim_1"), 1.0, 0.50),
}
# Cast iron has no A ramp: it is derived so that it is darker, warmer and rougher than steel (the owner's R1 request). Each band is the steel tone of the same band scaled to IRON_VALUE, then blended
# IRON_WARM of the way towards the A copper_0 brown (warm), with a narrow sheen (rough: no bright polish strip) and the strongest rim weight.
IRON_VALUE = 0.62
IRON_WARM = 0.45
IRON_SHEEN_LIFT = 1.06
IRON_RIM = 1.0

# Machine ramp sets: row -> A ramp name. The base set serves the Press and the Depot, the miner set the Miner family.
SETS = {
    "base": {"steel": "steel", "copper": "copper", "concrete": "concrete", "castiron": "iron", "glass": "glass"},
    "miner": {"steel": "copper", "copper": "copper_hi", "concrete": "concrete", "castiron": "iron", "glass": "glass"},
    "smelter": {"steel": "steel", "copper": "copper", "concrete": "brick", "castiron": "iron", "glass": "glass"},
    "assembler": {"steel": "teal", "copper": "copper", "concrete": "concrete", "castiron": "iron", "glass": "glass"},
}


def hex_rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def load_palette():
    data = json.loads(PALETTE.read_text(encoding="utf-8"))
    return {c["id"]: hex_rgb(c["hex"]) for g in data["groups"] for c in g["colors"]}


def lum(c):
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]


def saturate(c, f):
    y = 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]
    return tuple(max(0.0, min(255.0, y + (c[k] - y) * f)) for k in range(3))


def mix(a, b, t):
    return tuple(a[k] + (b[k] - a[k]) * t for k in range(3))


def reference_albedo():
    """The display colour of the base swatch of each ramp row, read from the committed Miner atlas (RGBA, image row 0 is the top, so swatch row v_row is image block 3 - v_row)."""
    from PIL import Image

    atlas = Image.open(MINER_EXPORT / "f007-c-miner.albedo.png").convert("RGBA")
    refs = {}
    for row, material in REFERENCE_MATERIAL.items():
        index = 2 * SWATCH_ORDER.index(material)
        col, v_row = index % 8, index // 8
        refs[row] = atlas.getpixel((col * 16 + 8, (3 - v_row) * 16 + 8))[:3]
    return refs


def ramp_targets(palette):
    """name -> (four band colours as display floats, rim weight)."""
    out = {}
    for name, (ids, sat, rim) in A_RAMPS.items():
        out[name] = ([saturate(palette[i], sat) for i in ids], rim)
    steel_tones = [palette[i] for i in A_RAMPS["steel"][0]]
    warm = palette["copper_0"]
    iron = [mix(tuple(v * IRON_VALUE for v in tone), warm, IRON_WARM) for tone in steel_tones]
    iron[3] = tuple(min(255.0, v * IRON_SHEEN_LIFT) for v in iron[2])
    out["iron"] = (iron, IRON_RIM)
    # the Miner's accent copper is one step brighter than its body copper; its sheen mixes half way to A's lit_1 (a warm polish strip, still below the lamp)
    sheen = mix(out["copper_hi"][0][2], palette["lit_1"], 0.35)
    out["copper_hi"] = (out["copper_hi"][0][:3] + [sheen], out["copper_hi"][1])
    return out


def build_sets(palette):
    refs = reference_albedo()
    targets = ramp_targets(palette)
    sets = {}
    for set_name, mapping in SETS.items():
        rows = {}
        for row in ROWS:
            colours, rim = targets[mapping[row]]
            multipliers = []
            for colour in colours:
                multipliers.append([min(GAIN, max(0.0, colour[k] / max(refs[row][k], 1))) for k in range(3)])
            rows[row] = {"ramp": mapping[row], "targets": [[round(v, 2) for v in c] for c in colours], "multipliers": [[round(v, 4) for v in m] for m in multipliers], "rim": rim}
        sets[set_name] = rows
    return refs, sets


def png(width, height, rows):
    raw = b"".join(b"\x00" + bytes(r) for r in rows)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")


def ramp_png(rows_data):
    """Image row 0 is the top (v = 1), so the last ramp row comes first, as in the T626 write_ramp."""
    rows = []
    for name in reversed(ROWS):
        row = bytearray()
        for m in rows_data[name]["multipliers"]:
            row += bytes([int(round(255 * m[0] / GAIN)), int(round(255 * m[1] / GAIN)), int(round(255 * m[2] / GAIN)), int(round(255 * rows_data[name]["rim"]))])
        rows.append(row)
    return png(4, len(ROWS), rows)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def generate():
    """Returns {relative file name: bytes} for everything written to export/ plus the manifest."""
    palette = load_palette()
    refs, sets = build_sets(palette)
    files = {}
    for set_name, rows in sets.items():
        files["f007-c-r1-%s-ramp.png" % set_name] = ramp_png(rows)
    doc = {
        "schemaVersion": 1,
        "task": "T655",
        "gain": GAIN,
        "bands": list(BANDS),
        "rows": list(ROWS),
        "referenceAlbedo": {row: list(refs[row]) for row in ROWS},
        "referenceMaterial": REFERENCE_MATERIAL,
        "iron": {"value": IRON_VALUE, "warmth": IRON_WARM, "sheenLift": IRON_SHEEN_LIFT, "rim": IRON_RIM,
                 "note": "no A ramp exists for cast iron: derived from A's steel ramp (value scaled, blended toward copper_0), darker, warmer and rougher (narrow steps, no polish strip, strongest rim)"},
        "sets": sets,
    }
    files["r1-ramps.json"] = (json.dumps(doc, indent=2, sort_keys=True) + "\n").encode("utf-8")
    manifest = {
        "schemaVersion": 1,
        "task": "T655",
        "generator": "art-source/f007/prototype/C/r1/r1_ramps.py",
        "generatorSha256": sha((HERE / "r1_ramps.py").read_bytes()),
        "inputs": {
            "palette": {"file": "palette-f007-a.json", "sha256": sha(PALETTE.read_bytes()), "origin": "art-source/f007/prototype/A/palette-f007-a.json (byte-equal copy; A may be removed by T666)"},
            "minerAlbedo": {"file": "art-source/f007/prototype/C/miner/export/f007-c-miner.albedo.png", "sha256": sha((MINER_EXPORT / "f007-c-miner.albedo.png").read_bytes())},
        },
        "files": [{"file": "export/" + name, "sha256": sha(data)} for name, data in sorted(files.items())],
        "license": "authored: project-owned script and palette, no third-party material, no generative model",
    }
    files["../manifest.json"] = (json.dumps(manifest, indent=2, sort_keys=True) + "\n").encode("utf-8")
    return files


def main():
    files = generate()
    if "--check" in sys.argv:
        bad = [n for n, data in files.items() if not (OUT / n).exists() or (OUT / n).read_bytes() != data]
        print("differs:" if bad else "up to date", ", ".join(bad))
        return 1 if bad else 0
    OUT.mkdir(parents=True, exist_ok=True)
    for name, data in files.items():
        (OUT / name).write_bytes(data)
    print("wrote", ", ".join(sorted(files)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
