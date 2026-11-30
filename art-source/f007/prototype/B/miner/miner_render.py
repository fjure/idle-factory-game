"""F007 direction B, T621: procedural model and headless render of the first machine (Miner, stage 0), Blender 5.2.1, Cycles on the CPU.

  "$BLENDER_EXE" -b <rig-v3.blend> --factory-startup --python-exit-code 1 -P miner_render.py -- --out <raw-dir> [--threads N] [--samples N]
                                                                                             [--seed N] [--set-ppu192] [--only base,overlay,emissive,shadow]

Layers written (brief B sections 5 to 7, levers L1 to L4; all lit by the rig-v3 camera and the neutral-cool dusk set retuned below):
  base.png            beauty of the static body (rail, hull, mast, vein), lamps UNLIT (dark glass), 128 px per world unit
  overlay-NN.png      beauty of the moving assembly alone (carriage, motor, drill steel, bit), NN = 0..13, 128 px per world unit. The static body is a
                      holdout: it hides what lies behind it and still shadows and occludes the moving parts, so no separate occluder sprite is needed
  emissive.png        lamp mask at half resolution (64 px per unit): lamp lens in lit_1, a baked glow in lit_0 on the faces next to the lamp, alpha = intensity
  shadow.png          soft cast shadow at half resolution: key light and a dim sky, subject as holdout, shadow-catcher plane, alpha = strength
  ppu192-base.png / ppu192-overlay-NN.png   the one-machine 192 px test (brief section 14): identical scene at 192 px per world unit
  render-info.json    tool versions, rig and script hashes, parameters, projected anchor points, hashes of every written PNG

The model is a pure function of this script and the F004 palette (`tools/art-pipeline/palette/palette-v1.json`): no external asset, no add-on, no
random number (the rock apron uses fixed tables), no generated texture (the tileable material textures are procedural nodes; ComfyUI is not used).

Units: 1 world unit = 128 px of the base layer. Camera: rig-v3 isometric 2:1 (screen right = +x +y, away from the viewer = -x +y, the viewer stands at
+x -y). The drill points along -y (forward-left on screen), the tall rear stands at +y (right of the marker keep-out).
"""
import hashlib
import json
import math
import os
import sys
import time

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
sys.path.insert(0, os.path.join(REPO, "tools", "art-pipeline", "blender"))
import rig_common as rc  # noqa: E402

PROJECTION = "isometric-2-1"
PPU = 128.0
RES = (640, 512)               # px at PPU 128: 5.0 x 4.0 world units; the camera looks at the origin, so the origin projects to the centre
FRAMES = 14
SAMPLES = 256
SEED = 0
SHADOW_STRENGTH_CAP = 0.30     # brief section 5: multiply strength cap so floor_2 stays at Y 0.032 or more

PALETTE = {c["id"]: c["hex"] for g in json.load(open(os.path.join(REPO, "tools", "art-pipeline", "palette", "palette-v1.json"), encoding="utf-8"))["groups"] for c in g["colors"]}

RING_FILL_ENERGY = 90.0
RING_FILL_CONE_DEG = 38.0

# Neutral-cool dusk set (brief section 2). Directions are the rig-v3 camera-space directions; only colour and energy are retuned here.
LIGHTS = {
    "key": {"color": (0.93, 0.95, 0.98), "energy": 1.25, "angle": math.radians(2.5)},
    "fill": {"color": (0.70, 0.78, 1.00), "energy": 3.6, "angle": math.radians(12.0)},
    "rim": {"color": (0.80, 0.88, 1.00), "energy": 1.0, "angle": math.radians(4.0)},
}
WORLD = {"color": (0.48, 0.49, 0.50, 1.0), "strength": 0.85}

# The feed rail: from the mast head P0 down and forward (-y) to the bit guide P1; the carriage slides on it.
RAIL_P0 = Vector((0.10, 0.60, 0.86))
RAIL_P1 = Vector((0.10, -1.10, 0.36))
RAIL_DIR = (RAIL_P1 - RAIL_P0).normalized()
RAIL_LEN = (RAIL_P1 - RAIL_P0).length
TILT = math.atan2(-RAIL_DIR.z, -RAIL_DIR.y)           # rotation about x that turns local -y into the rail direction
# Carriage centre along the rail per frame: frame 0 is the lowered pose (reduced motion: drill at the vein), dwell 2, retract 5 (fast), feed 7 (slow).
S_MIN, S_MAX = 0.52, 1.00


def carriage_s(frame):
    if frame < 2:
        return S_MAX
    if frame < 7:
        t = (frame - 1) / 5.0                        # 0.2 .. 1.0 over frames 2..6
        return S_MAX - (S_MAX - S_MIN) * (t * t * (3 - 2 * t))
    t = (frame - 6) / 7.0                            # 1/7 .. 1.0 over frames 7..13
    return S_MIN + (S_MAX - S_MIN) * t


def lin(c8):
    c = c8 / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(cid, mul=1.0):
    h = PALETTE[cid].lstrip("#")
    return (lin(int(h[0:2], 16)) * mul, lin(int(h[2:4], 16)) * mul, lin(int(h[4:6], 16)) * mul, 1.0)


# ------------------------------------------------------------------------------------------------------------------ materials

def _nodes(m):
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    return nt, nt.nodes, nt.links


def _mix(nt, fac, a, b, data="RGBA"):
    n = nt.nodes.new("ShaderNodeMix")
    n.data_type = data
    if isinstance(fac, (int, float)):
        n.inputs[0].default_value = fac
    else:
        nt.links.new(fac, n.inputs[0])
    ia, ib = (6, 7) if data == "RGBA" else (2, 3)
    for sock, v in ((n.inputs[ia], a), (n.inputs[ib], b)):
        if isinstance(v, (tuple, list)):
            sock.default_value = v
        elif isinstance(v, (int, float)):
            sock.default_value = v
        else:
            nt.links.new(v, sock)
    return n.outputs[2 if data == "RGBA" else 0], n


def _ramp(nt, fac_socket, stops):
    r = nt.nodes.new("ShaderNodeValToRGB")
    r.color_ramp.elements[0].position = stops[0][0]
    r.color_ramp.elements[0].color = (stops[0][1],) * 3 + (1.0,)
    r.color_ramp.elements[1].position = stops[-1][0]
    r.color_ramp.elements[1].color = (stops[-1][1],) * 3 + (1.0,)
    for pos, val in stops[1:-1]:
        e = r.color_ramp.elements.new(pos)
        e.color = (val,) * 3 + (1.0,)
    nt.links.new(fac_socket, r.inputs["Fac"])
    return r.outputs["Color"]


def _noise(nt, scale, detail=3.0, rough=0.55, w=0.0):
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.noise_dimensions = "3D"
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    return n


_MATS = {}


