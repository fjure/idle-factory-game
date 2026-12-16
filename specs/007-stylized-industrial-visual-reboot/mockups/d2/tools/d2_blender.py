"""F007 D2 "Industrial Diorama Refinement": procedural Blender design concepts.

Builds concept machines (Miner, Smelter, Press, Assembler: stages 0-3, finish tiers 0-3), the Depot (fill EMPTY/LOW/
HIGH/FULL) and the factory site in 3D, and renders them with one camera language:
  - orthographic, 30 degrees elevation, rows horizontal on screen (the game's projection: cell height = cell width/2),
  - machines turned 45 degrees on their bays (the game's diagonal machine view),
  - toon shading: diffuse -> 4 constant ramp bands x base colour, as the game's F007CToon ramp shader does,
  - warm key light from screen-left, cool ambient fill, at most 4 real point lamps; all other light pools are
    emissive decals (the "baked pool sprite" technique),
  - machines cast no shadows (the game has blob shadows only); environment casts baked shadows, because the
    environment would ship as pre-rendered sprites.
This is a CONCEPT render, not a Unity render. Deterministic: no random numbers, no network, no generated textures.

Run headless from the repository root:
  blender -b --factory-startup -P <this> -- <mode> <out_dir>
  mode: tiles   one image per machine/stage/tier/fill state on a transparent background (+ tris.json)
        scenes  early, mid, full and card factory views at phone resolution (+ <scene>-layout.json)
        oldtiles  the current game FBX models with the same camera and light, for the old-vs-new sheet
"""
import json
import math
import os
import sys

import bmesh
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Euler, Matrix, Vector

ARGV = sys.argv[sys.argv.index("--") + 1:]
MODE, OUT = ARGV[0], ARGV[1]
REPO = os.getcwd()
os.makedirs(OUT, exist_ok=True)


def srgb(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c) + (1.0,)


# ------------------------------------------------------------------ palette (Art Director bands, D-concept.md)
PAL = {
    "glass_sky": "#8a7aa0",
    "concrete": "#a39486", "concrete_hi": "#b8a898", "concrete_dk": "#7b6f66", "concrete_pit": "#6a6058",
    "steel": "#8d98a8", "steel_hi": "#c3cad6", "steel_dk": "#3e4656", "steel_xdk": "#2a303c",
    "iron": "#4a4a50", "teal": "#2f8a88", "teal_dk": "#1f6466", "teal_enamel": "#1b7477",
    "primer": "#7f8b86", "copper": "#c27a4a", "copper_dk": "#8a5234", "copper_hi": "#e0a070",
    "brass": "#c9a44e", "brick": "#9a5a44", "brick_dk": "#6e3e30", "hazard": "#bfa25a",
    "rubber": "#26262c", "glass": "#4d5a6c", "wood": "#9a7454", "ore": "#8a5a3c", "rock": "#6a5e5a",
    "line": "#d8c27a", "white_line": "#d6d0c4", "gravel": "#857a70", "cladding": "#5d6b74",
    "robot": "#c9824e", "roof": "#76706a", "tarp": "#5a6e80", "tarp_hi": "#7489a0", "epoxy": "#5b736f",
    "epoxy_dk": "#4a5f5c", "press_blue": "#56728f", "press_blue_dk": "#435c78", "cream": "#bfb4a0",
    "teal_primer": "#73888a", "blue_primer": "#7e8894", "cream_primer": "#9a958c", "iron_primer": "#66666c",
}
EMIT = {"warmglass": ("#c98a5a", 0.9), "glow": ("#ff8a3c", 1.5), "lamp": ("#ffd9a0", 4.0), "hot": ("#ff7a2a", 2.2), "screen": ("#5fd0c8", 1.6),
        "beacon": ("#ffb020", 3.0), "lens": ("#fff0d0", 3.0)}
MATS = {}


def toon(name, hexcol):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0.40, 0.42, 0.52, 1)
    e[1].position, e[1].color = 0.10, (0.62, 0.62, 0.70, 1)
    x = e.new(0.32)
    x.color = (0.86, 0.84, 0.84, 1)
    x = e.new(0.62)
    x.color = (1.06, 1.0, 0.92, 1)
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs[0].default_value = 1.0
    mul.inputs[6].default_value = srgb(hexcol)
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(diff.outputs[0], s2r.inputs[0])
    nt.links.new(s2r.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], mul.inputs[7])
    nt.links.new(mul.outputs[2], em.inputs[0])
    nt.links.new(em.outputs[0], out.inputs[0])
    return m


def emissive(name, hexcol, strength):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs[0].default_value = srgb(hexcol)
    em.inputs[1].default_value = strength
    nt.nodes.remove(nt.nodes["Principled BSDF"])
    nt.links.new(em.outputs[0], nt.nodes["Material Output"].inputs[0])
    return m


