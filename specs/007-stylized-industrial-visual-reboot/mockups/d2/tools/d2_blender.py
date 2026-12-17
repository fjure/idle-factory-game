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
# Gate A studies (owner 2026-12-17): lighting variant and camera framing are selectable so the pre-rendered plate
# always matches the Unity key light and camera. D2_LIGHT = D (current dusk, default) | A daylight | B warm | C dusk2.
# D2_CAM = "target_x,target_y,ortho" overrides the world-view framing (default 0.62,5.0,9.0).
LIGHT = os.environ.get("D2_LIGHT", "D")
LIGHTS = {
    #       sun colour  sun energy  world colour  world strength  sky ramp (horizon .. zenith)
    "D": ("#ffe2c0", 3.4, "#7a7ca8", 0.55, ("#ffc98a", "#f39a64", "#d8706a", "#9a5872", "#5c4670", "#3a3a5e", "#232842")),
    "A": ("#fff6ea", 4.4, "#b9c3d4", 0.85, ("#f4f1ea", "#dfe6ee", "#c6d4e4", "#a8bed8", "#8eabd0", "#7a9cc8", "#6688bb")),
    "B": ("#ffe4c4", 4.0, "#a8a6b4", 0.75, ("#ffe0b0", "#f6c08a", "#e9a27a", "#c98a7e", "#9a7a8a", "#6e6a86", "#4a4c6e")),
    "C": ("#ffd8b4", 3.8, "#8a90b8", 0.72, ("#ffd29a", "#f6a870", "#e08a72", "#a87088", "#6e5a86", "#484a74", "#2c3256")),
}[LIGHT]
CAM = tuple(float(v) for v in os.environ.get("D2_CAM", "0.62,5.0,9.0").split(","))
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
    "soot": "#3a3236", "refractory": "#b0846a", "brick_hot": "#b25a3a", "steel_blue": "#6f8aa6",
    "teal_primer": "#73888a", "blue_primer": "#7e8894", "cream_primer": "#9a958c", "iron_primer": "#66666c",
}
EMIT = {"warmglass": ("#c98a5a", 0.9), "glow": ("#ff8a3c", 1.5), "lamp": ("#ffd9a0", 4.0), "hot": ("#ff7a2a", 2.2), "screen": ("#5fd0c8", 1.6),
        "beacon": ("#ffb020", 3.0), "lens": ("#fff0d0", 3.0),
        "heat": ("#ff6a24", 0.8), "ember": ("#ff9a40", 2.6)}
MATS = {}


METAL = ("steel", "iron", "copper", "brass", "teal", "press_blue", "robot", "cladding", "rubber")
ROUGH = ("concrete", "brick", "rock", "ore", "gravel", "wood", "tarp", "roof", "soot")


def toon(name, hexcol):
    """Toon ramp x base colour, then contact shading (AO -> baked vertex AO in Unity), material grain (noise ->
    detail swatch in the atlas) and, on metals, one controlled highlight band (ramp row). No PBR."""
    metal = name.startswith(METAL)
    rough = name.startswith(ROUGH)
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
    if metal:                                                  # controlled highlight band on lit metal faces
        x = e.new(0.86)
        x.color = (1.22, 1.17, 1.08, 1)
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs[0].default_value = 1.0
    mul.inputs[6].default_value = srgb(hexcol)
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(diff.outputs[0], s2r.inputs[0])
    nt.links.new(s2r.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], mul.inputs[7])
    # contact shading: ambient occlusion, remapped so creases darken but nothing goes black
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.30
    aor = nt.nodes.new("ShaderNodeMapRange")
    aor.inputs[3].default_value = 0.50
    aor.inputs[4].default_value = 1.0
    nt.links.new(ao.outputs["AO"], aor.inputs[0])
    # material grain: soft noise in object space (wear, mottling); stronger on rough surfaces
    tc = nt.nodes.new("ShaderNodeTexCoord")
    nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = 7.0 if rough else 4.0
    nz.inputs["Detail"].default_value = 3.0
    nzr = nt.nodes.new("ShaderNodeMapRange")
    amp = 0.10 if rough else (0.05 if metal else 0.04)
    nzr.inputs[1].default_value = 0.35
    nzr.inputs[2].default_value = 0.65
    nzr.inputs[3].default_value = 1.0 - amp
    nzr.inputs[4].default_value = 1.0 + amp * 0.6
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    nt.links.new(nz.outputs["Fac"], nzr.inputs[0])
    shade = nt.nodes.new("ShaderNodeMath")
    shade.operation = "MULTIPLY"
    nt.links.new(aor.outputs[0], shade.inputs[0])
    nt.links.new(nzr.outputs[0], shade.inputs[1])
    mul2 = nt.nodes.new("ShaderNodeMix")
    mul2.data_type = "RGBA"
    mul2.blend_type = "MULTIPLY"
    mul2.inputs[0].default_value = 1.0
    nt.links.new(mul.outputs[2], mul2.inputs[6])
    nt.links.new(shade.outputs[0], mul2.inputs[7])
    nt.links.new(mul2.outputs[2], em.inputs[0])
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