def material(name, base, wear_to="steel_3", metallic=0.0, rough=0.55, wear=0.8, wear_rough=0.35, grain=0.0, ao_dark=0.55, bump=0.0, hueshift=0.0, base_mul=1.0, rough_var=0.14, cavity=0.0):
    """Stylised PBR: base colour from a palette id, three roughness bands by argument, curvature-driven edge wear (a Bevel node against the geometry normal),
    a crevice darkening by the AO node, and a faint low-contrast grain (kept under 1.1:1 at phone scale, brief section 4)."""
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    pb = nodes.new("ShaderNodeBsdfPrincipled")
    geo = nodes.new("ShaderNodeNewGeometry")
    dot = nodes.new("ShaderNodeVectorMath")
    dot.operation = "DOT_PRODUCT"
    links.new(geo.outputs["True Normal"], dot.inputs[0])
    links.new(geo.outputs["Normal"], dot.inputs[1])
    inv = nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    links.new(dot.outputs["Value"], inv.inputs[1])
    edge = _ramp(nt, inv.outputs["Value"], [(0.006, 0.0), (0.04, 1.0)])
    # chipped wear: edge mask broken up by noise so wear sits on some edges and not on others
    nz = _noise(nt, 18.0, 4.0, 0.6)
    chip = _ramp(nt, nz.outputs["Fac"], [(0.40, 0.0), (0.58, 1.0)])
    mul = nodes.new("ShaderNodeMath")
    mul.operation = "MULTIPLY"
    links.new(edge, mul.inputs[0])
    links.new(chip, mul.inputs[1])
    mul2 = nodes.new("ShaderNodeMath")
    mul2.operation = "MULTIPLY"
    mul2.inputs[1].default_value = wear
    links.new(mul.outputs["Value"], mul2.inputs[0])
    # grain and crevice
    gn = _noise(nt, 9.0, 5.0, 0.5)
    ao = nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.10
    ao.samples = 8
    g_col = _ramp(nt, gn.outputs["Fac"], [(0.0, 1.0 - grain), (1.0, 1.0)])
    bc = rgb(base, base_mul)
    base_col, _ = _mix(nt, g_col, (bc[0], bc[1], bc[2], 1.0), (bc[0] * 0.92, bc[1] * 0.94, bc[2] * 1.0, 1.0))
    ao_fac = _ramp(nt, ao.outputs["AO"], [(0.0, ao_dark), (1.0, 1.0)])
    if cavity:
        # panel seams and creases darker: a pointiness ramp (concave low), flat and convex surfaces untouched
        pn = _ramp(nt, geo.outputs["Pointiness"], [(0.38, 1.0 - cavity), (0.5, 1.0)])
        cm = nodes.new("ShaderNodeMath")
        cm.operation = "MULTIPLY"
        links.new(ao_fac, cm.inputs[0])
        links.new(pn, cm.inputs[1])
        ao_fac = cm.outputs["Value"]
    dark, _ = _mix(nt, ao_fac, (bc[0] * ao_dark, bc[1] * ao_dark, bc[2] * ao_dark, 1.0), base_col)
    final, _ = _mix(nt, mul2.outputs["Value"], dark, rgb(wear_to))
    links.new(final, pb.inputs["Base Color"])
    pb.inputs["Metallic"].default_value = metallic
    rr, _ = _mix(nt, mul2.outputs["Value"], rough, wear_rough, data="FLOAT")
    # small roughness variation from the grain noise (brief section 4: three bands, the variation stays small)
    rn = nodes.new("ShaderNodeMath")
    rn.operation = "SUBTRACT"
    rn.inputs[1].default_value = 0.5
    links.new(gn.outputs["Fac"], rn.inputs[0])
    rm = nodes.new("ShaderNodeMath")
    rm.operation = "MULTIPLY_ADD"
    rm.inputs[1].default_value = rough_var
    links.new(rn.outputs["Value"], rm.inputs[0])
    links.new(rr, rm.inputs[2])
    links.new(rm.outputs["Value"], pb.inputs["Roughness"])
    if bump:
        bn = nodes.new("ShaderNodeBump")
        bn.inputs["Strength"].default_value = bump
        bn.inputs["Distance"].default_value = 0.02
        links.new(gn.outputs["Fac"], bn.inputs["Height"])
        links.new(bn.outputs["Normal"], pb.inputs["Normal"])
    links.new(pb.outputs["BSDF"], out.inputs["Surface"])
    m["role"] = "body"
    _MATS[name] = m
    return m


def rock_material(name, base, fleck):
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    pb = nodes.new("ShaderNodeBsdfPrincipled")
    vo = nodes.new("ShaderNodeTexVoronoi")
    vo.inputs["Scale"].default_value = 11.0
    nz = _noise(nt, 6.0, 6.0, 0.6)
    chunk = _ramp(nt, vo.outputs["Distance"], [(0.0, 0.0), (0.55, 1.0)])
    b = rgb(base)
    c, _ = _mix(nt, nz.outputs["Fac"], (b[0] * 0.55, b[1] * 0.55, b[2] * 0.55, 1.0), (b[0], b[1], b[2], 1.0))
    # ore flecks: a small share of cells carry a lighter ore tone
    vo2 = nodes.new("ShaderNodeTexVoronoi")
    vo2.inputs["Scale"].default_value = 24.0
    vo2.feature = "F1"
    fl = _ramp(nt, vo2.outputs["Distance"], [(0.0, 1.0), (0.12, 0.0)])
    c, _ = _mix(nt, fl, c, rgb(fleck, 0.85))
    links.new(c, pb.inputs["Base Color"])
    pb.inputs["Roughness"].default_value = 0.88
    bn = nodes.new("ShaderNodeBump")
    bn.inputs["Strength"].default_value = 0.8
    bn.inputs["Distance"].default_value = 0.04
    links.new(chunk, bn.inputs["Height"])
    links.new(bn.outputs["Normal"], pb.inputs["Normal"])
    links.new(pb.outputs["BSDF"], out.inputs["Surface"])
    m["role"] = "body"
    _MATS[name] = m
    return m


def concrete_material(name, base, base_mul=1.0):
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    pb = nodes.new("ShaderNodeBsdfPrincipled")
    vo = nodes.new("ShaderNodeTexVoronoi")
    vo.inputs["Scale"].default_value = 60.0
    pits = _ramp(nt, vo.outputs["Distance"], [(0.0, 0.0), (0.10, 1.0)])
    nz = _noise(nt, 14.0, 6.0, 0.6)
    b = rgb(base, base_mul)
    c, _ = _mix(nt, nz.outputs["Fac"], (b[0] * 0.82, b[1] * 0.82, b[2] * 0.84, 1.0), (b[0] * 1.06, b[1] * 1.06, b[2] * 1.08, 1.0))
    c, _ = _mix(nt, pits, (b[0] * 0.55, b[1] * 0.55, b[2] * 0.58, 1.0), c)
    links.new(c, pb.inputs["Base Color"])
    pb.inputs["Roughness"].default_value = 0.92
    bn = nodes.new("ShaderNodeBump")
    bn.inputs["Strength"].default_value = 0.5
    bn.inputs["Distance"].default_value = 0.01
    links.new(pits, bn.inputs["Height"])
    links.new(bn.outputs["Normal"], pb.inputs["Normal"])
    links.new(pb.outputs["BSDF"], out.inputs["Surface"])
    m["role"] = "body"
    _MATS[name] = m
    return m


