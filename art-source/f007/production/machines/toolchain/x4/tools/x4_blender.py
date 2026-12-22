"""F007-X4 "Premium Soft Stylized Industrial": diagnosis matrix, redesigned slice assets, renders and Unity export.

Owner brief 2026-12-18: machines, buildings and environment read as "excessively angular, geometrically constructed,
artificial and unnatural". This tool isolates where that impression comes from and builds a redesigned slice:

  geometry   X3 (the committed D2/X2/X3 builders, loaded unchanged like x31_blender.py does) or X4 (this file)
  light      old (the X3 D2_LIGHT=B sun + flat world, machines cast no shadow, blob decals, Standard view)
             new (warm soft industrial: soft sun, warm area fill, hemispheric sky/ground world, every object casts
                  shadows, ray-traced AO and contact shadows, AgX view transform)
  shading    x3 (the committed D2 toon), toon (refined toon), soft (soft stylized), pbr (stylized PBR)

The X4 assets are modelled here in code, but not from primitive stacks: lathe profiles, swept curve tubes with
filleted bends, rounded and bevelled bodies with hardened normals, fillet skirts where parts meet, lumpy organic
props, curvature-driven edge wear and cavity attributes, per-part colour variation. Deterministic: no random
numbers, no network, no downloads, no AI generation.

Run headless from the repository root (Blender 5.2.1):
  blender -b --factory-startup -P x4_blender.py -- <mode> <out_dir>
  mode: matrix   16-cell diagnosis renders (geometry x light x shading), Miner + Smelter side by side
        close    1080x1350 close-ups per machine (X3 vs X4, X4 in three styles)
        phone    1080x2400 slice at the X3.1 camera language (before X3 slice, after X4 slice in three styles)
        export   FBX + baked textures (albedo, normal, ORM) + LOD1 for Unity, plus tris.json
        bake_r1  R1 baked albedo and packed masks, plus r1_bake.json
        bake_pools  analytic R2 light pools and R3 contact blob, plus pools.json
"""
import hashlib
import json
import math
import os
from pathlib import Path
import struct
import sys
import zlib

HERE4 = os.path.dirname(os.path.abspath(__file__))
X3SRC = os.path.normpath(os.path.join(HERE4, "..", "..", "x3", "tools", "x3_blender.py"))
_s = open(X3SRC, encoding="utf-8").read()
_s = _s[: _s.rindex("for _job in JOBS")]
exec(compile(_s, X3SRC, "exec"), globals())          # noqa: S102 - committed project code, loaded unchanged

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Euler, Matrix, Vector  # noqa: E402

X4MODE, X4OUT = ARGV[0], os.path.abspath(ARGV[1])      # absolute: Blender resolves relative render paths elsewhere
ONLY = [v for v in os.environ.get("X4_ONLY", "").split(",") if v]       # iteration filter, e.g. x4-new-soft
os.makedirs(X4OUT, exist_ok=True)

# ------------------------------------------------------------------ render-state switches (set per render)
STYLE = "x3"        # x3 | toon | soft | pbr
LIGHTING = "old"    # old | new
_TOON_D2 = toon
_PATTERNED_X3 = patterned

# ------------------------------------------------------------------ X4 material table
# base, metal (bare metal), painted (paint over metal: wear reveals metal), rough, wear colour, wear amount,
# variation amount, pattern (brick | none), pattern colours, legacy D2 key (for the old toon: metal/rough bands)
X4MAT = {
    "x4_teal": dict(base="#2f7d76", painted=True, rough=0.42, wear="#a9a59c", wamt=0.85, var=0.05, legacy="teal"),
    "x4_cream": dict(base="#e4d2aa", painted=True, rough=0.48, wear="#8e8981", wamt=0.70, var=0.05, legacy="cream"),
    "x4_brass": dict(base="#c99640", metal=True, rough=0.30, wear="#f2d394", wamt=0.55, var=0.06, legacy="brass"),
    "x4_steel": dict(base="#8d9298", metal=True, rough=0.36, wear="#cfd2d6", wamt=0.45, var=0.05, legacy="steel"),
    "x4_steel_dk": dict(base="#3e4249", painted=True, rough=0.52, wear="#8c8e92", wamt=0.75, var=0.05, legacy="steel_dk"),
    "x4_iron": dict(base="#4b4643", metal=True, rough=0.66, wear="#86807a", wamt=0.55, var=0.08, legacy="iron"),
    "x4_rubber": dict(base="#2c2a29", rough=0.78, var=0.04, legacy="rubber"),
    "x4_copper": dict(base="#b96a3d", metal=True, rough=0.34, wear="#efa878", wamt=0.45, var=0.07, legacy="copper"),
    "x4_hazard": dict(base="#d8a33c", painted=True, rough=0.50, wear="#55524d", wamt=0.9, var=0.05, legacy="hazard"),
    "x4_oxide": dict(base="#9b4431", painted=True, rough=0.55, wear="#5c5550", wamt=0.6, var=0.06, legacy="brick_hot"),
    "x4_enamel": dict(base="#3f6b57", painted=True, rough=0.35, wear="#d9d2c0", wamt=0.6, var=0.04, legacy="teal_dk"),
    "x4_brick": dict(base="#a8583d", rough=0.86, var=0.10, pattern="brick", pa="#ab5a3e", pb="#8c4530",
                     mortar="#cdb79a", pscale=2.1, pmap="wall", legacy="brick"),
    "x4_brick_y": dict(base="#c39a62", rough=0.84, var=0.08, pattern="brick", pa="#c49c64", pb="#a9824e",
                       mortar="#e2d3b6", pscale=2.1, pmap="wall", legacy="brick"),
    "x4_refractory": dict(base="#c58a5f", rough=0.88, var=0.10, pattern="brick", pa="#c88d62", pb="#a96d48",
                          mortar="#6e5144", pscale=2.6, pmap="cyl", legacy="refractory"),
    "x4_concrete": dict(base="#978b7d", rough=0.92, var=0.12, legacy="concrete"),
    "x4_concrete_dk": dict(base="#857a6f", rough=0.92, var=0.12, legacy="concrete_dk"),
    "x4_floor": dict(base="#8b7d6c", rough=0.85, var=0.20, legacy="concrete"),
    "x4_floor_b": dict(base="#7f7264", rough=0.85, var=0.20, legacy="concrete_dk"),
    "x4_stone": dict(base="#a99c88", rough=0.85, var=0.08, legacy="concrete_hi"),
    "x4_wood": dict(base="#8f6a45", rough=0.75, var=0.14, legacy="wood"),
    "x4_leather": dict(base="#4a3128", rough=0.70, var=0.10, legacy="wood"),
    "x4_ore": dict(base="#7d4b30", rough=0.90, var=0.20, legacy="ore"),
    "x4_coal": dict(base="#2f2b2a", rough=0.62, var=0.10, legacy="soot"),
    "x4_soot": dict(base="#2e2a2a", rough=0.85, var=0.08, legacy="soot"),
    "x4_slate": dict(base="#5b5661", rough=0.70, var=0.10, legacy="roof"),
    "x4_glassdk": dict(base="#3f4a55", metal=False, rough=0.12, var=0.03, legacy="glass"),
}
X4EMIT = {"x4_glow": ("#ff7a2a", 3.0), "x4_bulb": ("#ffe0a8", 8.0), "x4_window": ("#ffc888", 1.1),
          "x4_ember": ("#ff9a40", 2.4), "x4_gauge": ("#f3ead0", 0.6)}


def spec_for_legacy(key, hexcol):
    """Material spec for an X3 palette key, so X3 geometry can be shown in the new styles."""
    metal = key.startswith(METAL)
    rough = key.startswith(ROUGH)
    painted = metal and not key.startswith(("steel_hi", "brass", "copper", "steel"))
    if key.startswith(("teal", "press_blue", "robot", "cladding", "hazard", "cream", "era_dark")):
        painted = True
    return dict(base=hexcol, metal=metal and not painted, painted=painted, rough=0.9 if rough else (0.38 if metal else 0.55),
                wear="#a9a59c" if painted else "#cfd2d6", wamt=0.7 if (metal or painted) else 0.0, var=0.10 if rough else 0.05)


# ------------------------------------------------------------------ style materials
def _n(nt, kind, **inputs):
    node = nt.nodes.new(kind)
    for k, v in inputs.items():
        node.inputs[k].default_value = v
    return node


def _math(nt, op, a, b=None, clamp=False):
    m = nt.nodes.new("ShaderNodeMath")
    m.operation = op
    m.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            m.inputs[i].default_value = v
        else:
            nt.links.new(v, m.inputs[i])
    return m.outputs[0]


def _maprange(nt, v, a, b, c, d, clamp=True):
    m = nt.nodes.new("ShaderNodeMapRange")
    m.clamp = clamp
    nt.links.new(v, m.inputs[0])
    m.inputs[1].default_value, m.inputs[2].default_value = a, b
    m.inputs[3].default_value, m.inputs[4].default_value = c, d
    return m.outputs[0]


def _mix(nt, fac, a, b, blend="MIX"):
    m = nt.nodes.new("ShaderNodeMix")
    m.data_type = "RGBA"
    m.blend_type = blend
    for idx, v in ((0, fac), (6, a), (7, b)):
        if isinstance(v, (int, float)):
            m.inputs[idx].default_value = v
        elif isinstance(v, tuple):
            m.inputs[idx].default_value = v
        else:
            nt.links.new(v, m.inputs[idx])
    return m.outputs[2]


def _pattern_vector(nt, sp):
    """Object-space coordinates for the brick pattern: walls (u along x+y, v = z), cylinders (arc length, z)."""
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs[0])
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    if sp.get("pmap") == "cyl":
        at = nt.nodes.new("ShaderNodeMath")
        at.operation = "ARCTAN2"
        nt.links.new(sep.outputs[1], at.inputs[0])
        nt.links.new(sep.outputs[0], at.inputs[1])
        nt.links.new(_math(nt, "MULTIPLY", at.outputs[0], 0.80), comb.inputs[0])
    else:
        nt.links.new(_math(nt, "ADD", sep.outputs[0], sep.outputs[1]), comb.inputs[0])
    nt.links.new(sep.outputs[2], comb.inputs[1])
    return comb.outputs[0]


def albedo_graph(nt, sp):
    """Base colour with pattern, per-part variation, mottling, curvature wear, cavity grime and floor dust.
    Returns (albedo socket, wear-mask socket, bump-height socket)."""
    tc = nt.nodes.new("ShaderNodeTexCoord")
    bump_h = None
    if sp.get("pattern") == "brick":
        br = nt.nodes.new("ShaderNodeTexBrick")
        br.inputs["Color1"].default_value = srgb(sp["pa"])
        br.inputs["Color2"].default_value = srgb(sp["pb"])
        br.inputs["Mortar"].default_value = srgb(sp["mortar"])
        br.inputs["Scale"].default_value = sp.get("pscale", 2.0)
        br.inputs["Mortar Size"].default_value = 0.018
        br.inputs["Mortar Smooth"].default_value = 0.35
        br.inputs["Bias"].default_value = 0.0
        br.offset_frequency, br.squash_frequency = 2, 1
        nt.links.new(_pattern_vector(nt, sp), br.inputs["Vector"])
        base = br.outputs["Color"]
        bump_h = _math(nt, "SUBTRACT", 1.0, br.outputs["Fac"])
    else:
        rgb = nt.nodes.new("ShaderNodeRGB")
        rgb.outputs[0].default_value = srgb(sp["base"])
        base = rgb.outputs[0]
    var = sp.get("var", 0.06)
    # large-scale mottling plus a finer grain
    nz = _n(nt, "ShaderNodeTexNoise", Scale=2.2, Detail=4.0, Roughness=0.55)
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    nz2 = _n(nt, "ShaderNodeTexNoise", Scale=14.0, Detail=3.0, Roughness=0.6)
    nt.links.new(tc.outputs["Object"], nz2.inputs["Vector"])
    mott = _maprange(nt, nz.outputs["Fac"], 0.3, 0.7, 1.0 - var, 1.0 + var * 0.7)
    grain = _maprange(nt, nz2.outputs["Fac"], 0.3, 0.7, 1.0 - var * 0.5, 1.0 + var * 0.3)
    oi = nt.nodes.new("ShaderNodeObjectInfo")
    part = _maprange(nt, oi.outputs["Random"], 0.0, 1.0, 0.93, 1.05)
    shade = _math(nt, "MULTIPLY", _math(nt, "MULTIPLY", mott, grain), part)
    col = _mix(nt, 1.0, base, shade, "MULTIPLY")
    # curvature attribute written by add_wear_attr: R convex (edges), G concave (creases)
    va = nt.nodes.new("ShaderNodeVertexColor")
    va.layer_name = "x4"
    sepc = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(va.outputs["Color"], sepc.inputs[0])
    # edge wear per pixel: on rounded (bevelled) edges the smooth shading normal leaves the true face normal;
    # flat faces with hardened normals stay clean. B scales it per object (tubes less, piles none).
    gw = nt.nodes.new("ShaderNodeNewGeometry")
    dp = nt.nodes.new("ShaderNodeVectorMath")
    dp.operation = "DOT_PRODUCT"
    nt.links.new(gw.outputs["Normal"], dp.inputs[0])
    nt.links.new(gw.outputs["True Normal"], dp.inputs[1])
    dev = _maprange(nt, _math(nt, "SUBTRACT", 1.0, dp.outputs["Value"]), 0.006, 0.035, 0.0, 1.0)
    brk = _math(nt, "SUBTRACT", nz2.outputs["Fac"], 0.5)
    wraw = _math(nt, "ADD", _math(nt, "MULTIPLY", dev, sepc.outputs[2]), _math(nt, "MULTIPLY", brk, 0.7))
    wmask = _maprange(nt, wraw, 0.40, 0.70, 0.0, sp.get("wamt", 0.0))
    if sp.get("wamt", 0.0) > 0:
        col = _mix(nt, wmask, col, srgb(sp["wear"]))
    grime = _math(nt, "MULTIPLY", sepc.outputs[1], 0.35)
    col = _mix(nt, grime, col, srgb("#2a2420"))
    # floor dust: the lowest 30 cm of every object gather a warm grey film
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sepw = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geo.outputs["Position"], sepw.inputs[0])
    dust = _maprange(nt, sepw.outputs[2], 0.02, 0.32, 0.22, 0.0)
    col = _mix(nt, dust, col, srgb("#8a7a68"))
    return col, wmask, bump_h, nz2.outputs["Fac"]