def decal(name, hexcol, strength, alpha, dark=False):
    """Radial decal: light pool (additive look) or blob shadow. Transparent, no shadow."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.surface_render_method = "BLENDED"
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    gr = nt.nodes.new("ShaderNodeTexGradient")
    gr.gradient_type = "SPHERICAL"
    pw = nt.nodes.new("ShaderNodeMath")
    pw.operation = "POWER"
    pw.inputs[1].default_value = 1.6
    mu = nt.nodes.new("ShaderNodeMath")
    mu.operation = "MULTIPLY"
    mu.inputs[1].default_value = alpha
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs[0].default_value = srgb(hexcol)
    em.inputs[1].default_value = 0.0 if dark else strength
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(tc.outputs["Object"], gr.inputs[0])
    nt.links.new(gr.outputs[1], pw.inputs[0])
    nt.links.new(pw.outputs[0], mu.inputs[0])
    nt.links.new(mu.outputs[0], mix.inputs[0])
    nt.links.new(tr.outputs[0], mix.inputs[1])
    nt.links.new(em.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    return m


def M(key):
    if key not in MATS:
        if key in EMIT:
            MATS[key] = emissive(key, *EMIT[key])
        elif key == "pool":
            MATS[key] = decal("pool", "#ffb070", 1.0, 0.30)
        elif key == "blob":
            MATS[key] = decal("blob", "#000000", 0, 0.55, dark=True)
        else:
            MATS[key] = toon(key, PAL[key])
    return MATS[key]


# ------------------------------------------------------------------ geometry helpers
class Kit:
    """Collects the parts of one model under one empty; counts triangles."""

    def __init__(self, name, cast_shadow=True, env=False):
        self.root = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(self.root)
        self.cast = cast_shadow
        self.env = env
        self.parts = []

    def _obj(self, bm, mat, loc, rot=(0, 0, 0)):
        me = bpy.data.meshes.new("m")
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new("p", me)
        ob.data.materials.append(M(mat))
        ob.location = loc
        ob.rotation_euler = rot
        ob.parent = self.root
        ob.visible_shadow = self.cast
        bpy.context.scene.collection.objects.link(ob)
        self.parts.append(ob)
        return ob

    def box(self, sx, sy, sz, x, y, z, mat, rz=0.0, bevel=0.015, rx=0.0, ry=0.0):
        """Box with its base at z (centre in x, y)."""
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
        bmesh.ops.translate(bm, vec=(0, 0, sz / 2), verts=bm.verts)
        b = min(bevel, sx / 3, sy / 3, sz / 3)
        if b > 0.002:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=b, segments=1, affect="EDGES", profile=0.5)
        return self._obj(bm, mat, (x, y, z), (rx, ry, rz))

    def cyl(self, r, h, x, y, z, mat, seg=12, axis="Z", r2=None, rz=0.0):
        """Cylinder (or cone with r2) starting at (x, y, z) and extending along +axis."""
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
        bmesh.ops.translate(bm, vec=(0, 0, h / 2), verts=bm.verts)
        rot = {"Z": (0, 0, rz), "X": (0, math.pi / 2, rz), "Y": (-math.pi / 2, 0, rz)}[axis]
        return self._obj(bm, mat, (x, y, z), rot)

    def beam(self, p1, p2, t, mat, seg=0):
        """Square (seg=0) or round beam between two points."""
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        bm = bmesh.new()
        if seg:
            bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=t / 2, radius2=t / 2, depth=d.length)
        else:
            bmesh.ops.create_cube(bm, size=1.0)
            bmesh.ops.scale(bm, vec=(t, t, d.length), verts=bm.verts)
        q = d.to_track_quat("Z", "Y")
        return self._obj(bm, mat, (p1 + p2) / 2, q.to_euler())

    def wheel(self, r, w, x, y, z, mat, hub_mat, spokes=6, axis="X", rim=0.05):
        """Spoked wheel (sheave or flywheel) with its axle along axis, centred on (x, y, z)."""
        off = {"X": Vector((w / 2, 0, 0)), "Y": Vector((0, w / 2, 0))}[axis]
        c = Vector((x, y, z))
        p = c - off
        self.cyl(r, w, p.x, p.y, p.z, mat, seg=16, axis=axis)
        self.cyl(r - rim, w * 1.2, p.x - (0.1 * w if axis == "X" else 0), p.y - (0.1 * w if axis == "Y" else 0),
                 p.z, "steel_xdk", seg=16, axis=axis)
        for k in range(spokes):
            a = 2 * math.pi * k / spokes
            if axis == "X":
                q = c + Vector((0, math.cos(a), math.sin(a))) * (r - rim)
            else:
                q = c + Vector((math.cos(a), 0, math.sin(a))) * (r - rim)
            self.beam(c, q, w * 0.5, mat)
        self.cyl(r * 0.18, w * 1.4, p.x - (0.2 * w if axis == "X" else 0), p.y - (0.2 * w if axis == "Y" else 0),
                 p.z, hub_mat, seg=8, axis=axis)

    def railing(self, pts, h=0.32, mat="hazard"):
        for a, b in zip(pts, pts[1:]):
            a, b = Vector(a), Vector(b)
            self.beam(a + Vector((0, 0, h)), b + Vector((0, 0, h)), 0.025, mat)
            self.beam(a + Vector((0, 0, h * 0.5)), b + Vector((0, 0, h * 0.5)), 0.018, mat)
            n = max(1, int((b - a).length / 0.3))
            for k in range(n + 1):
                q = a + (b - a) * (k / n)
                self.beam(q, q + Vector((0, 0, h)), 0.022, mat)

    def lattice(self, base, top, h, z0, mat, levels=4, xbrace=True, t=0.035):
        """Four-legged tapering lattice tower; base/top are half-widths."""
        corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        for sx, sy in corners:
            self.beam((sx * base, sy * base, z0), (sx * top, sy * top, z0 + h), t * 1.3, mat)
        for i in range(levels + 1):
            f = i / levels
            w = base + (top - base) * f
            z = z0 + h * f
            ring = [(sx * w, sy * w, z) for sx, sy in corners]
            for a, b in zip(ring, ring[1:] + ring[:1]):
                self.beam(a, b, t, mat)
            if xbrace and i < levels:
                w2 = base + (top - base) * (i + 1) / levels
                z2 = z0 + h * (i + 1) / levels
                for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
                    self.beam((ax * w, ay * w, z), (bx * w2, by * w2, z2), t * 0.7, mat)

    def blob(self, rx, ry, alpha=1.0):
        bm = bmesh.new()
        bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
        ob = self._obj(bm, "blob", (0, 0, 0.004))
        ob.scale = (rx, ry, 1)
        ob.visible_shadow = False
        return ob

    def tris(self):
        n = 0
        for ob in self.parts:
            if ob.data.materials[0].name in ("blob", "pool"):
                continue
            me = ob.data
            me.calc_loop_triangles()
            n += len(me.loop_triangles)
        return n


def paint(kind, tier):
    """Family colour, modulated by the finish tier: 0 primer, 1 paint, 2-3 enamel (darker, richer)."""
    return {"miner": ("teal_primer", "teal", "teal_enamel", "teal_enamel"),
            "smelter": ("iron_primer", "steel_dk", "steel_xdk", "steel_xdk"),
            "press": ("blue_primer", "press_blue", "press_blue_dk", "press_blue_dk"),
            "assembler": ("cream_primer", "cream", "cream", "cream")}[kind][tier]


def trim(tier):
    return {0: "steel", 1: "hazard", 2: "brass", 3: "brass"}[tier]


MSCALE = 1.15     # machine scale on the 2 m bay


def plinth(k, tier, w=1.62, d=1.62):
    """Machine foundation: tier 0-1 raw concrete with steel nosing, tier 2+ clad plinth with kick plates, tier 3 stone."""
    k.box(w, d, 0.10, 0, 0, 0, "concrete_hi" if tier < 3 else "concrete", bevel=0.03)
    k.box(w + 0.02, 0.03, 0.04, 0, -d / 2, 0.07, "steel_hi" if tier < 2 else "brass", bevel=0)
    k.box(0.03, d + 0.02, 0.04, -w / 2, 0, 0.07, "steel_hi" if tier < 2 else "brass", bevel=0)
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.cyl(0.025, 0.05, sx * (w / 2 - 0.08), sy * (d / 2 - 0.08), 0.10, "steel_dk", seg=6)
    if tier == 1:                                                       # painted hazard nosing
        for i in range(7):
            k.box(0.10, 0.012, 0.05, -w / 2 + 0.15 + i * 0.22, -d / 2 - 0.004, 0.025, "hazard", bevel=0)
    if tier >= 2:                                                       # clad plinth faces, brass corner caps
        for i in range(8):
            k.box(0.18, 0.012, 0.07, -w / 2 + 0.12 + i * 0.2, -d / 2 - 0.006, 0.015, "teal_dk", bevel=0)
            k.box(0.012, 0.18, 0.07, -w / 2 - 0.006, -d / 2 + 0.12 + i * 0.2, 0.015, "teal_dk", bevel=0)
        for sx in (-1, 1):
            for sy in (-1, 1):
                k.box(0.08, 0.08, 0.13, sx * (w / 2 - 0.02), sy * (d / 2 - 0.02), 0.0, "brass", bevel=0.01)
    if tier >= 3:                                                       # stepped plinth with brass inlay + lamp posts
        k.box(w + 0.16, d + 0.16, 0.04, 0, 0, -0.02, "concrete_hi", bevel=0.02)
        k.box(w + 0.18, 0.02, 0.02, 0, -d / 2 - 0.08, 0.005, "brass", bevel=0)
        for sx in (-1, 1):
            k.cyl(0.025, 0.42, sx * (w / 2 + 0.02), -d / 2 - 0.02, 0.10, "brass", seg=8)
            k.cyl(0.05, 0.07, sx * (w / 2 + 0.02), -d / 2 - 0.02, 0.52, "lamp", seg=8)


def finish_extras(k, tier, plaque_at, lamp_at=None):
    if tier >= 2:
        x, y, z = plaque_at
        k.box(0.16, 0.02, 0.09, x, y, z, "brass", bevel=0.005)
    if tier >= 3 and lamp_at:
        x, y, z = lamp_at
        k.cyl(0.035, 0.18, x, y, z, "brass", seg=8)
        k.box(0.10, 0.08, 0.06, x, y, z + 0.18, "steel_xdk")
        k.box(0.08, 0.02, 0.04, x, y - 0.04, z + 0.19, "lamp")


# ------------------------------------------------------------------ machines (local axes; +y = back, origin = bay centre)
def miner(k, s, t, running=True):
    P, T = paint("miner", t), trim(t)
    # skid and engine house (every stage)
    k.box(1.05, 0.62, 0.12, 0.05, -0.05, 0.10, "steel_dk")
    eng_h = [0.34, 0.40, 0.46, 0.50][s]
    k.box(0.42, 0.50, eng_h, 0.32, 0.0, 0.22, P, bevel=0.03)
    k.box(0.44, 0.04, 0.05, 0.32, -0.25, 0.22 + eng_h - 0.08, T, bevel=0)
    for i in range(4 + s):                                        # radiator louvres
        k.box(0.02, 0.36, 0.20, 0.54, 0.0, 0.30 + 0.0, "steel_xdk", bevel=0) if i == 0 else None
    k.box(0.03, 0.40, eng_h * 0.6, 0.545, 0.0, 0.28, "steel_xdk", bevel=0)
    for i in range(s + 1):                                        # exhaust stacks grow with stage
        k.cyl(0.035, 0.22 + 0.06 * s, 0.24 + 0.09 * i, 0.16, 0.22 + eng_h, "steel_xdk", seg=8)
    # drill tower
    th = [0.62, 0.80, 0.95, 1.05][s]
    bw = [0.20, 0.24, 0.27, 0.30][s]
    k.lattice(bw, 0.07, th, 0.22, P if t == 0 else "steel_dk", levels=2 + s, xbrace=s >= 1)
    k.box(0.22, 0.22, 0.10, 0, 0, 0.22 + th, P, bevel=0.02)                     # crown block
    k.wheel(0.10 + 0.03 * s, 0.05, 0.0, 0.0, 0.22 + th + 0.08, "copper" if t < 2 else "brass", "steel_dk")
    k.cyl(0.03, th - 0.1, 0, 0, 0.18, "steel_hi", seg=8)                         # drill string
    k.box(0.16, 0.16, 0.14, 0, 0, 0.22 + th * (0.55 if running else 0.62), "copper", bevel=0.02)  # rotary head
    k.cyl(0.08, 0.10, 0, 0, 0.12, "steel_xdk", seg=10)                           # wellhead collar
    # hydraulic rams (stage 1+): twin cylinders bracing the tower
    if s >= 1:
        for sx in (-1, 1):
            k.beam((sx * 0.30, -0.28, 0.22), (sx * 0.11, -0.05, 0.22 + th * 0.55), 0.06, "steel_hi", seg=8)
            k.beam((sx * 0.30, -0.28, 0.22), (sx * 0.20, -0.16, 0.22 + th * 0.28), 0.09, "copper_dk", seg=8)
    # stage 2: ore hopper with chute, drill-floor platform with railing, winch drum
    if s >= 2:
        k.box(0.62, 0.62, 0.04, 0, 0, 0.22 + th * 0.42, "steel", bevel=0.01)
        k.railing([(-0.31, -0.31, 0.26 + th * 0.42), (0.31, -0.31, 0.26 + th * 0.42), (0.31, 0.31, 0.26 + th * 0.42)], h=0.2, mat=T)
        k.cyl(0.24, 0.26, -0.48, -0.30, 0.42, P, seg=12, r2=0.30)
        k.cyl(0.24, 0.20, -0.48, -0.30, 0.22, "steel_dk", seg=12, r2=0.08)
        for sx, sy in ((-0.64, -0.46), (-0.32, -0.46), (-0.64, -0.14), (-0.32, -0.14)):
            k.beam((sx, sy, 0.10), (sx, sy, 0.44), 0.04, "steel_dk")
        k.cyl(0.10, 0.36, 0.14, -0.33, 0.36, "copper", seg=12, axis="X")
    # stage 3: headframe: rear A-legs to a big sheave, winding house, ore bin glow-free, work lamps
    if s >= 3:
        top = (0.0, 0.0, 0.22 + th + 0.06)
        for sx in (-1, 1):
            k.beam((sx * 0.40, 0.48, 0.10), (sx * 0.08, 0.02, top[2] - 0.05), 0.07, P)
        k.wheel(0.24, 0.07, 0.0, 0.10, top[2] + 0.16, "copper" if t < 2 else "brass", "steel_xdk", spokes=8)
        k.box(0.10, 0.30, 0.10, 0, 0.10, top[2] + 0.06, "steel_dk")
        k.box(0.56, 0.30, 0.34, -0.30, 0.42, 0.10, "roof" if t < 2 else "cladding", bevel=0.02)
        k.box(0.60, 0.34, 0.04, -0.30, 0.42, 0.44, "steel_dk", bevel=0.01)
        k.beam((-0.30, 0.30, 0.40), (0.0, 0.08, top[2] + 0.20), 0.015, "steel_xdk")
        k.box(0.12, 0.05, 0.05, 0.12, -0.12, 0.22 + th * 0.8, "lamp" if running else "steel_xdk")
    finish_extras(k, t, (0.32, -0.26, 0.30), (0.62, -0.20, 0.10))
    if t >= 2:
        for sz in (0.05, eng_h - 0.12):
            k.box(0.44, 0.44, 0.025, 0.32, 0.0, 0.22 + sz, "brass" if t == 3 else "steel_hi", bevel=0)


def smelter(k, s, t, running=True):
    P, T = paint("smelter", t), trim(t)
    glow = "glow" if running else "brick_dk"
    if s <= 1:
        # brick furnace with steel buckstays and an arched roof (stage 1)
        h = 0.46 if s == 0 else 0.52
        k.box(0.82, 0.72, h, 0.0, 0.05, 0.10, "brick", bevel=0.02)
        for sx in (-0.41, 0.41):
            for sy in (-0.31, 0.41):
                k.box(0.06, 0.06, h + 0.06, sx, sy, 0.10, P, bevel=0)
        k.box(0.30, 0.05, 0.20, -0.12, -0.32, 0.18, "steel_xdk", bevel=0)
        k.box(0.24, 0.02, 0.14, -0.12, -0.345, 0.21, glow, bevel=0)                 # fire mouth
        if s == 1:
            k.cyl(0.36, 0.82, -0.41, 0.05, 0.10 + h, "brick_dk", seg=12, axis="X")
            k.box(0.84, 0.74, 0.04, 0.0, 0.05, 0.10 + h, P, bevel=0)
        k.cyl(0.10, 0.55 + 0.2 * s, 0.24, 0.24, 0.10 + h, P, seg=10)
        k.cyl(0.18, 0.10, 0.24, 0.24, 0.65 + 0.2 * s + h, "steel_xdk", seg=10, r2=0.06)  # hood cap
        k.cyl(0.11, 0.06, 0.24, 0.24, 0.50 + 0.2 * s + h, T, seg=10)
        k.box(0.22, 0.30, 0.10, -0.30, -0.42, 0.10, "iron")                       # tapping spout + pot
        k.cyl(0.10, 0.14, -0.30, -0.55, 0.10, "iron", seg=10, r2=0.12)
        k.cyl(0.08, 0.01, -0.30, -0.55, 0.245, glow, seg=10)
        if s == 1:                                                                # charging hopper + skip rails
            k.cyl(0.18, 0.18, -0.16, 0.20, 0.10 + h + 0.30, "steel", seg=8, r2=0.26)
            k.cyl(0.08, 0.30, -0.16, 0.20, 0.10 + h, "steel_dk", seg=8)
            for sx in (-0.08, 0.08):
                k.beam((0.40 + sx, -0.60, 0.10), (-0.10 + sx, 0.10, 0.10 + h + 0.45), 0.035, "steel_dk")
            k.box(0.18, 0.16, 0.12, 0.20, -0.20, 0.10 + h * 0.6, "copper_dk", rz=0.0)
    else:
        # shaft furnace (stage 2) and blast-furnace complex (stage 3)
        sh = 0.80 if s == 2 else 0.95
        k.box(0.92, 0.92, 0.22, 0.0, 0.0, 0.10, "brick", bevel=0.02)              # cast house base
        k.cyl(0.36, 0.30, 0.0, 0.06, 0.32, "brick_dk", seg=16, r2=0.40)
        k.cyl(0.40, sh * 0.55, 0.0, 0.06, 0.62, P, seg=16, r2=0.32)
        k.cyl(0.32, sh * 0.30, 0.0, 0.06, 0.62 + sh * 0.55, P, seg=16, r2=0.22)
        for z in (0.70, 0.90, 1.10):                                              # steel bands
            if z < 0.62 + sh * 0.8:
                k.cyl(0.41 - (z - 0.62) * 0.12, 0.04, 0.0, 0.06, z, T, seg=16)
        top = 0.62 + sh * 0.85
        k.cyl(0.16, 0.16, 0.0, 0.06, top, "steel", seg=10, r2=0.10)               # bell top
        for sx in (-0.12, 0.12):                                                  # uptakes and downcomer
            k.beam((sx, 0.06, top), (sx * 1.4, 0.10, top + 0.28), 0.07, "steel_dk", seg=8)
        k.beam((0.0, 0.10, top + 0.28), (0.44, 0.36, top + 0.10), 0.09, "steel_dk", seg=8)
        k.beam((0.44, 0.36, top + 0.10), (0.44, 0.36, 0.30), 0.10, "steel_dk", seg=8)
        k.cyl(0.14, 0.34, 0.44, 0.36, 0.30, "steel", seg=10)                      # dust catcher
        k.cyl(0.14, 0.14, 0.44, 0.36, 0.16, "steel_dk", seg=10, r2=0.04)
        k.box(0.06, 0.40, 0.03, -0.20, -0.40, 0.33, "iron", bevel=0)              # tap runner (glowing)
        k.box(0.04, 0.38, 0.01, -0.20, -0.40, 0.355, glow, bevel=0)
        k.cyl(0.13, 0.18, -0.20, -0.66, 0.10, "iron", seg=12, r2=0.15)
        k.cyl(0.12, 0.01, -0.20, -0.66, 0.285, glow, seg=12)
        k.cyl(0.43, 0.05, 0.0, 0.06, 0.60, "steel_dk", seg=16)                     # bustle pipe ring
        if s == 3:
            k.cyl(0.20, 1.10, -0.42, 0.42, 0.10, "steel" if t < 2 else "cladding", seg=12)  # hot-blast stove
            k.cyl(0.20, 0.10, -0.42, 0.42, 1.20, "steel_dk", seg=12, r2=0.05)
            k.beam((-0.42, 0.42, 0.70), (-0.10, 0.20, 0.62), 0.08, "copper", seg=8)
            k.cyl(0.40, 0.04, 0.0, 0.06, 0.62 + sh * 0.6, "steel", seg=16)          # top platform
            pts = [(-0.38 + 0.38 * math.cos(a), 0.06 + 0.38 * math.sin(a), 0.66 + sh * 0.6) for a in
                   [math.pi * (1.0 + i / 6) for i in range(7)]]
            k.railing([(p[0] + 0.38, p[1], p[2]) for p in pts], h=0.16, mat=T)
            k.box(0.10, 0.05, 0.05, 0.30, -0.30, 0.62 + sh * 0.6, "lamp" if running else "steel_xdk")
    finish_extras(k, t, (0.25, -0.36, 0.14), (0.42, -0.40, 0.10))


def press(k, s, t, running=True):
    P, T = paint("press", t), trim(t)
    W = [0.84, 0.90, 0.96, 1.02][s]
    col = [0.13, 0.15, 0.19, 0.22][s]
    H = [0.50, 0.54, 0.58, 0.62][s]
    k.box(W, 0.70, 0.26, 0, 0, 0.10, "steel_dk", bevel=0.03)                        # bed
    k.box(W * 0.62, 0.48, 0.05, 0, -0.02, 0.36, "copper", bevel=0.01)                 # bolster / die
    for sx in (-1, 1):
        k.box(col, 0.50, H, sx * (W / 2 - col / 2), 0.02, 0.36, P, bevel=0.03)        # portal columns
        if s >= 2:
            k.box(col + 0.04, 0.54, 0.06, sx * (W / 2 - col / 2), 0.02, 0.36 + H * 0.45, T, bevel=0)
    crown_h = [0.18, 0.20, 0.22, 0.24][s]
    k.box(W + 0.04, 0.60, crown_h, 0, 0.02, 0.36 + H, P, bevel=0.03)                   # crown
    k.box(W + 0.06, 0.05, 0.05, 0, -0.29, 0.36 + H + crown_h - 0.08, T, bevel=0)
    ram_z = 0.36 + H * (0.45 if running else 0.62)
    k.box(W - 2 * col - 0.04, 0.40, 0.18, 0, -0.02, ram_z, "steel_hi", bevel=0.02)    # ram (slide)
    k.cyl(0.05, 0.36 + H - ram_z - 0.18, 0, -0.02, ram_z + 0.18, "steel_hi", seg=8)   # connecting rod
    # flywheel drive on the right side (every stage, grows)
    fr = [0.22, 0.25, 0.29, 0.32][s]
    k.wheel(fr, 0.07, W / 2 + 0.08, 0.10, 0.36 + H + crown_h / 2 - 0.02, "steel" if t < 2 else "brass", "steel_xdk", spokes=6)
    k.box(0.20, 0.20, 0.18, W / 2 - 0.05, 0.28, 0.36 + H + crown_h, "steel_dk")       # motor
    k.beam((W / 2 + 0.02, 0.10, 0.36 + H + crown_h / 2), (W / 2 + 0.02, 0.28, 0.36 + H + crown_h + 0.09), 0.03, "rubber")
    if s >= 1:                                                                         # twin hydraulic cylinders
        for sx in (-0.18, 0.18):
            k.cyl(0.08, 0.20 + 0.04 * s, sx, 0.02, 0.36 + H + crown_h, "steel", seg=12)
            k.cyl(0.085, 0.04, sx, 0.02, 0.36 + H + crown_h + 0.17 + 0.04 * s, T, seg=12)
        k.beam((-0.18, 0.12, 0.36 + H + crown_h + 0.2), (-W / 2 - 0.05, 0.25, 0.30), 0.03, "copper", seg=6)
    if s >= 2:                                                                         # tie rods + feed rollers
        for sx in (-1, 1):
            for sy in (-0.22, 0.26):
                k.cyl(0.03, H + crown_h + 0.12, sx * (W / 2 + 0.02), sy, 0.30, "steel_hi", seg=6)
        for i in range(4):
            k.cyl(0.04, W * 0.6, -W * 0.3, -0.42 - i * 0.07, 0.26, "steel_hi", seg=8, axis="X")
        k.box(W * 0.62, 0.30, 0.04, 0, -0.52, 0.20, "steel_dk", bevel=0)
    if s >= 3:                                                                         # power pack, guard posts, walkway
        k.box(0.36, 0.34, 0.42, -0.56, 0.40, 0.10, P, bevel=0.02)
        k.cyl(0.10, 0.36, -0.56, 0.40, 0.52, "steel", seg=10)
        k.beam((-0.40, 0.40, 0.50), (-0.18, 0.10, 0.36 + H + crown_h + 0.1), 0.03, "copper", seg=6)
        for sx in (-0.52, 0.52):
            k.box(0.05, 0.05, 0.55, sx, -0.62, 0.10, "steel_xdk", bevel=0)
            k.box(0.02, 0.02, 0.40, sx + (0.03 if sx < 0 else -0.03), -0.62, 0.18, "lamp" if running else "steel_xdk", bevel=0)
        k.box(W + 0.16, 0.24, 0.03, 0, 0.36, 0.36 + H + crown_h, "steel", bevel=0)
        k.railing([(-W / 2 - 0.08, 0.48, 0.39 + H + crown_h), (W / 2 + 0.08, 0.48, 0.39 + H + crown_h)], h=0.16, mat=T)
    finish_extras(k, t, (0.0, -0.36, 0.20), (-W / 2 - 0.12, -0.30, 0.10))
    if t >= 2:
        for sx in (-1, 1):
            k.box(0.02, 0.44, H * 0.5, sx * (W / 2 + 0.005), 0.02, 0.50, "cladding", bevel=0)


def robot_arm(k, x, y, s, phase, mat, tool="copper"):
    k.cyl(0.10, 0.10, x, y, 0.42, "steel_xdk", seg=12)
    k.cyl(0.08, 0.10, x, y, 0.52, mat, seg=12)
    sh = Vector((x, y, 0.64))
    el = sh + Vector((0.10 * math.cos(phase), 0.10 * math.sin(phase), 0.36))
    wr = el + Vector((0.30 * math.cos(phase + 0.6), 0.30 * math.sin(phase + 0.6), -0.18))
    k.beam(sh, el, 0.08, mat)
    k.beam(el, wr, 0.065, mat)
    k.cyl(0.045, 0.06, el.x - 0.03, el.y, el.z, "steel_xdk", seg=8, axis="X")
    k.beam(wr, wr + Vector((0, 0, -0.10)), 0.05, "steel_dk", seg=8)
    for d in (-0.03, 0.03):
        k.box(0.015, 0.03, 0.06, wr.x + d, wr.y, wr.z - 0.16, tool, bevel=0)


def assembler(k, s, t, running=True):
    P, T = paint("assembler", t), trim(t)
    k.box(1.00, 0.58, 0.32, 0, 0, 0.10, P, bevel=0.03)                                   # bench
    k.box(1.02, 0.60, 0.04, 0, 0, 0.42, "steel_hi" if t < 2 else "steel", bevel=0.01)
    k.box(0.22, 0.30, 0.03, -0.30, -0.10, 0.46, "copper_dk", bevel=0)                   # parts tray
    for i in range(3):
        k.cyl(0.04, 0.03, -0.36 + i * 0.06, -0.12, 0.49, "copper", seg=8)
    gx = [0.42, 0.46, 0.48, 0.50][s]
    gh = [0.56, 0.62, 0.68, 0.74][s]
    for sx in (-1, 1):                                                                   # gantry posts
        k.box(0.07, 0.07, gh, sx * gx, 0.22, 0.10, "steel_dk", bevel=0)
    k.box(2 * gx + 0.08, 0.08, 0.08, 0, 0.22, 0.10 + gh, "teal" if t else "teal_primer", bevel=0.01)  # gantry beam
    car_x = 0.10 if running else -0.20
    k.box(0.14, 0.16, 0.12, car_x, 0.16, 0.06 + gh, "steel_dk")                          # carriage
    k.box(0.06, 0.06, 0.20, car_x, 0.10, gh - 0.14, "steel_hi", bevel=0)                 # tool head
    k.cyl(0.03, 0.08, car_x, 0.10, gh - 0.22, "copper", seg=8, r2=0.0)
    if s >= 1:                                                                           # 2nd axis + 2nd tool head
        for sx in (-1, 1):
            k.box(0.07, 0.62, 0.06, sx * gx, -0.05, 0.10 + gh, "steel_dk", bevel=0)
            k.box(0.07, 0.07, gh, sx * gx, -0.34, 0.10, "steel_dk", bevel=0)
        k.box(2 * gx + 0.08, 0.07, 0.07, 0, -0.34, 0.10 + gh, "teal" if t else "teal_primer", bevel=0.01)
        k.box(0.12, 0.12, 0.10, -0.25, -0.34, 0.08 + gh, "steel_dk")
        k.box(0.05, 0.05, 0.16, -0.25, -0.34, gh - 0.06, "steel_hi", bevel=0)
        for d in (-0.025, 0.025):
            k.box(0.012, 0.03, 0.05, -0.25 + d, -0.34, gh - 0.11, "copper", bevel=0)
    if s >= 2:                                                                           # robot arm + rotary table
        robot_arm(k, 0.30, -0.10, s, 2.3 if running else 1.8, "robot")
        k.cyl(0.16, 0.05, -0.05, -0.12, 0.46, "steel_dk", seg=12)
        k.cyl(0.10, 0.05, -0.05, -0.12, 0.51, "steel_hi", seg=8)                          # workpiece (gear)
        for i in range(8):
            a = i * math.pi / 4
            k.box(0.04, 0.03, 0.05, -0.05 + 0.11 * math.cos(a), -0.12 + 0.11 * math.sin(a), 0.51, "steel_hi", rz=a, bevel=0)
        k.box(0.16, 0.14, 0.40, 0.56, 0.20, 0.10, "steel_xdk", bevel=0.01)                 # cable chain cabinet
    if s >= 3:                                                                           # second arm, cell frame, light bar
        robot_arm(k, -0.30, 0.10, s, 5.2 if running else 4.4, "robot")
        for sx, sy in ((-0.56, -0.40), (0.56, -0.40), (-0.56, 0.36), (0.56, 0.36)):
            k.box(0.05, 0.05, gh + 0.30, sx, sy, 0.10, "steel_xdk", bevel=0)
        k.box(1.16, 0.05, 0.05, 0, -0.40, 0.38 + gh, "steel_xdk", bevel=0)
        k.box(1.00, 0.04, 0.025, 0, -0.40, 0.36 + gh, "lamp" if running else "steel_dk", bevel=0)
        k.box(1.16, 0.05, 0.05, 0, 0.36, 0.38 + gh, "steel_xdk", bevel=0)
        k.box(0.20, 0.14, 0.30, -0.62, -0.10, 0.10, P, bevel=0.02)                        # control cabinet
        k.box(0.12, 0.01, 0.08, -0.62, -0.175, 0.30, "screen" if running else "steel_xdk", bevel=0)
        for i in range(3):
            k.cyl(0.09, 0.03, 0.38, -0.40 + 0.0, 0.46 + 0.03 * i, "steel_hi", seg=10)
    finish_extras(k, t, (0.0, -0.30, 0.16), (0.62, -0.30, 0.10))


def depot(k, fill, t, w=1.9, d=2.9):
    """Storage plant: rack hall with a gantry crane; pallets fill 0/5/12/18 rack slots (EMPTY/LOW/HIGH/FULL)."""
    k.box(w, d, 0.12, 0, 0, 0, "concrete_hi", bevel=0.03)
    k.box(w + 0.02, 0.03, 0.05, 0, -d / 2, 0.09, "steel_hi" if t < 2 else "brass", bevel=0)
    n = {"empty": 0, "low": 5, "high": 12, "full": 18}[fill]
    slots = [(c, r, lv) for lv in range(3) for r in range(2) for c in range(3)]
    for r, ry in enumerate((-0.55, 0.55)):                                              # two rack rows
        for c in range(4):
            x = -0.66 + c * 0.44
            k.box(0.04, 0.50, 1.05, x, ry, 0.12, "teal" if t else "primer", bevel=0)
        for lv in range(3):
            k.box(1.36, 0.50, 0.03, 0, ry, 0.12 + 0.05 + lv * 0.34, "steel_dk" if t else "steel", bevel=0)
    for i, (c, r, lv) in enumerate(slots):
        if i >= n:
            break
        x, y, z = -0.44 + c * 0.44, (-0.55, 0.55)[r], 0.12 + 0.08 + lv * 0.34
        k.box(0.34, 0.38, 0.04, x, y, z, "wood", bevel=0)
        k.box(0.30, 0.34, 0.20, x, y, z + 0.04, ("copper", "steel_hi", "copper_dk")[(c + r + lv) % 3], bevel=0.015)
    # gantry crane over the racks
    for sx in (-1, 1):
        for sy in (-1, 1):
            k.box(0.07, 0.07, 1.45, sx * (w / 2 - 0.06), sy * (d / 2 - 0.10), 0.12, "steel_dk", bevel=0)
        k.box(0.08, d - 0.1, 0.09, sx * (w / 2 - 0.06), 0, 1.57, "steel_dk", bevel=0)
    k.box(w - 0.04, 0.12, 0.12, 0, -0.30, 1.62, "teal" if t else "primer", bevel=0.01)
    k.box(0.18, 0.16, 0.12, 0.20, -0.30, 1.50, "steel_dk")
    k.beam((0.20, -0.30, 1.50), (0.20, -0.30, 1.10), 0.012, "steel_xdk")
    k.box(0.10, 0.10, 0.04, 0.20, -0.30, 1.06, "hazard")
    # loading apron and fill gauge (a 4-step column, true to EMPTY/LOW/HIGH/FULL)
    k.box(w, 0.40, 0.02, 0, -d / 2 + 0.30, 0.12, "concrete", bevel=0)
    for i in range(8):
        k.box(0.10, 0.40, 0.022, -w / 2 + 0.12 + i * 0.24, -d / 2 + 0.30, 0.12, "hazard", rz=0.5, bevel=0)
    steps = {"empty": 0, "low": 1, "high": 3, "full": 4}[fill]
    k.box(0.14, 0.10, 0.92, w / 2 - 0.16, -d / 2 + 0.10, 0.12, "steel_xdk", bevel=0.01)
    for i in range(4):
        k.box(0.10, 0.02, 0.18, w / 2 - 0.16, -d / 2 + 0.045, 0.18 + i * 0.21,
              ("beacon" if fill == "full" else "screen") if i < steps else "steel_dk", bevel=0)
    if t >= 2:
        k.box(0.30, 0.02, 0.14, -0.40, -d / 2 + 0.03, 0.30, "brass", bevel=0.005)


BUILD = {"miner": miner, "smelter": smelter, "press": press, "assembler": assembler}


# ------------------------------------------------------------------ scene setup
def reset(res):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.film_transparent = True
    sc.render.image_settings.compression = 100
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    bg = w.node_tree.nodes["Background"]
    bg.inputs[0].default_value = srgb("#7a7ca8")
    bg.inputs[1].default_value = 0.55
    sc.world = w
    sun = bpy.data.lights.new("key", "SUN")
    sun.energy = 3.4
    sun.color = srgb("#ffe2c0")[:3]
    sun.angle = math.radians(2)
    so = bpy.data.objects.new("key", sun)
    so.rotation_euler = Euler((math.radians(52), 0, math.radians(-62)))
    sc.collection.objects.link(so)
    return sc, sun


def camera(sc, target, ortho, rot_z=0.0):
    cam = bpy.data.cameras.new("cam")
    cam.type = "ORTHO"
    cam.ortho_scale = ortho
    cam.sensor_fit = "HORIZONTAL"
    cam.clip_end = 400
    co = bpy.data.objects.new("cam", cam)
    co.rotation_euler = Euler((math.radians(60), 0, rot_z))
    fwd = co.rotation_euler.to_matrix() @ Vector((0, 0, -1))
    co.location = Vector(target) - fwd * 60
    sc.collection.objects.link(co)
    sc.camera = co
    return co


def place(k, x, y, rz=math.radians(45)):
    k.root.location = (x, y, 0)
    k.root.rotation_euler = (0, 0, rz)


def point_lamp(sc, loc, energy=60, radius=0.25):
    l = bpy.data.lights.new("lamp", "POINT")
    l.energy = energy
    l.color = srgb("#ffb070")[:3]
    l.shadow_soft_size = radius
    l.use_shadow = False
    o = bpy.data.objects.new("lamp", l)
    o.location = loc
    sc.collection.objects.link(o)


# ------------------------------------------------------------------ tiles
def render_tiles():
    tris = {}
    jobs = []
    for kind in BUILD:
        for s in range(4):
            jobs.append((kind, s, 1, "run"))
        for t in (0, 2, 3):
            jobs.append((kind, 3, t, "run"))
        jobs.append((kind, 3, 1, "stop"))
    for fill in ("empty", "low", "high", "full"):
        jobs.append(("depot", fill, 1, "run"))
    jobs.append(("depot", "full", 3, "run"))
    for kind, s, t, st in jobs:
        sc, sun = reset((640, 640))
        camera(sc, (0, 0, 0.75 if kind != "depot" else 0.95), 3.1 if kind != "depot" else 4.6)
        k = Kit(kind, cast_shadow=False)
        if kind == "depot":
            depot(k, s, t)
            place(k, 0, 0, 0)
            k.blob(1.1, 1.6)
        else:
            BUILD[kind](k, s, t, running=(st == "run"))
            k.blob(0.95 / MSCALE, 0.95 / MSCALE)
            place(k, 0, 0)
            k.root.scale = (MSCALE,) * 3
            pk = Kit("plinth", cast_shadow=False)
            plinth(pk, t)
        name = f"{kind}-s{s}-t{t}-{st}" if kind != "depot" else f"depot-{s}-t{t}"
        tris[name] = k.tris()
        sc.render.filepath = os.path.join(OUT, name + ".png")
        bpy.ops.render.render(write_still=True)
    json.dump(tris, open(os.path.join(OUT, "tris.json"), "w"), indent=1, sort_keys=True)


OLD_SCALE = 1.0   # one common scale for all old models (keeps their in-game relative sizes); set from the press


def render_old_tiles():
    global OLD_SCALE
    mesh0 = os.path.join(REPO, "Assets/IdleFactory/Art/F007/Prototype/C/Mesh/f007-c-press.fbx")
    reset((64, 64))
    bpy.ops.import_scene.fbx(filepath=mesh0)
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in bpy.context.scene.objects if o.type == "MESH" for c in o.bound_box]
    OLD_SCALE = 1.3 / max(max(p.x for p in pts) - min(p.x for p in pts), max(p.y for p in pts) - min(p.y for p in pts))
    mesh = os.path.join(REPO, "Assets/IdleFactory/Art/F007/Prototype/C/Mesh")
    atlas = os.path.join(mesh, "f007-c-miner.albedo.png")
    for model in ("miner", "smelter", "press", "assembler", "depot-high"):
        sc, sun = reset((640, 640))
        camera(sc, (0, 0, 0.75), 3.1 if model != "depot-high" else 4.2)
        bpy.ops.import_scene.fbx(filepath=os.path.join(mesh, f"f007-c-{model}.fbx"))
        obs = [o for o in sc.objects if o.type == "MESH"]
        m = toon("old", "#ffffff")
        tex = m.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(atlas)
        tex.interpolation = "Closest"
        m.node_tree.links.new(tex.outputs[0], [n for n in m.node_tree.nodes if n.type == "MIX"][0].inputs[6])
        for o in obs:
            o.data.materials.clear()
            o.data.materials.append(m)
            o.visible_shadow = False
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        f = OLD_SCALE
        root = bpy.data.objects.new("r", None)
        sc.collection.objects.link(root)
        for o in list(sc.objects):
            if o.parent is None and o.type not in ("CAMERA", "LIGHT") and o is not root:
                o.parent = root
        root.scale = (f, f, f)
        root.rotation_euler = (0, 0, math.radians(-45))
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
        cx = (min(p.x for p in pts) + max(p.x for p in pts)) / 2
        cy = (min(p.y for p in pts) + max(p.y for p in pts)) / 2
        root.location = (-cx, -cy, -min(p.z for p in pts))
        sc.render.filepath = os.path.join(OUT, f"old-{model}.png")
        bpy.ops.render.render(write_still=True)


# ------------------------------------------------------------------ factory site
CELL, ROW = 2.0, 3.6
DENSE = {0: "smelter", 1: "press", 2: "miner", 3: "miner", 4: "press", 5: "assembler", 6: "assembler",
         7: "press", 8: "smelter", 9: "smelter", 10: "miner", 11: "assembler"}
SCENES = {
    # slot -> (stage, running); unlocked slot count by factory level; depot fill; site finish tier; masts lit
    "early": dict(unlocked=4, occ={0: (0, True), 1: (1, False), 2: (0, True)}, fill="low", tier=0, phase=0),
    "mid": dict(unlocked=8, occ={0: (2, True), 1: (1, False), 2: (1, True), 3: (2, True), 4: (0, True),
                                 5: (1, False)}, fill="high", tier=1, phase=1),
    "full": dict(unlocked=12, occ={0: (3, False), 1: (2, False), 2: (3, True), 3: (2, False), 4: (3, True),
                                   5: (2, True), 6: (3, True), 7: (2, True), 8: (3, True), 9: (2, False),
                                   10: (3, True), 11: (2, False)}, fill="full", tier=2, phase=2),
}


def slot_xy(slot):
    r, c = divmod(slot, 3)
    return (c - 1) * CELL, (3 - r) * ROW


def grid_plane(k, sx, sy, x, y, z, mat):
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=0.5)
    ob = k._obj(bm, mat, (x, y, z))
    ob.scale = (sx, sy, 1)
    ob.visible_shadow = False
    return ob


def sky_backdrop(fy):
    sky = Kit("sky", cast_shadow=False)
    smat = bpy.data.materials.new("skymat")
    smat.use_nodes = True
    nt = smat.node_tree
    nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    rp = nt.nodes.new("ShaderNodeValToRGB")
    e = rp.color_ramp.elements
    e[0].position, e[0].color = 0.10, srgb("#f0a066")
    e[1].position, e[1].color = 0.75, srgb("#3a2f4e")
    x = e.new(0.30)
    x.color = srgb("#c9706e")
    x = e.new(0.50)
    x.color = srgb("#6a4a68")
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs[2], rp.inputs[0])
    nt.links.new(rp.outputs[0], em.inputs[0])
    nt.links.new(em.outputs[0], o.inputs[0])
    sky.box(60, 0.2, 16, 0, fy + 4.0, 0.0, "concrete", bevel=0)
    sky.parts[-1].data.materials[0] = smat
    sil = emissive("sil", "#2b2335", 1.0)
    sil2 = emissive("sil2", "#3a2c42", 1.0)
    # low distant skyline just above the hall roof: many small unlit masses, a few stacks and a truss line
    for i in range(34):
        sx = -11 + i * 0.68
        h = 0.25 + 0.45 * ((i * 7) % 5) / 4 + (0.35 if i % 6 == 2 else 0.0)
        w = 0.35 + 0.25 * ((i * 3) % 4) / 3
        sky.box(w, 0.4, h, sx, fy + 3.0, 2.55, "concrete", bevel=0)
        sky.parts[-1].data.materials[0] = sil if i % 3 else sil2
    for sx, h in ((-6.3, 1.5), (-1.1, 1.9), (2.9, 1.3), (6.1, 1.7)):
        sky.cyl(0.07, h, sx, fy + 2.9, 2.55, "concrete", seg=6, r2=0.05)
        sky.parts[-1].data.materials[0] = sil
    for sx in range(-12, 13, 2):
        sky.box(2.0, 0.2, 0.05, sx, fy + 2.6, 3.35, "concrete", bevel=0)
        sky.parts[-1].data.materials[0] = sil2
        sky.beam((sx - 1.0, fy + 2.6, 2.55), (sx, fy + 2.6, 3.35), 0.04, "concrete")
        sky.parts[-1].data.materials[0] = sil2
    for ob in sky.parts:
        ob.visible_shadow = False


def site(sc, cfg):
    tier, phase = cfg["tier"], cfg["phase"]
    env = Kit("site", cast_shadow=True, env=True)
    X0, X1 = -3.1, 3.1
    YF, YB = -1.3, 3 * ROW + 1.3
    # ground, works slab (teal-grey epoxy) with warm concrete border and steel nosing
    env.box(26, 7.5, 0.82, 0.8, YF - 3.8 + 0.0, -1.64, "concrete_dk", bevel=0)
    env.box(14, YB - YF + 2.6, 0.82, 0.8, (YF + YB) / 2 + 0.6, -0.82, "concrete_dk", bevel=0.02)
    env.box(14, YB - YF + 2.6, 0.06, 0.8, (YF + YB) / 2 + 0.6, -0.06, "concrete", bevel=0.02)
    for i in range(-6, 8):
        env.box(0.025, YB - YF + 2.6, 0.004, 0.8 + i * 1.0, (YF + YB) / 2 + 0.6, 0.0, "concrete_dk", bevel=0)
    env.box(X1 - X0 + 0.3, YB - YF, 0.04, 0, (YF + YB) / 2, -0.02, "epoxy", bevel=0.02)
    env.box(X1 - X0 + 0.34, 0.05, 0.05, 0, YF, 0.0, "steel_hi" if tier < 2 else "brass", bevel=0)
    env.box(14.0, 0.06, 0.06, 0.8, YF - 0.62, -0.02, "steel_hi" if tier < 2 else "brass", bevel=0)
    # aisles: walking lanes (painted), utility channel under grating with two visible lines
    for r in range(4):
        y = (3 - r) * ROW - 1.80
        env.box(X1 - X0 + 0.2, 0.70, 0.005, 0, y, 0.02, "epoxy_dk", bevel=0)
        env.box(X1 - X0 - 0.2, 0.30, 0.02, 0.0, y, 0.02, "steel_xdk", bevel=0)
        env.cyl(0.05, X1 - X0 - 0.4, X0 + 0.2, y - 0.06, 0.02, "copper_dk", seg=8, axis="X")
        env.cyl(0.04, X1 - X0 - 0.4, X0 + 0.2, y + 0.07, 0.02, "steel", seg=8, axis="X")
        for i in range(int((X1 - X0 - 0.2) / 0.09)):
            env.box(0.025, 0.30, 0.03, X0 + 0.15 + i * 0.09, y, 0.03, "steel_dk", bevel=0)
        for e in (-0.33, 0.33):
            env.box(X1 - X0 + 0.1, 0.035, 0.008, 0, y + e, 0.02, "line", bevel=0)
    # spine (covered channel) along the depot side, into the depot apron
    env.box(0.32, YB - YF - 0.6, 0.03, X1 + 0.05, (YF + YB) / 2, 0.02, "steel_xdk", bevel=0)
    for i in range(int((YB - YF - 0.6) / 0.1)):
        env.box(0.32, 0.03, 0.04, X1 + 0.05, YF + 0.3 + i * 0.1, 0.02, "steel_dk", bevel=0)
    occ = cfg["occ"]
    for slot in range(12):
        x, y = slot_xy(slot)
        if slot in occ:
            # stub from the machine plinth to the aisle channel (utility feed, no goods)
            env.box(0.16, 0.95, 0.04, x + 0.45, y - 1.20, 0.02, "steel_xdk", bevel=0)
            continue
        if slot < cfg["unlocked"]:                                     # build here: clean open pit, dashed outline
            env.box(1.66, 1.66, 0.02, x, y, -0.005, "concrete_pit", bevel=0)
            for a in range(6):
                f = -0.75 + a * 0.30
                for (bx, by, w_, d_) in ((x + f + 0.09, y - 0.83, 0.16, 0.05), (x + f + 0.09, y + 0.83, 0.16, 0.05),
                                         (x - 0.83, y + f + 0.09, 0.05, 0.16), (x + 0.83, y + f + 0.09, 0.05, 0.16)):
                    env.box(w_, d_, 0.02, bx, by, 0.01, "white_line", bevel=0)
            for sx, sy in ((-0.55, -0.55), (0.55, -0.55), (-0.55, 0.55), (0.55, 0.55)):
                env.cyl(0.03, 0.05, x + sx, y + sy, 0.0, "steel_dk", seg=6)
        else:                                                          # locked: tarp-covered bay, sandbags, no hazard frame
            env.box(1.62, 1.62, 0.10, x, y, 0.0, "tarp", bevel=0.05)
            for i in range(4):
                env.box(1.58, 0.06, 0.03, x, y - 0.60 + i * 0.40, 0.09, "tarp_hi", bevel=0.01)
            for sx, sy in ((-0.76, -0.76), (0.76, -0.76), (-0.76, 0.76), (0.76, 0.76)):
                env.box(0.22, 0.14, 0.10, x + sx, y + sy, 0.06, "wood", bevel=0.04)
    lamps = []
    for slot, (stage, running) in occ.items():
        x, y = slot_xy(slot)
        k = Kit(f"m{slot}", cast_shadow=False)
        BUILD[DENSE[slot]](k, stage, tier, running=running)
        k.blob(0.95 / MSCALE, 0.95 / MSCALE)
        place(k, x, y)
        k.root.scale = (MSCALE,) * 3
        pk = Kit("plinth", cast_shadow=False)
        plinth(pk, tier)
        pk.root.location = (x, y, 0)
        if running:
            lamps.append((x, y))
            pd = Kit("pool", cast_shadow=False)
            ob = grid_plane(pd, 2.0, 1.5, x, y - 0.6, 0.03, "pool")
    # back maintenance walkway (grating, railing) between the grid and the pipe bridge
    env.box(X1 - X0 + 2.0, 0.8, 0.10, 0.6, YB + 0.10, 0.0, "steel_dk", bevel=0.01)
    for i in range(int((X1 - X0 + 2.0) / 0.08)):
        env.box(0.025, 0.76, 0.02, X0 - 0.4 + i * 0.08, YB + 0.10, 0.10, "steel", bevel=0)
    env.railing([(X0 - 0.4, YB + 0.5, 0.10), (X1 + 1.6, YB + 0.5, 0.10)], h=0.36, mat="hazard" if tier < 2 else "brass")
    # front edge railing
    env.railing([(X0 - 1.0, YF - 0.62, 0.0), (X1 + 3.0, YF - 0.62, 0.0)], h=0.34, mat="hazard" if tier < 2 else "brass")
    # pipe bridge on portal frames
    py = YB + 1.1
    for i in range(6):
        x = X0 - 0.6 + i * 1.75
        for dy in (0.0, 0.9):
            env.box(0.12, 0.12, 2.0, x, py + dy, 0.0, "steel_dk", bevel=0)
        env.box(0.14, 1.06, 0.12, x, py + 0.45, 1.9, "steel_dk", bevel=0)
        env.box(0.14, 1.06, 0.08, x, py + 0.45, 1.30, "steel_dk", bevel=0)
        env.beam((x, py, 0.3), (x, py + 0.9, 1.3), 0.05, "steel_xdk")
    length = 10.4 if phase >= 1 else 6.6
    for dy, dz, r, m in ((0.15, 2.02, 0.16, "steel_hi"), (0.55, 2.02, 0.12, "copper"), (0.80, 2.0, 0.09, "teal"),
                         (0.30, 1.38, 0.10, "steel")):
        env.cyl(r, length, X0 - 0.8, py + dy, dz + r, m, seg=14, axis="X")
        for i in range(int(length / 1.1)):
            env.cyl(r + 0.03, 0.06, X0 - 0.6 + i * 1.1, py + dy, dz + r, "steel_dk", seg=14, axis="X")
    if phase >= 1:
        env.cyl(0.12, 2.1, X1 + 2.4, py + 0.55, 0.0, "copper", seg=12)
        env.cyl(0.16, 2.2, X1 + 2.4, py + 0.15, 0.0, "steel_hi", seg=12)
    # hall facade: steel frame, two-tone corrugated cladding, roller doors with door lamps, roof edge
    fy = py + 2.0
    env.box(18, 0.3, 2.6, 0.8, fy, 0.0, "cladding", bevel=0)
    for i in range(90):
        env.box(0.06, 0.04, 1.45, -8.0 + i * 0.2, fy - 0.16, 1.12, "steel_dk" if i % 2 else "cladding", bevel=0)
    env.box(18, 0.06, 1.1, 0.8, fy - 0.17, 0.0, "concrete_dk", bevel=0)
    for i in range(10):
        env.box(0.22, 0.28, 2.7, -7.2 + i * 1.8, fy - 0.22, 0.0, "steel_xdk", bevel=0)
    for dx in (-2.6, 4.0):
        env.box(1.5, 0.05, 1.9, dx, fy - 0.26, 0.0, "steel_xdk", bevel=0)
        for i in range(12):
            env.box(1.46, 0.06, 0.03, dx, fy - 0.28, 0.1 + i * 0.15, "roof", bevel=0)
        env.box(0.18, 0.10, 0.06, dx, fy - 0.34, 2.05, "lamp")
        grid_plane(Kit("dpool", cast_shadow=False), 2.2, 1.4, dx, fy - 1.0, 0.03, "pool")
    env.box(18.2, 0.9, 0.16, 0.8, fy - 0.1, 2.6, "steel_xdk", bevel=0)
    # tank with ladder behind the depot
    tx, ty = X0 - 1.0, YB + 0.3
    env.cyl(0.60, 1.7, tx, ty, 0.0, "steel" if tier < 2 else "teal_enamel", seg=20)
    env.cyl(0.62, 0.20, tx, ty, 1.7, "steel_dk", seg=20, r2=0.30)
    for z in (0.45, 0.9, 1.35):
        env.cyl(0.615, 0.04, tx, ty, z, "steel_dk", seg=20)
    env.box(0.10, 0.05, 1.8, tx + 0.60, ty - 0.20, 0.0, "hazard", bevel=0)
    # light masts (lattice); the lens is emissive and the floor pool is a decal: no real light
    masts = [(X0 - 0.6, 2 * ROW - 1.9), (X1 + 2.05, 2 * ROW + 1.0), (X0 - 0.6, -0.4), (X1 + 2.05, -0.6)][: 2 + phase]
    for mx, my in masts:
        m = Kit("mast", cast_shadow=True, env=True)
        m.box(0.36, 0.36, 0.12, 0, 0, 0.0, "concrete_hi", bevel=0.03)
        m.lattice(0.12, 0.05, 2.6, 0.12, "steel_dk", levels=5, xbrace=True, t=0.03)
        m.box(0.46, 0.20, 0.10, 0.0, -0.05, 2.72, "steel_xdk")
        m.box(0.40, 0.02, 0.06, 0.0, -0.16, 2.74, "lens")
        m.root.location = (mx, my, 0)
        grid_plane(Kit("mpool", cast_shadow=False), 3.2, 2.6, mx + (0.9 if mx < 0 else -0.9), my - 0.7, 0.035, "pool")
    # ore vein: rock outcrop with an ore seam at the left edge (Mine button target); nothing links it to the Miners
    for vx, vy, r, h in ((-4.25, 2 * ROW, 0.62, 0.62), (-3.95, 2 * ROW - 1.0, 0.48, 0.42), (-4.35, 2 * ROW + 1.0, 0.44, 0.48),
                         (-3.75, 2 * ROW + 0.5, 0.30, 0.28)):
        env.cyl(r, h, vx, vy, -0.02, "rock", seg=7, r2=r * 0.42)
        env.cyl(r * 0.5, h * 0.72, vx + 0.16, vy - 0.14, 0.0, "ore", seg=6, r2=r * 0.18)
        env.cyl(r * 0.22, h * 0.5, vx - 0.10, vy - 0.30, 0.0, "copper", seg=5, r2=0.02)
    # depot: storage plant at the right on its apron
    dk = Kit("depot", cast_shadow=False)
    depot(dk, cfg["fill"], tier, w=1.7, d=3.6)
    dk.blob(1.0, 1.8)
    place(dk, X1 + 1.15, ROW + 0.4, 0.0)
    # lower level: sawtooth roof of the lower workshop hall (glazing faces the sky), vents, stores
    yr = YF - 0.9
    env.box(26, 12, 0.02, 0.8, yr - 6.0, -0.95, "roof", bevel=0)
    for i in range(7):
        y0 = yr - 0.6 - i * 1.25
        env.box(26.0, 1.25, 0.06, 0.8, y0, -0.88, "roof", bevel=0, rx=math.radians(-18))
        env.box(26.0, 0.05, 0.42, 0.8, y0 + 0.58, -0.90, "glass", bevel=0)
        for gx in ((-2.4, 3.2) if i in (1, 3) else (0.6,) if i == 5 else ()):         # lit bays of the lower hall
            env.box(1.6, 0.06, 0.34, gx, y0 + 0.56, -0.86, "warmglass", bevel=0)
        for j in range(30):
            env.box(0.03, 0.06, 0.42, -11.0 + j * 0.8, y0 + 0.57, -0.90, "steel_xdk", bevel=0)
    for vx, vy in ((-3.4, 1.9), (0.2, 1.9), (2.8, 3.15), (-1.6, 4.4), (1.4, 5.65), (-3.0, 5.65)):
        env.cyl(0.16, 0.26, vx, yr - vy, -0.68, "steel", seg=10)
        env.cyl(0.22, 0.05, vx, yr - vy, -0.42, "steel_dk", seg=10)
    for vx, vy in ((-2.2, 3.15), (2.6, 5.65)):                                     # rooftop AC units
        env.box(0.9, 0.6, 0.36, vx, yr - vy, -0.86, "cladding", bevel=0.02)
        env.cyl(0.2, 0.04, vx - 0.2, yr - vy, -0.50, "steel_xdk", seg=12)
        env.cyl(0.2, 0.04, vx + 0.22, yr - vy, -0.50, "steel_xdk", seg=12)
    for i in range(2 + phase * 2):                                                  # cable drums on the yard edge
        env.cyl(0.22, 0.18, -4.3 + i * 0.6, YF - 0.95, -0.55, "wood", seg=12, axis="Y")
        env.cyl(0.13, 0.20, -4.3 + i * 0.6, YF - 0.96, -0.55, "copper_dk", seg=12, axis="Y")
    env.box(0.6, 0.45, 0.45, -0.9, YF - 1.0, -0.82, "cladding", bevel=0.02)          # transformer
    # roof walkway with railing and a fixed jib crane over the yard edge (no vehicles)
    env.box(0.7, 7.5, 0.05, -4.1, yr - 4.2, -0.70, "steel_dk", bevel=0)
    env.railing([(-4.45, yr - 0.6, -0.65), (-4.45, yr - 7.9, -0.65)], h=0.3, mat="hazard")
    env.box(0.16, 0.16, 1.5, 1.9, YF - 1.05, -0.82, "teal" if tier else "teal_primer", bevel=0)
    env.box(1.5, 0.12, 0.12, 1.4, YF - 1.05, 0.62, "teal" if tier else "teal_primer", bevel=0)
    env.beam((0.85, YF - 1.05, 0.62), (0.85, YF - 1.05, 0.1), 0.012, "steel_xdk")
    env.box(0.22, 0.18, 0.12, 0.85, YF - 1.05, 0.02, "hazard")
    for i in range(3):
        env.cyl(0.03, 0.20, -1.08 + i * 0.18, YF - 1.0, -0.37, "white_line", seg=6)
    lamps.sort(key=lambda p: (abs(p[0]) + abs(p[1] - 1.5 * ROW)))
    for x, y in lamps[:4]:
        point_lamp(sc, (x + 0.5, y - 1.0, 1.3), energy=70)
    sky_backdrop(fy)


def project(sc, cam, p):
    v = world_to_camera_view(sc, cam, Vector(p))
    W, H = sc.render.resolution_x, sc.render.resolution_y
    return v.x * W, (1 - v.y) * H


def render_scenes():
    for name, cfg in SCENES.items():
        for view in (("world", "card") if name == "full" else ("world",)):
            sc, sun = reset((1080, 2400) if view == "world" else (720, 1280))
            sc.render.film_transparent = False
            site(sc, cfg)
            if view == "world":
                cam = camera(sc, (0.62, 5.0, 0.0), 9.0)
            else:
                cam = camera(sc, (0.62, 2.0, 0.0), 9.0)
            sc.render.filepath = os.path.join(OUT, f"scene-{name}-{view}.png")
            bpy.ops.render.render(write_still=True)
            lay = {"scene": name, "view": view, "slots": []}
            for slot in range(12):
                x, y = slot_xy(slot)
                corners = [project(sc, cam, (x + dx, y + dy, 0)) for dx in (-0.9, 0.9) for dy in (-0.9, 0.9)]
                xs, ys = [c[0] for c in corners], [c[1] for c in corners]
                st = cfg["occ"].get(slot)
                top = project(sc, cam, (x + 0.55, y - 0.2, 1.35 if st else 0.2))
                lay["slots"].append({"slot": slot, "bay": [min(xs), min(ys), max(xs), max(ys)],
                                     "machine": DENSE[slot] if st else None, "stage": st[0] if st else None,
                                     "running": st[1] if st else None,
                                     "state": "occupied" if st else ("build" if slot < cfg["unlocked"] else "locked"),
                                     "plate": [top[0], top[1]]})
            dpos = [project(sc, cam, (3.1 + 1.15 + dx, ROW + 0.4 + dy, 0)) for dx in (-0.85, 0.85) for dy in (-1.7, 1.7)]
            lay["depot"] = [min(p[0] for p in dpos), min(p[1] for p in dpos), max(p[0] for p in dpos), max(p[1] for p in dpos)]
            lay["vein"] = list(project(sc, cam, (-4.1, 2 * ROW, 0.4)))
            json.dump(lay, open(os.path.join(OUT, f"scene-{name}-{view}-layout.json"), "w"), indent=1)


{"tiles": render_tiles, "scenes": render_scenes, "oldtiles": render_old_tiles}[MODE]()