def glass_material(name, role):
    """Unlit lamp: dark glass in the beauty (the mask carries all the light, brief section 6.1). Name starts with `emit` so the mask pass finds it."""
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    pb = nodes.new("ShaderNodeBsdfPrincipled")
    pb.inputs["Base Color"].default_value = rgb("steel_1", 1.0)
    pb.inputs["Roughness"].default_value = 0.12
    pb.inputs["Metallic"].default_value = 0.35
    links.new(pb.outputs["BSDF"], out.inputs["Surface"])
    m["role"] = role
    _MATS[name] = m
    return m


def MAT():
    # The plate-indicator ring (a 138 px plate plus an 8 px band around screen +0.83 u right, +0.5 u above the pivot) needs every opaque body pixel at relative
    # luminance 0.119 or above (or 0.033 or below). The parts inside it are the light paints with a shallow cavity; everything outside it carries the deep
    # cavity darkening, the dark paints and the contact bands. The scene is not lifted: only the surround of the ring is (Art Director round 1).
    return {
        "paint": material("b-paint-steel", "steel_2", rough=0.55, metallic=0.1, grain=0.14, ao_dark=0.55, wear=1.0, cavity=0.5),
        "paint_dk": material("b-paint-steel-dark", "steel_1", rough=0.5, metallic=0.1, grain=0.12, ao_dark=0.5, wear=1.0, cavity=0.5),
        "paint_dkk": material("b-paint-steel-deep", "steel_1", rough=0.5, metallic=0.1, grain=0.12, ao_dark=0.5, wear=1.0, cavity=0.5, base_mul=0.55),
        "tread": material("b-tread-plate", "steel_3", rough=0.45, metallic=0.2, grain=0.10, ao_dark=0.9, wear=0.8, base_mul=1.05, wear_to="steel_3"),
        "kick": material("b-kick-plate", "steel_3", rough=0.6, metallic=0.1, grain=0.08, ao_dark=0.85, wear=0.8, base_mul=0.55, wear_to="steel_3"),
        "skid": material("b-skid-steel", "steel_1", rough=0.5, metallic=0.1, grain=0.10, ao_dark=0.85, wear=0.8, base_mul=1.4, wear_to="steel_2"),
        "paint_lt": material("b-paint-steel-light", "steel_3", rough=0.5, metallic=0.1, grain=0.10, ao_dark=0.88, wear=1.0, base_mul=0.68, wear_to="steel_3"),
        "cast": material("b-cast-iron", "steel_1", wear_to="steel_2", rough=0.78, metallic=0.2, wear=0.7, wear_rough=0.6, grain=0.2, ao_dark=0.5, bump=0.3, cavity=0.5),
        "bare": material("b-bare-steel", "steel_3", wear_to="steel_3", rough=0.32, metallic=0.85, wear=0.0, ao_dark=0.7),
        "copper": material("b-copper", "copper_1", wear_to="copper_2", rough=0.34, metallic=0.75, wear=0.9, wear_rough=0.25, grain=0.12, ao_dark=0.7),
        "oxide": material("b-copper-oxide-paint", "copper_1", wear_to="copper_2", rough=0.6, metallic=0.0, wear=0.9, grain=0.12, ao_dark=0.65),
        "dim": material("b-dim-void", "dim_0", wear_to="dim_1", rough=0.7, metallic=0.0, wear=0.4, ao_dark=0.8),
        "ink": material("b-ink-contact", "ink_1", wear_to="ink_1", rough=0.9, metallic=0.0, wear=0.0, ao_dark=1.0),
        "concrete": concrete_material("b-concrete", "steel_3", 0.68),
        "rock": rock_material("b-rock", "res_coal", "res_ore_1"),
        "rock_lt": rock_material("b-rock-light", "res_ore_0", "res_ore_1"),
        "lens": glass_material("emit-lamp-lens", "lens"),
        "lens_s": glass_material("emit-lamp-small", "lens"),
    }


# ------------------------------------------------------------------------------------------------------------------ geometry helpers

def _finish(bm, name, mat, col, layer, bevel, segments=2, parent=None, smooth=True):
    if bevel > 0:
        edges = [e for e in bm.edges]
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, offset_type="OFFSET", segments=segments, profile=0.5, affect="EDGES")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    ob.data.materials.append(mat)
    col.objects.link(ob)
    ob["layer"] = layer
    if parent is not None:
        ob.parent = parent
    return ob


class Builder:
    def __init__(self, col, layer, mats, parent=None):
        self.col, self.layer, self.m, self.parent = col, layer, mats, parent
        self.count = 0

    def box(self, name, c, size, mat, bevel=0.012, rot=None, segments=2):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]
            v.co.y *= size[1]
            v.co.z *= size[2]
        if rot:
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Euler(rot).to_matrix())
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=c)
        self.count += 1
        return _finish(bm, name, self.m[mat] if isinstance(mat, str) else mat, self.col, self.layer, bevel, segments, self.parent)

    def prism_x(self, name, pts_yz, x0, x1, mat, bevel=0.015):
        """Convex profile in (y, z) extruded along x from x0 to x1."""
        bm = bmesh.new()
        lo = [bm.verts.new((x0, y, z)) for y, z in pts_yz]
        hi = [bm.verts.new((x1, y, z)) for y, z in pts_yz]
        n = len(pts_yz)
        bm.faces.new(list(reversed(lo)))
        bm.faces.new(hi)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new([lo[i], lo[j], hi[j], hi[i]])
        self.count += 1
        return _finish(bm, name, self.m[mat], self.col, self.layer, bevel, 2, self.parent)

    def cyl(self, name, c, r, depth, axis, mat, bevel=0.01, verts=24, r2=None):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=verts, radius1=r, radius2=r if r2 is None else r2, depth=depth)
        if axis == "x":
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"))
        elif axis == "y":
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "X"))
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=c)
        self.count += 1
        return _finish(bm, name, self.m[mat], self.col, self.layer, bevel, 2, self.parent)

    def cyl_between(self, name, p0, p1, r, mat, bevel=0.008, verts=18):
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=verts, radius1=r, radius2=r, depth=d.length)
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=q.to_matrix())
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=tuple((p0 + p1) / 2))
        self.count += 1
        return _finish(bm, name, self.m[mat], self.col, self.layer, bevel, 2, self.parent)

    def bolts(self, prefix, pts, r, depth, axis, mat="bare", sign=1.0):
        for i, p in enumerate(pts):
            c = list(p)
            self.cyl("%s-%d" % (prefix, i), c, r, depth, axis, mat, bevel=0.004, verts=10)

    def rocks(self, prefix, table, mat):
        for i, (x, y, z, s, rx, rz) in enumerate(table):
            bm = bmesh.new()
            bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
            for v in bm.verts:           # a deterministic faceting: squash and a per-vertex dent from the vertex index
                k = 1.0 + 0.16 * math.sin(v.co.x * 7.3 + v.co.y * 5.1 + v.co.z * 3.7 + i)
                v.co.x *= s * k
                v.co.y *= s * 0.85 * k
                v.co.z *= s * 0.62 * k
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Euler((rx, 0, rz)).to_matrix())
            bmesh.ops.translate(bm, verts=bm.verts[:], vec=(x, y, z))
            self.count += 1
            _finish(bm, "%s-%d" % (prefix, i), self.m[mat], self.col, self.layer, 0.0, 1, self.parent)


