"""F007 direction C, T626: the real-time Miner mesh (stage 0), built procedurally in Blender 5.2.1 and handed to `tools/art-pipeline/blender/export_mesh.py`.

The model is Direction B's Miner (`art-source/f007/prototype/B/miner/miner_render.py`, brief C section 7: same silhouette type, proportions and part layout), adapted
only for real time: no bevel stack and no bolts (a one-segment bevel on the main masses instead, whose strip faces carry the worn-edge swatch), 10-sided cylinders, three
rock facets instead of an icosphere scatter, no vertex colours. Adaptations, all for the budget and the ramp shader (brief C sections 3 and 7):

  * triangle budget: the machine stays under 3,000 triangles (brief section 3);
  * ramp UV layout: `uv_albedo` (UV0) points every face at one swatch of the 8 x 4 swatch atlas (base swatch, or the worn-edge swatch on a bevel strip);
    `uv_ramp` (UV1) carries the ramp row of the face's material (steel, copper, concrete, cast iron, glass). One texture, one material, one draw;
  * emissive mask: the same atlas layout, white on the glass swatch only (the lamp lenses);
  * footprint blob: a soft ellipse sprite of the footprint plus a margin, written next to the mesh (never part of the silhouette IoU input).

Pure function of this script and the F004 palette (`tools/art-pipeline/palette/palette-v1.json`): no external asset, no add-on, no random number, no generated texture.
Coordinates are Direction B's (x right-down, y right-up on the 2:1 ground, z up, 1 Blender unit = 1 world unit; the drill points along -y). The model is moved so that the
footprint centre of the whole subject lies at x = y = 0 and the lowest point at z = 0 (mesh-export pivot check).

Nodes (exported as empties, identity scale; positions are the frame 0 / lowered pose): `RailStart`, `RailEnd` (the feed rail, mast head to bit guide), `SpinnerPivot` (the bit
axis), `LampWork` (the work lamp lens), `IndicatorAnchor`. Meshes: `Body` (static), `Carriage` (slides along the rail), `Spinner` (rotates about the rail axis).
"""
import hashlib
import json
import math
import os
import struct
import zlib

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
PALETTE = {c["id"]: c["hex"] for g in json.load(open(os.path.join(REPO, "tools", "art-pipeline", "palette", "palette-v1.json"), encoding="utf-8"))["groups"] for c in g["colors"]}

ASSET = "f007-c-miner"
SWATCH_COLS, SWATCH_ROWS, SWATCH_PX = 8, 4, 16
RAMP_ROWS = ("steel", "copper", "concrete", "castiron", "glass")
# Ramp texture: 4 columns (shade, mid, light, sheen) per row; RGB = value multiplier per band (brief C section 3 step ratios), A = rim weight of the row.
# Steel: even steps about 1.3:1. Copper: steep light-to-mid step about 1.6:1 plus a sheen window that is brighter than its light band (the light band sits at 0.84 so that the
# sheen can reach 1.0), warm-dark shade. Concrete: compressed, about 1.12:1.
# Cast iron: dark and narrow, about 1.15:1, strongest rim. Glass: even steps.
RAMP = {
    "steel": ((0.59, 0.61, 0.66), (0.77, 0.79, 0.84), (1.00, 1.00, 1.00), (1.00, 1.00, 1.00), 0.50),
    "copper": ((0.40, 0.34, 0.34), (0.54, 0.52, 0.52), (0.86, 0.84, 0.82), (1.00, 0.97, 0.90), 0.65),
    "concrete": ((0.80, 0.82, 0.86), (0.89, 0.90, 0.92), (1.00, 1.00, 1.00), (1.00, 1.00, 1.00), 0.25),
    "castiron": ((0.76, 0.78, 0.84), (0.87, 0.88, 0.92), (1.00, 1.00, 1.00), (1.00, 1.00, 1.00), 1.00),
    "glass": ((0.60, 0.62, 0.68), (0.80, 0.82, 0.86), (1.00, 1.00, 1.00), (1.00, 1.00, 1.00), 0.50),
}