def flat_alpha(name, hexcol, alpha):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.surface_render_method = "BLENDED"
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tr = nt.nodes.new("ShaderNodeBsdfTransparent")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs[0].default_value = srgb(hexcol)
    mix = nt.nodes.new("ShaderNodeMixShader")
    mix.inputs[0].default_value = alpha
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
        elif key == "haze":
            MATS[key] = flat_alpha("haze", "#e0a48e", 0.22)
        elif key == "haze_lo":
            MATS[key] = flat_alpha("haze_lo", "#7c6a8a", 0.45)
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

    def box(self, sx, sy, sz, x, y, z, mat, rz=0.0, bevel=0.022, rx=0.0, ry=0.0):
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
    k.cyl(0.20, 0.05, 0, 0, 0.10, "ore", seg=9, r2=0.09)                         # cuttings mound around the hole
    k.box(0.05, 0.05, 0.10, 0, 0, 0.22 + th * (0.55 if running else 0.62) - 0.10, "steel_dk", bevel=0)  # kelly
    if running:
        k.cyl(0.06, 0.03, 0.0, 0.0, 0.14, "ember", seg=8)                         # spark at the bit (drilling)
    if s >= 1:                                                                    # drill pipe rack beside the tower
        for i in range(3 + s):
            k.cyl(0.025, 0.62, -0.34, -0.42 + i * 0.05, 0.16 + (i % 2) * 0.04, "steel_hi" if i % 2 else "steel", seg=6, axis="X")
        for sx in (-0.30, 0.20):
            k.box(0.04, 0.30, 0.10, sx, -0.36, 0.10, "steel_dk", bevel=0)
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
        for i in range(1, int(h / 0.09)):                                          # brick coursing
            k.box(0.83, 0.73, 0.008, 0.0, 0.05, 0.10 + i * 0.09, "brick_dk", bevel=0)
        k.box(0.34, 0.06, 0.24, -0.12, -0.32, 0.16, "refractory", bevel=0.01)
        k.box(0.30, 0.05, 0.20, -0.12, -0.33, 0.18, "steel_xdk", bevel=0)
        k.box(0.24, 0.02, 0.14, -0.12, -0.355, 0.21, glow, bevel=0)                 # fire mouth
        if running:
            k.box(0.40, 0.02, 0.06, -0.12, -0.335, 0.40, "heat", bevel=0)           # heat-tinted lintel
        if s == 1:
            k.cyl(0.36, 0.82, -0.41, 0.05, 0.10 + h, "brick_dk", seg=12, axis="X")
            k.box(0.84, 0.74, 0.04, 0.0, 0.05, 0.10 + h, P, bevel=0)
        k.cyl(0.10, 0.55 + 0.2 * s, 0.24, 0.24, 0.10 + h, P, seg=10)
        k.cyl(0.18, 0.10, 0.24, 0.24, 0.65 + 0.2 * s + h, "steel_xdk", seg=10, r2=0.06)  # hood cap
        k.cyl(0.105, 0.14, 0.24, 0.24, 0.51 + 0.2 * s + h, "soot", seg=10)                # soot-blackened stack top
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
        for i in range(8):                                                        # tuyeres: hot-blast nozzles
            a = math.pi * 2 * i / 8
            k.beam((0.43 * math.cos(a), 0.06 + 0.43 * math.sin(a), 0.62), (0.36 * math.cos(a), 0.06 + 0.36 * math.sin(a), 0.50),
                   0.035, "copper", seg=6)
        if running:                                                               # hearth heat band between brick and shell
            k.cyl(0.405, 0.03, 0.0, 0.06, 0.585, "heat", seg=16)
        for i in range(1, 3):
            k.box(0.93, 0.93, 0.008, 0.0, 0.0, 0.10 + i * 0.075, "brick_dk", bevel=0)
        k.cyl(0.11, 0.08, 0.0, 0.06, top + 0.16, "soot", seg=10)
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
    blank_z = 0.41
    k.box(0.30, 0.26, 0.03, 0, -0.04, blank_z, "ember" if running else "copper_dk", bevel=0.005)    # workpiece in the die
    if s >= 2:                                                                         # box-section side frames with gussets
        for sx in (-1, 1):
            xo = sx * (W / 2 + 0.06)
            k.box(0.10, 0.64, 0.30, xo, 0.02, 0.10, P, bevel=0.02)
            for sy in (-0.26, 0.30):
                k.beam((xo, sy, 0.40), (sx * (W / 2 - 0.02), sy, 0.36 + H * 0.75), 0.06, P)
                k.cyl(0.035, H + crown_h + 0.16, sx * (W / 2 + 0.02), sy - 0.04, 0.30, "steel_hi", seg=8)   # tie rods
                k.cyl(0.055, 0.05, sx * (W / 2 + 0.02), sy - 0.04, 0.46 + H + crown_h, "steel_xdk", seg=6)   # nuts
        for i in range(4):
            k.cyl(0.04, W * 0.6, -W * 0.3, -0.42 - i * 0.07, 0.26, "steel_hi", seg=8, axis="X")
        k.box(W * 0.62, 0.30, 0.04, 0, -0.52, 0.20, "steel_dk", bevel=0)
    if s >= 3:                                                                         # double crown, 4 cylinders, cushion
        k.box(W + 0.20, 0.66, 0.12, 0, 0.02, 0.36 + H + crown_h, "steel_dk", bevel=0.02)
        for sx in (-0.34, 0.34):
            k.cyl(0.075, 0.30, sx, 0.02, 0.48 + H + crown_h, "steel", seg=12)
            k.cyl(0.08, 0.04, sx, 0.02, 0.76 + H + crown_h, T, seg=12)
        for sx in (-0.34, -0.18, 0.18, 0.34):
            k.beam((sx, 0.12, 0.70 + H + crown_h), (sx * 0.4, 0.36, 0.86 + H + crown_h), 0.025, "rubber", seg=6)
        k.box(W * 0.7, 0.50, 0.10, 0, -0.02, 0.10, "steel_xdk", bevel=0.01)                 # die cushion under the bed
        k.box(0.36, 0.34, 0.42, -0.56, 0.40, 0.10, P, bevel=0.02)
        k.cyl(0.10, 0.36, -0.56, 0.40, 0.52, "steel", seg=10)
        k.beam((-0.40, 0.40, 0.50), (-0.18, 0.10, 0.36 + H + crown_h + 0.1), 0.03, "copper", seg=6)
        for sx in (-0.52, 0.52):
            k.box(0.05, 0.05, 0.55, sx, -0.62, 0.10, "steel_xdk", bevel=0)
            k.box(0.02, 0.02, 0.40, sx + (0.03 if sx < 0 else -0.03), -0.62, 0.18, "lamp" if running else "steel_xdk", bevel=0)
        k.box(W + 0.16, 0.24, 0.03, 0, 0.40, 0.48 + H + crown_h, "steel", bevel=0)
        k.railing([(-W / 2 - 0.08, 0.52, 0.51 + H + crown_h), (W / 2 + 0.08, 0.52, 0.51 + H + crown_h)], h=0.16, mat=T)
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


DEPOT_FILL = {"empty": 0, "low": 4, "high": 10, "full": 15}      # visible pallets per game fill state
DEPOT_GAUGE = {"empty": 0, "low": 1, "high": 3, "full": 4}