def style_material(name, sp):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    albedo, wmask, bump_h, fine = albedo_graph(nt, sp)
    metal = 1.0 if sp.get("metal") else 0.0
    ao = _n(nt, "ShaderNodeAmbientOcclusion", Distance=0.45)
    if STYLE in ("pbr", "bake"):
        p = nt.nodes.new("ShaderNodeBsdfPrincipled")
        if STYLE == "bake":                       # albedo stays free of AO: Unity gets AO in its own channel
            nt.links.new(albedo, p.inputs["Base Color"])
        else:
            aof = _maprange(nt, ao.outputs["AO"], 0.0, 1.0, 0.55, 1.0)
            nt.links.new(_mix(nt, 1.0, albedo, aof, "MULTIPLY"), p.inputs["Base Color"])
        if sp.get("painted"):
            nt.links.new(wmask, p.inputs["Metallic"])
        else:
            p.inputs["Metallic"].default_value = metal
        r = _math(nt, "ADD", sp.get("rough", 0.5), _math(nt, "MULTIPLY", _math(nt, "SUBTRACT", fine, 0.5), 0.25))
        r = _math(nt, "SUBTRACT", r, _math(nt, "MULTIPLY", wmask, 0.18), clamp=True)
        nt.links.new(r, p.inputs["Roughness"])
        p.inputs["Specular IOR Level"].default_value = 0.45
        bump = nt.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.12
        bump.inputs["Distance"].default_value = 0.01
        h = _math(nt, "MULTIPLY", fine, 0.4)
        if bump_h is not None:
            h = _math(nt, "ADD", h, _math(nt, "MULTIPLY", bump_h, -1.5))
            bump.inputs["Strength"].default_value = 0.35
        nt.links.new(h, bump.inputs["Height"])
        nt.links.new(bump.outputs[0], p.inputs["Normal"])
        nt.links.new(p.outputs[0], out.inputs[0])
        return m
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    nt.links.new(diff.outputs[0], s2r.inputs[0])
    lum = _math(nt, "MULTIPLY", s2r.outputs[0], 1.0)
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    e = ramp.color_ramp.elements
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.35
    if STYLE == "toon":
        # refined toon: three bands with narrow anti-aliased steps, warm-violet shadow, controlled metal band
        ramp.color_ramp.interpolation = "LINEAR"
        e[0].position, e[0].color = 0.0, (0.50, 0.47, 0.60, 1)
        e[1].position, e[1].color = 0.16, (0.50, 0.47, 0.60, 1)
        for pos, c in ((0.21, (0.80, 0.77, 0.80)), (0.46, (0.80, 0.77, 0.80)), (0.52, (1.04, 1.0, 0.93))):
            x = e.new(pos)
            x.color = c + (1,)
        if metal or sp.get("painted"):
            x = e.new(0.84)
            x.color = (1.04, 1.0, 0.93, 1)
            x = e.new(0.88)
            x.color = (1.20, 1.15, 1.06, 1)
        nt.links.new(lum, ramp.inputs[0])
        lit = ramp.outputs[0]
        aof = _maprange(nt, ao.outputs["AO"], 0.0, 1.0, 0.55, 1.0)
        c = _mix(nt, 1.0, _mix(nt, 1.0, albedo, lit, "MULTIPLY"), aof, "MULTIPLY")
        rim = _maprange(nt, lw.outputs["Facing"], 0.72, 0.80, 0.0, 0.10)
        c = _mix(nt, rim, c, srgb("#ffe6c8"), "ADD")
    else:
        # soft stylized: wrapped smooth ramp, hemispheric ambient (sky above, warm bounce below), gentle rim, soft spec
        ramp.color_ramp.interpolation = "EASE"
        e[0].position, e[0].color = 0.0, (0.40, 0.38, 0.48, 1)
        e[1].position, e[1].color = 1.0, (1.06, 1.02, 0.95, 1)
        x = e.new(0.30)
        x.color = (0.70, 0.66, 0.70, 1)
        x = e.new(0.65)
        x.color = (0.96, 0.93, 0.89, 1)
        nt.links.new(lum, ramp.inputs[0])
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        sepn = nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(geo.outputs["Normal"], sepn.inputs[0])
        up = _maprange(nt, sepn.outputs[2], -1.0, 1.0, 0.0, 1.0)
        hemi = _mix(nt, up, srgb("#4a3328"), srgb("#5e6a86"))
        light = _mix(nt, 0.30, ramp.outputs[0], hemi, "ADD")
        aof = _maprange(nt, ao.outputs["AO"], 0.0, 1.0, 0.50, 1.0)
        c = _mix(nt, 1.0, _mix(nt, 1.0, albedo, light, "MULTIPLY"), aof, "MULTIPLY")
        gl = nt.nodes.new("ShaderNodeBsdfGlossy")
        gl.inputs["Roughness"].default_value = max(0.25, sp.get("rough", 0.5) * 0.8)
        s2g = nt.nodes.new("ShaderNodeShaderToRGB")
        nt.links.new(gl.outputs[0], s2g.inputs[0])
        specamt = 0.22 if (metal or sp.get("painted")) else 0.06
        spec = _maprange(nt, _math(nt, "MULTIPLY", s2g.outputs[0], 1.0), 0.25, 1.2, 0.0, specamt)
        c = _mix(nt, spec, c, srgb("#fff2dc"), "ADD")
        rim = _maprange(nt, lw.outputs["Facing"], 0.55, 0.95, 0.0, 0.12)
        c = _mix(nt, rim, c, srgb("#ffd9b0"), "ADD")
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(c, em.inputs[0])
    nt.links.new(em.outputs[0], out.inputs[0])
    return m


def toon(name, hexcol):           # noqa: F811 - style dispatcher replacing the D2 toon for the matrix
    if STYLE == "x3":
        return _TOON_D2(name, hexcol)
    return style_material(name, spec_for_legacy(name, hexcol))


def patterned(key, a, b, mortar, scale, kind="brick"):   # noqa: F811
    if STYLE == "x3":
        return _PATTERNED_X3(key, a, b, mortar, scale, kind)
    if kind == "brick":
        MATS[key] = style_material(key, dict(base=a, rough=0.86, var=0.08, pattern="brick", pa=a, pb=b, mortar=mortar,
                                             pscale=scale, pmap="wall"))
    else:
        MATS[key] = style_material(key, dict(base=a, rough=0.8, var=0.10))


_M_D2 = M


def M(key):                       # noqa: F811 - X4 keys first, then the D2/X3 palette
    if key in MATS:
        return MATS[key]
    if key in X4EMIT:
        MATS[key] = emissive(key, *X4EMIT[key])
    elif key in X4MAT:
        sp = X4MAT[key]
        if STYLE == "x3":
            if sp.get("pattern") == "brick":
                _PATTERNED_X3(key, sp["pa"], sp["pb"], sp["mortar"], sp["pscale"])
            else:
                MATS[key] = _TOON_D2(sp["legacy"], sp["base"])
                MATS[key].name = key
        else:
            MATS[key] = style_material(key, sp)
    else:
        return _M_D2(key)
    return MATS[key]


# ------------------------------------------------------------------ geometry: X4 modelling kit
def _link(ob):
    bpy.context.scene.collection.objects.link(ob)
    return ob


def empty(name, loc=(0, 0, 0), parent=None):
    o = _link(bpy.data.objects.new(name, None))
    o.location = loc
    o.parent = parent
    return o


def finish(bm, name, mat, parent, loc=(0, 0, 0), rot=(0, 0, 0), bevel=None, smooth=True):
    """bmesh -> object with material, optional rounded bevel (hardened normals), smooth shading."""
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    if smooth:
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    ob = _link(bpy.data.objects.new(name, me))
    ob.data.materials.append(M(mat))
    ob.location = loc
    ob.rotation_euler = rot
    ob.parent = parent
    ob["wear"] = 1.0
    if bevel:
        w, seg, ang = (tuple(bevel) + (40,))[:3] if len(bevel) == 2 else bevel
        md = ob.modifiers.new("bevel", "BEVEL")
        md.width = w
        md.segments = seg
        md.limit_method = "ANGLE"
        md.angle_limit = math.radians(ang)
        md.profile = 0.5
        md.miter_outer = "MITER_ARC"
        md.harden_normals = True
        md.use_clamp_overlap = True
    return ob


def rbox(name, sx, sy, sz, loc, mat, parent, r=0.04, seg=3, rot=(0, 0, 0), taper=1.0):
    """Rounded box with its base at loc.z; taper < 1 narrows the top (gives machine bodies a planted stance)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        f = taper if v.co.z > 0 else 1.0
        v.co = Vector((v.co.x * sx * f, v.co.y * sy * f, (v.co.z + 0.5) * sz))
    r = min(r, sx * 0.45, sy * 0.45, sz * 0.45)
    return finish(bm, name, mat, parent, loc, rot, bevel=(r, seg, 30) if r > 0.003 else None)


def lathe(name, prof, loc, mat, parent, seg=24, rot=(0, 0, 0), closed=False, bevel=(0.012, 2, 35), arc=None):
    """Revolve a profile [(r, z), ...] around local Z. r == 0 makes a pole. closed=True for ring profiles."""
    bm = bmesh.new()
    rings = []
    a0, a1 = arc if arc else (0.0, 2 * math.pi)
    full = arc is None
    nseg = seg if full else seg + 1
    for r, z in prof:
        if r <= 1e-6:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([bm.verts.new((r * math.cos(a0 + (a1 - a0) * i / seg), r * math.sin(a0 + (a1 - a0) * i / seg), z))
                          for i in range(nseg)])
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for ra, rb in pairs:
        n = max(len(ra), len(rb))
        for i in range(n if full else n - 1):
            j = (i + 1) % n
            if len(ra) == 1:
                bm.faces.new((ra[0], rb[i], rb[j]))
            elif len(rb) == 1:
                bm.faces.new((ra[i], ra[j], rb[0]))
            else:
                bm.faces.new((ra[i], ra[j], rb[j], rb[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finish(bm, name, mat, parent, loc, rot, bevel=bevel)


def ring(name, R, r, z, loc, mat, parent, seg=28, rseg=8):
    prof = [(R + r * math.cos(2 * math.pi * k / rseg), z + r * math.sin(2 * math.pi * k / rseg)) for k in range(rseg)]
    return lathe(name, prof, loc, mat, parent, seg=seg, closed=True, bevel=None)


def fillet_path(pts, rad, steps=8):
    """Polyline with rounded corners (quadratic arcs), so pipes and frames bend instead of kinking."""
    pts = [Vector(p) for p in pts]
    if rad <= 0 or len(pts) < 3:
        return pts
    out = [pts[0]]
    for a, p, b in zip(pts, pts[1:], pts[2:]):
        d1, d2 = (p - a), (b - p)
        t = min(rad, d1.length * 0.48, d2.length * 0.48)
        p0, p1 = p - d1.normalized() * t, p + d2.normalized() * t
        for k in range(steps + 1):
            u = k / steps
            out.append(p0 * (1 - u) ** 2 + p * 2 * u * (1 - u) + p1 * u * u)
    out.append(pts[-1])
    return out


def tube(name, pts, radius, mat, parent, seg=12, fillet=0.0, caps=True, loc=(0, 0, 0), taper=None, bevel=(0.008, 2, 50)):
    """Sweep a circle along a filleted path with rotation-minimising frames."""
    path = fillet_path(pts, fillet)
    clean = [path[0]]
    for p in path[1:]:
        if (p - clean[-1]).length > 1e-4:
            clean.append(p)
    path = clean
    bm = bmesh.new()
    tangents = []
    for i in range(len(path)):
        a = path[max(0, i - 1)]
        b = path[min(len(path) - 1, i + 1)]
        tangents.append((b - a).normalized())
    t0 = tangents[0]
    ref = Vector((0, 0, 1)) if abs(t0.z) < 0.9 else Vector((1, 0, 0))
    nrm = t0.cross(ref).normalized()
    rings = []
    for i, (p, t) in enumerate(zip(path, tangents)):
        nrm = (nrm - t * nrm.dot(t)).normalized()
        bin_ = t.cross(nrm)
        rr = radius * (1.0 if taper is None else (1 + (taper - 1) * i / (len(path) - 1)))
        rings.append([bm.verts.new(p + (nrm * math.cos(2 * math.pi * k / seg) + bin_ * math.sin(2 * math.pi * k / seg)) * rr)
                      for k in range(seg)])
    for ra, rb in zip(rings, rings[1:]):
        for k in range(seg):
            j = (k + 1) % seg
            bm.faces.new((ra[k], ra[j], rb[j], rb[k]))
    if caps:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    ob = finish(bm, name, mat, parent, loc, bevel=bevel if caps else None)
    ob["wear"] = 0.35
    return ob


def extrude2d(name, poly, depth, loc, mat, parent, rot=(0, 0, 0), bevel=(0.01, 2, 35)):
    """Extrude a 2D polygon [(u, v)] in the local XZ plane along -Y..+Y by depth (arches, I-beams, brackets)."""
    bm = bmesh.new()
    front = [bm.verts.new((u, -depth / 2, v)) for u, v in poly]
    back = [bm.verts.new((u, depth / 2, v)) for u, v in poly]
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    n = len(poly)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front[i], back[i], back[j], front[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finish(bm, name, mat, parent, loc, rot, bevel=bevel, smooth=True)


def arch_poly(w, h_spring, n=12, inset=0.0):
    """Window/door outline: rectangle up to the springing line, semicircular head."""
    r = w / 2 - inset
    pts = [(-r, inset), (r, inset)]
    for k in range(n + 1):
        a = math.pi * k / n
        pts.append((r * math.cos(a), h_spring + r * math.sin(a)))
    return pts[:2] + pts[2:]


def lumpy(name, rad, h, loc, mat, parent, seed=1, sub=3, amp=0.22):
    """Organic pile (ore, coal): a flattened icosphere displaced by a deterministic sine field."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)
    for v in bm.verts:
        p = v.co.copy()
        n = (math.sin(p.x * 5.1 + seed) * math.sin(p.y * 4.3 + seed * 1.7) * math.sin(p.z * 6.2 + seed * 0.3)) * amp
        n += math.sin(p.x * 11.0 + p.y * 9.0 + seed * 2.1) * 0.06
        s = 1.0 + n
        v.co = Vector((p.x * rad * s, p.y * rad * s, max(0.0, p.z) * h * (1.0 + n * 0.6)))
    ob = finish(bm, name, mat, parent, loc, bevel=None)
    ob["wear"] = 0.0
    return ob


