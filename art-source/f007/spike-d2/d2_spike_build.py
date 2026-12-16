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
RAMP_SET = {"miner": "assembler", "smelter": "smelter", "press": "base", "assembler": "base", "depot": "base"}
D2_LIT_BANDS = 0.74           # d2_blender.toon(): mean of the mid (0.62) and light (0.86) bands, the bands most lit faces show
LIGHTNESS_WEIGHT = 0.5        # delta E with lightness at half weight (kL = 2): the hue of a part matters more than its exact value
MATERIAL_NAME = "d2-spike-toon"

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
        self.used = {}

    def lit(self, index):
        row = mb.MATERIALS[mb.SWATCH_ORDER[index // 2]][0]
        return tuple(min(255.0, c * m) for c, m in zip(swatch_rgb8(index), self.mult[row]))

    def index_for(self, key):
        if key in self.used:
            return self.used[key]["index"]
        if key in D2["EMIT"]:
            idx = 2 * mb.SWATCH_ORDER.index("lens")
            err = None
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
    else:
        D2["BUILD"][kind](k, stage, tier, running=running)
        k.root.scale = (D2["MSCALE"],) * 3
    bpy.context.view_layer.update()
    return k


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
        row = mb.MATERIALS[mb.SWATCH_ORDER[idx // 2]][0]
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
                loop[uv0].uv = mb.swatch_uv(i)
                loop[uv1].uv = mb.ramp_uv(row)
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
    stop = _build_kit(kind, stage, tier, False, fill) if kind != "depot" else None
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
        for i, j in pair.items():
            if _signature(run.parts[i]) != _signature(stop.parts[j]):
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
            rec["spinner"] = {"pivot": list(pivot), "axis": [0, 0, 1], "degreesPerSecond": 360.0}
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
                if rest:
                    extra = _joined(name + "_arm", rest, smap, Vector((0, 0, 0)), rec["triangles"])
                    extra.parent = parent
                mov = ride
                lo = Vector([min((p.matrix_world @ v.co)[ax] for p in mov for v in p.data.vertices) for ax in range(3)])
                hi = Vector([max((p.matrix_world @ v.co)[ax] for p in mov for v in p.data.vertices) for ax in range(3)])
            origin = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
            child = _joined("Carriage_" + name, mov, smap, origin, rec["triangles"])
            rec["carriage"] = {"origin": list(origin), "rail": list(b - a), "seconds": 1.2 if kind == "press" else 2.4}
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


def build(scene, params):
    global D2
    D2 = d2_loader.load(tempfile.gettempdir())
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
                             path_mode="STRIP", embed_textures=False, bake_anim=False)
    lo, hi = info["boundsMin"], info["boundsMax"]
    blob = os.path.join(out_dir, params["assetId"] + ".blob.png")
    half_x = 0.95 if params["machine"] != "depot" else 1.0
    half_y = 0.95 if params["machine"] != "depot" else 1.8
    size = mb.write_blob(blob, half_x + 0.15, (half_y + 0.15) * 0.5)
    info["blobPx"] = list(size)
    nodes = os.path.join(out_dir, params["assetId"] + ".nodes.json")
    with open(nodes, "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    return [{"path": os.path.basename(p), "sha256": mb.sha256(p)} for p in (fbx, blob, nodes)]
