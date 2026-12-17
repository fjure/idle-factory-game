"""F007 D2 Gate A (SPIKE ONLY): per-variant swatch atlas and ramps for the lighting studies, generated from one palette source.

  blender -b --factory-startup -P art-source/f007/spike-d2/gate_a_textures.py -- <out_dir>

Inputs: the D2 palette (d2_blender.py PAL / EMIT, loaded unchanged by d2_loader.py), the R1 ramps (r1-ramps.json) and gate_a_variants.json.
Per variant V in A, B, C it writes d2spike-albedo-<V>.png (same 16 x 16 cell layout as d2spike-albedo.png, so the meshes are unchanged) and
d2spike-ramp-<set>-<V>.png (same 4 x 7 rows). Only the exact D2 pairs, the emissive pairs and the metal / stone rows (the only cells and rows the D2
meshes use) are recalibrated; the R1 cells and rows are copied unchanged. The emissive texture is shared (emissive kept). Variant D = the existing files.
Also writes gate-a-textures.json (clamped channels per variant, inputs and their hashes).
"""
import hashlib
import json
import os
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import d2_loader  # noqa: E402
import d2_spike_build as sb  # noqa: E402

OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
os.makedirs(OUT, exist_ok=True)
VARIANTS = json.load(open(os.path.join(HERE, "gate_a_variants.json"), encoding="utf-8"))


def hex01(h):
    h = h.lstrip("#")
    return [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]


def saturate(rgb, s):
    luma = 0.299 * rgb[0] + 0.587 * rgb[1] + 0.114 * rgb[2]
    return [luma + (c - luma) * s for c in rgb]