# material name -> (ramp row, base palette id, linear multiplier, worn-edge palette id, worn multiplier)
MATERIALS = {
    "paint": ("steel", "steel_2", 1.0, "steel_3", 1.0),
    "paint_dk": ("steel", "steel_1", 1.0, "steel_2", 1.0),
    "paint_dkk": ("steel", "steel_1", 0.55, "steel_1", 1.0),
    "paint_lt": ("steel", "steel_3", 0.68, "steel_3", 1.0),
    "bare": ("steel", "steel_3", 1.0, "steel_3", 1.0),
    "copper": ("copper", "copper_1", 1.0, "copper_2", 1.0),
    "oxide": ("copper", "copper_1", 0.8, "copper_2", 0.9),
    "concrete": ("concrete", "steel_3", 0.68, "steel_3", 0.85),
    "rock": ("concrete", "res_coal", 1.0, "res_ore_1", 0.7),
    "rock_lt": ("concrete", "res_ore_0", 1.0, "res_ore_1", 1.0),
    "cast": ("castiron", "steel_1", 1.0, "steel_2", 1.0),
    "ink": ("castiron", "ink_1", 1.0, "ink_1", 1.0),
    "lens": ("glass", "dim_0", 1.0, "dim_0", 1.0),
}
SWATCH_ORDER = list(MATERIALS)           # swatch of material i: base at 2 i, worn edge at 2 i + 1
EMISSIVE_SWATCHES = {"lens"}             # the emissive mask is white on these materials' swatches

# The feed rail of B's Miner (mast head P0 to bit guide P1) and the carriage poses (B carriage_s: frame 0 is the lowered pose S_MAX, reduced motion).
RAIL_P0 = Vector((0.10, 0.60, 0.86))
RAIL_P1 = Vector((0.10, -1.10, 0.36))
RAIL_DIR = (RAIL_P1 - RAIL_P0).normalized()
RAIL_LEN = (RAIL_P1 - RAIL_P0).length
TILT = math.atan2(-RAIL_DIR.z, -RAIL_DIR.y)
S_MIN, S_MAX = 0.52, 1.00
MAX_TRIANGLES = 3000


def lin(c8):
    c = c8 / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def srgb8(v):
    v = max(0.0, min(1.0, v))
    return int(round(255.0 * (v * 12.92 if v <= 0.0031308 else 1.055 * v ** (1 / 2.4) - 0.055)))


def palette_linear(cid, mul):
    h = PALETTE[cid].lstrip("#")
    return tuple(lin(int(h[i:i + 2], 16)) * mul for i in (0, 2, 4))


def swatch_uv(index):
    col, row = index % SWATCH_COLS, index // SWATCH_COLS
    return ((col + 0.5) / SWATCH_COLS, (row + 0.5) / SWATCH_ROWS)


def ramp_uv(row_name):
    return ((RAMP_ROWS.index(row_name) + 0.5) / len(RAMP_ROWS), 0.5)


# ------------------------------------------------------------------------------------------------------------------ geometry