def rivets(name, pts, mat, parent, r=0.018):
    """One mesh of small domed rivets at the given points (normal along -y unless given as (p, n))."""
    bm = bmesh.new()
    for p, n in pts:
        q = Vector(n).to_track_quat("Z", "Y").to_matrix().to_4x4()
        geom = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=4, radius=r)
        vs = geom["verts"]
        bmesh.ops.scale(bm, vec=(1, 1, 0.55), verts=vs)
        bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(p)) @ q, verts=vs)
    return finish(bm, name, mat, parent, bevel=None)


# ------------------------------------------------------------------ X4 Miner (local: front -Y, origin = bay centre, metres)
def x4_miner(root, running=True):
    P = "x4_teal"
    # chassis on skid runners
    for sy in (-0.62, 0.62):
        rbox("skid", 2.2, 0.20, 0.13, (0.0, sy, 0.0), "x4_steel_dk", root, r=0.06)
    rbox("chassis", 2.15, 1.55, 0.16, (0.0, 0.0, 0.11), "x4_steel_dk", root, r=0.05)
    rbox("kick", 0.9, 0.03, 0.07, (0.45, -0.785, 0.15), "x4_hazard", root, r=0.012, seg=2)
    # engine house: one soft, slightly tapered body with a cream roof cap, panel door, louvred radiator
    rbox("engine", 1.0, 1.15, 0.80, (0.52, 0.05, 0.26), P, root, r=0.15, seg=4, taper=0.94)
    vault = [(-0.53 + 1.06 * k / 12, 1.02 + 0.17 * math.sin(math.pi * k / 12)) for k in range(13)]
    extrude2d("roof", vault + [(0.53, 0.98), (-0.53, 0.98)], 1.19, (0.52, 0.05, 0.0), "x4_cream", root, bevel=(0.03, 3, 40))
    rbox("door_seam", 0.56, 0.02, 0.50, (0.45, -0.505, 0.40), "x4_steel_dk", root, r=0.03, seg=2)
    rbox("door", 0.52, 0.03, 0.46, (0.45, -0.51, 0.42), P, root, r=0.03, seg=3)
    tube("handle", [(0.63, -0.53, 0.58), (0.63, -0.555, 0.60), (0.63, -0.555, 0.72), (0.63, -0.53, 0.74)], 0.012,
         "x4_brass", root, seg=8, fillet=0.02)
    rivets("rivets", [((x, -0.528, z), (0, -1, 0)) for x in (0.22, 0.68) for z in (0.46, 0.84)], "x4_steel", root)
    rbox("grille_frame", 0.04, 0.82, 0.52, (1.0, 0.05, 0.36), "x4_steel_dk", root, r=0.02)
    for i in range(6):
        rbox(f"louvre{i}", 0.05, 0.74, 0.035, (1.02, 0.05, 0.42 + i * 0.075), "x4_steel", root, r=0.015, seg=2,
             rot=(math.radians(-25), 0, 0))
    lathe("gauge_rim", [(0.0, 0.0), (0.075, 0.0), (0.08, 0.02), (0.07, 0.035), (0.0, 0.03)], (0.84, -0.50, 0.80), "x4_brass",
          root, seg=20, rot=(math.radians(90), 0, 0))
    lathe("gauge", [(0.0, 0.036), (0.062, 0.036), (0.0, 0.037)], (0.84, -0.50, 0.80), "x4_gauge", root, seg=20,
          rot=(math.radians(90), 0, 0), bevel=None)
    # exhaust: bent stack with a flared, sooty cap (asymmetry: off the back corner)
    tube("exhaust", [(0.85, 0.40, 1.08), (0.85, 0.40, 1.42), (0.99, 0.50, 1.62), (0.99, 0.50, 1.78)], 0.055, "x4_steel_dk",
         root, seg=14, fillet=0.14)
    lathe("exhaust_cap", [(0.0, 0.0), (0.075, 0.0), (0.09, 0.07), (0.07, 0.10), (0.0, 0.09)], (0.99, 0.50, 1.77), "x4_soot",
          root, seg=16)
    lathe("exhaust_skirt", [(0.0, 0.0), (0.13, 0.0), (0.11, 0.02), (0.07, 0.06), (0.06, 0.09), (0.0, 0.09)],
          (0.85, 0.40, 1.07), "x4_steel_dk", root, seg=16)
    # fuel tank capsule on saddles at the back
    tank = [(0.0, -0.45)] + [(0.19 * math.sin(math.pi / 2 * k / 4), -0.45 + 0.19 * (1 - math.cos(math.pi / 2 * k / 4)))
                             for k in range(1, 5)]
    tank = tank + [(r, -z) for r, z in reversed(tank)]
    lathe("tank", tank, (0.52, 0.78, 0.48), "x4_cream", root, seg=20, rot=(0, math.radians(90), 0), bevel=None)
    for sx in (0.25, 0.79):
        ring(f"strap{sx}", 0.195, 0.014, 0.0, (sx, 0.78, 0.48), "x4_steel_dk", root, seg=20, rseg=6).rotation_euler = (0, math.radians(90), 0)
        rbox(f"saddle{sx}", 0.08, 0.32, 0.18, (sx, 0.78, 0.26), "x4_steel_dk", root, r=0.03)
    # drill mast: four tapering tube legs into a crown, with fillet skirts at the feet
    mx, top = -0.56, 2.36
    feet = [(-1.0, -0.56), (-0.12, -0.56), (-1.0, 0.52), (-0.12, 0.52)]
    heads = [(mx - 0.13, -0.13), (mx + 0.13, -0.13), (mx - 0.13, 0.13), (mx + 0.13, 0.13)]
    legs = []
    for i, ((fx, fy), (hx, hy)) in enumerate(zip(feet, heads)):
        a, b = Vector((fx, fy, 0.27)), Vector((hx, hy, top))
        legs.append((a, b))
        tube(f"leg{i}", [a, b], 0.072, "x4_cream", root, seg=14)
        lathe(f"foot{i}", [(0.0, 0.0), (0.14, 0.0), (0.13, 0.025), (0.085, 0.07), (0.066, 0.13), (0.0, 0.13)],
              (fx, fy, 0.265), "x4_cream", root, seg=16)
    for zf in (0.36, 0.68):
        pts = [la + (lb - la) * zf for la, lb in legs]
        order = [0, 1, 3, 2, 0]
        tube(f"brace{zf}", [pts[k] for k in order], 0.032, "x4_steel_dk", root, seg=10, fillet=0.05, caps=False)
    p0 = [la + (lb - la) * 0.36 for la, lb in legs]
    p1 = [la + (lb - la) * 0.68 for la, lb in legs]
    tube("diag_a", [p0[0], p1[1]], 0.024, "x4_steel_dk", root, seg=8)
    tube("diag_b", [p0[1], p1[0]], 0.024, "x4_steel_dk", root, seg=8)
    rbox("crown", 0.44, 0.44, 0.17, (mx, 0.0, top - 0.04), "x4_steel_dk", root, r=0.06)
    rbox("crown_cap", 0.36, 0.30, 0.05, (mx, 0.0, top + 0.13), "x4_cream", root, r=0.02)
    for sx in (-0.07, 0.07):
        rbox(f"cheek{sx}", 0.035, 0.22, 0.40, (mx + sx, 0.0, top + 0.12), "x4_steel_dk", root, r=0.015)
    # guide rails for the gearbox carriage
    for sx in (-0.17, 0.17):
        tube(f"rail{sx}", [(mx + sx, 0.16, 0.30), (mx + sx, 0.16, top - 0.06)], 0.022, "x4_steel", root, seg=8)
    # gearbox carriage (static) with a motor bulge and hose ports
    lathe("gearbox", [(0.0, 0.0), (0.20, 0.0), (0.24, 0.04), (0.245, 0.20), (0.21, 0.26), (0.10, 0.28), (0.0, 0.28)],
          (mx, 0.0, 1.10), "x4_brass", root, seg=24)
    ring("gear_band", 0.248, 0.018, 0.12, (mx, 0.0, 1.10), "x4_steel_dk", root, seg=24)
    lathe("motor", [(0.0, 0.0), (0.11, 0.0), (0.12, 0.03), (0.12, 0.22), (0.10, 0.25), (0.0, 0.25)], (mx, 0.0, 1.36), P,
          root, seg=18)
    rbox("carriage", 0.40, 0.10, 0.16, (mx, 0.16, 1.16), "x4_steel_dk", root, r=0.03)
    # hydraulic hoses from the engine to the gearbox: sagging curves
    tube("hose_a", [(0.0, -0.20, 0.80), (-0.12, -0.26, 0.70), (-0.24, -0.18, 0.95), (mx + 0.16, -0.10, 1.22)], 0.026,
         "x4_rubber", root, seg=10, fillet=0.16)
    tube("hose_b", [(0.0, -0.05, 0.86), (-0.14, -0.08, 0.76), (-0.26, -0.02, 1.02), (mx + 0.18, 0.02, 1.26)], 0.026,
         "x4_rubber", root, seg=10, fillet=0.16)
    # wellhead collar on the chassis, ore pile and a few loose lumps at the front-left
    lathe("collar", [(0.0, 0.0), (0.26, 0.0), (0.24, 0.035), (0.16, 0.07), (0.13, 0.12), (0.0, 0.12)], (mx, 0.0, 0.265),
          "x4_steel_dk", root, seg=20)
    lumpy("ore_bed", 0.40, 0.10, (-1.02, -0.88, 0.0), "x4_ore", root, seed=2, sub=2)
    for i, (x, y, r) in enumerate(((-1.02, -0.88, 0.16), (-0.86, -1.02, 0.12), (-1.20, -0.74, 0.13), (-0.90, -0.72, 0.10),
                                   (-1.18, -1.00, 0.10), (-0.70, -1.16, 0.07), (-1.40, -0.60, 0.07))):
        lumpy(f"rock{i}", r, r * 0.7, (x, y, 0.04), "x4_ore", root, seed=5 + i * 3, sub=1, amp=0.45)
    # work lamp on the mast
    lathe("lamp", [(0.0, 0.0), (0.06, 0.0), (0.075, 0.07), (0.0, 0.08)], (mx - 0.1, -0.20, 1.85), "x4_steel_dk", root, seg=14,
          rot=(math.radians(120), 0, 0))
    lathe("lamp_lens", [(0.0, 0.0), (0.055, 0.0), (0.0, 0.01)], (mx - 0.1, -0.265, 1.81), "x4_bulb" if running else "x4_glassdk",
          root, seg=14, rot=(math.radians(120), 0, 0), bevel=None)
    # moving parts (separate objects, own pivots): sheave wheel (spins about X), drill string + auger (spins about Z)
    wheel = empty("Wheel", (mx, 0.0, top + 0.34), root)
    rim = [(0.27, -0.05), (0.35, -0.05), (0.36, -0.035), (0.325, 0.0), (0.36, 0.035), (0.35, 0.05), (0.27, 0.05)]
    lathe("sheave", rim, (0, 0, 0), "x4_copper", wheel, seg=28, rot=(0, math.radians(90), 0), closed=True)
    lathe("hub", [(0.0, -0.06), (0.05, -0.06), (0.06, -0.04), (0.06, 0.04), (0.05, 0.06), (0.0, 0.06)], (0, 0, 0), "x4_steel_dk",
          wheel, seg=14, rot=(0, math.radians(90), 0))
    for k in range(5):
        a = 2 * math.pi * k / 5
        tube(f"spoke{k}", [(0, 0.05 * math.cos(a), 0.05 * math.sin(a)), (0, 0.28 * math.cos(a), 0.28 * math.sin(a))], 0.02,
             "x4_copper", wheel, seg=8)
    drill = empty("DrillHead", (mx, 0.0, 0.0), root)
    tube("string", [(0, 0, 0.12), (0, 0, 1.12)], 0.045, "x4_steel", drill, seg=12)
    helix = [(0.105 * math.cos(t * 0.5), 0.105 * math.sin(t * 0.5), 0.14 + t * 0.0135) for t in range(0, 41)]
    tube("auger", helix, 0.024, "x4_steel", drill, seg=8)
    lathe("bit", [(0.0, 0.0), (0.03, 0.02), (0.09, 0.10), (0.10, 0.14), (0.0, 0.14)], (0, 0, 0.0), "x4_iron", drill, seg=12)
    cable = tube("cable", [(mx, -0.33, top + 0.34), (mx, -0.33, 1.80), (mx, -0.10, 1.62)], 0.008, "x4_steel_dk", root, seg=6)
    return dict(moving={"Wheel": "rotate X", "DrillHead": "rotate Z"}, cable=cable.name)