def depot(k, fill, t, w=1.9, d=2.9):
    """Automated high-bay store, rack faces turned to the camera.
    Front: intake station (roller conveyor fed by the spine, transfer table, light curtain).
    Then a low rack block (2 levels), the stacker-crane aisle, and a tall rack block (levels 1-3 used).
    Pallets fill the 15 visible bays in a fixed order: EMPTY 0, LOW 4, HIGH 10, FULL 15; gauge 0/1/3/4 steps.
    Finish tiers: 0 primer, 1 painted with hazard beams, 2 enamel + clad end walls + brass, 3 control cabin, canopy."""
    n, steps = DEPOT_FILL[fill], DEPOT_GAUGE[fill]
    rack = {0: "primer", 1: "teal", 2: "teal_enamel", 3: "teal_enamel"}[t]
    beamc = {0: "steel", 1: "hazard", 2: "hazard", 3: "brass"}[t]
    k.box(w, d, 0.12, 0, 0, 0, "concrete_hi", bevel=0.03)
    k.box(w + 0.02, 0.03, 0.05, 0, -d / 2, 0.09, "steel_hi" if t < 2 else "brass", bevel=0)
    bw, nb = 0.46, 3
    xs = [(-1 + i) * bw for i in range(nb)]
    yA, yB = -d / 2 + 1.55, d / 2 - 0.55
    lvA, lvB = 2, 4
    LV = 0.34

    def rack_block(y, levels, depth=0.46):
        for i in range(nb + 1):
            x = -nb * bw / 2 + i * bw
            for dy in (-depth / 2, depth / 2):
                k.box(0.035, 0.035, 0.10 + levels * LV, x, y + dy, 0.12, rack, bevel=0)
            k.beam((x, y - depth / 2, 0.15), (x, y + depth / 2, 0.10 + levels * LV), 0.02, rack)
        for lv in range(levels + 1):
            z = 0.12 + 0.06 + lv * LV
            for dy in (-depth / 2, depth / 2):
                k.box(nb * bw, 0.03, 0.03, 0, y + dy, z, beamc if lv else "steel_dk", bevel=0)
    rack_block(yA, lvA)
    rack_block(yB, lvB)
    slots = [(yA, lv, i) for lv in range(lvA) for i in range(nb)] + [(yB, lv, i) for lv in range(1, lvB) for i in range(nb)]
    for j, (y, lv, i) in enumerate(slots):
        if j >= n:
            break
        z = 0.12 + 0.09 + lv * LV
        k.box(0.38, 0.40, 0.04, xs[i], y, z, "wood", bevel=0)
        load = ("copper", "steel_hi", "copper_dk", "steel_blue")[(j * 3 + i) % 4]
        k.box(0.34, 0.36, 0.22, xs[i], y, z + 0.04, load, bevel=0.02)
        if j % 3 == 0:
            k.box(0.35, 0.37, 0.02, xs[i], y, z + 0.17, "white_line", bevel=0)               # strapping band
    # stacker crane in the aisle between the blocks: rails, mast on a travelling base, lifting carriage
    ya = (yA + yB) / 2
    k.box(nb * bw + 0.3, 0.06, 0.03, 0, ya, 0.12, "steel_xdk", bevel=0)
    Hm = 0.12 + lvB * LV + 0.16
    cx = {"empty": -0.5, "low": 0.25, "high": -0.15, "full": 0.45}[fill]
    k.box(0.30, 0.16, 0.10, cx, ya, 0.13, "steel_dk")
    for dx in (-0.06, 0.06):
        k.box(0.05, 0.08, Hm - 0.22, cx + dx, ya, 0.23, "hazard" if t < 3 else "brass", bevel=0)
    k.box(0.22, 0.12, 0.08, cx, ya, Hm, "steel_dk")
    k.box(nb * bw + 0.3, 0.05, 0.05, 0, ya, Hm + 0.06, "steel_xdk", bevel=0)
    cz = 0.12 + 0.09 + (2 if fill in ("high", "full") else 1) * LV
    k.box(0.20, 0.14, 0.14, cx, ya - 0.02, cz, "steel_dk")
    for dx in (-0.07, 0.07):
        k.box(0.035, 0.30, 0.02, cx + dx, ya - 0.10, cz, "steel_hi", bevel=0)
    if fill in ("low", "high"):                                                       # crane carrying a pallet
        k.box(0.30, 0.30, 0.18, cx, ya - 0.10, cz + 0.03, "copper", bevel=0.02)
    k.box(0.05, 0.05, 0.05, cx, ya, Hm + 0.08, "beacon" if fill != "empty" else "steel_dk", bevel=0)
    # intake station at the front: roller conveyor from the spine (left), transfer table, light curtain
    iy = -d / 2 + 0.50
    k.box(w - 0.24, 0.42, 0.22, 0.0, iy, 0.12, "steel_dk", bevel=0.01)
    for i in range(13):
        k.cyl(0.03, 0.42, -0.72 + i * 0.12, iy - 0.21, 0.35, "steel_hi", seg=6, axis="Y")
    k.box(0.08, 0.46, 0.06, -w / 2 + 0.16, iy, 0.36, "hazard", bevel=0)
    if fill != "empty":                                                               # a pallet arriving
        k.box(0.36, 0.36, 0.04, -0.30, iy, 0.38, "wood", bevel=0)
        k.box(0.32, 0.32, 0.20, -0.30, iy, 0.42, "steel_blue", bevel=0.02)
    k.box(0.46, 0.46, 0.10, 0.48, iy + 0.02, 0.12, "steel_xdk", bevel=0.01)           # transfer table to the aisle
    for sx in (0.22, 0.74):                                                          # light-curtain posts
        k.box(0.04, 0.04, 0.46, sx, iy + 0.30, 0.12, "steel_xdk", bevel=0)
        k.box(0.015, 0.015, 0.36, sx + 0.02, iy + 0.28, 0.16, "screen", bevel=0)
    for i in range(7):
        k.box(0.10, 0.30, 0.02, -w / 2 + 0.20 + i * 0.24, -d / 2 + 0.12, 0.12, "hazard", rz=0.5, bevel=0)
    # fill gauge: four lamps, exact to the game state; amber when FULL (storage-full warning matches)
    gx, gy = w / 2 - 0.12, (iy + yA) / 2 + 0.05
    k.box(0.14, 0.10, 1.04, gx, gy, 0.12, "steel_xdk", bevel=0.01)
    for i in range(4):
        k.box(0.10, 0.02, 0.20, gx, gy - 0.055, 0.20 + i * 0.23,
              ("beacon" if fill == "full" else "screen") if i < steps else "steel_dk", bevel=0)
    if t >= 2:                                                                        # clad end walls, brass trim
        for sx in (-1, 1):
            k.box(0.03, 0.50, 0.12 + lvB * LV, sx * (nb * bw / 2 + 0.03), yB, 0.12, "teal_enamel", bevel=0)
            k.box(0.035, 0.52, 0.04, sx * (nb * bw / 2 + 0.03), yB, 0.24 + lvB * LV, "brass", bevel=0)
        k.box(0.30, 0.02, 0.14, -0.40, -d / 2 + 0.03, 0.30, "brass", bevel=0.005)
    if t >= 3:                                                                        # control cabin + intake canopy
        cxp, cyp = w / 2 - 0.30, yA - 0.02
        k.box(0.36, 0.30, 0.36, -cxp, cyp - 0.42, 0.12, "cladding", bevel=0.02)
        k.box(0.30, 0.02, 0.16, -cxp, cyp - 0.575, 0.30, "warmglass", bevel=0)
        k.box(0.40, 0.34, 0.04, -cxp, cyp - 0.42, 0.48, "brass", bevel=0.01)
        k.box(w - 0.2, 0.60, 0.03, 0.0, iy, 0.80, "roof", bevel=0.01)
        for sx in (-1, 1):
            k.box(0.04, 0.04, 0.68, sx * (w / 2 - 0.14), iy - 0.26, 0.12, "brass", bevel=0)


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
    bg.inputs[0].default_value = srgb(LIGHTS[2])
    bg.inputs[1].default_value = LIGHTS[3]
    sc.world = w
    sun = bpy.data.lights.new("key", "SUN")
    sun.energy = LIGHTS[1]
    sun.color = srgb(LIGHTS[0])[:3]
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
CELL, ROW = 2.0, float(os.environ.get("D2_ROW", "3.6"))     # Gate A camera studies may vary the row pitch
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
    skyc = LIGHTS[4]
    e[0].position, e[0].color = 0.08, srgb(skyc[0])
    e[1].position, e[1].color = 0.86, srgb(skyc[6])
    for pos, col in zip((0.16, 0.27, 0.40, 0.56, 0.70), skyc[1:6]):
        x = e.new(pos)
        x.color = srgb(col)
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs[2], rp.inputs[0])
    nt.links.new(rp.outputs[0], em.inputs[0])
    nt.links.new(em.outputs[0], o.inputs[0])
    sky.box(60, 0.2, 16, 0, fy + 4.0, 0.0, "concrete", bevel=0)
    sky.parts[-1].data.materials[0] = smat
    sun = emissive("sun", "#ffe0a8", 1.6)
    sky.cyl(1.1, 0.05, -5.2, fy + 3.6, 2.2, "concrete", seg=24, axis="Y")               # low sun behind the skyline
    sky.parts[-1].data.materials[0] = sun
    cl = emissive("cloud", "#f2a888", 1.0)
    cl2 = emissive("cloud2", "#a8708a", 1.0)
    for cx, cz, w, m in ((-3.0, 4.3, 5.5, cl), (3.5, 4.9, 7.0, cl2), (-7.0, 5.6, 4.0, cl2), (6.5, 3.9, 3.0, cl),
                         (0.5, 6.4, 6.0, cl2)):
        sky.box(w, 0.1, 0.10, cx, fy + 3.7, cz, "concrete", bevel=0)
        sky.parts[-1].data.materials[0] = m
    sky.box(60, 0.05, 0.55, 0, fy + 2.3, 2.45, "haze", bevel=0)                          # haze between hall and skyline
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
    """Factory site that grows with existing game state only:
    phase (from factory level: 4/8/12 unlocked bays -> 0/1/2) builds foundations, hall cladding, pipe bridge,
    masts, maintenance bay and the lower works; the finish tier (prestige) refines railings, tank and trims;
    depot fill drives the store. No new save data, no bonuses, no machine-to-machine transport (FR-024)."""
    tier, phase = cfg["tier"], cfg["phase"]
    unlocked = cfg["unlocked"]
    env = Kit("site", cast_shadow=True, env=True)
    X0, X1 = -3.1, 3.1
    YF, YB = -1.3, 3 * ROW + 1.3
    rail_m = "hazard" if tier < 2 else "brass"
    # ground: lower yard and the raised works slab (retaining wall)
    env.box(26, 7.5, 0.82, 0.8, YF - 3.8, -1.64, "concrete_dk", bevel=0)
    env.box(14, YB - YF + 2.6, 0.82, 0.8, (YF + YB) / 2 + 0.6, -0.82, "concrete_dk", bevel=0.02)
    env.box(14, YB - YF + 2.6, 0.06, 0.8, (YF + YB) / 2 + 0.6, -0.06, "concrete", bevel=0.02)
    for i in range(-6, 8):
        env.box(0.025, YB - YF + 2.6, 0.004, 0.8 + i * 1.0, (YF + YB) / 2 + 0.6, 0.0, "concrete_dk", bevel=0)
    for i in range(9):                                                   # retaining wall pilasters (irregular)
        env.box(0.24, 0.10, 0.80, -5.6 + i * 1.55 + (0.3 if i % 3 == 1 else 0), YF - 0.72, -0.82, "concrete", bevel=0.01)
    # foundations grow row by row: finished epoxy floor under unlocked rows, raw pour + formwork under locked rows
    rows_open = (unlocked + 2) // 3
    for r in range(4):
        y = (3 - r) * ROW
        y0, y1 = y - ROW / 2, y + ROW / 2
        if r == 0:
            y1 = YB
        if r == 3:
            y0 = YF
        if r < rows_open:
            env.box(X1 - X0 + 0.3, y1 - y0, 0.04, 0, (y0 + y1) / 2, -0.02, "epoxy", bevel=0.01)
        else:
            env.box(X1 - X0 + 0.3, y1 - y0, 0.03, 0, (y0 + y1) / 2, -0.02, "concrete_pit", bevel=0)
            for sx in (X0 - 0.12, X1 + 0.12):                                     # timber formwork edge
                env.box(0.08, y1 - y0, 0.10, sx, (y0 + y1) / 2, 0.0, "wood", bevel=0.01)
            for i in range(10):                                                   # rebar starters
                env.cyl(0.012, 0.18, X0 + 0.3 + i * 0.62, y0 + 0.25, 0.0, "copper_dk", seg=5)
    env.box(X1 - X0 + 0.34, 0.05, 0.05, 0, YF, 0.0, "steel_hi" if tier < 2 else "brass", bevel=0)
    # aisles: channels exist only where the floor is finished; locked rows keep an open trench
    for r in range(4):
        y = (3 - r) * ROW - 1.80
        if r >= rows_open and r > 0:
            env.box(X1 - X0 - 0.2, 0.30, 0.02, 0.0, y, -0.01, "concrete_dk", bevel=0)
            continue
        env.box(X1 - X0 + 0.2, 0.70, 0.005, 0, y, 0.02, "epoxy_dk", bevel=0)
        utility_trench(env, X0 + 0.1, X1 - 0.1, y)
        for e in (-0.33, 0.33):
            env.box(X1 - X0 + 0.1, 0.035, 0.008, 0, y + e, 0.02, "line", bevel=0)
    # spine channel into the depot intake, only along finished rows
    ys0 = YF + 0.3
    ys1 = min(YB - 0.3, (3 - (rows_open - 1)) * ROW - ROW / 2 + ROW) if rows_open < 4 else YB - 0.3
    ys1 = YB - 0.3 if rows_open >= 4 else max(ys1, 2 * ROW)
    utility_trench(env, ys0, ys1, X1 + 0.05, along="Y")
    occ = cfg["occ"]
    for slot in range(12):
        x, y = slot_xy(slot)
        if slot in occ:
            env.box(0.18, 0.95, 0.035, x + 0.45, y - 1.20, 0.02, "steel", bevel=0.01)      # covered feed duct
            env.box(0.20, 0.10, 0.05, x + 0.45, y - 0.78, 0.02, "steel_dk", bevel=0.01)
            continue
        if slot < unlocked:                                            # build here: open pit, dashed outline
            env.box(1.66, 1.66, 0.02, x, y, -0.005, "concrete_pit", bevel=0)
            for a_ in range(6):
                f = -0.75 + a_ * 0.30
                for (bx, by, w_, d_) in ((x + f + 0.09, y - 0.83, 0.16, 0.05), (x + f + 0.09, y + 0.83, 0.16, 0.05),
                                         (x - 0.83, y + f + 0.09, 0.05, 0.16), (x + 0.83, y + f + 0.09, 0.05, 0.16)):
                    env.box(w_, d_, 0.02, bx, by, 0.01, "white_line", bevel=0)
            for sx, sy in ((-0.55, -0.55), (0.55, -0.55), (-0.55, 0.55), (0.55, 0.55)):
                env.cyl(0.03, 0.05, x + sx, y + sy, 0.0, "steel_dk", seg=6)
        else:                                                          # locked: tarp-covered bay, sandbags
            env.box(1.62, 1.62, 0.10, x, y, 0.0, "tarp", bevel=0.05)
            for i in range(4):
                env.box(1.58, 0.06, 0.03, x, y - 0.60 + i * 0.40, 0.09, "tarp_hi", bevel=0.01)
            for sx, sy in ((-0.76, -0.76), (0.76, -0.76), (-0.76, 0.76), (0.76, 0.76)):
                env.box(0.22, 0.14, 0.10, x + sx, y + sy, 0.06, "wood", bevel=0.04)
    lamps = []
    for slot, (stage, running) in (() if cfg.get("env_only") else occ.items()):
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
            grid_plane(pd, 2.0, 1.5, x, y - 0.6, 0.03, "pool")
    # back maintenance walkway; railing
    env.box(X1 - X0 + 2.0, 0.8, 0.10, 0.6, YB + 0.10, 0.0, "steel_dk", bevel=0.01)
    for j in range(7):                                                   # lengthwise walkway grating (no cross slats)
        env.box(X1 - X0 + 1.96, 0.05, 0.02, 0.6, YB - 0.22 + j * 0.105, 0.10, "steel", bevel=0)
    for i in range(int((X1 - X0 + 2.0) / 1.2) + 1):                       # panel joints every 1.2 m
        env.box(0.04, 0.78, 0.025, X0 - 0.4 + i * 1.2, YB + 0.10, 0.10, "steel_dk", bevel=0)
    env.railing([(X0 - 0.4, YB + 0.5, 0.10), (X1 + 1.6, YB + 0.5, 0.10)], h=0.36, mat=rail_m)
    env.railing([(X0 - 1.0, YF - 0.62, 0.0), (X1 + 3.0, YF - 0.62, 0.0)], h=0.34, mat=rail_m)
    # pipe bridge grows: 3 frames + 1 line early; 6 frames + 4 lines and the drop to the depot later; cable tray at full
    py = YB + 1.1
    nframes = (3, 6, 6)[phase]
    for i in range(nframes):
        x = X0 - 0.6 + i * 1.75
        for dy in (0.0, 0.9):
            env.box(0.12, 0.12, 2.0, x, py + dy, 0.0, "steel_dk", bevel=0)
        env.box(0.14, 1.06, 0.12, x, py + 0.45, 1.9, "steel_dk", bevel=0)
        env.box(0.14, 1.06, 0.08, x, py + 0.45, 1.30, "steel_dk", bevel=0)
        env.beam((x, py, 0.3), (x, py + 0.9, 1.3), 0.05, "steel_xdk")
    length = (3.6, 10.4, 10.4)[phase]
    lines = ((0.15, 2.02, 0.16, "steel_hi"), (0.55, 2.02, 0.12, "copper"), (0.80, 2.0, 0.09, "teal"), (0.30, 1.38, 0.10, "steel"))
    for dy, dz, r, m in lines[: (1, 4, 4)[phase]]:
        env.cyl(r, length, X0 - 0.8, py + dy, dz + r, m, seg=14, axis="X")
        for i in range(int(length / 1.1)):
            env.cyl(r + 0.03, 0.06, X0 - 0.6 + i * 1.1, py + dy, dz + r, "steel_dk", seg=14, axis="X")
    if phase >= 1:
        env.cyl(0.12, 2.1, X1 + 2.4, py + 0.55, 0.0, "copper", seg=12)
        env.cyl(0.16, 2.2, X1 + 2.4, py + 0.15, 0.0, "steel_hi", seg=12)
    if phase >= 2:
        env.box(10.4, 0.30, 0.05, X0 + 4.4, py + 0.45, 2.45, "steel_xdk", bevel=0)
        for i in range(26):
            env.box(0.05, 0.30, 0.06, X0 - 0.6 + i * 0.4, py + 0.45, 2.50, "copper_dk", bevel=0)
    if phase == 0:                                                       # unfinished bridge end: stacked beams
        for i in range(4):
            env.box(2.0, 0.14, 0.14, X1 - 1.2, py - 0.4 + i * 0.05, 0.0 + i * 0.14, "steel_dk", bevel=0.01)
    # hall facade: steel frame always; cladding grows with phase; doors and band; prestige colour band
    fy = py + 2.0
    clad_to = (4, 8, 9)[phase]
    env.box(18, 0.3, 2.6, 0.8, fy, 0.0, "steel_xdk" if phase == 0 else "cladding", bevel=0)
    for i in range(10):
        bx = -7.2 + i * 1.8
        env.box(0.22, 0.28, 2.7, bx, fy - 0.22, 0.0, "steel_xdk", bevel=0)
        if i < clad_to:
            for j in range(9):
                env.box(0.06, 0.04, 1.45, bx + 0.1 + j * 0.2, fy - 0.16, 1.12, "steel_dk" if j % 2 else "cladding", bevel=0)
        else:                                                            # open bays: bracing and scaffold
            env.beam((bx, fy - 0.2, 0.2), (bx + 1.8, fy - 0.2, 2.5), 0.05, "steel_dk")
            for zz in (0.8, 1.6):
                env.box(1.8, 0.35, 0.04, bx + 0.9, fy - 0.45, zz, "wood", bevel=0)
            env.box(0.04, 0.04, 2.2, bx + 0.9, fy - 0.62, 0.0, "hazard", bevel=0)
    env.box(18, 0.06, 1.1, 0.8, fy - 0.17, 0.0, "concrete_dk", bevel=0)
    doors = ((-2.6,), (-2.6, 4.0), (-2.6, 4.0))[phase]
    for dx in doors:
        env.box(1.5, 0.05, 1.9, dx, fy - 0.26, 0.0, "steel_xdk", bevel=0)
        for i in range(12):
            env.box(1.46, 0.06, 0.03, dx, fy - 0.28, 0.1 + i * 0.15, "roof", bevel=0)
        env.box(0.18, 0.10, 0.06, dx, fy - 0.34, 2.05, "lamp")
        grid_plane(Kit("dpool", cast_shadow=False), 2.2, 1.4, dx, fy - 1.0, 0.03, "pool")
    if phase >= 1:
        env.box(18.0, 0.04, 0.14, 0.8, fy - 0.19, 2.30, "teal" if tier < 2 else "teal_enamel", bevel=0)
    if tier >= 2:
        env.box(18.0, 0.04, 0.04, 0.8, fy - 0.20, 2.46, "brass", bevel=0)
    env.box(18.2, 0.9, 0.16, 0.8, fy - 0.1, 2.6, "steel_xdk", bevel=0)
    # tank (left back): primer early, painted, enamel + brass bands with prestige
    tx, ty = X0 - 1.0, YB + 0.3
    env.cyl(0.60, 1.7, tx, ty, 0.0, ("primer", "steel", "teal_enamel", "teal_enamel")[tier], seg=20)
    env.cyl(0.62, 0.20, tx, ty, 1.7, "steel_dk", seg=20, r2=0.30)
    for z in (0.45, 0.9, 1.35):
        env.cyl(0.615, 0.04, tx, ty, z, "brass" if tier >= 2 else "steel_dk", seg=20)
    env.box(0.10, 0.05, 1.8, tx + 0.60, ty - 0.20, 0.0, "hazard", bevel=0)
    # light masts: irregular, more with phase (lens emissive + pool decal; no real light)
    masts = [(X0 - 0.7, 2 * ROW - 1.6), (X1 + 2.15, 2 * ROW + 1.3), (X0 - 0.5, 0.2), (X1 + 1.95, -0.9)][: (1, 2, 4)[phase]]
    for mx, my in masts:
        m = Kit("mast", cast_shadow=True, env=True)
        m.box(0.36, 0.36, 0.12, 0, 0, 0.0, "concrete_hi", bevel=0.03)
        m.lattice(0.12, 0.05, 2.6, 0.12, "steel_dk", levels=5, xbrace=True, t=0.03)
        m.box(0.46, 0.20, 0.10, 0.0, -0.05, 2.72, "steel_xdk")
        m.box(0.40, 0.02, 0.06, 0.0, -0.16, 2.74, "lens")
        m.root.location = (mx, my, 0)
        grid_plane(Kit("mpool", cast_shadow=False), 3.2, 2.6, mx + (0.9 if mx < 0 else -0.9), my - 0.7, 0.035, "pool")
    # maintenance bay beside the depot intake (phase 1+): tool cabinet, spare-part rack, hoist frame
    if phase >= 1:
        mx, my = X1 + 1.15, -0.55
        env.box(1.5, 1.1, 0.02, mx, my, 0.0, "epoxy_dk", bevel=0)
        for e in (-0.55, 0.55):
            env.box(1.5, 0.04, 0.012, mx, my + e, 0.02, "line", bevel=0)
        env.box(0.40, 0.25, 0.55, mx - 0.45, my + 0.35, 0.0, "teal" if tier < 2 else "teal_enamel", bevel=0.02)
        env.box(0.55, 0.30, 0.62, mx + 0.25, my + 0.38, 0.0, "steel_dk", bevel=0.01)
        for lv in range(3):
            env.box(0.50, 0.26, 0.12, mx + 0.25, my + 0.38, 0.06 + lv * 0.20, ("copper", "steel_hi", "copper_dk")[lv], bevel=0.01)
        if phase >= 2:
            for sx in (-0.7, 0.7):
                env.box(0.06, 0.06, 1.2, mx + sx, my - 0.3, 0.0, "hazard", bevel=0)
            env.box(1.5, 0.08, 0.10, mx, my - 0.3, 1.2, "hazard", bevel=0)
            env.box(0.16, 0.12, 0.10, mx + 0.2, my - 0.3, 1.08, "steel_dk")
    # ore vein at the left edge (Mine button target); nothing links it to the Miners
    for vx, vy, r, h in ((-4.25, 2 * ROW, 0.62, 0.62), (-3.95, 2 * ROW - 1.0, 0.48, 0.42), (-4.35, 2 * ROW + 1.0, 0.44, 0.48),
                         (-3.75, 2 * ROW + 0.5, 0.30, 0.28)):
        env.cyl(r, h, vx, vy, -0.02, "rock", seg=7, r2=r * 0.42)
        env.cyl(r * 0.5, h * 0.72, vx + 0.16, vy - 0.14, 0.0, "ore", seg=6, r2=r * 0.18)
        env.cyl(r * 0.22, h * 0.5, vx - 0.10, vy - 0.30, 0.0, "copper", seg=5, r2=0.02)
    if not cfg.get("env_only"):
        dk = Kit("depot", cast_shadow=False)
        depot(dk, cfg["fill"], tier, w=1.7, d=3.6)
        dk.blob(1.0, 1.8)
        place(dk, X1 + 1.15, ROW + 0.4, 0.0)
    lower_works(env, phase, tier, YF)
    lamps.sort(key=lambda p: (abs(p[0]) + abs(p[1] - 1.5 * ROW)))
    for x, y in lamps[:4]:
        point_lamp(sc, (x + 0.5, y - 1.0, 1.3), energy=70)
    sky_backdrop(fy)


