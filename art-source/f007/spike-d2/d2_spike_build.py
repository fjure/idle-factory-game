"""F007 D2 Unity feasibility spike (SPIKE ONLY, not production): mesh-export builder for `tools/art-pipeline/blender/export_mesh.py`.

  params["machine"]: miner | smelter | press | assembler | depot

What it does
  * Runs the D2 concept builders unchanged (`d2_loader.py` loads `mockups/d2/tools/d2_blender.py`).
  * One FBX per machine family. Its children are pre-built variants that Unity toggles with `SetActive`:
      machines: `S0_T1` .. `S3_T1` (stages 0-3 at finish tier 1), `S3_T0`, `S3_T2`, `S3_T3` (finish tiers on stage 3), `Plinth_T0` .. `Plinth_T3`;
      depot:    `Fill_Empty`, `Fill_Low`, `Fill_High`, `Fill_Full` (tier 1, the site size 1.7 x 3.6).
    A variant whose parts move when the machine runs gets a moving child: `Spinner_<variant>` (Miner rotary head, turns about the drill axis, object origin =
    pivot) or `Carriage_<variant>` (Press ram and connecting rod, Assembler gantry carriage and tool head; object origin = rest pose, the rail is in the node data).
    Moving parts are found by building every variant twice (running and stopped) and comparing the parts: no hand list.
  * ONE material for everything: the T626 shared swatch atlas (8 x 4) and ramp rows of `art-source/f007/prototype/C/miner/miner_mesh_build.py`, no new swatch.
    Every D2 palette key is mapped to the nearest existing swatch (delta E in Lab with lightness at half weight, of the lit colour: D2 colour x 0.74, the mean of the D2 toon ramp's
    mid and light bands, against swatch x the mean R1 mid/light multiplier of the machine's ramp set). Emissive D2 keys map to the one emissive swatch (`lens`). The ramp set per machine picks the
    family hue that the shared atlas cannot hold: Miner = R1 assembler set (teal steel row), Smelter = R1 smelter set (brick concrete row), Press, Assembler
    and Depot = R1 base set. The mapping and its error are written to `<assetId>.swatch-map.json`.
  * Bevel highlight: on bevelled D2 boxes the bevel strip faces (normals off the box axes) take the worn-edge swatch of their material (the lighter neighbour).
Coordinates are D2's local machine axes (+y back, front -y, origin = bay centre, ground z = 0), machines scaled by D2's MSCALE 1.15, NOT turned by 45 degrees:
Unity's MeshDepthSettings.GroundRotation does the turn, as for the C machines.
"""
import json
import math
import os
import sys
import difflib
import tempfile

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(REPO, "art-source", "f007", "prototype", "C", "miner"))
import d2_loader  # noqa: E402
import miner_mesh_build as mb  # noqa: E402

R1_RAMPS = os.path.join(REPO, "art-source", "f007", "prototype", "C", "r1", "export", "r1-ramps.json")
MAX_TRIANGLES = 3000
RAMP_SET = {"miner": "assembler", "smelter": "smelter", "press": "base", "assembler": "base", "depot": "base", "bays": "base"}
D2_LIT_BANDS = 0.74           # d2_blender.toon(): mean of the mid (0.62) and light (0.86) bands, the bands most lit faces show
LIGHTNESS_WEIGHT = 0.5        # delta E with lightness at half weight (kL = 2): the hue of a part matters more than its exact value
MATERIAL_NAME = "d2-spike-toon"

# Spike material read (T690 interim 2, owner asked for "Materialdarstellung"): a spike-only atlas and ramp, never the Prototype/C textures.
# Atlas 8 x 16 cells of 16 px: cells 0-25 are the R1 swatches (same colours), then a base/worn pair of an exact swatch for every D2 palette key.
SPIKE_COLS, SPIKE_ROWS = 16, 16                              # 256 cells: R1 26, exact D2 pairs 94, emissive D2 pairs 18
SPIKE_RAMP_ROWS = tuple(mb.RAMP_ROWS) + ("metal", "stone")   # metal: the highlight band; stone: neutral concrete. Both from the base set in every ramp set,
                                                                 # so an exact D2 swatch keeps its colour on every machine (the R1 sets tint steel teal, concrete brick)