# ------------------------------------------------------------------ X4 Smelter (local: front -Y)
def x4_smelter(root, running=True):
    lathe("base", [(0.0, 0.0), (0.98, 0.0), (0.98, 0.16), (0.92, 0.22), (0.0, 0.22)], (0, 0, 0), "x4_stone", root, seg=32,
          bevel=(0.02, 3, 35))
    prof = [(0.0, 0.22), (0.78, 0.22), (0.80, 0.40), (0.82, 0.66), (0.78, 0.98), (0.66, 1.28), (0.50, 1.52), (0.41, 1.68),
            (0.40, 1.80), (0.0, 1.80)]
    lathe("kiln", prof, (0, 0, 0), "x4_refractory", root, seg=32, bevel=(0.02, 2, 30))

    def rad_at(z):
        for (r0, z0), (r1, z1) in zip(prof[1:], prof[2:]):
            if z0 <= z <= z1:
                return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
        return 0.4
    for i, z in enumerate((0.42, 0.98, 1.50)):
        ring(f"band{i}", rad_at(z) + 0.012, 0.032, z, (0, 0, 0), "x4_iron", root, seg=32)
    ring("neck", 0.43, 0.04, 1.74, (0, 0, 0), "x4_brass", root, seg=24)
    lathe("top_plate", [(0.0, 1.78), (0.42, 1.78), (0.43, 1.81), (0.40, 1.84), (0.0, 1.84)], (0, 0, 0), "x4_iron", root, seg=28)
    for k, ang in enumerate((20, 75, 130, 185, 330)):
        a = math.radians(ang)
        zs = [0.30 + 0.12 * j for j in range(11)]
        pts = [((rad_at(z) + 0.02) * math.cos(a), (rad_at(z) + 0.02) * math.sin(a), z) for z in zs]
        tube(f"strap{k}", pts, 0.02, "x4_iron", root, seg=6)
    # chimney with a jog, brass bands and a flared sooty cap (asymmetric silhouette)
    tube("chimney", [(0.0, 0.0, 1.72), (0.0, 0.0, 2.20), (0.22, 0.26, 2.46), (0.22, 0.26, 3.15)], 0.16, "x4_iron", root, seg=20,
         fillet=0.22)
    lathe("chimney_cap", [(0.0, 0.0), (0.20, 0.0), (0.25, 0.10), (0.22, 0.14), (0.0, 0.12)], (0.22, 0.26, 3.12), "x4_soot", root,
          seg=20)
    for z in (2.72, 2.98):
        ring(f"cband{z}", 0.165, 0.018, 0.0, (0.22, 0.26, z), "x4_brass", root, seg=20)
    # fire mouth: cast arch frame on the front, glowing interior, hinged door (moving part)
    fy = -rad_at(0.62) - 0.02
    frame = arch_poly(0.62, 0.30, n=12)
    inner = arch_poly(0.42, 0.30, n=12, inset=0.0)
    extrude2d("mouth_frame", frame, 0.16, (0.0, fy + 0.04, 0.38), "x4_iron", root, bevel=(0.025, 3, 30))
    extrude2d("mouth_glow", [(u, v + 0.04) for u, v in inner], 0.04, (0.0, fy - 0.045, 0.38),
              "x4_glow" if running else "x4_soot", root, bevel=None)
    door = empty("Door", (-0.24, fy - 0.08, 0.38), root)
    extrude2d("door_panel", [(u + 0.24, v + 0.03) for u, v in arch_poly(0.46, 0.28, n=10)], 0.05, (0, 0, 0), "x4_iron", door,
              bevel=(0.015, 2, 30))
    lathe("door_port", [(0.0, 0.0), (0.05, 0.0), (0.06, 0.03), (0.0, 0.03)], (0.24, -0.03, 0.32), "x4_ember" if running else "x4_soot",
          door, seg=14, rot=(math.radians(90), 0, 0))
    tube("door_handle", [(0.40, -0.03, 0.20), (0.44, -0.07, 0.20), (0.44, -0.07, 0.36), (0.40, -0.03, 0.36)], 0.012, "x4_brass",
         door, seg=8, fillet=0.03)
    door.rotation_euler = (0, 0, math.radians(-38))
    for z in (0.46, 0.80):
        rbox(f"hinge{z}", 0.05, 0.06, 0.07, (-0.27, fy - 0.06, z), "x4_steel_dk", root, r=0.012, seg=2)
    # tap spout and crucible on a tilting cradle (moving part)
    a = math.radians(-58)
    sx, sy = (rad_at(0.38) + 0.02) * math.cos(a), (rad_at(0.38) + 0.02) * math.sin(a)
    tube("spout", [(sx * 0.95, sy * 0.95, 0.64), (sx + 0.16, sy - 0.06, 0.61), (0.88, -0.80, 0.57)], 0.045, "x4_iron",
         root, seg=12, fillet=0.08)
    cx, cy, cz = 1.00, -0.80, 0.36
    for px in (-0.36, 0.36):
        rbox(f"post{px}", 0.09, 0.09, cz + 0.06, (cx + px, cy, 0.0), "x4_steel_dk", root, r=0.03)
        lathe(f"post_foot{px}", [(0.0, 0.0), (0.12, 0.0), (0.11, 0.02), (0.07, 0.05), (0.06, 0.08), (0.0, 0.08)],
              (cx + px, cy, 0.0), "x4_steel_dk", root, seg=12)
    tube("axle", [(cx - 0.42, cy, cz), (cx + 0.42, cy, cz)], 0.025, "x4_steel", root, seg=10)
    cru = empty("Crucible", (cx, cy, cz), root)
    lathe("pot", [(0.0, -0.20), (0.13, -0.20), (0.20, -0.14), (0.24, 0.0), (0.25, 0.12), (0.27, 0.15), (0.245, 0.16),
                  (0.22, 0.02), (0.0, 0.02)], (0, 0, 0), "x4_iron", cru, seg=24)
    lathe("melt", [(0.0, 0.11), (0.23, 0.11), (0.0, 0.112)], (0, 0, 0), "x4_glow" if running else "x4_soot", cru, seg=24, bevel=None)
    rbox("lip", 0.10, 0.12, 0.04, (0.0, -0.27, 0.12), "x4_iron", cru, r=0.02, seg=2)
    for px in (-0.26, 0.26):
        tube(f"trunnion{px}", [(px * 0.95, 0, 0.0), (px * 1.3, 0, 0.0)], 0.035, "x4_steel_dk", cru, seg=10)
    cru.rotation_euler = (math.radians(-12), 0, 0)
    # bellows (moving part: scales on Z from its base board) with an air pipe into a tuyere
    bx, by = -0.92, 0.62
    rbox("bellows_stand", 0.70, 0.52, 0.18, (bx, by, 0.0), "x4_wood", root, r=0.03)
    bel = empty("Bellows", (bx, by, 0.18), root)
    rbox("board_lo", 0.52, 0.40, 0.05, (0, 0, 0), "x4_wood", bel, r=0.02)
    pleats = [(0.25 if k % 2 == 0 else 0.35, 0.05 + 0.042 * k) for k in range(9)]
    lathe("pleats", [(0.0, 0.05)] + pleats + [(0.0, pleats[-1][1])], (0, 0, 0), "x4_leather", bel, seg=4,
          rot=(0, 0, math.radians(45)), bevel=(0.02, 2, 30)).scale = (1.25, 0.95, 1.0)
    rbox("board_hi", 0.52, 0.40, 0.05, (0, 0, pleats[-1][1]), "x4_wood", bel, r=0.02)
    tube("bellows_handle", [(-0.26, 0.0, 0.43), (-0.44, 0.0, 0.52), (-0.58, 0.0, 0.54)], 0.02, "x4_wood", bel, seg=8, fillet=0.06)
    tube("air_pipe", [(bx + 0.30, by - 0.05, 0.36), (bx + 0.48, by - 0.12, 0.36), (bx + 0.48, by - 0.12, 0.30),
                      (-0.55, 0.30, 0.30)], 0.045, "x4_copper", root, seg=12, fillet=0.10)
    lathe("tuyere", [(0.0, 0.0), (0.08, 0.0), (0.07, 0.06), (0.05, 0.10), (0.0, 0.10)], (-0.62, 0.33, 0.30), "x4_copper", root, seg=12,
          rot=(0, math.radians(90), math.radians(-28)))
    # coal heap at the back right and a shovel leaning on it
    lumpy("coal", 0.40, 0.28, (0.78, 0.72, 0.0), "x4_coal", root, seed=3)
    tube("shovel_shaft", [(0.55, 0.42, 0.05), (0.85, 0.80, 0.70)], 0.018, "x4_wood", root, seg=8)
    rbox("shovel_blade", 0.16, 0.04, 0.20, (0.52, 0.38, 0.0), "x4_steel", root, r=0.02, rot=(0.3, 0, math.radians(-40)))
    return dict(moving={"Door": "rotate Z (hinge)", "Crucible": "rotate X (tilt)", "Bellows": "scale Z"})


# ------------------------------------------------------------------ X4 Press (local: front -Y)
def x4_press(root, running=True):
    rbox("base", 2.08, 1.88, 0.24, (0.0, 0.0, 0.0), "x4_stone", root, r=0.05, seg=3)
    rbox("deck", 1.86, 1.56, 0.12, (0.0, 0.0, 0.24), "x4_steel_dk", root, r=0.03, seg=2)
    # heavy twin-column portal frame
    for sx in (-0.66, 0.66):
        rbox(f"col_{sx}", 0.34, 0.62, 1.92, (sx, 0.10, 0.36), "x4_iron", root, r=0.045, seg=3)
        rbox(f"col_rib_{sx}", 0.18, 0.86, 0.42, (sx, 0.12, 0.36), "x4_steel_dk", root, r=0.03, seg=2)
        ring(f"col_ring_{sx}", 0.09, 0.022, 0.0, (sx, -0.22, 1.25), "x4_brass", root, seg=16)
    # massive crown beam
    rbox("crown", 1.92, 0.86, 0.44, (0.0, 0.10, 2.22), "x4_iron", root, r=0.055, seg=3)
    rbox("crown_cap", 1.56, 0.66, 0.12, (0.0, 0.10, 2.64), "x4_steel_dk", root, r=0.03, seg=2)
    # central hydraulic cylinder and pressure dome
    lathe("cyl", [(0.0, 0.0), (0.36, 0.0), (0.36, 0.12), (0.28, 0.16), (0.28, 0.68), (0.34, 0.72), (0.34, 0.82), (0.0, 0.86)],
          (0.0, 0.10, 2.72), "x4_steel", root, seg=24, bevel=(0.015, 2, 35))
    ring("cyl_band", 0.295, 0.028, 3.16, (0.0, 0.10, 0.0), "x4_brass", root, seg=24)
    # curved copper hydraulic lines
    tube("hpipe_l", [(-0.28, 0.10, 3.24), (-0.72, 0.10, 3.18), (-0.86, 0.10, 2.80), (-0.86, 0.36, 1.40)], 0.042, "x4_copper", root, seg=12, fillet=0.14)
    tube("hpipe_r", [(0.28, 0.10, 3.04), (0.64, 0.28, 2.96), (0.78, 0.42, 2.40), (0.78, 0.42, 1.05)], 0.036, "x4_copper", root, seg=12, fillet=0.12)
    # anvil die block & warm heated workpiece on the front deck
    rbox("anvil", 0.92, 0.76, 0.32, (0.0, -0.02, 0.36), "x4_steel_dk", root, r=0.035, seg=2)
    rbox("die_plate", 0.66, 0.56, 0.08, (0.0, -0.02, 0.68), "x4_steel", root, r=0.02, seg=2)
    rbox("workpiece", 0.42, 0.32, 0.08, (0.0, -0.02, 0.76), "x4_ember" if running else "x4_iron", root, r=0.015, seg=2)
    # moving ram assembly (pumps along Z)
    ram = empty("Ram", (0.0, 0.0, 1.52), root)
    lathe("piston", [(0.0, 0.0), (0.14, 0.0), (0.14, 0.95), (0.0, 0.95)], (0.0, 0.10, 0.0), "x4_steel", ram, seg=20, bevel=None)
    rbox("ram_head", 0.88, 0.66, 0.26, (0.0, 0.0, -0.26), "x4_iron", ram, r=0.035, seg=2)
    rbox("ram_die", 0.56, 0.44, 0.10, (0.0, 0.0, -0.36), "x4_brass", ram, r=0.02, seg=2)
    # side flywheel (rotates around X/Y)
    fw = empty("Flywheel", (0.98, 0.10, 1.58), root)
    lathe("fw_rim", [(0.26, -0.06), (0.48, -0.06), (0.50, 0.0), (0.48, 0.06), (0.26, 0.06)], (0, 0, 0), "x4_iron", fw, seg=28,
          rot=(0, math.radians(90), 0), closed=True, bevel=(0.012, 2, 35))
    lathe("fw_hub", [(0.0, -0.10), (0.13, -0.10), (0.13, 0.10), (0.0, 0.10)], (0, 0, 0), "x4_brass", fw, seg=18,
          rot=(0, math.radians(90), 0))
    for k in range(4):
        a = k * math.pi / 2
        tube(f"fw_sp_{k}", [(0, 0, 0), (0, 0.36 * math.cos(a), 0.36 * math.sin(a))], 0.03, "x4_steel_dk", fw, seg=8)
    # rivets & status lamp
    rivets("crown_rivs", [((-0.82, -0.35, 2.34), (0, -1, 0)), ((-0.42, -0.35, 2.34), (0, -1, 0)), ((0.42, -0.35, 2.34), (0, -1, 0)), ((0.82, -0.35, 2.34), (0, -1, 0))], "x4_brass", root, r=0.024)
    lathe("lamp_top", [(0.0, 0.0), (0.08, 0.0), (0.08, 0.12), (0.0, 0.15)], (-0.72, -0.26, 2.66),
          "x4_glow" if running else "x4_soot", root, seg=14)
    return dict(moving={"Ram": "scale/loc Z", "Flywheel": "rotate X"})


# ------------------------------------------------------------------ X4 Assembler (local: front -Y)
def x4_assembler(root, running=True):
    rbox("base", 2.12, 1.92, 0.22, (0.0, 0.0, 0.0), "x4_stone", root, r=0.05, seg=3)
    rbox("table", 1.88, 1.58, 0.56, (0.0, 0.06, 0.22), "x4_steel_dk", root, r=0.04, seg=3)
    rbox("worktop", 1.68, 1.32, 0.08, (0.0, 0.04, 0.78), "x4_steel", root, r=0.025, seg=2)
    # control console on front-left
    rbox("console", 0.62, 0.36, 0.44, (-0.54, -0.78, 0.22), "x4_iron", root, r=0.035, seg=2)
    rbox("screen", 0.44, 0.04, 0.22, (-0.54, -0.96, 0.44), "x4_glow" if running else "x4_soot", root, r=0.012, seg=2,
         rot=(math.radians(-22), 0, 0))
    # parts rack on back-right
    rbox("rack", 0.58, 0.52, 0.96, (0.64, 0.54, 0.86), "x4_iron", root, r=0.03, seg=2)
    for z in (1.06, 1.32, 1.58):
        rbox(f"plate_{z}", 0.42, 0.34, 0.05, (0.64, 0.52, z), "x4_brass", root, r=0.012, seg=2)
    # asymmetric curved gantry arch
    tube("gantry", [(-0.78, 0.36, 0.82), (-0.78, 0.36, 2.08), (-0.36, 0.36, 2.48), (0.48, 0.36, 2.48), (0.76, 0.36, 2.08)],
         0.085, "x4_iron", root, seg=14, fillet=0.26)
    tube("hose", [(-0.72, 0.50, 1.98), (-0.42, 0.64, 2.34), (0.16, 0.56, 2.28), (0.04, 0.16, 1.96)],
         0.032, "x4_copper", root, seg=10, fillet=0.16)
    # workpiece assembly jig
    rbox("jig", 0.54, 0.54, 0.10, (0.0, -0.06, 0.86), "x4_iron", root, r=0.02, seg=2)
    # moving robotic arm (swings around Z)
    arm = empty("ArmPivot", (-0.18, 0.24, 1.18), root)
    lathe("arm_base", [(0.0, -0.26), (0.20, -0.26), (0.18, 0.0), (0.16, 0.18), (0.0, 0.20)], (0, 0, 0), "x4_iron", arm, seg=20)
    tube("arm_boom", [(0.0, 0.0, 0.12), (0.0, -0.22, 0.72), (0.34, -0.44, 0.60), (0.38, -0.48, 0.24)],
         0.06, "x4_brass", arm, seg=12, fillet=0.12)
    lathe("weld_tip", [(0.0, 0.0), (0.07, 0.0), (0.03, -0.14), (0.0, -0.16)], (0.38, -0.48, 0.24),
          "x4_ember" if running else "x4_steel", arm, seg=12)
    # moving rotary precision spindle
    sp = empty("Spindle", (0.32, -0.12, 0.96), root)
    lathe("sp_body", [(0.0, 0.0), (0.20, 0.0), (0.20, 0.14), (0.12, 0.22), (0.0, 0.24)], (0, 0, 0), "x4_steel", sp, seg=20)
    for k in range(3):
        a = k * 2 * math.pi / 3
        rbox(f"sp_jaw_{k}", 0.06, 0.12, 0.08, (0.18 * math.cos(a), 0.18 * math.sin(a), 0.08), "x4_iron", sp, r=0.015, seg=2,
             rot=(0, 0, a))
    lathe("lamp_top", [(0.0, 0.0), (0.075, 0.0), (0.075, 0.11), (0.0, 0.14)], (0.66, 0.54, 1.82),
          "x4_glow" if running else "x4_soot", root, seg=14)
    return dict(moving={"ArmPivot": "rotate Z", "Spindle": "rotate Z"})