# ------------------------------------------------------------------------------------------------------------------ the Miner

def hull_top(y):
    """Top of the wedge hull at plan position y: from z 0.34 at y -0.62 to 0.72 at y 0.84."""
    return 0.34 + (y + 0.62) / 1.46 * 0.34


def build_static(col, m):
    b = Builder(col, "base", m)
    # --- plinth: poured slab with a chamfered lip and a low kerb at the front (surroundings: loose rock apron and a kerb)
    b.box("plinth", (0.10, 0.06, 0.07), (1.34, 1.74, 0.14), "concrete", bevel=0.03, segments=3)
    b.box("kerb", (0.10, -0.86, 0.17), (1.30, 0.10, 0.06), "paint_dk", bevel=0.012)
    for i in range(6):
        b.cyl("kerb-bolt-%d" % i, (-0.40 + 0.26 * i, -0.915, 0.20), 0.016, 0.012, "y", "bare", bevel=0.003, verts=8)
    # a light tread plate along the +x wall (the walkway beside the hull): lifts the plate where the hull shades it, and separates hull from plate at the seam
    b.box("tread-plate", (0.675, 0.12, 0.147), (0.27, 1.50, 0.014), "tread", bevel=0.004)
    for i in range(7):
        b.box("tread-rib-%d" % i, (0.70, -0.55 + 0.2 * i, 0.157), (0.18, 0.02, 0.006), "paint_lt", bevel=0.002)
    # seams in the slab
    b.box("seam-a", (0.10, 0.24, 0.141), (1.30, 0.012, 0.004), "paint_lt", bevel=0.0)
    b.box("seam-b", (0.52, 0.06, 0.141), (0.012, 1.70, 0.004), "paint_lt", bevel=0.0)
    # --- ore vein and loose rock at the front (the bit bites into it)
    b.box("vein-mass", (0.10, -1.30, 0.16), (0.86, 0.46, 0.32), "rock", bevel=0.07, segments=3)
    b.box("vein-seam", (0.10, -1.065, 0.20), (0.50, 0.04, 0.10), "rock_lt", bevel=0.02)
    b.box("vein-cap", (0.10, -1.30, 0.335), (0.66, 0.34, 0.04), "rock_lt", bevel=0.015)         # a lighter top edge breaks the block against the plate noise
    for i, (fx, fy, fz, fsx, fsy, fsz, rx, ry, rz) in enumerate(((-0.20, -1.27, 0.40, 0.28, 0.20, 0.17, 0.12, 0.18, 0.55), (0.36, -1.37, 0.38, 0.25, 0.22, 0.15, -0.10, 0.14, -0.42),
                                                                (0.04, -1.46, 0.35, 0.22, 0.18, 0.13, 0.08, -0.12, 0.30))):
        b.box("vein-facet-%d" % i, (fx, fy, fz), (fsx, fsy, fsz), "rock", bevel=0.03, rot=(rx, ry, rz))
    b.rocks("rock", [(-0.22, -1.12, 0.16, 0.12, 0.2, 0.4), (0.46, -1.16, 0.15, 0.10, -0.3, 1.1), (0.58, -0.96, 0.19, 0.075, 0.1, 0.7),
                     (-0.34, -0.94, 0.19, 0.06, 0.4, 2.0), (0.26, -1.40, 0.18, 0.09, 0.0, 0.2), (-0.08, -1.46, 0.16, 0.08, 0.2, 1.7)], "rock")
    # --- skid rails under the hull
    for xs in (-0.28, 0.50):
        b.box("skid-front-%+.2f" % xs, (xs, -0.595, 0.205), (0.10, 0.25, 0.12), "paint_dkk", bevel=0.02)          # outside the indicator ring: deep shade
        b.box("skid-rear-%+.2f" % xs, (xs, 0.205, 0.205), (0.10, 1.27, 0.12), "skid", bevel=0.01)
    # --- hull: low wedge rising to the rear; profile in (y, z)
    hull = [(-0.62, 0.20), (0.84, 0.20), (0.84, 0.68), (-0.62, 0.36)]
    # two-tone paint break at y 0.02: the dark front half carries the contact and separation shading, the light rear half sits inside the indicator ring
    split = -0.46
    zs = hull_top(split)
    b.prism_x("hull-front", [(-0.62, 0.20), (split, 0.20), (split, zs), (-0.62, 0.36)], -0.34, 0.54, "paint_dkk", bevel=0.028)
    b.prism_x("hull-rear", [(split, 0.20), (0.84, 0.20), (0.84, 0.68), (split, zs)], -0.34, 0.54, "paint_lt", bevel=0.028)
    # top deck plates (raised panels) and the lit trim strip along the upper-left edge
    for i, (y0, y1) in enumerate(((-0.52, -0.12), (0.04, 0.34), (0.42, 0.76))):
        yc = (y0 + y1) / 2
        b.box("deck-plate-%d" % i, (0.10, yc, hull_top(yc) + 0.0025), (0.68, (y1 - y0), 0.004), "paint" if i == 0 else "paint_lt", bevel=0.001, rot=(math.atan2(0.34, 1.46), 0, 0))
    b.box("hull-trim", (-0.28, 0.1, hull_top(0.1) - 0.01), (0.05, 1.40, 0.04), "bare", bevel=0.01, rot=(math.atan2(0.34, 1.46), 0, 0))
    # front plate (-y face) with raised ribs and bolts; a front guard bumper
    b.box("bumper", (0.10, -0.68, 0.30), (0.96, 0.10, 0.17), "cast", bevel=0.02)
    for i in range(4):
        b.box("front-rib-%d" % i, (-0.20 + 0.20 * i, -0.645, 0.30), (0.04, 0.03, 0.20), "bare", bevel=0.006)
    b.bolts("bumper-bolt", [(-0.30 + 0.20 * i, -0.738, 0.36) for i in range(5)], 0.016, 0.014, "y")
    # +x wall (right, shadow side): louvre block toward the front, a service hatch, vertical ribs; the rear part stays flat for the indicator pad
    for k in range(5):
        b.box("louvre-%d" % k, (0.555, -0.46, 0.25 + 0.052 * k), (0.03, 0.28, 0.026), "bare", bevel=0.005)
    b.box("hatch", (0.552, 0.00, 0.38), (0.024, 0.22, 0.20), "paint_lt", bevel=0.01)
    b.box("hatch-handle", (0.568, 0.00, 0.40), (0.02, 0.10, 0.025), "bare", bevel=0.006)
    for i, yy in enumerate((-0.52, -0.22, 0.14)):
        b.box("wall-rib-%d" % i, (0.548, yy, 0.24 + (hull_top(yy) - 0.24) / 2 - 0.03), (0.02, 0.03, hull_top(yy) - 0.24 - 0.06), "bare", bevel=0.005)
    # the indicator pad: a clean light panel, kept free of detail
    b.box("indicator-pad", (0.548, 0.50, 0.42), (0.016, 0.44, 0.34), "paint_lt", bevel=0.006)
    # copper-oxide stencil bands on the bumper face (-y, visible) and a painted edge stripe along the +x wall foot
    for i in range(4):
        b.box("band-%d" % i, (-0.30 + 0.20 * i, -0.742, 0.31), (0.07, 0.012, 0.15), "oxide", bevel=0.003)
    # dark contact band at the hull foot where the hull meets the plate, on the front wall and the front third of the +x wall (both outside the indicator ring),
    # and a dark slide channel on the deck under the rail travel, so the carriage has something to rest over
    b.box("contact-front", (0.10, -0.636, 0.23), (0.92, 0.024, 0.06), "ink", bevel=0.003)
    b.box("rail-slot", (0.10, -0.36, hull_top(-0.36) + 0.027), (0.20, 0.46, 0.010), "ink", bevel=0.002, rot=(math.atan2(0.34, 1.46), 0, 0))
    b.box("engine-stripe", (0.607, 0.56, 0.80), (0.012, 0.40, 0.05), "oxide", bevel=0.003)
    # --- rear engine block and mast (the boom mast, 1.0 H): the tallest part, kept right of the marker keep-out
    b.box("engine", (0.40, 0.56, 0.80), (0.40, 0.46, 0.30), "paint_lt", bevel=0.026)
    b.box("engine-cap", (0.40, 0.56, 0.985), (0.44, 0.50, 0.05), "paint_lt", bevel=0.015)
    for k in range(4):
        b.box("engine-rib-%d" % k, (0.40, 0.322, 0.70 + 0.06 * k), (0.30, 0.02, 0.028), "paint_lt", bevel=0.004)
    b.box("mast", (0.10, 0.54, 0.74), (0.26, 0.20, 0.28), "paint_lt", bevel=0.024)
    b.box("mast-head", (0.12, 0.60, 0.91), (0.22, 0.24, 0.08), "paint_lt", bevel=0.018)
    b.cyl("rail-pin-a", (0.12 + 0.13, 0.60, 0.86), 0.045, 0.04, "x", "bare", bevel=0.006)
    b.cyl("rail-pin-b", (0.12 - 0.13, 0.60, 0.86), 0.045, 0.04, "x", "bare", bevel=0.006)
    b.bolts("mast-bolt", [(0.10 + 0.09 * i - 0.09, 0.435, 0.68 + 0.12 * (i % 2)) for i in range(3)], 0.014, 0.012, "y")
    # --- the feed rail: two parallel guide beams and cross ties, from the mast head to the bit guide
    mid = (RAIL_P0 + RAIL_P1) / 2
    b.box("rail-beam", (RAIL_P0.x, mid.y, mid.z), (0.20, RAIL_LEN, 0.10), "paint_lt", bevel=0.014, rot=(TILT, 0, 0))
    for xs in (-0.075, 0.075):          # raised guide strips on the beam (the carriage slides between them)
        off = Vector((xs, 0.0, 0.06)).copy()
        off.rotate(Euler((TILT, 0, 0)))
        b.box("rail-strip-%+.2f" % xs, (RAIL_P0.x + off.x, mid.y + off.y, mid.z + off.z), (0.045, RAIL_LEN, 0.035), "paint_lt", bevel=0.008, rot=(TILT, 0, 0))
    for i in range(6):
        p = RAIL_P0 + RAIL_DIR * (0.16 + 0.26 * i)
        b.box("rail-tie-%d" % i, (p.x, p.y, p.z + 0.02), (0.17, 0.035, 0.03), "paint_lt", bevel=0.008, rot=(TILT, 0, 0))
    # front bit guide and the support strut from the hull front
    b.box("bit-guide", (RAIL_P1.x, RAIL_P1.y - 0.02, RAIL_P1.z - 0.03), (0.26, 0.12, 0.20), "cast", bevel=0.02, rot=(TILT, 0, 0))
    b.cyl("bit-guide-ring", (RAIL_P1.x, RAIL_P1.y - 0.09, RAIL_P1.z - 0.06), 0.085, 0.03, "y", "bare", bevel=0.008, verts=20)
    b.box("strut", (0.10, -0.48, 0.55), (0.10, 0.07, 0.40), "paint_dk", bevel=0.01, rot=(0.20, 0, 0))
    # feed cylinder (copper) from the hull deck up to the rail
    p_lo, p_hi = Vector((0.10, -0.02, hull_top(-0.02) + 0.03)), RAIL_P0 + RAIL_DIR * 0.80
    b.cyl_between("feed-cylinder", p_lo, p_lo + (p_hi - p_lo) * 0.62, 0.055, "copper")
    b.cyl_between("feed-rod", p_lo + (p_hi - p_lo) * 0.60, p_hi, 0.028, "bare", bevel=0.004, verts=12)
    b.cyl("feed-clevis", tuple(p_lo), 0.07, 0.17, "x", "cast", bevel=0.01, verts=14)
    # --- lamps on bracket arms (static, unlit in the beauty)
    # work lamp: a post bolted to the hull deck, a housing with a hood and a glass lens facing the vein (-y); it stands left of the plate-indicator ring
    b.box("lamp-post", (0.30, -0.28, 0.56), (0.075, 0.075, 0.28), "cast", bevel=0.01)
    b.box("lamp-brace", (0.30, -0.28, 0.50), (0.04, 0.16, 0.04), "cast", bevel=0.006, rot=(0.6, 0, 0))
    b.box("lamp-foot", (0.30, -0.28, 0.43), (0.14, 0.14, 0.035), "cast", bevel=0.006)
    b.box("lamp-housing", (0.30, -0.30, 0.76), (0.22, 0.14, 0.17), "paint", bevel=0.02)
    b.box("lamp-hood", (0.30, -0.32, 0.86), (0.26, 0.19, 0.03), "paint_dk", bevel=0.008)
    b.box("lamp-lens", (0.30, -0.375, 0.76), (0.16, 0.02, 0.11), "lens", bevel=0.006)
    # small low lamp on the front bumper
    b.box("lamp2-bracket", (0.58, -0.70, 0.44), (0.05, 0.05, 0.10), "paint_dk", bevel=0.006)
    b.box("lamp2-housing", (0.58, -0.76, 0.50), (0.10, 0.08, 0.08), "cast", bevel=0.012)
    b.box("lamp2-lens", (0.58, -0.805, 0.50), (0.07, 0.014, 0.05), "lens_s", bevel=0.004)
    return b.count