def utility_trench(env, a, b, c, along="X"):
    """Utility trench (V04): a closed service duct, not a conveyor. Concrete kerbs, long checker-plate covers in
    1.2 m segments with recessed lifting handles, a lengthwise grating strip, and an inspection hatch with a
    cable junction box every 2.4 m. No transverse slats, no rollers, nothing that suggests moving goods."""
    L = b - a
    n = max(1, round(L / 1.2))
    seg = L / n

    def bx(u0, lu, wv, h, z, mat, dv=0.0, bevel=0.0):
        if along == "X":
            env.box(lu, wv, h, a + u0 + lu / 2, c + dv, z, mat, bevel=bevel)
        else:
            env.box(wv, lu, h, c + dv, a + u0 + lu / 2, z, mat, bevel=bevel)
    bx(0, L, 0.42, 0.03, 0.0, "concrete_hi", bevel=0.01)                              # kerbs
    for i in range(n):
        u = i * seg
        bx(u + 0.02, seg - 0.04, 0.24, 0.025, 0.03, "steel", dv=-0.04, bevel=0.006)     # checker-plate cover
        bx(u + seg / 2 - 0.05, 0.10, 0.03, 0.006, 0.055, "steel_xdk", dv=-0.04)         # lifting handle recess
        bx(u + 0.02, seg - 0.04, 0.07, 0.02, 0.03, "steel_xdk", dv=0.13)                # lengthwise grating strip
        if i % 2 == 1:                                                                 # inspection hatch + junction box
            bx(u + seg / 2 - 0.14, 0.28, 0.26, 0.03, 0.035, "steel_dk", dv=-0.04, bevel=0.006)
            bx(u + seg / 2 - 0.06, 0.12, 0.10, 0.10, 0.03, "teal_dk", dv=0.25, bevel=0.01)