R1_SWATCHES = 2 * len(mb.SWATCH_ORDER)
EXACT = []                    # (D2 palette key, ramp row), PAL order; filled by init_exact() once d2_blender.py is loaded
EXACT_KEYS = []
EMIT_KEYS = []                # D2 emissive keys, EMIT order: each gets its own pair (albedo + emissive colour), after the exact pairs


def init_exact():
    """Every D2 palette key gets an exact swatch pair. Row by D2's own rule (toon(): metal = name.startswith(METAL)): metals take the metal row
    (highlight band), everything else the neutral stone row."""
    EXACT[:] = [(k, "metal" if k.startswith(D2["METAL"]) else "stone") for k in D2["PAL"]]
    EXACT_KEYS[:] = [k for k, _r in EXACT]
    EMIT_KEYS[:] = list(D2["EMIT"])
    if R1_SWATCHES + 2 * len(EXACT) + 2 * len(EMIT_KEYS) > SPIKE_COLS * SPIKE_ROWS:
        raise SystemExit("d2_spike_build.py: %d exact swatches do not fit the spike atlas" % len(EXACT))
WORN_LIFT = 1.15              # worn-edge (bevel highlight) swatch of an exact pair: base x 1.15
METAL_SHEEN = 1.5             # metal row: the steel row with a brighter sheen window (steel 1.39 -> 1.5 x light, multiplier incl. gain); 1.75 washed whole faces out
METAL_RIM = 0.7
AO_RAYS = 24
AO_DISTANCE = 0.30            # m (world, after MSCALE): contact range
AO_FLOOR = 0.35               # fully occluded corner keeps 35 % (the shader then applies its own strength)

# Emissive (review 2026-12-17: the additive R1 emissive clipped every hue to cream): each D2 emissive key keeps its own colour per texel; the shader
# lerps the lit albedo toward it by the mask in alpha, so the hue never clips. Mask = how much of the lit colour is replaced (D2 strength 0.8 -> 0.75 ... >= 1.8 -> 1).
EMIT_MASK_BASE, EMIT_MASK_SLOPE = 0.55, 0.25
# Motion (review 2026-12-17: the D2 pose difference is 0.10-0.12 m, invisible at fit)
PRESS_STROKE = 0.36           # m world: the ram strikes the blank, then rises 0.36 m (into the crown)
MINER_PLUNGE = 0.28           # m world: the rotary head and kelly plunge down the drill string
MINER_PLUNGE_SECONDS = 3.0
ROBOT_SWING_DEGREES = 30.0    # Assembler robots swing about their base, +-30 degrees, half a cycle apart
ROBOT_SWING_SECONDS = 3.0
ROBOT_BASES = ((0.30, -0.10), (-0.30, 0.10))   # d2_blender.assembler(): robot_arm(k, 0.30, -0.10, ...), robot_arm(k, -0.30, 0.10, ...)

D2 = None


# ------------------------------------------------------------------ colour mapping