# ------------------------------------------------------------------ X4 Depot (local: front -Y)
def x4_depot(root, running=True):
    rbox("base", 2.34, 2.20, 0.24, (0.0, 0.0, 0.0), "x4_stone", root, r=0.055, seg=3)
    # main storage hall block
    rbox("hall", 1.56, 1.72, 1.62, (-0.28, 0.08, 0.24), "x4_iron", root, r=0.06, seg=3)
    rbox("roof", 1.68, 1.84, 0.18, (-0.28, 0.08, 1.82), "x4_steel_dk", root, r=0.04, seg=2)
    # glowing loading bay arch on the front face
    extrude2d("bay_frame", arch_poly(0.92, 0.44, n=12), 0.18, (-0.28, -0.78, 0.26), "x4_steel_dk", root, bevel=(0.025, 3, 30))
    extrude2d("bay_glow", arch_poly(0.68, 0.40, n=12), 0.04, (-0.28, -0.84, 0.26),
              "x4_glow" if running else "x4_soot", root, bevel=None)
    # tall cylindrical storage silo on the right side
    lathe("silo", [(0.0, 0.24), (0.56, 0.24), (0.56, 2.18), (0.50, 2.38), (0.34, 2.52), (0.0, 2.56)],
          (0.64, 0.22, 0.0), "x4_steel", root, seg=28, bevel=(0.018, 2, 35))
    for z in (0.72, 1.38, 2.02):
        ring(f"silo_band_{z}", 0.575, 0.028, z, (0.64, 0.22, 0.0), "x4_brass", root, seg=28)
    # curved copper manifolds connecting silo to hall (central global inventory visual)
    tube("manifold_a", [(0.34, -0.02, 1.84), (0.18, -0.22, 1.84), (0.12, -0.22, 1.50), (0.12, -0.22, 0.72)],
         0.055, "x4_copper", root, seg=12, fillet=0.12)
    tube("manifold_b", [(0.34, 0.44, 1.24), (0.18, 0.56, 1.24), (0.12, 0.56, 0.52)],
         0.048, "x4_copper", root, seg=12, fillet=0.12)
    # stacked crates on front-right apron
    rbox("crate_a", 0.42, 0.40, 0.34, (0.56, -0.62, 0.24), "x4_wood", root, r=0.02, seg=2, rot=(0, 0, 0.14))
    rbox("crate_b", 0.34, 0.32, 0.28, (0.54, -0.60, 0.58), "x4_brass", root, r=0.02, seg=2, rot=(0, 0, -0.22))
    # moving roof crane boom (swings slowly around Z)
    crane = empty("CraneArm", (-0.42, 0.10, 2.02), root)
    lathe("crane_mast", [(0.0, 0.0), (0.16, 0.0), (0.12, 0.56), (0.0, 0.60)], (0, 0, 0), "x4_iron", crane, seg=16)
    tube("crane_boom", [(0.0, 0.0, 0.48), (0.0, -0.88, 0.86), (0.0, -0.88, 0.62)], 0.045, "x4_brass", crane, seg=10, fillet=0.08)
    # moving roof vent fan
    fan = empty("VentFan", (-0.64, 0.44, 2.00), root)
    ring("fan_shroud", 0.24, 0.035, 0.04, (0, 0, 0), "x4_steel_dk", fan, seg=20)
    for k in range(3):
        a = k * 2 * math.pi / 3
        rbox(f"fan_blade_{k}", 0.06, 0.18, 0.02, (0.09 * math.cos(a), 0.09 * math.sin(a), 0.04), "x4_copper", fan, r=0.008, seg=2,
             rot=(0.3, 0, a))
    return dict(moving={"CraneArm": "rotate Z", "VentFan": "rotate Z"})


# ------------------------------------------------------------------ X4 environment: plinth, floor, building section, pipes
def x4_plinth(root, w=2.55, d=2.55):
    rbox("pad", w, d, 0.16, (0, 0, -0.02), "x4_concrete_dk", root, r=0.07, seg=3)
    for i, (sx, sy, lx, ly) in enumerate(((0, -d / 2, w - 0.1, 0.05), (0, d / 2, w - 0.1, 0.05), (-w / 2, 0, 0.05, d - 0.1),
                                          (w / 2, 0, 0.05, d - 0.1))):
        rbox(f"nosing{i}", lx, ly, 0.035, (sx * 0.985, sy * 0.985, 0.115), "x4_steel", root, r=0.012, seg=2)
    for sx in (-1, 1):
        for sy in (-1, 1):
            lathe(f"bolt{sx}{sy}", [(0.0, 0.0), (0.045, 0.0), (0.045, 0.03), (0.02, 0.035), (0.018, 0.07), (0.0, 0.075)],
                  (sx * (w / 2 - 0.16), sy * (d / 2 - 0.16), 0.14), "x4_steel_dk", root, seg=8)


def x4_floor(root, x0, x1, y0, y1, tile=2.0):
    """Concrete slab tiles (chamfered, tiny height and tint variation) on a foundation slab with a stepped footing."""
    nx, ny = int(round((x1 - x0) / tile)), int(round((y1 - y0) / tile))
    for i in range(nx):
        for j in range(ny):
            h = ((i * 7 + j * 13) % 5 - 2) * 0.002
            rbox(f"tile{i}_{j}", tile - 0.035, tile - 0.035, 0.10 + h, (x0 + (i + 0.5) * tile, y0 + (j + 0.5) * tile, -0.10),
                 "x4_floor" if (i + 2 * j) % 3 else "x4_floor_b", root, r=0.025, seg=2)
    rbox("slab", x1 - x0 + 0.1, y1 - y0 + 0.1, 0.55, ((x0 + x1) / 2, (y0 + y1) / 2, -0.66), "x4_concrete_dk", root, r=0.05, seg=2)
    rbox("footing", x1 - x0 + 0.5, 0.7, 0.32, ((x0 + x1) / 2, y0 + 0.15, -0.98), "x4_concrete_dk", root, r=0.05, seg=2)
    rbox("yard", x1 - x0 + 30, 30, 0.05, ((x0 + x1) / 2, y0 - 14.5, -1.03), "x4_concrete_dk", root, r=0.0)