def main():
    sb.D2 = d2_loader.load(tempfile.gettempdir())
    sb.init_exact()
    mb = sb.mb
    doc = sb.ramp_doc()
    gain = doc["gain"]
    n_exact = sb.emit_base()
    n_all = n_exact + 2 * len(sb.EMIT_KEYS)
    report = {"generator": "art-source/f007/spike-d2/gate_a_textures.py (Blender %s, d2_loader.py)" % __import__("bpy").app.version_string,
              "license": "project-original (generated from the project's own D2 palette and R1 ramps; no third-party data)",
              "brief": "F007 D2 Gate A V01 lighting studies (reviews/owner-checkpoints.md, T690 decision); SPIKE ONLY, not production-ready",
              "transformation": "albedo = saturate(PAL, saturation) x 0.74 x tint / (key colour x intensity x mean mid-light ramp multiplier), clamped to 1; "
                                "ramp metal/stone rows: shade = lit mean x shadeRatio x shadeTint, sheen = light x metalSheen, rim x rimScale; R1 cells and rows copied",
              "inputs": {p: hashlib.sha256(open(os.path.join(sb.REPO, p), "rb").read().replace(b"\r\n", b"\n")).hexdigest() for p in (
        "specs/007-stylized-industrial-visual-reboot/mockups/d2/tools/d2_blender.py", "art-source/f007/spike-d2/gate_a_variants.json",
        "art-source/f007/prototype/C/r1/export/r1-ramps.json")}, "variants": {}}
    for name, v in VARIANTS["variants"].items():
        if v.get("current"):
            continue
        key = [c * v["keyIntensity"] for c in hex01(v["keyColour"])]

        def rows_of(row):
            """4 bands x RGB multipliers (gain included) of a recalibrated metal / stone row."""
            base = sb.ramp_multipliers(doc, "base", row)
            mid, light = base[1], base[2]
            lit = [(a + b) / 2 for a, b in zip(mid, light)]
            shade = [l * v["shadeRatio"] * t for l, t in zip(lit, v["shadeTint"])]
            sheen = [c * v["metalSheen"] for c in light] if row == "metal" else base[3]
            return [shade, mid, light, sheen], lit

        clamped = []

        def albedo_of(i):
            if i < sb.R1_SWATCHES:
                return sb.swatch_rgb8(i) + (255,)
            if i >= n_all:
                return (0, 0, 0, 255)
            ek = sb.emit_key_of(i)
            if ek is not None:
                src, row, lift = sb.D2["EMIT"][ek][0], "stone", 1.0
            else:
                k, row = sb.EXACT[(i - sb.R1_SWATCHES) // 2]
                src, lift = sb.D2["PAL"][k], (sb.WORN_LIFT if (i - sb.R1_SWATCHES) % 2 else 1.0)
            _bands, lit = rows_of(row)
            target = [c * sb.D2_LIT_BANDS * t for c, t in zip(saturate(hex01(src), v["saturation"]), v["tint"])]
            out = []
            for ch in range(3):
                a = target[ch] / (key[ch] * lit[ch]) * lift
                if a > 1.0:
                    clamped.append((i, ch, round(a, 3)))
                out.append(int(round(255 * max(0.0, min(1.0, a)))))
            return tuple(out) + (255,)

        rows = []
        for y in range(sb.SPIKE_ROWS * mb.SWATCH_PX):
            v_row = sb.SPIKE_ROWS - 1 - (y // mb.SWATCH_PX)
            row = bytearray()
            for x in range(sb.SPIKE_COLS * mb.SWATCH_PX):
                row += bytes(albedo_of(v_row * sb.SPIKE_COLS + x // mb.SWATCH_PX))
            rows.append(row)
        open(os.path.join(OUT, "d2spike-albedo-%s.png" % name), "wb").write(mb._png(sb.SPIKE_COLS * mb.SWATCH_PX, sb.SPIKE_ROWS * mb.SWATCH_PX, rows))
        for ramp_set in ("base", "smelter", "assembler"):
            rrows = []
            for row in reversed(sb.SPIKE_RAMP_ROWS):
                if row in ("metal", "stone"):
                    m, _lit = rows_of(row)
                    rim = sb.ramp_rim(doc, ramp_set, row) * v["rimScale"]
                else:
                    m, rim = sb.ramp_multipliers(doc, ramp_set, row), sb.ramp_rim(doc, ramp_set, row)
                px = bytearray()
                for band in m:
                    px += bytes([max(0, min(255, int(round(255 * c / gain)))) for c in band] + [int(round(255 * min(1.0, rim)))])
                rrows.append(px)
            open(os.path.join(OUT, "d2spike-ramp-%s-%s.png" % (ramp_set, name)), "wb").write(mb._png(4, len(sb.SPIKE_RAMP_ROWS), rrows))
        report["variants"][name] = {"clampedChannels": len({(c[0], c[1]) for c in clamped}), "worstClamp": max((c[2] for c in clamped), default=1.0), "clampedCells": sorted({c[0] for c in clamped})}
    # the same variant and framing data, flat for Unity's JsonUtility (no dictionaries): gate-a-unity.json
    flat = {"proposed": VARIANTS["proposed"], "variants": [], "framings": []}
    for name, v in VARIANTS["variants"].items():
        flat["variants"].append({"name": name, "label": v["label"], "current": bool(v.get("current")),
                                 "keyColour": hex01(v["keyColour"]) if "keyColour" in v else [], "keyIntensity": v.get("keyIntensity", 0.0),
                                 "shadeFloor": v.get("shadeFloor", []), "rimColour": v.get("rimColour", [])})
    for name, f in VARIANTS["framings"].items():
        flat["framings"].append({"name": name, "label": f["label"], "cam": f["cam"], "row": f["row"], "landscape": bool(f.get("landscape"))})
    loc = VARIANTS["variants"]["B"]["localLight"]
    flat["local"] = {"colour": hex01(loc["colour"]), "intensity": loc["intensity"], "range": loc["range"]}
    with open(os.path.join(OUT, "gate-a-unity.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(flat, f, indent=2, sort_keys=True)
        f.write("\n")
    with open(os.path.join(OUT, "gate-a-textures.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(report, f, indent=2, sort_keys=True)
        f.write("\n")
    print("GATE-A-TEXTURES-OK", {k: (r["clampedChannels"], r["worstClamp"]) for k, r in report["variants"].items()})


main()