class Parts:
    def __init__(self, group):
        self.group = group
        self.objects = []
        self.tris = 0

    def _finish(self, bm, name, mat, bevel, bevel_segments=1):
        row = MATERIALS[mat][0]
        index = SWATCH_ORDER.index(mat)
        worn_faces = set()
        if bevel > 0:
            res = bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, offset_type="OFFSET", segments=bevel_segments, profile=0.5, affect="EDGES")
            worn_faces = set(res["faces"])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        uv0 = bm.loops.layers.uv.new("uv_albedo")
        uv1 = bm.loops.layers.uv.new("uv_ramp")
        for face in bm.faces:
            base_uv = swatch_uv(2 * index + (1 if face in worn_faces else 0))
            for loop in face.loops:
                loop[uv0].uv = base_uv
                loop[uv1].uv = ramp_uv(row)
        self.tris += sum(len(f.verts) - 2 for f in bm.faces)
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        for p in me.polygons:
            p.use_smooth = False
        me.materials.append(bpy.data.materials["c-miner-toon"])
        ob = bpy.data.objects.new(self.group + "-" + name, me)
        bpy.context.scene.collection.objects.link(ob)
        self.objects.append(ob)
        return ob

    def box(self, name, c, size, mat, bevel=0.0, rot=None):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]
            v.co.y *= size[1]
            v.co.z *= size[2]
        if rot:
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Euler(rot).to_matrix())
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=c)
        return self._finish(bm, name, mat, bevel)

    def prism_x(self, name, pts_yz, x0, x1, mat, bevel=0.0):
        bm = bmesh.new()
        lo = [bm.verts.new((x0, y, z)) for y, z in pts_yz]
        hi = [bm.verts.new((x1, y, z)) for y, z in pts_yz]
        n = len(pts_yz)
        bm.faces.new(list(reversed(lo)))
        bm.faces.new(hi)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new([lo[i], lo[j], hi[j], hi[i]])
        return self._finish(bm, name, mat, bevel)

    def cyl(self, name, c, r, depth, axis, mat, verts=10, r2=None):
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=verts, radius1=r, radius2=r if r2 is None else r2, depth=depth)
        if axis == "x":
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"))
        elif axis == "y":
            bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "X"))
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=c)
        return self._finish(bm, name, mat, 0.0)

    def cyl_between(self, name, p0, p1, r, mat, verts=10):
        p0, p1 = Vector(p0), Vector(p1)
        d = p1 - p0
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=verts, radius1=r, radius2=r, depth=d.length)
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bmesh.ops.rotate(bm, verts=bm.verts[:], cent=(0, 0, 0), matrix=q.to_matrix())
        bmesh.ops.translate(bm, verts=bm.verts[:], vec=tuple((p0 + p1) / 2))
        return self._finish(bm, name, mat, 0.0)


def hull_top(y):
    return 0.34 + (y + 0.62) / 1.46 * 0.34


