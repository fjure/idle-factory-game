"""F007 D2 Unity feasibility spike (SPIKE ONLY): the pre-rendered environment plate and its Blender reference.

  blender -b --factory-startup -P art-source/f007/spike-d2/d2_spike_plate.py -- <out_dir>

Runs D2's `site()` (loaded unchanged by `d2_loader.py`) with the spike's bay layout `SPIKE_LAYOUT` and writes, with D2's world camera (orthographic, 30 degrees
elevation, 9 m wide, centred on (0.62, 5.0, 0), 1080 x 2400):
  * `d2-spike-plate.png`: the site WITHOUT machines, plinths, depot, blob decals and the free/locked bay markings (those are real-time in Unity: the
    markings are the `bays` overlay meshes); baked shadows, lamp pools and AO stay;
  * `d2-spike-blender-reference.png`: the same frame WITH the D2 machines, for the side-by-side with the Unity render;
  * `d2-spike-plate.json`: the camera, the pixels per metre and the bay centres, which the Unity spike scene uses.
This plate proves the route only; the final D2 plates come from the refined `d2_blender.py`.
Gate A: D2_LIGHT (A | B | C | D) and D2_ROW are read by d2_blender.py itself; D2_CAM ("target_x,target_y,ortho") sets this plate's camera, D2_RES
("1080x2400" or "2400x1080") its resolution, and D2_SPIKE_REF=0 skips the Blender reference render.
"""
import json
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import d2_loader  # noqa: E402

OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
os.makedirs(OUT, exist_ok=True)

# slot -> (machine, stage); slots 0-2 are the back row (D2 slot_xy). Tier 1, every machine running.
SPIKE_LAYOUT = {0: ("smelter", 3), 1: ("press", 3), 2: ("miner", 3), 3: ("assembler", 3),
                4: ("smelter", 0), 5: ("press", 0), 6: ("miner", 0), 7: ("assembler", 0)}
CFG = dict(unlocked=9, occ={s: (st, True) for s, (_m, st) in SPIKE_LAYOUT.items()}, fill="full", tier=1, phase=2)
_cam = [float(v) for v in os.environ.get("D2_CAM", "0.62,5.0,9.0").split(",")]
TARGET, ORTHO = (_cam[0], _cam[1], 0.0), _cam[2]
RES = tuple(int(v) for v in os.environ.get("D2_RES", "1080x2400").split("x"))
WITH_REF = os.environ.get("D2_SPIKE_REF", "1") != "0"


MARKING_MATS = {"concrete_pit", "white_line", "steel_dk", "tarp", "tarp_hi", "wood"}
MARKINGS = {}


def strip_bay_markings(ns):
    """Delete the free / locked bay markings (pit, dashes, cones; tarp, battens, sandbags) of every bay without a machine: Unity draws them as overlays."""
    bpy.context.view_layer.update()
    for slot in range(12):
        if slot in SPIKE_LAYOUT:
            continue
        x, y = ns["slot_xy"](slot)
        gone = 0
        for ob in list(bpy.data.objects):
            if ob.type != "MESH" or not ob.data.materials or ob.data.materials[0] is None:
                continue
            if ob.data.materials[0].name.split(".")[0] not in MARKING_MATS:
                continue
            # a marking lies inside the bay (<= 1.7 m); the raw-pour slab and formwork of a locked row are centred on a bay too, but span the row
            if ob.parent is None or not ob.parent.name.startswith("site"):     # parts of the site kit only (other kits carry parent-local locations)
                continue
            w = ob.matrix_world.translation
            if abs(w.x - x) <= 0.9 and abs(w.y - y) <= 0.9 and w.z < 0.2 and max(ob.dimensions.x, ob.dimensions.y) <= 1.7:
                bpy.data.objects.remove(ob, do_unlink=True)
                gone += 1
        MARKINGS[slot] = gone
    print("bay markings removed", MARKINGS)


def render(ns, name, machines):
    sc, _sun = ns["reset"](RES)
    sc.render.film_transparent = False
    if not machines:
        noop = lambda *a, **k: None  # noqa: E731
        ns["BUILD"] = {k: noop for k in ns["BUILD"]}
        ns["plinth"] = noop
        ns["depot"] = noop
        ns["Kit"].blob = lambda self, rx, ry, alpha=1.0: None
    ns["site"](sc, CFG)
    if not machines:
        strip_bay_markings(ns)
    cam = ns["camera"](sc, TARGET, ORTHO)
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    return sc, cam


ns = d2_loader.load(OUT)
ns["DENSE"] = {s: m for s, (m, _st) in SPIKE_LAYOUT.items()}
for s in range(12):
    ns["DENSE"].setdefault(s, "miner")
if WITH_REF:
    sc, cam = render(ns, "d2-spike-blender-reference", True)
ns = d2_loader.load(OUT)
ns["DENSE"] = {s: m for s, (m, _st) in SPIKE_LAYOUT.items()}
for s in range(12):
    ns["DENSE"].setdefault(s, "miner")
sc, cam = render(ns, "d2-spike-plate", False)
bays = []
for slot in range(12):
    x, y = ns["slot_xy"](slot)
    m = SPIKE_LAYOUT.get(slot)
    bays.append({"slot": slot, "ground": [x, y], "machine": m[0] if m else None, "stage": m[1] if m else None,
                 "state": "occupied" if m else ("build" if slot < CFG["unlocked"] else "locked"), "px": list(ns["project"](sc, cam, (x, y, 0)))})
doc = {"camera": {"target": list(TARGET), "orthoWidth": ORTHO, "elevationDegrees": 30, "resolution": list(RES), "pixelsPerMetre": RES[0] / ORTHO},
       "light": ns["LIGHT"], "lightSettings": list(ns["LIGHTS"][:4]), "row": ns["ROW"],
       "machineScale": ns["MSCALE"], "machineYawDegrees": 45, "tier": CFG["tier"], "phase": CFG["phase"], "depotFill": CFG["fill"],
       "depot": {"ground": [3.1 + 1.15, ns["ROW"] + 0.4], "yawDegrees": 0, "px": list(ns["project"](sc, cam, (3.1 + 1.15, ns["ROW"] + 0.4, 0)))},
       "bays": bays, "bayMarkingsRemoved": MARKINGS, "d2SourceSha256": d2_loader.source_sha256()}
with open(os.path.join(OUT, "d2-spike-plate.json"), "w", encoding="utf-8", newline="\n") as f:
    json.dump(doc, f, indent=2, sort_keys=True)
    f.write("\n")
print("PLATE-OK")