def x4_wall_bay(root, length, windows, height=4.6, t=0.36):
    """Brick wall bay in local coords (u along +X, wall face toward -Y): concrete footing, arched steel windows with
    yellow-brick voussoir arches and stone sills, a cornice, oxide steel I-columns and a bowstring roof truss."""
    rbox("footing", length + 0.3, t + 0.28, 0.40, (length / 2, 0.0, -0.05), "x4_concrete", root, r=0.04)
    sill_z, spring, ww = 1.15, 2.75, 1.30
    rbox("wall_low", length, t, sill_z - 0.35, (length / 2, 0, 0.35), "x4_brick", root, r=0.02, seg=2)
    edges = [0.0]
    for u in windows:
        edges += [u - ww / 2, u + ww / 2]
    edges.append(length)
    for a, b in zip(edges[::2], edges[1::2]):
        if b - a > 0.01:
            rbox(f"pier{a:.1f}", b - a, t, spring + ww / 2 + 0.55 - sill_z, ((a + b) / 2, 0, sill_z), "x4_brick", root, r=0.02, seg=2)
    top_z = spring + ww / 2 + 0.55
    for i, u in enumerate(windows):
        r = ww / 2
        span = [(-r, spring)] + [(r * math.cos(math.pi * (1 - k / 14)), spring + r * math.sin(math.pi * (1 - k / 14)))
                                  for k in range(1, 14)] + [(r, spring), (r, top_z), (-r, top_z)]
        extrude2d(f"spandrel{i}", span, t, (u, 0, 0), "x4_brick", root, bevel=None)
        outer = [((r + 0.16) * math.cos(math.pi * k / 14), spring + (r + 0.16) * math.sin(math.pi * k / 14)) for k in range(15)]
        inner = [(r * math.cos(math.pi * k / 14), spring + r * math.sin(math.pi * k / 14)) for k in range(15)]
        extrude2d(f"arch{i}", outer + list(reversed(inner)), t + 0.06, (u, 0, 0), "x4_brick_y", root, bevel=(0.012, 2, 30))
        rbox(f"key{i}", 0.16, t + 0.10, 0.22, (u, 0, spring + r - 0.02), "x4_stone", root, r=0.02, taper=1.15)
        rbox(f"sill{i}", ww + 0.24, t + 0.16, 0.09, (u, -0.04, sill_z - 0.06), "x4_stone", root, r=0.02)
        extrude2d(f"glass{i}", arch_poly(ww, spring - sill_z, n=14), 0.02, (u, 0.02, sill_z), "x4_window", root, bevel=None)
        for k in range(1, 4):                                           # steel glazing bars
            du = -r + k * ww / 4
            hh = spring - sill_z + math.sqrt(max(0.0, r * r - du * du))
            rbox(f"mull{i}{k}", 0.035, 0.05, hh, (u + du, -0.01, sill_z), "x4_steel_dk", root, r=0.008, seg=1)
        for k in range(1, 4):
            rbox(f"tran{i}{k}", ww, 0.05, 0.035, (u, -0.01, sill_z + k * (spring - sill_z) / 3), "x4_steel_dk", root, r=0.008, seg=1)
        tube(f"archbar{i}", [(u + (r - 0.02) * math.cos(math.pi * k / 14), -0.01, spring + (r - 0.02) * math.sin(math.pi * k / 14))
                              for k in range(15)], 0.02, "x4_steel_dk", root, seg=6)
    rbox("band", length, t, height - top_z, (length / 2, 0, top_z), "x4_brick", root, r=0.02, seg=2)
    rbox("cornice", length + 0.1, t + 0.16, 0.12, (length / 2, -0.03, height), "x4_stone", root, r=0.03)
    # oxide I-columns in front of the piers (fillets in the profile), with base plates and cap plates
    def ibeam(fw, hd, tf, tw, rf):
        return [(-fw / 2, -hd / 2), (fw / 2, -hd / 2), (fw / 2, -hd / 2 + tf), (tw / 2 + rf, -hd / 2 + tf), (tw / 2, -hd / 2 + tf + rf),
                (tw / 2, hd / 2 - tf - rf), (tw / 2 + rf, hd / 2 - tf), (fw / 2, hd / 2 - tf), (fw / 2, hd / 2), (-fw / 2, hd / 2),
                (-fw / 2, hd / 2 - tf), (-tw / 2 - rf, hd / 2 - tf), (-tw / 2, hd / 2 - tf - rf), (-tw / 2, -hd / 2 + tf + rf),
                (-tw / 2 - rf, -hd / 2 + tf), (-fw / 2, -hd / 2 + tf)]
    cols = [0.0] + [((windows[i] + windows[i + 1]) / 2) for i in range(len(windows) - 1)] + [length]
    prof = ibeam(0.22, 0.26, 0.035, 0.03, 0.025)
    for i, u in enumerate(cols):
        bm = bmesh.new()
        lo = [bm.verts.new((a, b, 0.0)) for a, b in prof]
        hi = [bm.verts.new((a, b, height + 0.75)) for a, b in prof]
        bm.faces.new(list(reversed(lo)))
        bm.faces.new(hi)
        for k in range(len(prof)):
            j = (k + 1) % len(prof)
            bm.faces.new((lo[k], lo[j], hi[j], hi[k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        finish(bm, f"col{i}", "x4_oxide", root, (u, -t / 2 - 0.16, 0.0), bevel=(0.008, 2, 30))
        rbox(f"base{i}", 0.38, 0.40, 0.04, (u, -t / 2 - 0.16, 0.0), "x4_steel_dk", root, r=0.01, seg=2)
        rbox(f"cap{i}", 0.30, 0.34, 0.03, (u, -t / 2 - 0.16, height + 0.75), "x4_steel_dk", root, r=0.01, seg=2)
    # bowstring truss over the wall line, continuing past the bay (the section is cut, the hall goes on)
    yt, z0, rise = -t / 2 - 0.16, height + 0.78, 0.85
    L = length + 2.4
    arc = [(L * k / 16, yt, z0 + rise * math.sin(math.pi * k / 16)) for k in range(17)]
    tube("top_chord", arc, 0.065, "x4_oxide", root, seg=10)
    tube("bot_chord", [(0, yt, z0), (L, yt, z0)], 0.05, "x4_oxide", root, seg=10)
    for k in range(1, 16):
        x, _, z = arc[k]
        tube(f"vert{k}", [(x, yt, z0), (x, yt, z)], 0.022, "x4_oxide", root, seg=6)
        if k % 2 == 1 and k < 15:
            x2, _, z2 = arc[k + 1]
            tube(f"diag{k}", [(x, yt, z0), (x2, yt, z2)], 0.018, "x4_oxide", root, seg=6)
    rbox("roof", L, 2.2, 0.08, (L / 2, 1.1 + yt, z0 + rise + 0.02), "x4_slate", root, r=0.02, rot=(math.radians(-8), 0, 0))
    return top_z


def x4_pipes(root, run, radius=0.10, mat="x4_copper", flange_every=1.9, fillet=0.32):
    """Pipe run with filleted bends, bolted flanges at the joints and a valve wheel near the end."""
    tube("pipe", run, radius, mat, root, seg=16, fillet=fillet)
    path = fillet_path([Vector(p) for p in run], fillet)
    acc, nxt = 0.0, flange_every * 0.5
    for a, b in zip(path, path[1:]):
        seglen = (b - a).length
        while acc + seglen >= nxt:
            p = a + (b - a) * ((nxt - acc) / seglen)
            d = (b - a).normalized()
            rot = d.to_track_quat("Z", "Y").to_euler()
            lathe(f"flange{nxt:.1f}", [(0.0, -0.03), (radius + 0.06, -0.03), (radius + 0.065, -0.02), (radius + 0.065, 0.02),
                                       (radius + 0.06, 0.03), (0.0, 0.03)], p, "x4_steel_dk", root, seg=18, rot=rot,
                  bevel=(0.006, 2, 40))
            nxt += flange_every
        acc += seglen
    return path


def x4_valve(root, p, axis_rot):
    v = empty("valve", p, root)
    v.rotation_euler = axis_rot
    lathe("valve_body", [(0.0, -0.10), (0.13, -0.10), (0.15, 0.0), (0.13, 0.10), (0.0, 0.10)], (0, 0, 0), "x4_brass", v, seg=16)
    tube("valve_stem", [(0, -0.12, 0), (0, -0.30, 0)], 0.018, "x4_steel", v, seg=8)
    w = ring("handwheel", 0.11, 0.014, 0.0, (0, -0.30, 0), "x4_oxide", v, seg=20, rseg=6)
    w.rotation_euler = (math.radians(90), 0, 0)
    for k in range(3):
        a = 2 * math.pi * k / 3
        tube(f"hw_spoke{k}", [(0, -0.30, 0), (0.11 * math.cos(a), -0.30, 0.11 * math.sin(a))], 0.010, "x4_oxide", v, seg=6)


def x4_bracket(root, x, y, z, drop=0.0):
    """Wall bracket: an arm out of the wall with a curved brace and a pipe saddle."""
    rbox("br_plate", 0.16, 0.03, 0.30, (x, y, z - 0.26), "x4_steel_dk", root, r=0.01, seg=2)
    rbox("br_arm", 0.06, 0.34, 0.05, (x, y - 0.17, z - 0.17), "x4_steel_dk", root, r=0.012, seg=2)
    tube("br_brace", [(x, y - 0.01, z - 0.45), (x, y - 0.20, z - 0.30), (x, y - 0.30, z - 0.16)], 0.014, "x4_steel_dk", root, seg=6,
         fillet=0.08)


def x4_lamp(root, x, y, z, light=True, power=120.0):
    """Pendant enamel shade with a warm bulb and a real point light."""
    tube("lamp_cord", [(x, y, z + 0.18), (x, y, z + 2.4)], 0.008, "x4_rubber", root, seg=6)
    lathe("shade", [(0.04, 0.20), (0.06, 0.18), (0.10, 0.12), (0.26, 0.0), (0.27, -0.015), (0.25, -0.005), (0.09, 0.11),
                    (0.05, 0.16), (0.0, 0.17)], (x, y, z), "x4_enamel", root, seg=24, bevel=None)
    lathe("bulb", [(0.0, -0.02), (0.05, 0.0), (0.06, 0.06), (0.03, 0.11), (0.0, 0.11)], (x, y, z - 0.02), "x4_bulb", root, seg=12,
          bevel=None)
    if light:
        ld = bpy.data.lights.new("pend", "POINT")
        ld.energy = power
        ld.color = srgb("#ffbd7a")[:3]
        ld.shadow_soft_size = 0.12
        lo = _link(bpy.data.objects.new("pend", ld))
        lo.location = (x, y, z - 0.08)


# ------------------------------------------------------------------ attributes: curvature wear and cavity
def apply_modifiers(ob):
    if ob.type != "MESH" or not ob.modifiers:
        return
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    old = ob.data
    ob.modifiers.clear()
    ob.data = me
    if old.users == 0:
        bpy.data.meshes.remove(old)


def add_wear_attr(ob, gain=5.0):
    """Per-vertex convexity (R) and concavity (G) from the final mesh; B holds a per-object variation value."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    conv = []
    for v in bm.verts:
        if not v.link_edges:
            conv.append(0.0)
            continue
        c = 0.0
        for e in v.link_edges:
            d = (e.other_vert(v).co - v.co)
            if d.length > 1e-6:
                c -= v.normal.dot(d.normalized())
        conv.append(c / len(v.link_edges))
    bm.free()
    if "x4" in me.color_attributes:
        me.color_attributes.remove(me.color_attributes["x4"])
    ca = me.color_attributes.new("x4", "BYTE_COLOR", "POINT")
    wm = float(ob.get("wear", 1.0))
    cols = []
    for c in conv:
        cols += [min(1.0, max(0.0, c * gain)), min(1.0, max(0.0, -c * gain)), wm, 1.0]
    ca.data.foreach_set("color", cols)


def finalize_x4(roots):
    for r in roots:
        for ob in [o for o in bpy.data.objects if o.type == "MESH" and is_under(o, r)]:
            apply_modifiers(ob)
            add_wear_attr(ob)


def is_under(ob, root):
    p = ob
    while p is not None:
        if p == root:
            return True
        p = p.parent
    return False


def tris_under(root):
    n = 0
    dg = bpy.context.evaluated_depsgraph_get()
    for ob in bpy.data.objects:
        if ob.type == "MESH" and is_under(ob, root):
            me = ob.evaluated_get(dg).to_mesh()
            me.calc_loop_triangles()
            n += len(me.loop_triangles)
            ob.evaluated_get(dg).to_mesh_clear()
    return n


# ------------------------------------------------------------------ X3 pieces (unchanged builders)
X3_STAGE, X3_ERA, X3_MS = 2, 1, 1.55


def x3_machine(kind, x, y, rz=45.0):
    k = Kit(f"x3-{kind}", cast_shadow=False)
    BUILD[kind](k, X3_STAGE, min(3, X3_ERA + (1 if X3_ERA >= 2 else 0)), running=True)
    era_addon(k, kind, X3_ERA)
    k.blob(0.95 / MSCALE, 0.95 / MSCALE)
    k.root.location = (x, y, 0)
    k.root.rotation_euler = (0, 0, math.radians(rz))
    k.root.scale = (X3_MS,) * 3
    pk = Kit("x3-plinth", cast_shadow=False)
    plinth(pk, min(3, X3_ERA))
    pk.root.location = (x, y, 0)
    pk.root.scale = (X3_MS / 1.15, X3_MS / 1.15, 1.0)
    return k


def x4_machine(kind, x, y, rz=45.0, running=True, with_plinth=True):
    root = empty(f"X4{kind.capitalize()}", (x, y, 0.0))
    root.rotation_euler = (0, 0, math.radians(rz))
    body = empty("body", (0, 0, 0.14 if with_plinth else 0.0), root)
    body.scale = (1.08, 1.08, 1.08)
    info = (x4_miner if kind == "miner" else x4_smelter)(body, running)
    if with_plinth:
        pl = empty("plinth", (0, 0, 0), root)
        x4_plinth(pl)
    return root, info


# ------------------------------------------------------------------ lighting rigs and cameras
def setup_scene(res):
    sc, sun = reset(res)
    sc.render.film_transparent = False
    sc.eevee.taa_render_samples = 64
    if LIGHTING == "new":
        sc.view_settings.view_transform = "AgX"
        sc.view_settings.look = "AgX - Medium High Contrast"
        sc.view_settings.exposure = 0.35
        sun.energy = 2.6
        sun.color = srgb("#ffcf98")[:3]
        sun.angle = math.radians(9)
        w = sc.world.node_tree
        bg = w.nodes["Background"]
        tc = w.nodes.new("ShaderNodeTexCoord")
        sep = w.nodes.new("ShaderNodeSeparateXYZ")
        rp = w.nodes.new("ShaderNodeValToRGB")
        e = rp.color_ramp.elements
        e[0].position, e[0].color = 0.0, srgb("#5a4638")
        e[1].position, e[1].color = 1.0, srgb("#8d9bbb")
        x = e.new(0.5)
        x.color = srgb("#e2c2a2")
        mr = w.nodes.new("ShaderNodeMapRange")
        w.links.new(tc.outputs["Generated"], sep.inputs[0])
        w.links.new(sep.outputs[2], mr.inputs[0])
        mr.inputs[1].default_value, mr.inputs[2].default_value = -0.6, 0.6
        w.links.new(mr.outputs[0], rp.inputs[0])
        w.links.new(rp.outputs[0], bg.inputs[0])
        bg.inputs[1].default_value = 0.65
        al = bpy.data.lights.new("fill", "AREA")
        al.energy = 900.0
        al.size = 7.0
        al.color = srgb("#ffc890")[:3]
        ao = _link(bpy.data.objects.new("fill", al))
        ao.location = (-7.0, -6.0, 8.0)
        ao.rotation_euler = (Vector((0, 0, 0)) - ao.location).to_track_quat("-Z", "Y").to_euler()
        ee = sc.eevee
        ee.use_raytracing = True
        ee.use_shadows = True
        ee.shadow_ray_count = 3
        ee.shadow_step_count = 12
        ee.use_fast_gi = True
        ee.fast_gi_distance = 1.5
    return sc, sun


def apply_lighting_rules(sc):
    """Old: machines cast no shadows and sit on blob decals (the X3 rule). New: everything casts, no fake decals."""
    for ob in sc.objects:
        if ob.type != "MESH" or not ob.data.materials:
            continue
        mn = ob.data.materials[0].name
        if LIGHTING == "new":
            if mn in ("blob", "pool"):
                ob.hide_render = True
            else:
                ob.visible_shadow = True
    if LIGHTING == "new":
        for ob in sc.objects:
            if ob.type == "LIGHT" and ob.data.type == "POINT":
                ob.data.use_shadow = True


def cam_x31(sc, target, width, dist=40.0):
    """The X3.1 camera language: perspective telephoto, 46 deg elevation, 11 deg yaw; width = visible metres."""
    cd = bpy.data.cameras.new("cam")
    co = _link(bpy.data.objects.new("cam", cd))
    co.rotation_euler = Euler((math.radians(90 - 46), 0, math.radians(11)))
    fwd = co.rotation_euler.to_matrix() @ Vector((0, 0, -1))
    cd.type = "PERSP"
    cd.sensor_fit = "HORIZONTAL"
    cd.sensor_width = 36
    cd.lens = 36 * dist / width
    cd.clip_end = 400
    co.location = Vector(target) - fwd * dist
    sc.camera = co
    return co


def ground_plane(sc, size=30):
    k = Kit("ground", cast_shadow=True, env=True)
    k.box(size, size, 0.05, 0, 0, -0.05, "x4_concrete" if True else "concrete", bevel=0)
    return k


def render(sc, path):
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()


def configure(style, lighting):
    global STYLE, LIGHTING
    STYLE, LIGHTING = style, lighting


# ------------------------------------------------------------------ mode: matrix
def matrix():
    cells = []
    for geo in ("x3", "x4"):
        for lighting in ("old", "new"):
            for style in ("x3", "toon", "soft", "pbr"):
                if ONLY and f"{geo}-{lighting}-{style}" not in ONLY:
                    continue
                configure(style, lighting)
                sc, sun = setup_scene((900, 640))
                setup_materials()
                ground_plane(sc)
                if geo == "x3":
                    x3_machine("miner", -1.55, 0.0)
                    x3_machine("smelter", 1.55, 0.0)
                else:
                    r1, _ = x4_machine("miner", -1.55, 0.0)
                    r2, _ = x4_machine("smelter", 1.55, 0.0)
                    finalize_x4([r1, r2])
                    if lighting == "old":
                        for xx in (-1.55, 1.55):
                            kb = Kit("blob", cast_shadow=False)
                            kb.blob(1.35, 1.35)
                            kb.root.location = (xx, 0, 0.002)
                apply_lighting_rules(sc)
                cam_x31(sc, (0.0, 0.0, 0.85), 6.6)
                name = f"m-{geo}-{lighting}-{style}.png"
                render(sc, os.path.join(X4OUT, name))
                cells.append(name)
    json.dump({"cells": cells}, open(os.path.join(X4OUT, "matrix.json"), "w", newline="\n"), indent=1)


# ------------------------------------------------------------------ mode: close-ups
def closeups():
    shots = [("x3", "old", "x3"), ("x4", "new", "toon"), ("x4", "new", "soft"), ("x4", "new", "pbr"), ("x4", "old", "x3"),
             ("x3", "new", "soft")]
    tris = {}
    for kind in ("miner", "smelter"):
        for geo, lighting, style in shots:
            configure(style, lighting)
            sc, sun = setup_scene((1080, 1350))
            setup_materials()
            ground_plane(sc)
            if geo == "x3":
                k = x3_machine(kind, 0.0, 0.0)
                tris[f"x3-{kind}"] = k.tris()
            else:
                r, _ = x4_machine(kind, 0.0, 0.0)
                finalize_x4([r])
                tris[f"x4-{kind}"] = tris_under(r)
                if lighting == "old":
                    kb = Kit("blob", cast_shadow=False)
                    kb.blob(1.35, 1.35)
            apply_lighting_rules(sc)
            cam_x31(sc, (0.0, 0.0, 1.05), 3.9)
            render(sc, os.path.join(X4OUT, f"close-{kind}-{geo}-{lighting}-{style}.png"))
    json.dump(tris, open(os.path.join(X4OUT, "close-tris.json"), "w", newline="\n"), indent=1)


# ------------------------------------------------------------------ slice layouts (same layout for X3 and X4)
MINER_XY, SMELTER_XY = (-2.3, 1.2), (2.3, 0.2)
WALL_Y, WALL_X0, WALL_X1 = 6.2, -6.4, 3.6
FLOOR = (-8.0, 6.0, -6.0, 8.0)
FREE_BAYS = [(-2.3, -3.2), (2.3, -4.2)]


def x4_slice_pipes(pp):
    """The slice's pipe set in world coordinates (also exported 1:1 as the Unity pipes asset)."""
    yv = WALL_Y - 0.55
    hdr = [(WALL_X0 + 0.4, yv, 3.25), (3.1, yv, 3.25), (3.1, 2.6, 3.25), (3.1, 2.6, 1.15), (2.95, 1.35, 1.15)]
    x4_pipes(pp, hdr, 0.10, "x4_copper")
    for x in (-5.4, -3.4, -1.4, 0.6, 2.4):
        x4_bracket(pp, x, WALL_Y - 0.20, 3.18)
    tube("stand", [(3.1, 3.9, 0.0), (3.1, 3.9, 3.05)], 0.05, "x4_steel_dk", pp, seg=12)
    lathe("stand_foot", [(0.0, 0.0), (0.16, 0.0), (0.15, 0.025), (0.08, 0.07), (0.06, 0.12), (0.0, 0.12)], (3.1, 3.9, 0.0),
          "x4_steel_dk", pp, seg=14)
    tube("saddle", [(3.1 - 0.14, 3.9, 3.05), (3.1 - 0.14, 3.9, 3.25), (3.1, 3.9, 3.40), (3.1 + 0.14, 3.9, 3.25), (3.1 + 0.14, 3.9, 3.05)],
         0.018, "x4_steel", pp, seg=6, fillet=0.1)
    x4_valve(pp, (3.1, 2.6, 1.75), (0, 0, math.radians(90)))
    x4_pipes(pp, [(WALL_X0 + 0.4, yv - 0.05, 2.75), (-3.4, yv - 0.05, 2.75), (-3.4, yv - 0.05, 0.25), (-3.4, 2.6, 0.25),
                  (-2.9, 1.9, 0.25)], 0.06, "x4_steel_dk", flange_every=2.4, fillet=0.25)


def x4_foundation(root):
    """Slab edge, stepped footing and yard of the slice floor (the tiles are a separate instanced asset)."""
    x0, x1, y0, y1 = FLOOR
    rbox("slab", x1 - x0 + 0.1, y1 - y0 + 0.1, 0.55, ((x0 + x1) / 2, (y0 + y1) / 2, -0.66), "x4_concrete_dk", root, r=0.05, seg=2)
    rbox("footing", x1 - x0 + 0.5, 0.7, 0.32, ((x0 + x1) / 2, y0 + 0.15, -0.98), "x4_concrete_dk", root, r=0.05, seg=2)
    rbox("yard", x1 - x0 + 30, 30, 0.05, ((x0 + x1) / 2, y0 - 14.5, -1.03), "x4_concrete_dk", root, r=0.0)


def slice_x4(sc, running=True):
    env = empty("X4Env")
    fl = empty("floor", parent=env)
    x4_floor(fl, *FLOOR)
    wb = empty("BuildingSection", (WALL_X0, WALL_Y, 0.0), env)
    x4_wall_bay(wb, WALL_X1 - WALL_X0, windows=[1.9, 5.0, 8.1])
    lw = empty("WallReturn", (WALL_X0 - 0.18, WALL_Y - 4.38, 0.0), env)
    lw.rotation_euler = (0, 0, math.radians(90))
    x4_wall_bay(lw, 4.2, windows=[2.1])
    pp = empty("Pipes", parent=env)
    x4_slice_pipes(pp)
    for i, (x, y) in enumerate(FREE_BAYS):
        fb = empty(f"FreeBay{i}", (x, y, 0.0), env)
        x4_plinth(fb)
    m, _ = x4_machine("miner", *MINER_XY, rz=45.0, running=running)
    s, _ = x4_machine("smelter", *SMELTER_XY, rz=45.0, running=running)
    lamps = empty("Lamps", parent=env)
    x4_lamp(lamps, MINER_XY[0] + 0.3, MINER_XY[1] + 0.9, 3.75, power=260.0)
    x4_lamp(lamps, SMELTER_XY[0] - 0.4, SMELTER_XY[1] + 1.0, 3.75, power=260.0)
    x4_lamp(lamps, 0.0, 4.4, 3.85, power=80.0)
    finalize_x4([env, m, s])
    return env, m, s


def slice_x3(sc):
    """The same layout built from the committed X3 pieces: checker floor slab, brick box wall with window boxes,
    plain columns, straight pipe drops, X3 machines on X3 plinths."""
    E = era(1)
    T = tech(1)
    env = Kit("x3env", cast_shadow=True, env=True)
    x0, x1, y0, y1 = FLOOR
    env.box(x1 - x0, y1 - y0, 0.05, (x0 + x1) / 2, (y0 + y1) / 2, -0.02, T["floor"], bevel=0)
    env.box(x1 - x0, 0.3, 0.6, (x0 + x1) / 2, y0, -0.62, "concrete_dk", bevel=0)
    L = WALL_X1 - WALL_X0
    env.box(L, 0.25, 4.6, (WALL_X0 + WALL_X1) / 2, WALL_Y, 0.0, T["wall"], bevel=0.01)
    env.box(0.25, 4.2, 4.6, WALL_X0 - 0.12, WALL_Y - 2.1, 0.0, T["wall"], bevel=0.01)
    for u in (1.9, 5.0, 8.1):
        env.box(1.3, 0.04, 1.9, WALL_X0 + u, WALL_Y - 0.14, 1.2, T["glass"], bevel=0)
    for u in (0.0, 3.45, 6.55, 10.0):
        column(env, WALL_X0 + u, WALL_Y - 0.3, 0.0, 5.4, E)
    env.box(L + 2.4, 0.2, 0.2, (WALL_X0 + WALL_X1) / 2 + 1.2, WALL_Y - 0.3, 5.4, E["beam"], bevel=0)
    env.box(L + 2.4, 2.2, 0.08, (WALL_X0 + WALL_X1) / 2 + 1.2, WALL_Y + 0.8, 5.6, T["roof"], bevel=0)
    yv = WALL_Y - 0.4
    env.cyl(0.10, L, WALL_X0 + 0.4, yv, 3.25, "copper", seg=12, axis="X")
    env.cyl(0.10, 3.4, 3.1, 2.6, 3.25, "copper", seg=12, axis="Y")
    env.cyl(0.10, 2.1, 3.1, 2.6, 1.15, "copper", seg=12)
    env.cyl(0.06, 2.5, -3.4, yv, 0.25, "steel_dk", seg=10)
    env.box(0.05, 0.05, 3.25, 3.1, 3.9, 0.0, "steel_dk", bevel=0)
    for x, y in (MINER_XY, SMELTER_XY):
        wall_lamp(env, x + 0.5, y + 1.2, 3.2, E)
    x3_machine("miner", *MINER_XY)
    x3_machine("smelter", *SMELTER_XY)
    for x, y in FREE_BAYS:
        pk = Kit("x3-free", cast_shadow=False)
        plinth(pk, min(3, X3_ERA))
        pk.root.location = (x, y, 0)
        pk.root.scale = (X3_MS / 1.15, X3_MS / 1.15, 1.0)
    env.box(x1 - x0 + 30, 30, 0.05, (x0 + x1) / 2, y0 - 14.5, -1.03, "concrete_dk", bevel=0)
    return env


def phone_camera(sc):
    """X3.1 portrait language: 46/11 perspective, machine about 28 % of the screen width at default zoom."""
    return cam_x31(sc, (0.0, 0.9, 0.9), 9.4)


def phone():
    meta = {}
    for name, geo, lighting, style in (("before-x3", "x3", "old", "x3"), ("after-x4-toon", "x4", "new", "toon"),
                                       ("after-x4-soft", "x4", "new", "soft"), ("after-x4-pbr", "x4", "new", "pbr"),
                                       ("x4-oldlight-x3toon", "x4", "old", "x3"), ("x3-newlight-soft", "x3", "new", "soft")):
        if ONLY and name not in ONLY:
            continue
        configure(style, lighting)
        sc, sun = setup_scene((1080, 2400))
        setup_materials()
        if geo == "x3":
            slice_x3(sc)
        else:
            slice_x4(sc)
        apply_lighting_rules(sc)
        backdrop(sc)
        cam = phone_camera(sc)
        render(sc, os.path.join(X4OUT, f"phone-{name}.png"))
        pts = [project(sc, cam, (MINER_XY[0] + dx, MINER_XY[1] + dy, z)) for dx in (-1.25, 1.25) for dy in (-1.25, 1.25)
               for z in (0.0, 2.6)]
        meta[name] = {"miner_px_width": round(max(p[0] for p in pts) - min(p[0] for p in pts), 1)}
        # close-up of the same slice, same camera language
        cam2 = cam_x31(sc, (0.0, 0.7, 1.0), 7.6)
        sc.camera = cam2
        sc.render.resolution_x, sc.render.resolution_y = 1080, 1350
        render(sc, os.path.join(X4OUT, f"slice-close-{name}.png"))
    json.dump(meta, open(os.path.join(X4OUT, "phone.json"), "w", newline="\n"), indent=1)


def backdrop(sc):
    """A quiet warm backdrop band behind the section, identical for both slices (not under test)."""
    m = bpy.data.materials.new("backdrop")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    rp = nt.nodes.new("ShaderNodeValToRGB")
    e = rp.color_ramp.elements
    e[0].position, e[0].color = 0.25, srgb("#e9b48a")
    e[1].position, e[1].color = 0.75, srgb("#7d6f8e")
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(tc.outputs["Generated"], sep.inputs[0])
    nt.links.new(sep.outputs[2], rp.inputs[0])
    nt.links.new(rp.outputs[0], em.inputs[0])
    nt.links.new(em.outputs[0], o.inputs[0])
    k = Kit("backdrop", cast_shadow=False)
    k.box(80, 0.2, 30, 0, 14.0, -6.0, "concrete", bevel=0)
    for ob in k.parts:
        ob.visible_shadow = False
        ob.data.materials[0] = m


# ------------------------------------------------------------------ mode: export (bake + FBX + LOD1 for Unity)
ASSETS = {
    # name: (builder, texture size, moving-part empties)
    "miner": (lambda r: x4_miner(r, True), 1024, ("Wheel", "DrillHead")),
    "smelter": (lambda r: x4_smelter(r, True), 1024, ("Door", "Crucible", "Bellows")),
    "press": (lambda r: x4_press(r, True), 1024, ("Ram", "Flywheel")),
    "assembler": (lambda r: x4_assembler(r, True), 1024, ("ArmPivot", "Spindle")),
    "depot": (lambda r: x4_depot(r, True), 1024, ("CraneArm", "VentFan")),
    "plinth": (lambda r: x4_plinth(r), 512, ()),
    "building": (lambda r: x4_wall_bay(r, WALL_X1 - WALL_X0, windows=[1.9, 5.0, 8.1]), 2048, ()),
    "floortile": (lambda r: rbox("tile", 1.965, 1.965, 0.10, (0, 0, -0.10), "x4_floor", r, r=0.025, seg=2), 512, ()),
    "pipes": (lambda r: x4_slice_pipes(r), 1024, ()),
    "foundation": (lambda r: x4_foundation(r), 512, ()),
    "wallreturn": (lambda r: x4_wall_bay(r, 4.2, windows=[2.1]), 1024, ()),
    "lamp": (lambda r: x4_lamp(r, 0.0, 0.0, 0.0, light=False), 256, ()),
}


def _select(obs, active=None):
    bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or obs[0]


def _bake(obs, img, kind, samples=1, pass_filter=None, swap_metal=False):
    """Bake one pass of every material on obs into img (Cycles, CPU, deterministic seed)."""
    sc = bpy.context.scene
    sc.cycles.samples = samples
    sc.cycles.seed = 0
    undo = []
    for o in obs:
        for m in o.data.materials:
            nt = m.node_tree
            n = nt.nodes.get("x4bake") or nt.nodes.new("ShaderNodeTexImage")
            n.name = "x4bake"
            n.image = img
            nt.nodes.active = n
            if swap_metal:                        # a Principled input -> emission for an EMIT bake (metallic, or base colour:
                sock = swap_metal if isinstance(swap_metal, str) else "Metallic"   # a DIFFUSE bake returns black for metals)
                p = next((x for x in nt.nodes if x.bl_idname == "ShaderNodeBsdfPrincipled"), None)
                out = next(x for x in nt.nodes if x.bl_idname == "ShaderNodeOutputMaterial")
                em = nt.nodes.new("ShaderNodeEmission")
                if p is not None and p.inputs[sock].is_linked:
                    nt.links.new(p.inputs[sock].links[0].from_socket, em.inputs[0])
                elif sock == "Base Color":
                    em.inputs[0].default_value = tuple(p.inputs[sock].default_value) if p is not None else (0, 0, 0, 1)
                else:
                    v = p.inputs[sock].default_value if p is not None else 0.0
                    em.inputs[0].default_value = (v, v, v, 1)
                old = out.inputs[0].links[0].from_socket if out.inputs[0].is_linked else None
                nt.links.new(em.outputs[0], out.inputs[0])
                undo.append((nt, em, out, old))
    _select(obs)
    kw = dict(type=kind, margin=6, use_clear=True)
    if pass_filter:
        kw["pass_filter"] = pass_filter
    bpy.ops.object.bake(**kw)
    for nt, em, out, old in undo:
        nt.nodes.remove(em)
        if old is not None:
            nt.links.new(old, out.inputs[0])


def _new_img(name, size, data=False):
    img = bpy.data.images.new(name, size, size, alpha=False, float_buffer=False)
    img.colorspace_settings.name = "Non-Color" if data else "sRGB"
    return img


def export_asset(name, builder, size, movers, tris):
    clear()
    configure("bake", "new")
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    root = empty(f"X4_{name}")
    builder(root)
    finalize_x4([root])
    meshes = [o for o in bpy.data.objects if o.type == "MESH" and is_under(o, root)]
    for o in meshes:                                   # triangles: Blender bake and Unity share one tangent basis
        o.modifiers.new("tri", "TRIANGULATE").keep_custom_normals = True
        apply_modifiers(o)
    for o in meshes:                                   # bake into world-consistent mesh space later, keep parents
        if not o.data.uv_layers:
            o.data.uv_layers.new(name="UV0")
    _select(meshes)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=0.004, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=0.004, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")
    imgs = {}
    alb = _new_img(f"{name}_albedo", size)
    _bake(meshes, alb, "EMIT", 1, swap_metal="Base Color")
    imgs["albedo"] = alb
    nrm = _new_img(f"{name}_normal", size, data=True)
    _bake(meshes, nrm, "NORMAL", 1)
    imgs["normal"] = nrm
    ao = _new_img(f"{name}_ao", size, data=True)
    _bake(meshes, ao, "AO", 32)
    rough = _new_img(f"{name}_rough", size, data=True)
    _bake(meshes, rough, "ROUGHNESS", 1)
    metal = _new_img(f"{name}_metal", size, data=True)
    _bake(meshes, metal, "EMIT", 1, swap_metal=True)
    emis = _new_img(f"{name}_emission", size)
    _bake(meshes, emis, "EMIT", 1)
    # ORM: R occlusion, G roughness, B metallic (Unity shaders read the same packing)
    import numpy as np
    n = size * size * 4
    buf = {}
    for k, im in (("ao", ao), ("rough", rough), ("metal", metal)):
        a = np.empty(n, dtype=np.float32)
        im.pixels.foreach_get(a)
        buf[k] = a.reshape(-1, 4)
    orm = _new_img(f"{name}_orm", size, data=True)
    o4 = np.ones((size * size, 4), dtype=np.float32)
    # AO floor 2/255: a fully occluded, fully rough dielectric texel would be pure (0, 255, 0), the project's reserved chroma key
    o4[:, 0], o4[:, 1], o4[:, 2] = np.maximum(buf["ao"][:, 0], 2.0 / 255.0), buf["rough"][:, 0], buf["metal"][:, 0]
    orm.pixels.foreach_set(o4.ravel())
    imgs["orm"] = orm
    e4 = np.empty(n, dtype=np.float32)
    emis.pixels.foreach_get(e4)
    has_emis = float(e4.reshape(-1, 4)[:, :3].max()) > 0.01
    if has_emis:
        imgs["emission"] = emis
    outdir = os.path.join(X4OUT, name)
    os.makedirs(outdir, exist_ok=True)
    for k, im in imgs.items():
        im.filepath_raw = os.path.join(outdir, f"x4_{name}_{k}.png")
        im.file_format = "PNG"
        im.save()
    # join: static body and one mesh per moving part (pivot = the mover empty)
    groups = {"Body": [o for o in meshes if not any(is_under(o, bpy.data.objects[mv]) for mv in movers)]}
    for mv in movers:
        groups[mv] = [o for o in meshes if is_under(o, bpy.data.objects[mv])]
    mat = bpy.data.materials.new(f"X4_{name}")
    joined = []
    for g, obs in groups.items():
        if not obs:
            continue
        piv = bpy.data.objects[g] if g in movers else root
        for o in obs:
            mw = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = mw
        _select(obs)
        bpy.ops.object.join()
        j = bpy.context.view_layer.objects.active
        j.name = f"{name}_{g}"
        j.data.name = j.name
        # move origin to the pivot, keep the mesh in place
        inv = j.matrix_world.inverted()
        pw = piv.matrix_world.copy()
        j.data.transform(pw.inverted() @ j.matrix_world)
        j.matrix_world = pw
        j.parent = None
        j.data.materials.clear()
        j.data.materials.append(mat)
        joined.append(j)
    # LOD1: decimated copies (collapse), same UVs and textures
    lods = []
    for j in joined:
        c = j.copy()
        c.data = j.data.copy()
        c.name = j.name + "_LOD1"
        _link(c)
        md = c.modifiers.new("dec", "DECIMATE")
        md.ratio = 0.4
        md.use_collapse_triangulate = True
        _select([c])
        bpy.ops.object.modifier_apply(modifier="dec")
        lods.append(c)
    dg = bpy.context.evaluated_depsgraph_get()

    def ntri(o):
        me = o.data
        me.calc_loop_triangles()
        return len(me.loop_triangles)
    tris[name] = {"lod0": sum(ntri(j) for j in joined), "lod1": sum(ntri(c) for c in lods),
                  "parts": {j.name: ntri(j) for j in joined}, "texture": size, "maps": sorted(imgs)}
    _select(joined + lods)
    bpy.ops.export_scene.fbx(filepath=os.path.join(outdir, f"x4_{name}.fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF",
                             use_custom_props=False, add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=True,
                             colors_type="NONE", path_mode="STRIP", object_types={"MESH"}, use_tspace=True)


def export_all():
    tris = {}
    only = ONLY or list(ASSETS)
    for name in only:
        builder, size, movers = ASSETS[name]
        export_asset(name, builder, size, movers, tris)
    path = os.path.join(X4OUT, "tris.json")
    old = json.load(open(path)) if os.path.exists(path) else {}
    old.update(tris)
    json.dump(old, open(path, "w", newline="\n"), indent=1, sort_keys=True)


PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"


def png_first_rgb(path):
    # The first PNG pixel has zero predictors under every filter. Decode it
    # directly to check Blender's row orientation and raw input color values.
    data = path.read_bytes()
    if data[:8] != PNG_SIGNATURE:
        raise ValueError(f"{path}: expected a PNG")
    offset = 8
    compressed = []
    while offset < len(data):
        size, kind = struct.unpack_from(">I4s", data, offset)
        chunk = data[offset + 8:offset + 8 + size]
        if kind == b"IHDR":
            _, _, depth, color, _, _, interlace = struct.unpack(">IIBBBBB", chunk)
            if depth != 8 or color not in (2, 6) or interlace != 0:
                raise ValueError(f"{path}: expected 8-bit noninterlaced RGB or RGBA")
        elif kind == b"IDAT":
            compressed.append(chunk)
        offset += size + 12
    first = zlib.decompressobj().decompress(b"".join(compressed), 4)
    if len(first) != 4 or first[0] > 4:
        raise ValueError(f"{path}: invalid PNG scanline")
    return tuple(first[1:])


def load_bake_rgb(path):
    image = bpy.data.images.load(str(path), check_existing=False)
    try:
        image.colorspace_settings.name = "Non-Color"
        image.alpha_mode = "CHANNEL_PACKED"
        width, height = image.size
        pixels = np.empty(width * height * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        rgb = pixels.reshape(height, width, 4)[::-1, :, :3]
        first_rgb = tuple(np.rint(rgb[0, 0] * 255).astype(np.uint8))
        if first_rgb != png_first_rgb(path):
            raise ValueError(f"{path}: Blender pixel {first_rgb} differs from raw PNG")
        return rgb
    finally:
        bpy.data.images.remove(image)


def png_chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))


def write_bake_png(path, values, *, srgb=False):
    height, width, channels = values.shape
    samples = np.rint(np.clip(values, 0.0, 1.0) * 255).astype(np.uint8)
    rows = samples.reshape(height, width * channels)
    filtered = np.empty((height, 1 + width * channels), dtype=np.uint8)
    filtered[:, 0] = 1  # PNG Sub filter: differences from the previous pixel.
    filtered[:, 1:1 + channels] = rows[:, :channels]
    filtered[:, 1 + channels:] = rows[:, channels:] - rows[:, :-channels]
    header = struct.pack(">IIBBBBB", width, height, 8, {3: 2, 4: 6}[channels], 0, 0, 0)
    encoded = PNG_SIGNATURE + png_chunk(b"IHDR", header)
    if srgb:
        encoded += png_chunk(b"sRGB", b"\x00")
    encoded += png_chunk(b"IDAT", zlib.compress(filtered.tobytes(), level=9))
    path.write_bytes(encoded + png_chunk(b"IEND", b""))


def write_bake_json(path, data):
    path.write_bytes((json.dumps(data, indent=2, allow_nan=False) + "\n").encode("utf-8"))


def bake_hashes(paths):
    return {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in paths}


def bake_r1(art_dir):
    records = []
    for albedo_path in sorted(art_dir.glob("*/x4_*_albedo.png")):
        name = albedo_path.parent.name
        prefix = f"x4_{name}"
        input_paths = [
            albedo_path.with_name(f"{prefix}_{channel}.png")
            for channel in ("albedo", "normal", "orm")
        ]
        albedo, normal, orm = (load_bake_rgb(path) for path in input_paths)
        emission_path = albedo_path.with_name(f"{prefix}_emission.png")
        # The X4 exporter omits emission maps for non-emissive assets.
        if emission_path.is_file():
            emission = load_bake_rgb(emission_path)
            input_paths.append(emission_path)
        else:
            emission = np.zeros_like(albedo)
        if len({image.shape for image in (albedo, normal, orm, emission)}) != 1:
            raise ValueError(f"{name}: baked input maps must share dimensions")
        ao, roughness, metal = np.moveaxis(orm, -1, 0)
        nx, ny = np.moveaxis(normal[:, :, :2] * 2 - 1, -1, 0)
        direction = (-0.5547, 0.8321)
        directional_strength = 0.0 if name in ("floortile", "foundation") else 0.30
        relief = 1 + directional_strength * (nx * direction[0] + ny * direction[1]) - 0.18 * np.hypot(nx, ny)
        baked = albedo * ((1 - 0.55 * (1 - ao)) * relief)[:, :, None]
        gloss = 1 - roughness
        emission_strength = emission.max(axis=2)
        mask = np.stack(
            ((0.05 + 0.95 * metal) * (0.30 + 0.70 * gloss),
             gloss, emission_strength, np.maximum(ao, 2 / 255)),
            axis=2,
        )
        if name == "building":
            if mask.shape != (2048, 2048, 4):
                raise ValueError("building: expected 2048x2048 inputs for a 1024x1024 mask")
            mask = mask.reshape(1024, 2, 1024, 2, 4).mean(axis=(1, 3))

        luminous = emission_strength > 0.1
        has_emission = bool(luminous.any())
        emission_tint = [0.0, 0.0, 0.0]
        if has_emission:
            mean = emission[luminous].mean(axis=0, dtype=np.float64)
            emission_tint = (mean / mean.max()).tolist()

        baked_path = albedo_path.with_name(f"{prefix}_baked.png")
        mask_path = albedo_path.with_name(f"{prefix}_mask.png")
        write_bake_png(baked_path, baked, srgb=True)
        write_bake_png(mask_path, mask)
        records.append({
            "name": name,
            "emissionTint": emission_tint,
            "hasEmission": has_emission,
            "sha256": bake_hashes([*input_paths, baked_path, mask_path]),
            "params": {
                "aoStrength": 0.55,
                "directionalStrength": directional_strength,
                "reliefDirection": direction,
                "slopeStrength": 0.18,
                "emissionThreshold": 0.1,
                "maskChannels": ["specIntensity", "gloss", "emissionStrength", "ambientOcclusion"],
                "maskSize": [mask.shape[1], mask.shape[0]],
            },
            "blenderVersion": bpy.app.version_string,
            "provenance": {
                "source": "Existing F007 X4 export maps, with source hashes above.",
                "license": "Same as the project-owned F007 X4 source maps.",
                "brief": "x5/perf/r-variants.md",
                "transformation": "bake_r1 NumPy post-process of original maps, preserving meshes and UVs.",
            },
        })
        print(f"R1 baked {name} ({albedo.shape[1]}x{albedo.shape[0]})", flush=True)
    if not records:
        raise ValueError(f"No X4 albedo maps in {art_dir}")
    write_bake_json(art_dir / "r1_bake.json", records)


def bake_pools(pool_dir):
    pool_dir.mkdir(parents=True, exist_ok=True)
    lamp_range = 6.0

    def pool(file, plane_distance):
        size = 256
        half = math.sqrt(lamp_range ** 2 - plane_distance ** 2)
        axis = ((np.arange(size, dtype=np.float64) + 0.5) / size * 2 - 1) * half
        dist2 = plane_distance ** 2 + axis[:, None] ** 2 + axis[None, :] ** 2
        attenuation = np.maximum(1 - (dist2 / lamp_range ** 2) ** 2, 0) ** 2 / dist2
        ndotl = plane_distance / np.sqrt(dist2)
        wrap = ((ndotl + 0.45) / 1.45) ** 2
        peak = (1 - (plane_distance ** 2 / lamp_range ** 2) ** 2) ** 2 / plane_distance ** 2
        rgb = np.repeat((attenuation * wrap / peak)[:, :, None], 3, axis=2)
        write_bake_png(pool_dir / file, rgb)
        return {"file": file, "half": half, "peak": peak}

    floor = pool("x4_pool_floor.png", 3.67)
    walls = [
        {"dy": dy, **pool(file, dy)}
        for dy, file in [
            (1.6, "x4_pool_wall_16.png"),
            (3.9, "x4_pool_wall_39.png"),
            (4.8, "x4_pool_wall_48.png"),
        ]
    ]
    size = 128
    half_size = 0.3125
    corner_radius = 0.0625
    axis = np.abs((np.arange(size, dtype=np.float64) + 0.5) / size - 0.5)
    delta = axis - (half_size - corner_radius)
    rounded_box = np.hypot(np.maximum(delta[:, None], 0), np.maximum(delta[None, :], 0))
    distance = rounded_box + np.minimum(np.maximum(delta[:, None], delta[None, :]), 0) - corner_radius
    t = np.clip(distance / (0.5 - half_size), 0, 1)
    smoothstep = t * t * (3 - 2 * t)
    rgb = np.repeat(((1 - smoothstep) ** 1.6)[:, :, None], 3, axis=2)
    blob = {"file": "x4_blob.png", "halfSizeFraction": half_size, "cornerRadius": corner_radius}
    write_bake_png(pool_dir / blob["file"], rgb)
    write_bake_json(pool_dir / "pools.json", {
        "range": lamp_range,
        "floor": floor,
        "walls": walls,
        "blob": blob,
        "blenderVersion": bpy.app.version_string,
        "provenance": {
            "source": "F007 X4 lamp attenuation, diffuse wrap, and plinth dimensions.",
            "license": "Project-authored analytic textures.",
            "brief": "x5/perf/r-variants.md",
            "transformation": "bake_pools analytic NumPy bake in Blender Python, without Cycles.",
        },
        "sha256": bake_hashes([pool_dir / record["file"] for record in [floor, *walls, blob]]),
    })
    print("R2 baked floor, 3 walls and contact blob", flush=True)


if X4MODE == "bake_r1":
    bake_r1(Path(X4OUT))
elif X4MODE == "bake_pools":
    bake_pools(Path(X4OUT))
else:
    {"matrix": matrix, "close": closeups, "phone": phone, "export": export_all}.get(X4MODE, lambda: None)()