def build_static(p):
    B = 0.022      # one-segment bevel offset of the main masses; the strip faces take the worn-edge swatch
    p.box("plinth", (0.10, 0.06, 0.07), (1.34, 1.74, 0.14), "concrete", bevel=0.03)
    p.box("kerb", (0.10, -0.86, 0.17), (1.30, 0.10, 0.06), "paint_dk")
    p.box("tread-plate", (0.675, 0.12, 0.147), (0.27, 1.50, 0.014), "paint_lt")
    p.box("seam-a", (0.10, 0.24, 0.141), (1.30, 0.012, 0.004), "paint_lt")
    # ore vein and loose rock at the front (the bit bites into it): chunky facets, a lighter cap breaks the block against the plate
    p.box("vein-mass", (0.10, -1.30, 0.16), (0.86, 0.46, 0.32), "rock", bevel=0.05)
    p.box("vein-seam", (0.10, -1.065, 0.20), (0.50, 0.04, 0.10), "rock_lt")
    p.box("vein-cap", (0.10, -1.30, 0.335), (0.66, 0.34, 0.04), "rock_lt")
    for i, (fx, fy, fz, fsx, fsy, fsz, rx, ry, rz) in enumerate(((-0.20, -1.27, 0.40, 0.28, 0.20, 0.17, 0.12, 0.18, 0.55), (0.36, -1.37, 0.38, 0.25, 0.22, 0.15, -0.10, 0.14, -0.42),
                                                                (0.04, -1.46, 0.35, 0.22, 0.18, 0.13, 0.08, -0.12, 0.30))):
        p.box("vein-facet-%d" % i, (fx, fy, fz), (fsx, fsy, fsz), "rock", rot=(rx, ry, rz))
    for i, (x, y, z, s) in enumerate(((-0.22, -1.12, 0.16, 0.20), (0.46, -1.16, 0.15, 0.18), (0.58, -0.96, 0.19, 0.13))):
        p.box("rock-%d" % i, (x, y, z), (s, s * 0.85, s * 0.62), "rock", rot=(0.2 * i, 0.3, 0.4 + i))
    # skid rails under the hull
    for xs in (-0.28, 0.50):
        p.box("skid-front-%+.2f" % xs, (xs, -0.595, 0.205), (0.10, 0.25, 0.12), "paint_dkk")
        p.box("skid-rear-%+.2f" % xs, (xs, 0.205, 0.205), (0.10, 1.27, 0.12), "paint_dk")
    # hull: low wedge rising to the rear, two-tone paint break
    split = -0.46
    zs = hull_top(split)
    p.prism_x("hull-front", [(-0.62, 0.20), (split, 0.20), (split, zs), (-0.62, 0.36)], -0.34, 0.54, "paint_dkk", bevel=B)
    p.prism_x("hull-rear", [(split, 0.20), (0.84, 0.20), (0.84, 0.68), (split, zs)], -0.34, 0.54, "paint_lt", bevel=B)
    for i, (y0, y1) in enumerate(((-0.52, -0.12), (0.04, 0.34), (0.42, 0.76))):
        yc = (y0 + y1) / 2
        p.box("deck-plate-%d" % i, (0.10, yc, hull_top(yc) + 0.0025), (0.68, (y1 - y0), 0.004), "paint" if i == 0 else "paint_lt", rot=(math.atan2(0.34, 1.46), 0, 0))
    p.box("hull-trim", (-0.28, 0.1, hull_top(0.1) - 0.01), (0.05, 1.40, 0.04), "bare", rot=(math.atan2(0.34, 1.46), 0, 0))
    p.box("bumper", (0.10, -0.68, 0.30), (0.96, 0.10, 0.17), "cast", bevel=0.02)
    for i in range(4):
        p.box("front-rib-%d" % i, (-0.20 + 0.20 * i, -0.645, 0.30), (0.04, 0.03, 0.20), "bare")
    for k in range(3):
        p.box("louvre-%d" % k, (0.555, -0.46, 0.27 + 0.08 * k), (0.03, 0.28, 0.034), "bare")
    p.box("hatch", (0.552, 0.00, 0.38), (0.024, 0.22, 0.20), "paint_lt")
    p.box("indicator-pad", (0.548, 0.50, 0.42), (0.016, 0.44, 0.34), "paint_lt")
    for i in range(4):
        p.box("band-%d" % i, (-0.30 + 0.20 * i, -0.742, 0.31), (0.07, 0.012, 0.15), "oxide")
    p.box("contact-front", (0.10, -0.636, 0.23), (0.92, 0.024, 0.06), "ink")
    p.box("rail-slot", (0.10, -0.36, hull_top(-0.36) + 0.027), (0.20, 0.46, 0.010), "ink", rot=(math.atan2(0.34, 1.46), 0, 0))
    # rear engine block and mast (the tallest part, 1.0 H)
    p.box("engine", (0.40, 0.56, 0.80), (0.40, 0.46, 0.30), "paint_lt", bevel=B)
    p.box("engine-cap", (0.40, 0.56, 0.985), (0.44, 0.50, 0.05), "paint_lt")
    for k in range(2):
        p.box("engine-rib-%d" % k, (0.40, 0.322, 0.72 + 0.12 * k), (0.30, 0.02, 0.04), "paint_lt")
    p.box("mast", (0.10, 0.54, 0.74), (0.26, 0.20, 0.28), "paint_lt", bevel=B)
    p.box("mast-head", (0.12, 0.60, 0.91), (0.22, 0.24, 0.08), "paint_lt")
    p.cyl("rail-pin-a", (0.25, 0.60, 0.86), 0.045, 0.04, "x", "bare")
    p.cyl("rail-pin-b", (-0.01, 0.60, 0.86), 0.045, 0.04, "x", "bare")
    # the feed rail: a beam, two guide strips, three cross ties, the bit guide and the support strut
    mid = (RAIL_P0 + RAIL_P1) / 2
    p.box("rail-beam", (RAIL_P0.x, mid.y, mid.z), (0.20, RAIL_LEN, 0.10), "paint_lt", rot=(TILT, 0, 0))
    for xs in (-0.075, 0.075):
        off = Vector((xs, 0.0, 0.06))
        off.rotate(Euler((TILT, 0, 0)))
        p.box("rail-strip-%+.2f" % xs, (RAIL_P0.x + off.x, mid.y + off.y, mid.z + off.z), (0.045, RAIL_LEN, 0.035), "paint_lt", rot=(TILT, 0, 0))
    for i in range(3):
        q = RAIL_P0 + RAIL_DIR * (0.30 + 0.55 * i)
        p.box("rail-tie-%d" % i, (q.x, q.y, q.z + 0.02), (0.17, 0.035, 0.03), "paint_lt", rot=(TILT, 0, 0))
    p.box("bit-guide", (RAIL_P1.x, RAIL_P1.y - 0.02, RAIL_P1.z - 0.03), (0.26, 0.12, 0.20), "cast", bevel=0.02, rot=(TILT, 0, 0))
    p.cyl("bit-guide-ring", (RAIL_P1.x, RAIL_P1.y - 0.09, RAIL_P1.z - 0.06), 0.085, 0.03, "y", "bare", verts=12)
    p.box("strut", (0.10, -0.48, 0.55), (0.10, 0.07, 0.40), "paint_dk", rot=(0.20, 0, 0))
    p_lo, p_hi = Vector((0.10, -0.02, hull_top(-0.02) + 0.03)), RAIL_P0 + RAIL_DIR * 0.80
    p.cyl_between("feed-cylinder", p_lo, p_lo + (p_hi - p_lo) * 0.62, 0.055, "copper", verts=10)
    p.cyl_between("feed-rod", p_lo + (p_hi - p_lo) * 0.60, p_hi, 0.028, "bare", verts=8)
    p.cyl("feed-clevis", tuple(p_lo), 0.07, 0.17, "x", "cast", verts=10)
    # lamps (static): the work lamp on a post with a hood and a glass lens facing the vein, and a small low lamp on the bumper
    p.box("lamp-post", (0.30, -0.28, 0.56), (0.075, 0.075, 0.28), "cast")
    p.box("lamp-foot", (0.30, -0.28, 0.43), (0.14, 0.14, 0.035), "cast")
    p.box("lamp-housing", (0.30, -0.30, 0.76), (0.22, 0.14, 0.17), "paint", bevel=0.015)
    p.box("lamp-hood", (0.30, -0.32, 0.86), (0.26, 0.19, 0.03), "paint_dk")
    p.box("lamp-lens", (0.30, -0.375, 0.76), (0.16, 0.02, 0.11), "lens")
    p.box("lamp2-bracket", (0.58, -0.70, 0.44), (0.05, 0.05, 0.10), "paint_dk")
    p.box("lamp2-housing", (0.58, -0.76, 0.50), (0.10, 0.08, 0.08), "cast")
    p.box("lamp2-lens", (0.58, -0.805, 0.50), (0.07, 0.014, 0.05), "lens")