def build_moving(col, m):
    """The carriage assembly in the rail frame: local -y points along the rail toward the bit; origin on the rail axis at the carriage centre."""
    empty = bpy.data.objects.new("carriage", None)
    col.objects.link(empty)
    empty.rotation_mode = "XYZ"
    empty.rotation_euler = (TILT, 0, 0)
    empty["layer"] = "moving"
    b = Builder(col, "moving", m, parent=empty)
    b.box("carriage-body", (0, 0, 0.09), (0.26, 0.30, 0.18), "paint", bevel=0.022)
    b.box("carriage-slide-l", (-0.12, 0, -0.02), (0.05, 0.34, 0.06), "cast", bevel=0.01)
    b.box("carriage-slide-r", (0.12, 0, -0.02), (0.05, 0.34, 0.06), "cast", bevel=0.01)
    b.cyl("motor", (0, 0.20, 0.13), 0.115, 0.28, "y", "copper", bevel=0.012, verts=22)
    b.cyl("motor-cap", (0, 0.35, 0.13), 0.095, 0.04, "y", "bare", bevel=0.008, verts=22)
    for k in range(4):
        b.cyl("motor-band-%d" % k, (0, 0.12 + 0.07 * k, 0.13), 0.122, 0.012, "y", "cast", bevel=0.003, verts=22)
    b.box("hose-block", (0.10, -0.04, 0.22), (0.06, 0.10, 0.07), "paint_dk", bevel=0.008)
    b.cyl("chuck", (0, -0.22, 0.09), 0.085, 0.14, "y", "cast", bevel=0.01, verts=18)
    b.cyl("chuck-collar", (0, -0.30, 0.09), 0.10, 0.03, "y", "bare", bevel=0.006, verts=18)
    b.bolts("carriage-bolt", [(-0.09, -0.12, 0.185), (0.09, -0.12, 0.185), (-0.09, 0.12, 0.185), (0.09, 0.12, 0.185)], 0.014, 0.012, "z")
    # drill steel and a cross bit on a spinner empty (the bit spins about the rail axis; a cross repeats every 90 degrees, the loop turns it 180)
    spinner = bpy.data.objects.new("spinner", None)
    col.objects.link(spinner)
    spinner.parent = empty
    spinner.location = (0, -0.40, 0.09)
    spinner["layer"] = "moving"
    b.parent = spinner
    b.cyl("drill-steel", (0, -0.06, 0), 0.036, 0.34, "y", "bare", bevel=0.006, verts=14)
    b.box("bit-cross-a", (0, -0.30, 0), (0.17, 0.11, 0.030), "cast", bevel=0.006)
    b.box("bit-cross-b", (0, -0.30, 0), (0.030, 0.11, 0.17), "cast", bevel=0.006)
    b.cyl("bit-tip", (0, -0.38, 0), 0.050, 0.08, "y", "copper", bevel=0.008, verts=8, r2=0.012)
    spin = spinner
    return empty, spin