def lower_works(env, phase, tier, YF):
    """Lower yard below the retaining wall, asymmetric and growing with phase:
    early a workshop shell and a materials yard; mid adds the boiler house with its stack and a link stair to the
    works slab; full adds a short sawtooth bay, a jib crane and the transformer compound. Roofs stay below the slab
    edge so nothing covers the front row; no vehicles (World Bible §4), no lit background (only foreground glazing)."""
    z0 = -0.82
    yr = YF - 1.0
    # yard surface details: painted walkway, drainage channel, bollards
    env.box(13.0, 0.40, 0.004, 0.0, yr - 0.15, z0 + 0.002, "epoxy_dk", bevel=0)
    env.box(1.2, 0.22, 0.01, 1.4, yr - 4.6, z0 + 0.002, "steel_xdk", bevel=0)          # drain grate
    # second terrace: the yard ends in a retaining wall; below lies a darker, hazy lower district (depth layer)
    ye = yr - 4.3
    env.box(26, 0.3, 1.6, 0.8, ye, z0 - 1.6, "concrete_dk", bevel=0)
    for i in range(12):
        env.box(0.22, 0.10, 1.56, -8.0 + i * 1.6 + (0.4 if i % 4 == 2 else 0), ye - 0.18, z0 - 1.6, "concrete", bevel=0)
    env.railing([(-9.0, ye, z0), (11.0, ye, z0)], h=0.3, mat="steel")
    zl = z0 - 1.6
    env.box(26, 9, 0.02, 0.8, ye - 4.6, zl, "concrete_dk", bevel=0)
    for bx, by, w, d, h, m in ((-5.6, ye - 1.6, 3.4, 2.2, 0.9, "cladding"), (-2.2, ye - 2.4, 2.6, 3.2, 0.6, "brick"),
                               (0.6, ye - 1.4, 2.0, 1.6, 1.1, "roof"), (3.1, ye - 2.0, 2.8, 2.6, 0.7, "cladding"),
                               (6.0, ye - 1.5, 2.4, 2.0, 1.0, "brick"), (-4.4, ye - 4.6, 3.0, 2.4, 0.8, "roof"),
                               (1.6, ye - 4.4, 3.6, 2.2, 0.5, "brick"), (5.4, ye - 4.8, 2.6, 2.6, 0.9, "cladding")):
        env.box(w, d, h, bx, by, zl, m, bevel=0.02)
        env.box(w + 0.08, d + 0.08, 0.05, bx, by, zl + h, "steel_xdk", bevel=0)
    for vx, vy in ((-5.0, ye - 1.3), (3.6, ye - 1.7), (-1.8, ye - 2.2)):
        env.cyl(0.15, 0.25, vx, vy, zl + 0.9, "steel", seg=8)
    env.cyl(0.14, 2.2, -2.6, ye - 3.0, zl, "brick", seg=10, r2=0.10)
    env.box(30, 12, 0.05, 0.8, ye - 6.0, zl + 1.25, "haze_lo", bevel=0)                 # atmospheric separation
    for i in range(5):
        env.cyl(0.05, 0.30, -0.4 + i * 0.55, yr - 0.45, z0, "hazard", seg=8)
    # workshop A (left, always): brick base, clad upper, flat roof with parapet, skylight strip and vents
    ax, ay, aw, ad = -3.6, yr - 2.4, 3.8, 3.0
    env.box(aw, ad, 0.30, ax, ay, z0, "brick", bevel=0.01)
    env.box(aw, ad, 0.32, ax, ay, z0 + 0.30, "cladding" if phase else "steel_xdk", bevel=0.01)
    for i in range(int(aw / 0.2)):
        env.box(0.05, 0.03, 0.28, ax - aw / 2 + 0.1 + i * 0.2, ay + ad / 2 + 0.01, z0 + 0.32, "steel_dk", bevel=0)
    env.box(aw + 0.1, ad + 0.1, 0.06, ax, ay, z0 + 0.62, "roof", bevel=0.01)
    for sx in (-1, 1):
        env.box(aw + 0.1, 0.06, 0.08, ax, ay + sx * (ad / 2 + 0.02), z0 + 0.68, "concrete", bevel=0)
    env.box(0.06, ad, 0.08, ax - aw / 2, ay, z0 + 0.68, "concrete", bevel=0)
    env.box(0.5, ad - 0.5, 0.10, ax + 0.6, ay, z0 + 0.68, "glass", bevel=0.01)
    env.box(0.44, ad - 0.6, 0.02, ax + 0.6, ay, z0 + 0.78, "warmglass" if phase else "glass", bevel=0)
    for vx, vy in ((ax - 0.8, ay + 0.5), (ax - 0.2, ay - 0.6)):
        env.cyl(0.13, 0.20, vx, vy, z0 + 0.68, "steel", seg=10)
        env.cyl(0.18, 0.04, vx, vy, z0 + 0.88, "steel_dk", seg=10)
    env.box(1.0, 0.05, 0.55, ax + 0.6, ay + ad / 2 + 0.03, z0, "steel_xdk", bevel=0)              # door to the yard
    env.box(0.16, 0.08, 0.05, ax + 0.6, ay + ad / 2 + 0.07, z0 + 0.58, "lamp")
    grid_plane(Kit("wpool", cast_shadow=False), 1.8, 1.2, ax + 0.6, ay + ad / 2 + 0.6, z0 + 0.01, "pool")
    if phase == 0:                                                     # materials yard: beams, gravel, formwork panels
        for i in range(5):
            env.box(1.8, 0.14, 0.12, 0.7, yr - 1.2 - i * 0.16, z0 + (i % 2) * 0.12, "steel_dk", bevel=0.01)
        env.cyl(0.9, 0.45, 2.7, yr - 2.4, z0, "gravel", seg=9, r2=0.15)
        for i in range(3):
            env.box(1.2, 0.08, 0.7, 4.2, yr - 1.4 - i * 0.12, z0, "wood", rx=math.radians(-12), bevel=0.01)
    if phase >= 1:                                                     # boiler house with stack (centre-right)
        bx, by = 0.9, yr - 2.6
        env.box(1.6, 1.8, 0.62, bx, by, z0, "brick", bevel=0.01)
        for i in range(1, 7):
            env.box(1.61, 1.81, 0.006, bx, by, z0 + i * 0.09, "brick_dk", bevel=0)
        env.box(1.7, 1.9, 0.08, bx, by, z0 + 0.62, "roof", bevel=0.01)
        env.cyl(0.18, 1.9, bx - 0.4, by - 0.3, z0 + 0.62, "brick", seg=12, r2=0.13)
        env.cyl(0.15, 0.20, bx - 0.4, by - 0.3, z0 + 2.45, "soot", seg=12)
        for zz in (1.0, 1.6):
            env.cyl(0.165, 0.04, bx - 0.4, by - 0.3, z0 + zz, "steel_dk", seg=12)
        for i in range(3):
            env.box(0.22, 0.04, 0.20, bx + 0.1 + i * 0.35 - 0.3, by + 0.91, z0 + 0.25, "warmglass", bevel=0)
        env.beam((bx + 0.8, by + 0.6, z0 + 0.55), (bx + 0.8, YF - 0.80, z0 + 0.55), 0.08, "copper", seg=8)  # steam line
        env.beam((bx + 0.8, YF - 0.80, z0 + 0.55), (bx + 0.8, YF - 0.80, 0.0), 0.08, "copper", seg=8)
        # link stair from the yard to the works slab (right), with landing
        sx0 = 3.6
        for i in range(8):
            env.box(0.7, 0.18, 0.10, sx0, YF - 1.7 + i * 0.12, z0 + i * 0.10, "steel_dk", bevel=0)
        env.railing([(sx0 + 0.35, YF - 1.7, z0 + 0.1), (sx0 + 0.35, YF - 0.8, z0 + 0.9)], h=0.3, mat="hazard" if tier < 2 else "brass")
    if phase == 1:                                                     # lean-to store shed where the sawtooth bay comes later
        env.box(2.2, 2.0, 0.42, 5.0, yr - 2.2, z0, "steel_xdk", bevel=0.01)
        env.box(2.3, 2.1, 0.05, 5.0, yr - 2.2, z0 + 0.44, "roof", bevel=0, rx=math.radians(-6))
        for i in range(4):
            env.box(0.40, 0.40, 0.30, 4.3 + i * 0.48, yr - 0.95, z0, ("copper", "steel_hi", "wood", "copper_dk")[i], bevel=0.02)
    if phase >= 2:                                                     # short sawtooth bay, transformer compound, jib crane
        sxc, syc = 5.0, yr - 2.4
        env.box(2.6, 2.8, 0.36, sxc, syc, z0, "cladding", bevel=0.01)
        for i in range(3):
            y0 = syc + 1.0 - i * 0.95
            env.box(2.6, 0.95, 0.05, sxc, y0, z0 + 0.40, "roof", bevel=0, rx=math.radians(-18))
            env.box(2.6, 0.04, 0.30, sxc, y0 + 0.44, z0 + 0.38, "warmglass" if i == 1 else "glass", bevel=0)
        cx, cy = -0.6, yr - 4.3
        env.box(1.6, 1.0, 0.02, cx, cy, z0, "gravel", bevel=0)
        for i in range(2):
            env.box(0.5, 0.4, 0.45, cx - 0.35 + i * 0.7, cy, z0, "cladding", bevel=0.02)
            for j in range(3):
                env.cyl(0.03, 0.18, cx - 0.48 + i * 0.7 + j * 0.13, cy, z0 + 0.45, "white_line", seg=6)
        env.railing([(cx - 0.8, cy - 0.5, z0), (cx + 0.8, cy - 0.5, z0), (cx + 0.8, cy + 0.5, z0)], h=0.28, mat="steel")
        env.box(0.14, 0.14, 1.3, 2.4, yr - 0.6, z0, "teal" if tier else "teal_primer", bevel=0)
        env.box(1.4, 0.10, 0.10, 1.9, yr - 0.6, z0 + 1.3, "teal" if tier else "teal_primer", bevel=0)
        env.beam((1.4, yr - 0.6, z0 + 1.3), (1.4, yr - 0.6, z0 + 0.7), 0.012, "steel_xdk")
        env.box(0.20, 0.16, 0.10, 1.4, yr - 0.6, z0 + 0.62, "hazard")
    for i in range(1 + phase * 2):                                     # cable drums (count grows)
        env.cyl(0.20, 0.16, -1.2 + i * 0.5, yr - 0.95, z0 + 0.2, "wood", seg=12, axis="Y")
        env.cyl(0.12, 0.18, -1.2 + i * 0.5, yr - 0.96, z0 + 0.2, "copper_dk", seg=12, axis="Y")