def build_carriage(p):
    """The carriage assembly in the rail frame (local -y along the rail toward the bit), built at the origin; the caller places it at the lowered pose."""
    p.box("carriage-body", (0, 0, 0.09), (0.26, 0.30, 0.18), "paint", bevel=0.018)
    p.box("carriage-slide-l", (-0.12, 0, -0.02), (0.05, 0.34, 0.06), "cast")
    p.box("carriage-slide-r", (0.12, 0, -0.02), (0.05, 0.34, 0.06), "cast")
    p.cyl("motor", (0, 0.20, 0.13), 0.115, 0.28, "y", "copper", verts=12)
    p.cyl("motor-cap", (0, 0.35, 0.13), 0.095, 0.04, "y", "bare", verts=12)
    p.box("hose-block", (0.10, -0.04, 0.22), (0.06, 0.10, 0.07), "paint_dk")
    p.cyl("chuck", (0, -0.22, 0.09), 0.085, 0.14, "y", "cast", verts=10)
    p.cyl("chuck-collar", (0, -0.30, 0.09), 0.10, 0.03, "y", "bare", verts=10)


def build_spinner(p):
    """Drill steel and a cross bit, built about the spinner axis at the origin (the bit axis is local y)."""
    p.cyl("drill-steel", (0, -0.06, 0), 0.036, 0.34, "y", "bare", verts=8)
    p.box("bit-cross-a", (0, -0.30, 0), (0.17, 0.11, 0.030), "cast")
    p.box("bit-cross-b", (0, -0.30, 0), (0.030, 0.11, 0.17), "cast")
    p.cyl("bit-tip", (0, -0.38, 0), 0.050, 0.08, "y", "copper", verts=8, r2=0.012)