# ------------------------------------------------------------------------------------------------------------------ pass machinery

def args():
    a = rc.args_after_dashes()
    o = {"out": "raw", "threads": None, "samples": SAMPLES, "seed": SEED, "only": "base,overlay,emissive,shadow", "ppu192": False, "agx": False, "hide": ""}
    i = 0
    while i < len(a):
        k = a[i]
        if k == "--set-ppu192":
            o["ppu192"] = True
            i += 1
        elif k == "--agx":
            o["agx"] = True
            i += 1
        elif k in ("--out", "--threads", "--samples", "--seed", "--only", "--hide") and i + 1 < len(a):
            o[k[2:]] = a[i + 1]
            i += 2
        else:
            raise SystemExit("miner_render.py: unknown or incomplete option " + k)
    o["samples"], o["seed"] = int(o["samples"]), int(o["seed"])
    o["only"] = o["only"].split(",")
    return o


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        h.update(f.read())
    return h.hexdigest()


def holdout_mat():
    m = bpy.data.materials.new("pass-holdout")
    nt, nodes, links = _nodes(m)
    h = nodes.new("ShaderNodeHoldout")
    out = nodes.new("ShaderNodeOutputMaterial")
    links.new(h.outputs["Holdout"], out.inputs["Surface"])
    return m


def glow_mat(lamp_pos_list, radius=0.5):
    """The mask pass material of the lit side: emission in lit_0 that falls off with the distance to the nearest lamp and with the cosine to its direction
    (a baked glow limited to `radius` world units around each lamp, no bloom). Alpha = the same intensity."""
    m = bpy.data.materials.new("pass-glow")
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    geo = nodes.new("ShaderNodeNewGeometry")
    best = None
    for i, pos in enumerate(lamp_pos_list):
        sub = nodes.new("ShaderNodeVectorMath")
        sub.operation = "SUBTRACT"
        sub.inputs[0].default_value = tuple(pos)
        links.new(geo.outputs["Position"], sub.inputs[1])
        dist = nodes.new("ShaderNodeVectorMath")
        dist.operation = "LENGTH"
        links.new(sub.outputs["Vector"], dist.inputs[0])
        nrm = nodes.new("ShaderNodeVectorMath")
        nrm.operation = "NORMALIZE"
        links.new(sub.outputs["Vector"], nrm.inputs[0])
        cosv = nodes.new("ShaderNodeVectorMath")
        cosv.operation = "DOT_PRODUCT"
        links.new(nrm.outputs["Vector"], cosv.inputs[0])
        links.new(geo.outputs["Normal"], cosv.inputs[1])
        cl = nodes.new("ShaderNodeMath")
        cl.operation = "MAXIMUM"
        cl.inputs[1].default_value = 0.0
        links.new(cosv.outputs["Value"], cl.inputs[0])
        d = nodes.new("ShaderNodeMath")
        d.operation = "DIVIDE"
        d.inputs[1].default_value = radius
        links.new(dist.outputs["Value"], d.inputs[0])
        one = nodes.new("ShaderNodeMath")
        one.operation = "SUBTRACT"
        one.inputs[0].default_value = 1.0
        links.new(d.outputs["Value"], one.inputs[1])
        c2 = nodes.new("ShaderNodeMath")
        c2.operation = "MAXIMUM"
        c2.inputs[1].default_value = 0.0
        links.new(one.outputs["Value"], c2.inputs[0])
        sq = nodes.new("ShaderNodeMath")
        sq.operation = "POWER"
        sq.inputs[1].default_value = 2.0
        links.new(c2.outputs["Value"], sq.inputs[0])
        k = nodes.new("ShaderNodeMath")
        k.operation = "MULTIPLY"
        links.new(sq.outputs["Value"], k.inputs[0])
        sr = nodes.new("ShaderNodeMath")
        sr.operation = "SQRT"
        links.new(cl.outputs["Value"], sr.inputs[0])
        links.new(sr.outputs["Value"], k.inputs[1])
        if best is None:
            best = k.outputs["Value"]
        else:
            mx = nodes.new("ShaderNodeMath")
            mx.operation = "MAXIMUM"
            links.new(best, mx.inputs[0])
            links.new(k.outputs["Value"], mx.inputs[1])
            best = mx.outputs["Value"]
    cap = nodes.new("ShaderNodeMath")
    cap.operation = "MULTIPLY"
    cap.inputs[1].default_value = 0.65              # the glow never exceeds 0.65 of lit_0 (the lens core is lit_1)
    links.new(best, cap.inputs[0])
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = rgb("lit_0")
    transp = nodes.new("ShaderNodeBsdfTransparent")
    mix = nodes.new("ShaderNodeMixShader")
    links.new(cap.outputs["Value"], mix.inputs["Fac"])
    links.new(transp.outputs["BSDF"], mix.inputs[1])
    links.new(em.outputs["Emission"], mix.inputs[2])
    links.new(mix.outputs["Shader"], out.inputs["Surface"])
    return m