X_SPINE = 3.15


def project(sc, cam, p):
    v = world_to_camera_view(sc, cam, Vector(p))
    W, H = sc.render.resolution_x, sc.render.resolution_y
    return v.x * W, (1 - v.y) * H


def render_envplates():
    """Environment-only plates for the Unity spike: same camera as the world view; no machines, plinths, depot or
    real lamps (those are real-time in Unity). One plate per growth phase."""
    for name, cfg in SCENES.items():
        sc, sun = reset((1080, 2400))
        sc.render.film_transparent = False
        site(sc, dict(cfg, env_only=True))
        camera(sc, (CAM[0], CAM[1], 0.0), CAM[2])
        sc.render.filepath = os.path.join(OUT, f"env-{name}{'' if LIGHT == 'D' else '-' + LIGHT}.png")
        bpy.ops.render.render(write_still=True)


def render_scenes():
    for name, cfg in SCENES.items():
        for view in (("world", "card") if name == "full" else ("world",)):
            sc, sun = reset((1080, 2400) if view == "world" else (720, 1280))
            sc.render.film_transparent = False
            site(sc, cfg)
            if view == "world":
                cam = camera(sc, (CAM[0], CAM[1], 0.0), CAM[2])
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


{"tiles": render_tiles, "scenes": render_scenes, "oldtiles": render_old_tiles, "envplates": render_envplates}[MODE]()