def join(parts, name):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in parts.objects:
        ob.select_set(True)
    bpy.context.view_layer.objects.active = parts.objects[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob


def empty(name, location):
    ob = bpy.data.objects.new(name, None)
    ob.empty_display_type = "PLAIN_AXES"
    ob.empty_display_size = 0.05
    ob.location = location
    bpy.context.scene.collection.objects.link(ob)
    return ob


def build(scene, params):
    """export_mesh.py hook: builds the subject and returns the objects to export (three meshes and the node empties)."""
    mat = bpy.data.materials.new("c-miner-toon")
    mat.use_nodes = True

    static = Parts("static")
    build_static(static)
    body = join(static, "Body")

    # carriage assembly: built in the rail frame, rotated by TILT about x and placed at the lowered pose (S_MAX); the spinner is built about its own axis
    car = Parts("carriage")
    build_carriage(car)
    carriage = join(car, "Carriage")
    spin = Parts("spinner")
    build_spinner(spin)
    spinner = join(spin, "Spinner")
    rest = RAIL_P0 + RAIL_DIR * (S_MAX * RAIL_LEN)
    place = Matrix.Translation(rest) @ Euler((TILT, 0, 0)).to_matrix().to_4x4()
    carriage.data.transform(place)
    spinner_pivot_local = Vector((0, -0.40, 0.09))
    spinner.data.transform(place @ Matrix.Translation(spinner_pivot_local))
    spinner_pivot = place @ spinner_pivot_local
    nodes = {
        "RailStart": RAIL_P0.copy(),
        "RailEnd": RAIL_P1.copy(),
        "SpinnerPivot": spinner_pivot.copy(),
        "LampWork": Vector((0.30, -0.375, 0.76)),
        "IndicatorAnchor": Vector((0.548, 0.50, 0.42)),
    }

    # footprint centre of the three meshes at x = y = 0, lowest point at z = 0
    lo = [1e9] * 3
    hi = [-1e9] * 3
    for ob in (body, carriage, spinner):
        for v in ob.data.vertices:
            for i in range(3):
                lo[i] = min(lo[i], v.co[i])
                hi[i] = max(hi[i], v.co[i])
    shift = Vector((-(lo[0] + hi[0]) / 2.0, -(lo[1] + hi[1]) / 2.0, -lo[2]))
    for ob in (body, carriage, spinner):
        ob.data.transform(Matrix.Translation(shift))
    empties = [empty(name, pos + shift) for name, pos in nodes.items()]
    tris = static.tris + car.tris + spin.tris
    if tris > MAX_TRIANGLES:
        raise SystemExit("miner_mesh_build.py: %d triangles exceed the budget of %d" % (tris, MAX_TRIANGLES))
    scene["c_miner_info"] = json.dumps({
        "shift": list(shift), "triangles": tris, "boundsMin": [lo[i] + shift[i] for i in range(3)], "boundsMax": [hi[i] + shift[i] for i in range(3)],
        "nodes": {name: list(pos + shift) for name, pos in nodes.items()},
        "rail": {"start": list(RAIL_P0 + shift), "end": list(RAIL_P1 + shift), "sMin": S_MIN, "sMax": S_MAX, "length": RAIL_LEN},
    })
    return [body, carriage, spinner] + empties


# ------------------------------------------------------------------------------------------------------------------ textures (pure Python PNG)

def _png(width, height, rows):
    raw = b"".join(b"\x00" + bytes(row) for row in rows)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")


def _swatch_rows(colour_of):
    w, h = SWATCH_COLS * SWATCH_PX, SWATCH_ROWS * SWATCH_PX
    rows = []
    for y in range(h):
        v_row = SWATCH_ROWS - 1 - (y // SWATCH_PX)        # image row 0 is the top: v = 1
        row = bytearray()
        for x in range(w):
            index = v_row * SWATCH_COLS + (x // SWATCH_PX)
            row += bytes(colour_of(index))
        rows.append(row)
    return w, h, rows


def write_albedo(path):
    def colour(index):
        if index >= 2 * len(SWATCH_ORDER):
            return (0, 0, 0, 255)
        _row, base, mul, wear, wmul = MATERIALS[SWATCH_ORDER[index // 2]]
        rgb = palette_linear(wear, wmul) if index % 2 else palette_linear(base, mul)
        return tuple(srgb8(c) for c in rgb) + (255,)

    w, h, rows = _swatch_rows(colour)
    open(path, "wb").write(_png(w, h, rows))


def write_emissive(path):
    def colour(index):
        on = index < 2 * len(SWATCH_ORDER) and SWATCH_ORDER[index // 2] in EMISSIVE_SWATCHES
        return (255, 255, 255, 255) if on else (0, 0, 0, 255)

    w, h, rows = _swatch_rows(colour)
    open(path, "wb").write(_png(w, h, rows))


def write_ramp(path):
    """4 x 5 linear texture: shade, mid, light, sheen per row (image row 0 is the top, v = 1, so the last ramp row comes first)."""
    rows = []
    for name in reversed(RAMP_ROWS):
        shade, mid, light, sheen, rim = RAMP[name]
        row = bytearray()
        for band in (shade, mid, light, sheen):
            row += bytes([int(round(255 * band[0])), int(round(255 * band[1])), int(round(255 * band[2])), int(round(255 * rim))])
        rows.append(row)
    open(path, "wb").write(_png(4, len(RAMP_ROWS), rows))


def write_blob(path, half_x, half_y, px_per_unit=48):
    """The contact-shadow blob (brief C section 4): a soft ellipse in the 2:1 floor plane, dark cool tint, smoothstep falloff, alpha capped at 0.7."""
    w = int(math.ceil(half_x * 2 * px_per_unit)) // 2 * 2
    h = int(math.ceil(half_y * 2 * px_per_unit)) // 2 * 2
    rows = []
    for y in range(h):
        row = bytearray()
        for x in range(w):
            dx = (x + 0.5 - w / 2.0) / (w / 2.0)
            dy = (y + 0.5 - h / 2.0) / (h / 2.0)
            f = max(0.0, min(1.0, 1.0 - math.sqrt(dx * dx + dy * dy)))
            a = f * f * (3 - 2 * f) * 0.7
            row += bytes([26, 31, 46, int(round(255 * a))])
        rows.append(row)
    open(path, "wb").write(_png(w, h, rows))
    return w, h


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        h.update(f.read())
    return h.hexdigest()


def post_export(params, out_dir, subject):
    """export_mesh.py hook after the GLB: the FBX Unity imports, the swatch textures, the ramp, the blob and the node data. Returns the output records."""
    info = json.loads(bpy.context.scene["c_miner_info"])
    outputs = []
    fbx = os.path.join(out_dir, params["assetId"] + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             axis_forward="-Z", axis_up="Y", object_types={"MESH", "EMPTY"}, use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             path_mode="STRIP", embed_textures=False, bake_anim=False)
    outputs.append(fbx)
    for suffix, writer in ((".albedo.png", write_albedo), (".emissive.png", write_emissive)):
        path = os.path.join(out_dir, params["assetId"] + suffix)
        writer(path)
        outputs.append(path)
    ramp = os.path.join(out_dir, "f007-c-ramp.png")
    write_ramp(ramp)
    outputs.append(ramp)
    lo, hi = info["boundsMin"], info["boundsMax"]
    margin = float(params.get("blobMargin", 0.35))
    blob = os.path.join(out_dir, params["assetId"] + ".blob.png")
    size = write_blob(blob, (hi[0] - lo[0]) / 2 + margin, (hi[1] - lo[1]) / 2 * 0.5 + margin * 0.5)
    outputs.append(blob)
    info["blobPx"] = list(size)
    info["swatches"] = {"columns": SWATCH_COLS, "rows": SWATCH_ROWS, "px": SWATCH_PX, "order": SWATCH_ORDER}
    info["rampRows"] = list(RAMP_ROWS)
    info["ramp"] = {name: {"shade": RAMP[name][0], "mid": RAMP[name][1], "light": RAMP[name][2], "sheen": RAMP[name][3], "rim": RAMP[name][4]} for name in RAMP_ROWS}
    nodes_path = os.path.join(out_dir, params["assetId"] + ".nodes.json")
    with open(nodes_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    outputs.append(nodes_path)
    return [{"path": os.path.basename(p), "sha256": sha256(p)} for p in outputs]