def lens_emit_mat():
    m = bpy.data.materials.new("pass-lens")
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = rgb("lit_1")
    links.new(em.outputs["Emission"], out.inputs["Surface"])
    return m


def white_alpha_mat():
    m = bpy.data.materials.new("pass-white")
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    e = nodes.new("ShaderNodeEmission")
    e.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    links.new(e.outputs["Emission"], out.inputs["Surface"])
    return m


def swap(objs, picker):
    saved = []
    for ob in objs:
        saved.append((ob, list(ob.data.materials)))
        for i, mt in enumerate(list(ob.data.materials)):
            ob.data.materials[i] = picker(mt)
    return saved


def restore(saved):
    for ob, mats in saved:
        for i, mt in enumerate(mats):
            ob.data.materials[i] = mt


def main():
    opts = args()
    scene = bpy.context.scene
    bad = rc.check_rig_v3(scene)
    if bad:
        raise SystemExit("miner_render.py: rig violates the contract:\n  " + "\n  ".join(bad))
    rig_path = bpy.data.filepath
    cam = scene.objects[rc.CAMERAS[PROJECTION]["name"]]
    scene.camera = cam
    lights = {}
    for p in rc.CAMERAS:
        for role in rc.DUSK:
            ob = scene.objects[rc.dusk_name(role, p)]
            ob.hide_render = p != PROJECTION
            if p == PROJECTION:
                lights[role] = ob
    for role, ob in lights.items():           # neutral-cool retune (brief section 2): same directions, no warm hue
        ob.data.color = LIGHTS[role]["color"]
        ob.data.energy = LIGHTS[role]["energy"]
        ob.data.angle = LIGHTS[role]["angle"]
    bg = scene.world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = WORLD["color"]
    bg.inputs["Strength"].default_value = WORLD["strength"]
    scene.cycles.samples = opts["samples"]
    scene.cycles.sample_clamp_indirect = 3.0      # noise control without a denoiser: clamp fireflies from indirect bounces, filter glossy, no caustics
    scene.cycles.blur_glossy = 1.0
    scene.cycles.caustics_reflective = False
    scene.cycles.caustics_refractive = False
    scene.cycles.seed = opts["seed"]
    scene.view_settings.view_transform = "AgX" if opts["agx"] else "Standard"      # AgX only for the recorded one-asset comparison (brief section 6.3)
    scene.render.dither_intensity = 0.0
    if opts["threads"]:
        scene.render.threads_mode = "FIXED"
        scene.render.threads = int(opts["threads"])
    out_dir = os.path.abspath(opts["out"])
    os.makedirs(out_dir, exist_ok=True)

    col = bpy.data.collections.new("miner")
    scene.collection.children.link(col)
    mats = MAT()
    n_static = build_static(col, mats)
    carriage, spin_parts = build_moving(col, mats)
    # A bounce card: a large diffuse floor tone below the plinth that the camera never sees (visible_camera off). It stands in for the deck the machine sits on,
    # so concave corners receive floor-bounced light as they do in the game; it is hidden in the emissive and shadow passes.
    bpy.ops.mesh.primitive_plane_add(size=24.0, location=(0.0, 0.0, -0.01))
    bounce = bpy.context.object
    bounce.name = "bounce-card"
    bounce.visible_camera = False
    bm_ = bpy.data.materials.new("bounce-floor")
    nt_, nodes_, links_ = _nodes(bm_)
    out_ = nodes_.new("ShaderNodeOutputMaterial")
    df_ = nodes_.new("ShaderNodeBsdfDiffuse")
    df_.inputs["Color"].default_value = rgb("plate_1")
    links_.new(df_.outputs["BSDF"], out_.inputs["Surface"])
    bounce.data.materials.append(bm_)
    # A local fill: a narrow cool spot aimed at the deck between the mast and the engine, where the key is blocked and the indicator ring needs light. It is a
    # surround fix, not a scene lift: the cone ends before the front hull, the rail and the rocks. Hidden in the emissive, shadow and mask passes.
    sp = bpy.data.lights.new("ring-fill", "SPOT")
    sp.color = (0.80, 0.85, 1.0)
    sp.energy = RING_FILL_ENERGY
    sp.spot_size = math.radians(RING_FILL_CONE_DEG)
    sp.spot_blend = 0.6
    sp.shadow_soft_size = 0.25
    ringfill = bpy.data.objects.new("ring-fill", sp)
    col.objects.link(ringfill)
    ringfill.location = (1.3, -0.5, 1.7)
    ringfill.rotation_euler = (Vector((0.38, 0.36, 0.55)) - Vector(ringfill.location)).to_track_quat("-Z", "Y").to_euler()
    base_objs = [o for o in col.objects if o.type == "MESH" and o.get("layer") == "base"]
    moving_objs = [o for o in col.objects if o.type == "MESH" and o.get("layer") == "moving"]
    holdout = holdout_mat()
    for o in list(base_objs):          # development aid: hide parts by name prefix (never used for the committed layers)
        if opts["hide"] and o.name.startswith(tuple(opts["hide"].split(","))):
            base_objs.remove(o)
            o.hide_render = True
    bpy.context.view_layer.update()
    tris = {"base": sum(len(o.data.polygons) for o in base_objs), "moving": sum(len(o.data.polygons) for o in moving_objs)}

    def set_res(ppu_px, canvas_ppu=PPU):
        scene.render.resolution_x = int(RES[0] * ppu_px / PPU)
        scene.render.resolution_y = int(RES[1] * ppu_px / PPU)
        cam.data.ortho_scale = RES[0] / PPU          # the same 5.0 world units across at every resolution

    def pose(frame, spin_deg=0.0):
        s = carriage_s(frame)
        carriage.location = RAIL_P0 + RAIL_DIR * (s * RAIL_LEN)
        spin_parts.rotation_euler = (0.0, math.radians(180.0 * frame / FRAMES), 0.0)
        bpy.context.view_layer.update()

    def render(path):
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        return {"file": os.path.basename(path), "sha256": sha256(path)}

    outputs = []
    t0 = time.perf_counter()
    tool = opts["only"]
    anchors = {}
    # projected anchor points for provenance (render px of the 640 x 512 base render)
    from bpy_extras.object_utils import world_to_camera_view
    set_res(PPU)
    for name, p in (("origin", Vector((0, 0, 0))), ("lamp", Vector((0.30, -0.385, 0.76))), ("lamp2", Vector((0.58, -0.805, 0.50))),
                    ("mastHead", RAIL_P0), ("bitGuide", RAIL_P1)):
        v = world_to_camera_view(scene, cam, p)
        anchors[name] = [round(v.x * scene.render.resolution_x, 3), round((1.0 - v.y) * scene.render.resolution_y, 3)]

    def beauty(prefix, ppu_px, do_base=True, do_overlay=True):
        set_res(ppu_px)
        res = []
        for o in moving_objs:
            o.hide_render = True
        for o in base_objs:
            o.hide_render = False
            o.is_holdout = False
        if do_base:
            res.append(render(os.path.join(out_dir, prefix + "base.png")))
        if do_overlay:
            for o in moving_objs:
                o.hide_render = False
            for o in base_objs:
                o.is_holdout = True
            for f in range(FRAMES):
                pose(f)
                res.append(render(os.path.join(out_dir, "%soverlay-%02d.png" % (prefix, f))))
            for o in base_objs:
                o.is_holdout = False
        return res

    if "base" in tool or "overlay" in tool:
        outputs += beauty("", PPU, "base" in tool, "overlay" in tool)
    if opts["ppu192"]:
        outputs += beauty("ppu192-", 192.0)

    if "emissive" in tool:
        set_res(PPU / 2.0)
        bounce.hide_render = True
        ringfill.hide_render = True
        for o in moving_objs:
            o.hide_render = True
        lamp_pos = [Vector((0.30, -0.385, 0.76)), Vector((0.58, -0.805, 0.50))]
        glow, lens, white = glow_mat(lamp_pos), lens_emit_mat(), None
        # lens in lit_1; the lamp's own housing parts neither glow nor receive the glow (holdout); every other face takes the baked falloff
        lamp_parts = [o for o in base_objs if o.name.startswith("lamp") and o.data.materials[0].get("role") != "lens"]
        saved = swap([o for o in base_objs if o not in lamp_parts], lambda mt: lens if mt.get("role") == "lens" else glow)
        saved += swap(lamp_parts, lambda mt: holdout)
        sky = scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value
        scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.0
        for ob in lights.values():
            ob.hide_render = True
        scene.cycles.transparent_max_bounces = 256     # the mask is a stack of transparent glow surfaces: past the default 8 a ray ends as opaque black
        outputs.append(render(os.path.join(out_dir, "emissive.png")))
        restore(saved)
        scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = sky
        for ob in lights.values():
            ob.hide_render = False

    if "mask" in tool:
        ringfill.hide_render = True
        # Hull / plate id mask for the seam-separation check: hull parts red, plate parts (plinth, kerb, seams, tread) blue (green is the reserved capture key), everything else (rocks, vein) opaque black.
        set_res(PPU)
        bounce.hide_render = True
        for o in moving_objs:
            o.hide_render = True
        def flat_mat(nm, colour):
            mm = bpy.data.materials.new(nm)
            nt2, nodes2, links2 = _nodes(mm)
            o2 = nodes2.new("ShaderNodeOutputMaterial")
            e2 = nodes2.new("ShaderNodeEmission")
            e2.inputs["Color"].default_value = colour
            links2.new(e2.outputs["Emission"], o2.inputs["Surface"])
            return mm
        m_hull, m_plate, m_other = flat_mat("mask-hull", (1, 0, 0, 1)), flat_mat("mask-plate", (0, 0, 1, 1)), flat_mat("mask-other", (0, 0, 0, 1))
        saved_m = []
        for ob in base_objs:
            if ob.name.startswith(("plinth", "kerb", "seam", "tread")):
                pick = m_plate
            elif ob.name.startswith(("rock", "vein")):
                pick = m_other
            else:
                pick = m_hull
            saved_m.append((ob, list(ob.data.materials)))
            for i in range(len(ob.data.materials)):
                ob.data.materials[i] = pick
        scene.cycles.samples = 16
        outputs.append(render(os.path.join(out_dir, "mask.png")))
        restore(saved_m)
        scene.cycles.samples = opts["samples"]
        for o in moving_objs:
            o.hide_render = False

    if "shadow" in tool:
        set_res(PPU / 2.0)
        bounce.hide_render = True
        ringfill.hide_render = True
        for o in moving_objs:
            o.hide_render = False
        pose(0)
        ground = None
        bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0.0, 0.0, 0.0))
        ground = bpy.context.object
        ground.name = "shadow-catcher"
        ground.is_shadow_catcher = True
        for o in base_objs + moving_objs:
            o.is_holdout = True
        for role, ob in lights.items():
            ob.hide_render = role != "key"
        lights["key"].data.angle = math.radians(5.0)          # a soft penumbra
        bg.inputs["Strength"].default_value = 0.6
        bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
        outputs.append(render(os.path.join(out_dir, "shadow.png")))

    seconds = round(time.perf_counter() - t0, 3)
    info = {
        "tools": {"blender": {"version": bpy.app.version_string, "hash": bpy.app.build_hash.decode(), "addons": []}},
        "parameters": {
            "rigVersion": rc.RIG_V3_VERSION, "rigFile": os.path.basename(rig_path), "rigSha256": sha256(rig_path),
            "renderScript": "art-source/f007/prototype/B/miner/miner_render.py", "renderScriptSha256": sha256(os.path.abspath(__file__)),
            "projection": PROJECTION, "engine": "CYCLES/CPU", "seed": opts["seed"], "samples": opts["samples"], "denoiser": False, "adaptiveSampling": False,
            "viewTransform": "AgX" if opts["agx"] else "Standard", "ppu": PPU, "renderPx": list(RES), "frames": FRAMES, "threads": opts["threads"] or "auto",
            "lights": {k: {"color": list(v["color"]), "energy": v["energy"], "angleDeg": round(math.degrees(v["angle"]), 2)} for k, v in LIGHTS.items()},
            "world": {"color": list(WORLD["color"]), "strength": WORLD["strength"]},
            "rail": {"p0": list(RAIL_P0), "p1": list(RAIL_P1), "sMin": S_MIN, "sMax": S_MAX},
            "triangles": tris, "parts": {"base": len(base_objs), "moving": len(moving_objs)}, "anchorsRenderPx": anchors,
        },
        "renderSeconds": seconds, "outputs": outputs,
    }
    with open(os.path.join(out_dir, "render-info.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    print("RENDER-OK", out_dir, "%.1fs" % seconds)


main()