def _lab(rgb8):
    def lin(c):
        c = c / 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (lin(max(0.0, min(255.0, c))) for c in rgb8)
    x = (0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047
    y = 0.2126 * r + 0.7152 * g + 0.0722 * b
    z = (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883

    def f(t):
        return t ** (1 / 3) if t > 0.008856 else 7.787 * t + 16 / 116
    return (116 * f(y) - 16, 500 * (f(x) - f(y)), 200 * (f(y) - f(z)))


def _de(a, b):
    la, lb = _lab(a), _lab(b)
    return math.sqrt((LIGHTNESS_WEIGHT * (la[0] - lb[0])) ** 2 + (la[1] - lb[1]) ** 2 + (la[2] - lb[2]) ** 2)


def spike_swatch_uv(index):
    col, row = index % SPIKE_COLS, index // SPIKE_COLS
    return ((col + 0.5) / SPIKE_COLS, (row + 0.5) / SPIKE_ROWS)


def spike_ramp_uv(row_name):
    return ((SPIKE_RAMP_ROWS.index(row_name) + 0.5) / len(SPIKE_RAMP_ROWS), 0.5)


def ramp_doc():
    return json.load(open(R1_RAMPS, encoding="utf-8"))


def ramp_multipliers(doc, ramp_set, row):
    """4 bands x RGB multipliers (gain included) of a spike ramp row; metal = base-set steel with the brighter sheen, stone = base-set concrete."""
    if row == "stone":
        return doc["sets"]["base"]["concrete"]["multipliers"]
    if row != "metal":
        return doc["sets"][ramp_set][row]["multipliers"]
    m = [list(b) for b in doc["sets"]["base"]["steel"]["multipliers"]]
    m[3] = [c * METAL_SHEEN for c in m[2]]
    return m


def ramp_rim(doc, ramp_set, row):
    if row == "metal":
        return METAL_RIM
    if row == "stone":
        return doc["sets"]["base"]["concrete"]["rim"]
    return doc["sets"][ramp_set][row]["rim"]


def emit_base():
    return R1_SWATCHES + 2 * len(EXACT)


def emit_key_of(index):
    return EMIT_KEYS[(index - emit_base()) // 2] if index >= emit_base() else None


def emit_rgba8(key):
    h, strength = D2["EMIT"][key]
    h = h.lstrip("#")
    mask = min(1.0, EMIT_MASK_BASE + EMIT_MASK_SLOPE * strength)
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (int(round(255 * mask)),)


def exact_rgb8(index, doc):
    """Exact D2 swatch: the D2 lit colour (PAL x 0.74) divided by the mean mid/light multiplier of its row (base ramp set), worn = base x 1.15.
    Emissive pairs: the D2 emissive colour the same way (stone row), no worn lift (the unmasked rest of an emissive part shows it)."""
    ek = emit_key_of(index)
    if ek is not None:
        h = D2["EMIT"][ek][0].lstrip("#")
        m = ramp_multipliers(doc, "base", "stone")
        mean = [(a + b) / 2 for a, b in zip(m[1], m[2])]
        return tuple(int(max(0, min(255, round(int(h[i * 2:i * 2 + 2], 16) * D2_LIT_BANDS / mean[i])))) for i in range(3))
    key, row = EXACT[(index - R1_SWATCHES) // 2]
    h = D2["PAL"][key].lstrip("#")
    m = ramp_multipliers(doc, "base", row)
    mean = [(a + b) / 2 for a, b in zip(m[1], m[2])]
    lift = WORN_LIFT if (index - R1_SWATCHES) % 2 else 1.0
    return tuple(int(max(0, min(255, round(int(h[i * 2:i * 2 + 2], 16) * D2_LIT_BANDS / mean[i] * lift)))) for i in range(3))


def spike_row_of(index):
    if index >= emit_base():
        return "stone"
    if index >= R1_SWATCHES:
        return EXACT[(index - R1_SWATCHES) // 2][1]
    return mb.MATERIALS[mb.SWATCH_ORDER[index // 2]][0]


def write_spike_textures(out_dir):
    """d2spike-albedo.png (128 x 128), d2spike-emissive.png, d2spike-ramp-<set>.png (4 x 6, linear, multiplier / gain, A = rim)."""
    doc = ramp_doc()
    gain = doc["gain"]
    lens = mb.SWATCH_ORDER.index("lens")
    n = emit_base() + 2 * len(EMIT_KEYS)

    def cells(colour_of):
        rows = []
        for y in range(SPIKE_ROWS * mb.SWATCH_PX):
            v_row = SPIKE_ROWS - 1 - (y // mb.SWATCH_PX)         # image row 0 is the top: v = 1
            row = bytearray()
            for x in range(SPIKE_COLS * mb.SWATCH_PX):
                row += bytes(colour_of(v_row * SPIKE_COLS + x // mb.SWATCH_PX))
            rows.append(row)
        return rows

    def albedo(i):
        if i < R1_SWATCHES:
            return swatch_rgb8(i) + (255,)
        if i < n:
            return exact_rgb8(i, doc) + (255,)
        return (0, 0, 0, 255)

    def emissive(i):
        # RGB = the emissive colour, A = the mask; the R1 lens pair stays a white full mask (unused by the D2 meshes, kept for the R1 layout)
        if i < R1_SWATCHES:
            return (255, 255, 255, 255) if i // 2 == lens else (0, 0, 0, 0)
        ek = emit_key_of(i) if i < n else None
        return emit_rgba8(ek) if ek else (0, 0, 0, 0)

    paths = []
    for name, fn in (("d2spike-albedo.png", albedo), ("d2spike-emissive.png", emissive)):
        path = os.path.join(out_dir, name)
        open(path, "wb").write(mb._png(SPIKE_COLS * mb.SWATCH_PX, SPIKE_ROWS * mb.SWATCH_PX, cells(fn)))
        paths.append(path)
    for ramp_set in ("base", "smelter", "assembler"):
        rows = []
        for row in reversed(SPIKE_RAMP_ROWS):
            m, rim = ramp_multipliers(doc, ramp_set, row), ramp_rim(doc, ramp_set, row)
            px = bytearray()
            for band in m:
                px += bytes([max(0, min(255, int(round(255 * c / gain)))) for c in band] + [int(round(255 * rim))])
            rows.append(px)
        path = os.path.join(out_dir, "d2spike-ramp-%s.png" % ramp_set)
        open(path, "wb").write(mb._png(4, len(SPIKE_RAMP_ROWS), rows))
        paths.append(path)
    return paths


def swatch_rgb8(index):
    _row, base, mul, wear, wmul = mb.MATERIALS[mb.SWATCH_ORDER[index // 2]]
    rgb = mb.palette_linear(wear, wmul) if index % 2 else mb.palette_linear(base, mul)
    return tuple(mb.srgb8(c) for c in rgb)


class SwatchMap:
    def __init__(self, ramp_set):
        doc = json.load(open(R1_RAMPS, encoding="utf-8"))
        self.ramp_set = ramp_set
        sets = doc["sets"][ramp_set]
        self.mult = {row: [(m1 + m2) / 2 for m1, m2 in zip(sets[row]["multipliers"][1], sets[row]["multipliers"][2])] for row in mb.RAMP_ROWS}   # mean of mid and light
        self.doc = doc
        self.used = {}

    def lit(self, index):
        row = mb.MATERIALS[mb.SWATCH_ORDER[index // 2]][0]
        return tuple(min(255.0, c * m) for c, m in zip(swatch_rgb8(index), self.mult[row]))

    def index_for(self, key):
        if key in self.used:
            return self.used[key]["index"]
        if key in EXACT_KEYS:
            idx = R1_SWATCHES + 2 * EXACT_KEYS.index(key)
            self.used[key] = {"index": idx, "material": "d2-exact:" + key, "worn": False, "rampRow": spike_row_of(idx), "deltaE": 0.0,
                              "d2Hex": D2["PAL"][key], "emissive": False, "swatchRgb8": list(exact_rgb8(idx, self.doc))}
            return idx
        if key in D2["EMIT"]:
            idx = emit_base() + 2 * EMIT_KEYS.index(key)
            self.used[key] = {"index": idx, "material": "d2-emissive:" + key, "worn": False, "rampRow": "stone", "deltaE": 0.0, "d2Hex": D2["EMIT"][key][0],
                              "emissive": True, "emissiveRgba8": list(emit_rgba8(key)), "swatchRgb8": list(exact_rgb8(idx, self.doc))}
            return idx
        else:
            h = D2["PAL"][key].lstrip("#")
            target = tuple(int(h[i:i + 2], 16) * D2_LIT_BANDS for i in (0, 2, 4))
            lens = mb.SWATCH_ORDER.index("lens")
            best = min((i for i in range(2 * len(mb.SWATCH_ORDER)) if i // 2 != lens), key=lambda i: (_de(target, self.lit(i)), i))
            idx, err = best, round(_de(target, self.lit(best)), 2)
        mat = mb.SWATCH_ORDER[idx // 2]
        self.used[key] = {"index": idx, "material": mat, "worn": bool(idx % 2), "rampRow": mb.MATERIALS[mat][0], "deltaE": err,
                          "d2Hex": D2["PAL"].get(key) or D2["EMIT"][key][0], "emissive": key in D2["EMIT"]}
        return idx


# ------------------------------------------------------------------ building

def _tag_boxes():
    """Wrap Kit.box so that a bevelled box remembers it (the bevel strip faces then take the worn-edge swatch)."""
    kit = D2["Kit"]
    if getattr(kit.box, "_spike", False):
        return
    orig = kit.box

    def box(self, sx, sy, sz, x, y, z, mat, rz=0.0, bevel=0.015, rx=0.0, ry=0.0):
        ob = orig(self, sx, sy, sz, x, y, z, mat, rz=rz, bevel=bevel, rx=rx, ry=ry)
        ob["d2_bevel"] = 1 if min(bevel, sx / 3, sy / 3, sz / 3) > 0.002 else 0
        return ob
    box._spike = True
    kit.box = box


def _build_kit(kind, stage, tier, running, fill=None):
    k = D2["Kit"](kind, cast_shadow=False)
    if kind == "depot":
        D2["depot"](k, fill, tier, w=1.7, d=3.6)
    elif kind == "bays":
        bay_state(k, fill)
    else:
        D2["BUILD"][kind](k, stage, tier, running=running)
        k.root.scale = (D2["MSCALE"],) * 3
    bpy.context.view_layer.update()
    return k


def bay_state(k, state):
    """The free and locked bay markings of d2_blender.site() (copied line for line, slot centre at the origin), as runtime overlays instead of plate pixels:
    free = open pit, dashed outline, four corner cones; locked = tarp cover with battens and sandbags."""
    x = y = 0.0
    if state == "free":
        # (site() also lays a 1.66 m "concrete_pit" slab at z -0.005: it lies under the finished floor and never shows in D2, so the overlay leaves it out)
        for a_ in range(6):
            f = -0.75 + a_ * 0.30
            for (bx, by, w_, d_) in ((x + f + 0.09, y - 0.83, 0.16, 0.05), (x + f + 0.09, y + 0.83, 0.16, 0.05),
                                     (x - 0.83, y + f + 0.09, 0.05, 0.16), (x + 0.83, y + f + 0.09, 0.05, 0.16)):
                k.box(w_, d_, 0.02, bx, by, 0.01, "white_line", bevel=0)
        for sx, sy in ((-0.55, -0.55), (0.55, -0.55), (-0.55, 0.55), (0.55, 0.55)):
            k.cyl(0.03, 0.05, x + sx, y + sy, 0.0, "steel_dk", seg=6)
    else:
        k.box(1.62, 1.62, 0.10, x, y, 0.0, "tarp", bevel=0.05)
        for i in range(4):
            k.box(1.58, 0.06, 0.03, x, y - 0.60 + i * 0.40, 0.09, "tarp_hi", bevel=0.01)
        for sx, sy in ((-0.76, -0.76), (0.76, -0.76), (-0.76, 0.76), (0.76, 0.76)):
            k.box(0.22, 0.14, 0.10, x + sx, y + sy, 0.06, "wood", bevel=0.04)


def _remove_kit(k):
    for ob in k.parts + [k.root]:
        me = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        if me is not None and me.users == 0:
            bpy.data.meshes.remove(me)


def _signature(ob):
    m = ob.matrix_world
    return [tuple(round(c, 5) for c in (m @ v.co)) for v in ob.data.vertices]


def _key(ob):
    return ob.data.materials[0].name.split(".")[0]


def _joined(name, parts, smap, origin, tris_acc):
    """One mesh object from the parts (world matrix baked, minus origin), UV0 = swatch, UV1 = ramp row, flat faces, the one material."""
    bm = bmesh.new()
    for ob in parts:
        key = _key(ob)
        if key in ("blob", "pool"):
            continue
        idx = smap.index_for(key)
        row = spike_row_of(idx)
        tmp = bmesh.new()
        tmp.from_mesh(ob.data)
        uv0 = tmp.loops.layers.uv.new("uv_albedo")
        uv1 = tmp.loops.layers.uv.new("uv_ramp")
        bevelled = bool(ob.get("d2_bevel", 0))
        for face in tmp.faces:
            n = face.normal
            on_axis = max(abs(n.x), abs(n.y), abs(n.z)) > 0.99
            i = idx
            if bevelled and not on_axis and idx % 2 == 0:
                i = idx + 1                       # bevel highlight: the worn-edge swatch of the same material
            for loop in face.loops:
                loop[uv0].uv = spike_swatch_uv(i)
                loop[uv1].uv = spike_ramp_uv(row)
        tmp.transform(Matrix.Translation(-origin) @ ob.matrix_world)
        me_tmp = bpy.data.meshes.new("tmp")
        tmp.to_mesh(me_tmp)
        tmp.free()
        bm.from_mesh(me_tmp)
        bpy.data.meshes.remove(me_tmp)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    tris = sum(len(f.verts) - 2 for f in bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    me.materials.append(bpy.data.materials[MATERIAL_NAME])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = origin
    tris_acc[name] = tris
    return ob


def _variant(kind, name, stage, tier, smap, info, fill=None):
    run = _build_kit(kind, stage, tier, True, fill)
    stop = _build_kit(kind, stage, tier, False, fill) if kind not in ("depot", "bays") else None
    moving = set()
    pair = {}                                     # running part index -> stopped part index, for parts present in both poses
    if stop is not None:
        # the refined builders add parts only while running (spark, ember, cuttings): align the two part lists by (material, vertex count);
        # running-only parts stay static in the running variant, stopped-only parts are dropped
        def key(ob):
            return (ob.data.materials[0].name if ob.data.materials else "", len(ob.data.vertices))
        sm = difflib.SequenceMatcher(None, [key(o) for o in run.parts], [key(o) for o in stop.parts], autojunk=False)
        for blk in sm.get_matching_blocks():
            for j in range(blk.size):
                pair[blk.a + j] = blk.b + j
        # a part moves only if no stopped part has its geometry: parts that look alike (a lamp post and its strip, both 8-vertex boxes of one material
        # in the stopped pose) can be paired off by one, which alone would mark static parts as moving
        stop_sigs = {tuple(_signature(o)) for o in stop.parts}
        for i, j in pair.items():
            sig = _signature(run.parts[i])
            if sig != _signature(stop.parts[j]) and tuple(sig) not in stop_sigs:
                moving.add(i)
        rec_only = len(run.parts) - len(pair)
        if rec_only:
            print("d2_spike_build.py: %s: %d running-only part(s) kept static" % (name, rec_only))
    static = [p for i, p in enumerate(run.parts) if i not in moving]
    mov = [run.parts[i] for i in sorted(moving)]
    rec = {"triangles": {}}
    parent = _joined(name, static, smap, Vector((0, 0, 0)), rec["triangles"])
    if mov and kind in ("miner", "press", "assembler"):
        lo = Vector([min((p.matrix_world @ v.co)[a] for p in mov for v in p.data.vertices) for a in range(3)])
        hi = Vector([max((p.matrix_world @ v.co)[a] for p in mov for v in p.data.vertices) for a in range(3)])
        if kind == "miner":
            # the rotary head (and only it) moves between the poses; it turns about the drill axis (x = y = 0 of the machine)
            pivot = Vector((0.0, 0.0, (lo.z + hi.z) / 2))
            child = _joined("Spinner_" + name, mov, smap, pivot, rec["triangles"])
            rec["spinner"] = {"pivot": list(pivot), "axis": [0, 0, 1], "degreesPerSecond": 360.0, "plunge": [0.0, 0.0, -MINER_PLUNGE], "plungeSeconds": MINER_PLUNGE_SECONDS}
        else:
            # rail from the running pose to the stopped pose of the first moving part (Press: the ram travels up; Assembler: the carriage travels along x)
            si = sorted(moving)[0]
            a = run.parts[si].matrix_world.translation.copy()
            b = stop.parts[pair[si]].matrix_world.translation.copy()
            if kind == "assembler":
                # only the parts that slide along x ride the carriage; the robot arm keeps its running pose
                ride = [run.parts[i] for i in sorted(moving) if abs((stop.parts[pair[i]].matrix_world.translation - run.parts[i].matrix_world.translation).y) < 1e-4
                        and abs((stop.parts[pair[i]].matrix_world.translation - run.parts[i].matrix_world.translation).z) < 1e-4]
                rest = [p for p in mov if p not in ride]
                # the robot arms: one swinging child per robot, half a cycle apart. d2_blender.assembler() builds robot 0 at stage 2 and robot 1 at stage 3,
                # each with the same number of moving parts, in creation order (a reach is longer than the base spacing, so position does not tell them apart)
                ms = D2["MSCALE"]
                robots = 2 if stage >= 3 else 1
                if len(rest) % robots:
                    raise SystemExit("d2_spike_build.py: %s: %d robot parts do not split into %d robots" % (name, len(rest), robots))
                per = len(rest) // robots
                groups = {i: rest[i * per:(i + 1) * per] for i in range(robots)}
                rec["swings"] = []
                for i, parts in sorted(groups.items()):
                    pivot = Vector((ROBOT_BASES[i][0] * ms, ROBOT_BASES[i][1] * ms, 0.62 * ms))
                    arm = _joined("Swing_%s_%d" % (name, i), parts, smap, pivot, rec["triangles"])
                    arm.parent = parent
                    rec["swings"].append({"child": arm.name, "pivot": list(pivot), "axis": [0, 0, 1], "degrees": ROBOT_SWING_DEGREES,
                                          "seconds": ROBOT_SWING_SECONDS, "phase": 0.5 * i})
                mov = ride
                lo = Vector([min((p.matrix_world @ v.co)[ax] for p in mov for v in p.data.vertices) for ax in range(3)])
                hi = Vector([max((p.matrix_world @ v.co)[ax] for p in mov for v in p.data.vertices) for ax in range(3)])
            origin = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
            child = _joined("Carriage_" + name, mov, smap, origin, rec["triangles"])
            rail, offset = list(b - a), [0.0, 0.0, 0.0]
            if kind == "press":
                # the ram strikes the blank (d2_blender.press(): blank top z = 0.41 + 0.03, x MSCALE), then rises PRESS_STROKE; the rod rides inside the crown
                offset = [0.0, 0.0, (0.44 * D2["MSCALE"] + 0.004) - lo.z]
                rail = [0.0, 0.0, PRESS_STROKE]
            rec["carriage"] = {"origin": list(origin), "rail": rail, "offset": offset, "seconds": 1.2 if kind == "press" else 2.4}
        child.parent = parent
    rec["movingParts"] = len(mov)
    rec["total"] = sum(rec["triangles"].values())
    if rec["total"] > MAX_TRIANGLES:
        raise SystemExit("d2_spike_build.py: %s has %d triangles, over the budget of %d" % (name, rec["total"], MAX_TRIANGLES))
    info["variants"][name] = rec
    _remove_kit(run)
    if stop is not None:
        _remove_kit(stop)
    return parent


def _bake_ao(root, enabled=True):
    """Contact shading: ambient occlusion per face corner by ray casting against the variant itself (its moving children included) and a ground quad at its base,
    written to a linear float colour attribute "ao" (grey). No render, no GPU: BVH ray casts in Blender's Python."""
    from mathutils.bvhtree import BVHTree
    obs = [root] + [c for c in root.children_recursive if c.type == "MESH"]
    verts, polys = [], []
    for ob in obs:
        base = len(verts)
        mw = ob.matrix_world
        verts.extend(mw @ v.co for v in ob.data.vertices)
        polys.extend([base + i for i in p.vertices] for p in ob.data.polygons)
    zmin = min(v.z for v in verts)
    b = len(verts)
    verts.extend([Vector((-6, -6, zmin)), Vector((6, -6, zmin)), Vector((6, 6, zmin)), Vector((-6, 6, zmin))])
    polys.append([b, b + 1, b + 2, b + 3])
    tree = BVHTree.FromPolygons(verts, polys, epsilon=0.0)
    # fixed cosine-weighted hemisphere directions (golden spiral), the same for every corner
    dirs = []
    for i in range(AO_RAYS):
        r = math.sqrt((i + 0.5) / AO_RAYS)
        phi = i * 2.399963
        dirs.append((r * math.cos(phi), r * math.sin(phi), math.sqrt(max(0.0, 1 - r * r))))
    total = 0.0
    count = 0
    for ob in obs:
        me = ob.data
        mw = ob.matrix_world
        nm = mw.to_3x3().inverted().transposed()
        attr = me.color_attributes.get("ao") or me.color_attributes.new("ao", "FLOAT_COLOR", "CORNER")
        for p in me.polygons:
            n = (nm @ p.normal).normalized()
            t = n.orthogonal().normalized()
            bt = n.cross(t)
            c = mw @ p.center
            for li in p.loop_indices:
                v = mw @ me.vertices[me.loops[li].vertex_index].co
                o = v * 0.6 + c * 0.4 + n * 0.004       # 40 % toward the face centre: a big quad is not darkened by a bolt at its corner
                hit = 0
                for dx, dy, dz in (dirs if enabled else ()):
                    d = t * dx + bt * dy + n * dz
                    if tree.ray_cast(o, d, AO_DISTANCE)[0] is not None:
                        hit += 1
                ao = 1.0 - (1.0 - AO_FLOOR) * hit / AO_RAYS
                attr.data[li].color = (ao, ao, ao, 1.0)
                total += ao
                count += 1
        me.color_attributes.active_color = attr
        me.color_attributes.render_color_index = me.color_attributes.find("ao")
    return total / max(1, count)


def build(scene, params):
    global D2
    D2 = d2_loader.load(tempfile.gettempdir())
    init_exact()
    _tag_boxes()
    kind = params["machine"]
    mat = bpy.data.materials.new(MATERIAL_NAME)
    mat.use_nodes = True
    smap = SwatchMap(RAMP_SET[kind])
    info = {"machine": kind, "rampSet": smap.ramp_set, "d2SourceSha256": d2_loader.source_sha256(), "variants": {}}
    objects = []
    if kind == "depot":
        for fill in ("empty", "low", "high", "full"):
            objects.append(_variant(kind, "Fill_" + fill.capitalize(), None, 1, smap, info, fill=fill))
    elif kind == "bays":
        for state in ("free", "locked"):
            objects.append(_variant(kind, "Bay_" + state.capitalize(), None, 1, smap, info, fill=state))
    else:
        for s in range(4):
            objects.append(_variant(kind, "S%d_T1" % s, s, 1, smap, info))
        for t in (0, 2, 3):
            objects.append(_variant(kind, "S3_T%d" % t, 3, t, smap, info))
        for t in range(4):
            pk = D2["Kit"]("plinth", cast_shadow=False)
            D2["plinth"](pk, t)
            bpy.context.view_layer.update()
            rec = {"triangles": {}}
            objects.append(_joined("Plinth_T%d" % t, pk.parts, smap, Vector((0, 0, 0)), rec["triangles"]))
            info["variants"]["Plinth_T%d" % t] = {"triangles": rec["triangles"], "total": sum(rec["triangles"].values())}
            _remove_kit(pk)
    bpy.context.view_layer.update()
    info["aoMean"] = {}
    for ob in objects:
        info["aoMean"][ob.name] = round(_bake_ao(ob, enabled=kind != "bays"), 3)   # bay markings lie flat on the plate: no contact shading
    info["spikeMaterial"] = {"atlas": "%dx%d cells, R1 swatches 0-%d, exact D2 pairs %d-%d, emissive D2 pairs %d-%d (RGB colour + A mask, lerped)" % (
                                 SPIKE_COLS, SPIKE_ROWS, R1_SWATCHES - 1, R1_SWATCHES, emit_base() - 1, emit_base(), emit_base() + 2 * len(EMIT_KEYS) - 1),
                             "rampRows": list(SPIKE_RAMP_ROWS), "metalSheen": METAL_SHEEN, "aoRays": AO_RAYS, "aoDistance": AO_DISTANCE, "aoFloor": AO_FLOOR}
    subject = []
    for ob in objects:
        subject.append(ob)
        subject.extend(c for c in ob.children_recursive)
    lo = [min((o.matrix_world @ v.co)[a] for o in subject for v in o.data.vertices) for a in range(3)]
    hi = [max((o.matrix_world @ v.co)[a] for o in subject for v in o.data.vertices) for a in range(3)]
    info["boundsMin"], info["boundsMax"] = lo, hi
    info["swatchMap"] = smap.used
    scene["d2_spike_info"] = json.dumps(info)
    return subject


def post_export(params, out_dir, subject):
    info = json.loads(bpy.context.scene["d2_spike_info"])
    fbx = os.path.join(out_dir, params["assetId"] + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             axis_forward="-Z", axis_up="Y", object_types={"MESH", "EMPTY"}, use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             path_mode="STRIP", embed_textures=False, bake_anim=False, colors_type="LINEAR", prioritize_active_color=True)
    textures = write_spike_textures(out_dir)
    lo, hi = info["boundsMin"], info["boundsMax"]
    blob = os.path.join(out_dir, params["assetId"] + ".blob.png")
    half_x = 0.95 if params["machine"] != "depot" else 1.0       # (bays: the blob is written but not placed)
    half_y = 0.95 if params["machine"] != "depot" else 1.8
    size = mb.write_blob(blob, half_x + 0.15, (half_y + 0.15) * 0.5)
    info["blobPx"] = list(size)
    nodes = os.path.join(out_dir, params["assetId"] + ".nodes.json")
    with open(nodes, "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    return [{"path": os.path.basename(p), "sha256": mb.sha256(p)} for p in [fbx, blob, nodes] + textures]
