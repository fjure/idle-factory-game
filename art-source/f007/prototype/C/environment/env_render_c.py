"""F007 direction C, T628: procedural models and headless renders of the environment pieces of the C world (floor, ground, site patch, kerbs, yard walls, buttress,
cosmetic infrastructure, gantry, slot plates and the ore deposit). Blender 5.2.1, Cycles on the CPU, the same rig-v3 camera and neutral-cool dusk set as the T621 Miner.

  "$BLENDER_EXE" -b <rig-v3.blend> --factory-startup --python-exit-code 1 -P env_render.py -- --out <raw-dir> [--asset a,b,c] [--threads N] [--samples N] [--seed N]

The materials, the geometry builder and the lighting constants come from `art-source/f007/prototype/B/miner/miner_render.py` (T621), which this script executes up to its entry
point (the file is read, never copied), exactly as `machines_render.py` does, so the look of the family stays one set of constants. Every piece is a pure function of the two scripts
and the F004 palette: no external asset, no add-on, no random number, no generated texture.

Two frames. The site pieces (floor, ground, kerbs, walls, buttress, infrastructure, gantry) are built in a **screen frame**: the pieces hang on an empty turned 45 degrees about
z, so local x runs across the screen, local y runs back (up the screen, foreshortened by 0.5) and local z is up (0.866 of its length on screen). That makes a kerb or a wall a
horizontal strip on screen, which is what the lattice of the world needs. The slot plates and the deposit are built in the **iso frame** like the machines.
The floor and the ground are periodic: their materials sample 4D noise on a torus of the tile period, and the raw render covers 3 x 3 periods of which the driver crops the middle one.
Each raw render is 1152 x 960 px at 96 px per world unit; the origin projects to the centre (576, 480). The driver crops each asset and records its pivot.
"""
import hashlib
import json
import math
import os
import sys
import time

MY_DIR = os.path.dirname(os.path.abspath(__file__))
_MINER = os.path.abspath(os.path.join(MY_DIR, "..", "..", "B", "miner", "miner_render.py"))
_src = open(_MINER, encoding="utf-8").read()
assert _src.rstrip().endswith("main()")
_src = _src.rstrip()[: -len("main()")]
__file__ = _MINER
exec(compile(_src, _MINER, "exec"))            # noqa: S102 - defines the helpers, materials, Builder and pass materials; does not render
HERE = MY_DIR
__file__ = os.path.join(MY_DIR, "env_render_c.py")

PPU = 96                                       # the helper script sets 128; direction C renders its 2D world at 96 PPU
RES_ENV = (1152, 960)
CELL = (2.9166667, 4.5)                        # one lattice cell in the screen frame: 2.9166667 across, 4.5 deep (2.25 on screen): the C layout pitch 70 x 54 F006 px at 96 PPU
SLAB = (9.5, 14.5)                             # a slab covers 3 x 3 cells
HX = CELL[0] / 2.0
PLATE = (2.5, 2.8)
TAU = 2.0 * math.pi


# ------------------------------------------------------------------------------------------------------------------ periodic materials

def _periodic(nt, px, py):
    """Torus coordinates of the local frame position: a 3-vector (cos a, sin a, cos b) and the scalar w = sin b, so 4D noise repeats every px along x and py along y."""
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs["Vector"])

    def fn(op, src, mul):
        m = nt.nodes.new("ShaderNodeMath")
        m.operation = "MULTIPLY"
        m.inputs[1].default_value = mul
        nt.links.new(src, m.inputs[0])
        f = nt.nodes.new("ShaderNodeMath")
        f.operation = op
        nt.links.new(m.outputs["Value"], f.inputs[0])
        return f.outputs["Value"]

    ca = fn("COSINE", sep.outputs["X"], TAU / px)
    sa = fn("SINE", sep.outputs["X"], TAU / px)
    cb = fn("COSINE", sep.outputs["Y"], TAU / py)
    sb = fn("SINE", sep.outputs["Y"], TAU / py)
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(ca, comb.inputs["X"])
    nt.links.new(sa, comb.inputs["Y"])
    nt.links.new(cb, comb.inputs["Z"])
    return comb.outputs["Vector"], sb


def _noise4(nt, vec, w, scale, detail=4.0, rough=0.55):
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.noise_dimensions = "4D"
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    nt.links.new(vec, n.inputs["Vector"])
    nt.links.new(w, n.inputs["W"])
    return n


def periodic_material(name, base, px, py, mul=1.0, rough=0.8, grain=0.18, scale=2.2, pits=0.0, bump=0.0, metallic=0.0, ao_dark=0.7):
    """A tile material that repeats exactly every px x py in the local frame: a palette base colour, a low-contrast periodic grain (kept under 1.1:1 at phone scale, brief section 4)
    and an optional periodic bump. Ambient occlusion darkens the creases between plates and at the foot of a wall."""
    if name in _MATS:
        return _MATS[name]
    m = bpy.data.materials.new(name)
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    pb = nodes.new("ShaderNodeBsdfPrincipled")
    vec, w = _periodic(nt, px, py)
    nz = _noise4(nt, vec, w, scale)
    b = rgb(base, mul)
    c, _ = _mix(nt, nz.outputs["Fac"], (b[0] * (1.0 - grain), b[1] * (1.0 - grain), b[2] * (1.0 - grain * 0.8), 1.0), (b[0], b[1], b[2], 1.0))
    if pits:
        nz2 = _noise4(nt, vec, w, scale * 5.0, 3.0, 0.6)
        pit = _ramp(nt, nz2.outputs["Fac"], [(0.55, 0.0), (0.75, 1.0)])
        c, _ = _mix(nt, pit, c, (b[0] * (1.0 - pits), b[1] * (1.0 - pits), b[2] * (1.0 - pits * 0.9), 1.0))
    ao = nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.12
    ao.samples = 8
    ao_fac = _ramp(nt, ao.outputs["AO"], [(0.0, ao_dark), (1.0, 1.0)])
    c, _ = _mix(nt, ao_fac, (b[0] * ao_dark, b[1] * ao_dark, b[2] * ao_dark, 1.0), c)
    links.new(c, pb.inputs["Base Color"])
    pb.inputs["Roughness"].default_value = rough
    pb.inputs["Metallic"].default_value = metallic
    if bump:
        bn = nodes.new("ShaderNodeBump")
        bn.inputs["Strength"].default_value = bump
        bn.inputs["Distance"].default_value = 0.02
        links.new(nz.outputs["Fac"], bn.inputs["Height"])
        links.new(bn.outputs["Normal"], pb.inputs["Normal"])
    links.new(pb.outputs["BSDF"], out.inputs["Surface"])
    m["role"] = "body"
    _MATS[name] = m
    return m


def env_mats():
    m = MAT()
    p = (CELL[0], CELL[1])
    m["deck"] = periodic_material("c-env-deck", "floor_2", p[0], p[1], mul=1.0, rough=0.7, grain=0.16, scale=1.6, bump=0.0)
    m["deck_gap"] = material("c-env-deck-gap", "floor_0", rough=0.9, ao_dark=0.8, wear=0.0, base_mul=1.2)
    m["ground"] = periodic_material("c-env-ground", "floor_1", p[0], p[1], mul=0.76, rough=0.95, grain=0.34, scale=3.2, pits=0.55, bump=0.7)
    m["ground_joint"] = material("c-env-ground-joint", "floor_0", rough=0.95, ao_dark=0.8, wear=0.0, base_mul=0.5)
    m["wall_face"] = periodic_material("c-env-wall-face", "steel_0", 3.0, 3.0, mul=2.4, rough=0.82, grain=0.16, scale=1.2, pits=0.2, bump=0.25, ao_dark=0.75)
    m["wall_cap"] = material("c-env-wall-cap", "steel_1", rough=0.6, metallic=0.1, grain=0.10, ao_dark=0.85, wear=0.9, base_mul=0.62, wear_to="steel_2")
    m["plate"] = material("c-env-plate", "plate_0", rough=0.55, metallic=0.1, grain=0.12, ao_dark=0.8, wear=0.9, base_mul=1.0, wear_to="plate_1")
    m["plate_lt"] = material("c-env-plate-light", "plate_1", rough=0.5, metallic=0.1, grain=0.12, ao_dark=0.8, wear=0.9, base_mul=0.95, wear_to="plate_2")
    m["patch_plate"] = material("c-env-patch-plate", "floor_2", rough=0.6, metallic=0.1, grain=0.12, ao_dark=0.8, wear=0.8, base_mul=1.12, wear_to="plate_0")
    m["pad_dark"] = material("c-env-pad-dark", "floor_1", rough=0.7, metallic=0.1, grain=0.12, ao_dark=0.75, wear=0.8, base_mul=1.15, wear_to="plate_0")
    m["pad_occ"] = material("c-env-pad-occ", "floor_0", rough=0.7, metallic=0.1, grain=0.12, ao_dark=0.75, wear=0.8, base_mul=1.2, wear_to="floor_2")
    m["steel_dk"] = material("c-env-steel-dark", "steel_0", rough=0.55, metallic=0.2, grain=0.12, ao_dark=0.7, wear=0.9, base_mul=1.0, wear_to="steel_2", cavity=0.3)
    m["oxide"] = material("c-env-oxide", "steel_1", rough=0.6, metallic=0.1, grain=0.12, ao_dark=0.7, wear=0.7, base_mul=0.9, wear_to="steel_2")
    m["tank"] = material("c-env-tank", "steel_1", rough=0.5, metallic=0.2, grain=0.12, ao_dark=0.75, wear=0.8, base_mul=0.95, wear_to="steel_2", cavity=0.3)
    m["lens_dark"] = glass_material("emit-lamp-lens-env", "lens")
    return m


# ------------------------------------------------------------------------------------------------------------------ the frame and the builders

class State:
    frame = None


def new_frame(col, screen):
    ob = bpy.data.objects.new("frame", None)
    col.objects.link(ob)
    if screen:
        ob.rotation_euler = (0.0, 0.0, math.radians(45.0))
    State.frame = ob if screen else None
    return ob


def B(col, mats, layer="base"):
    return Builder(col, layer, mats, State.frame)


def bolts_row(b, prefix, x0, x1, n, y, z, r=0.03, axis="y", mat="bare"):
    for i in range(n):
        x = x0 + (x1 - x0) * i / max(n - 1, 1)
        b.cyl("%s-%d" % (prefix, i), (x, y, z), r, 0.02, axis, mat, bevel=0.004, verts=10)


def build_floor(col, m):
    b = B(col, m)
    b.box("deck-gap", (0, 0, -0.01), (SLAB[0], SLAB[1], 0.02), "deck_gap", bevel=0.0)
    for ix in range(-1, 2):
        for iy in range(-1, 2):
            for (px, py) in ((-0.73, -1.12), (0.73, -1.12), (-0.73, 1.12), (0.73, 1.12)):
                cx, cy = ix * CELL[0] + px, iy * CELL[1] + py
                b.box("deck-plate", (cx, cy, 0.012), (1.40, 2.20, 0.024), "deck", bevel=0.012, segments=2)
                for sx, sy in ((-0.58, -0.95), (0.58, -0.95), (-0.58, 0.95), (0.58, 0.95)):
                    b.cyl("deck-bolt", (cx + sx, cy + sy, 0.027), 0.032, 0.012, "z", "bare", bevel=0.003, verts=8)
    return b.count


def build_ground(col, m):
    b = B(col, m)
    b.box("ground-slab", (0, 0, -0.01), (SLAB[0], SLAB[1], 0.04), "ground", bevel=0.0)
    # gravel and concrete, no panel seams: a different surface from the steel deck (T623 remediation M1)
    return b.count


def build_site_patch(col, m):
    """A reinforced hardstanding for the depot approach: a chamfered steel rim, four plates on the deck grid, a contact shadow under the rim and a threshold strip (T623 remediation M3)."""
    b = B(col, m)
    b.box("patch-ao", (0, 0, 0.004), (2.90, 4.48, 0.008), "deck_gap", bevel=0.0)
    b.box("patch-base", (0, 0, 0.016), (2.78, 4.36, 0.032), "deck_gap", bevel=0.012, segments=2)
    for (px, py) in ((-0.68, -1.06), (0.68, -1.06), (-0.68, 1.06), (0.68, 1.06)):
        b.box("patch-plate", (px, py, 0.05), (1.24, 2.00, 0.044), "patch_plate", bevel=0.02, segments=3)
        for sx, sy in ((-0.50, -0.86), (0.50, -0.86), (-0.50, 0.86), (0.50, 0.86)):
            b.cyl("patch-bolt", (px + sx, py + sy, 0.077), 0.034, 0.014, "z", "bare", bevel=0.003, verts=8)
    # the rim: a chamfered steel frame all round, higher than the plates, so the patch is a framed pad and never a hatch or an opening
    for sx in (-1, 1):
        b.box("patch-rim-x", (sx * 1.34, 0, 0.055), (0.12, 4.48, 0.07), "steel_dk", bevel=0.022, segments=3)
    for sy in (-1, 1):
        b.box("patch-rim-y", (0, sy * 2.18, 0.055), (2.80, 0.12, 0.07), "steel_dk", bevel=0.022, segments=3)
    b.box("patch-seam-x", (0, 0, 0.05), (0.03, 4.1, 0.046), "deck_gap", bevel=0.0)
    b.box("patch-seam-y", (0, 0, 0.05), (2.6, 0.03, 0.046), "deck_gap", bevel=0.0)
    return b.count


def build_kerb_front(col, m):
    b = B(col, m)
    b.box("kerb-front-slab", (0, -0.12, -0.075), (12.0, 0.24, 0.15), "wall_cap", bevel=0.02, segments=2)
    b.box("kerb-front-lip", (0, -0.03, 0.0), (12.0, 0.06, 0.02), "plate_lt", bevel=0.004)
    for k in range(-2, 3):
        b.box("kerb-front-joint", (k * CELL[0], -0.12, -0.075), (0.03, 0.26, 0.152), "ground_joint", bevel=0.0)
    bolts_row(b, "kerb-front-bolt", -4.375, 4.375, 13, -0.244, -0.075, r=0.028, axis="y")
    return b.count


def build_kerb_side(col, m):
    b = B(col, m)
    b.box("kerb-side", (0, 0, 0.03), (0.125, 14.5, 0.06), "wall_cap", bevel=0.012)
    for k in range(-2, 3):
        b.box("kerb-side-joint", (0, k * CELL[1], 0.031), (0.13, 0.03, 0.062), "ground_joint", bevel=0.0)
    return b.count


def build_kerb_back(col, m):
    b = B(col, m)
    b.box("kerb-back", (0, 0.04, 0.045), (12.0, 0.08, 0.09), "wall_cap", bevel=0.012)
    for k in range(-2, 3):
        b.box("kerb-back-joint", (k * CELL[0], 0.04, 0.045), (0.03, 0.09, 0.092), "ground_joint", bevel=0.0)
    return b.count


WALL_H = 1.20


def build_wall_back(col, m):
    b = B(col, m)
    b.box("wall-body", (0, 0.17, WALL_H / 2), (12.0, 0.34, WALL_H), "wall_face", bevel=0.015)
    b.box("wall-plinth", (0, 0.04, 0.07), (12.0, 0.06, 0.14), "wall_cap", bevel=0.01)
    for k in range(-3, 4):
        x = k * HX
        b.box("wall-seam", (x, -0.005, WALL_H / 2), (0.03, 0.02, WALL_H - 0.1), "deck_gap", bevel=0.0)
        for z in (0.35, 0.70, 1.05):
            for s in (-1, 1):
                b.cyl("wall-bolt", (x + s * 0.12, -0.01, z), 0.026, 0.014, "y", "bare", bevel=0.003, verts=8)
    b.box("wall-coping", (0, 0.17, WALL_H + 0.05), (12.0, 0.42, 0.10), "wall_cap", bevel=0.02, segments=2)
    return b.count


SIDE_H = 0.95


def build_wall_side(col, m):
    b = B(col, m)
    b.box("wall-side-body", (0, 0, SIDE_H / 2), (0.42, CELL[1], SIDE_H), "wall_face", bevel=0.014)
    b.box("wall-side-plinth", (0, 0, 0.06), (0.50, CELL[1], 0.12), "wall_cap", bevel=0.012)
    b.box("wall-side-coping", (0, 0, SIDE_H + 0.05), (0.50, CELL[1], 0.10), "wall_cap", bevel=0.02, segments=2)
    return b.count


def build_buttress(col, m):
    b = B(col, m)
    b.box("buttress-body", (0, 0.04, 0.70), (0.40, 0.46, 1.40), "wall_face", bevel=0.02)
    b.box("buttress-plinth", (0, 0.02, 0.07), (0.50, 0.50, 0.14), "wall_cap", bevel=0.015)
    b.box("buttress-cap", (0, 0.04, 1.45), (0.50, 0.56, 0.10), "wall_cap", bevel=0.02, segments=2)
    for z in (0.4, 0.8, 1.15):
        b.cyl("buttress-bolt", (0, -0.2, z), 0.026, 0.014, "y", "bare", bevel=0.003, verts=8)
    return b.count


def build_wall_corner(col, m):
    """The corner of the yard: a taller square pilaster where the back wall meets a side wall, with a plinth, a chamfered cap and bolt plates, so the two walls read as one enclosure (T623 lesson)."""
    b = B(col, m)
    b.box("corner-body", (0, 0.10, 0.80), (0.56, 0.56, 1.60), "wall_face", bevel=0.025)
    b.box("corner-plinth", (0, 0.10, 0.08), (0.68, 0.68, 0.16), "wall_cap", bevel=0.02)
    b.box("corner-cap", (0, 0.10, 1.66), (0.68, 0.68, 0.12), "wall_cap", bevel=0.025, segments=2)
    for z in (0.45, 0.90, 1.30):
        b.cyl("corner-bolt", (0, -0.20, z), 0.028, 0.014, "y", "bare", bevel=0.003, verts=8)
    return b.count


def build_conduit(col, m):
    b = B(col, m)
    for i, z in enumerate((-0.10, 0.05, 0.20)):
        b.cyl("pipe-%d" % i, (0, 0, z), 0.05, 12.0, "x", "oxide", bevel=0.006, verts=18)
    for k in range(-3, 4):
        x = k * HX
        b.box("pipe-bracket", (x, 0.02, 0.05), (0.07, 0.07, 0.40), "steel_dk", bevel=0.01)
        if k % 2 == 0:
            b.box("junction-box", (x, -0.03, 0.05), (0.34, 0.12, 0.30), "tank", bevel=0.02)
            b.cyl("junction-bolt", (x, -0.10, 0.05), 0.026, 0.012, "y", "bare", bevel=0.003, verts=8)
    return b.count


def build_walkway(col, m):
    b = B(col, m)
    b.box("walk-deck", (0, 0, -0.04), (12.0, 0.40, 0.05), "plate", bevel=0.008)
    for i in range(-27, 28):
        b.box("walk-grate-bar", (i * CELL[0] / 12.0, 0, -0.005), (0.04, 0.38, 0.02), "steel_dk", bevel=0.002)
    for k in range(-3, 4):
        x = k * HX
        b.box("walk-post", (x, -0.18, 0.12), (0.05, 0.05, 0.32), "steel_dk", bevel=0.006)
        b.box("walk-bracket", (x, 0.12, -0.16), (0.06, 0.34, 0.06), "steel_dk", bevel=0.006)
    b.box("walk-rail-top", (0, -0.18, 0.27), (12.0, 0.04, 0.04), "plate_lt", bevel=0.006)
    b.box("walk-rail-mid", (0, -0.18, 0.15), (12.0, 0.03, 0.03), "plate", bevel=0.006)
    b.box("walk-kick", (0, -0.19, -0.01), (12.0, 0.02, 0.07), "wall_cap", bevel=0.004)
    return b.count


def build_tank(col, m):
    b = B(col, m)
    r, h = 0.78, 1.55
    b.cyl("tank-foot", (0, 0, 0.06), r + 0.08, 0.12, "z", "wall_cap", bevel=0.015, verts=40)
    b.cyl("tank-body", (0, 0, 0.12 + h / 2), r, h, "z", "tank", bevel=0.012, verts=44)
    for z in (0.5, 1.0, 1.45):
        b.cyl("tank-band", (0, 0, z), r + 0.012, 0.045, "z", "steel_dk", bevel=0.004, verts=44)
    b.cyl("tank-dome", (0, 0, 0.12 + h + 0.04), r * 0.96, 0.08, "z", "wall_cap", bevel=0.02, verts=44)
    b.cyl("tank-hatch", (0.18, 0.12, 0.12 + h + 0.12), 0.18, 0.08, "z", "steel_dk", bevel=0.012, verts=24)
    # ladder up the right side, drawn from the frame: two rails and rungs
    lx = r * 0.78
    ly = -r * 0.62
    for s in (-1, 1):
        b.box("ladder-rail", (lx + s * 0.10, ly, 0.12 + h / 2), (0.035, 0.035, h), "bare", bevel=0.004)
    for i in range(10):
        b.box("ladder-rung", (lx, ly, 0.30 + i * 0.15), (0.21, 0.03, 0.03), "bare", bevel=0.003)
    return b.count


def build_rail(col, m):
    b = B(col, m)
    for i in range(-5, 6):
        x = i * CELL[0] / 3.0
        b.box("rail-post", (x, 0, 0.12), (0.05, 0.05, 0.24), "plate_lt", bevel=0.006)
    b.box("rail-top", (0, 0, 0.24), (12.0, 0.045, 0.04), "plate_lt", bevel=0.006)
    b.box("rail-mid", (0, 0, 0.15), (12.0, 0.03, 0.03), "plate", bevel=0.006)
    b.box("rail-kick", (0, 0.0, 0.04), (12.0, 0.02, 0.07), "wall_cap", bevel=0.004)
    return b.count


def build_drain(col, m):
    b = B(col, m)
    b.box("drain-frame", (0, 0, -0.01), (12.0, 0.40, 0.04), "ground_joint", bevel=0.006)
    b.box("drain-channel", (0, 0, -0.005), (12.0, 0.28, 0.01), "ink", bevel=0.0)
    for i in range(-27, 28):
        b.box("drain-grate-bar", (i * CELL[0] / 12.0, 0, 0.014), (0.05, 0.27, 0.025), "steel_dk", bevel=0.003)
    for k in range(-3, 4):
        b.box("drain-grate-rim", (k * HX, 0, 0.016), (0.03, 0.30, 0.03), "plate", bevel=0.003)
    return b.count


def build_gantry_upright(col, m):
    b = B(col, m)
    b.box("upright-base", (0, 0, 0.04), (0.62, 0.62, 0.08), "wall_cap", bevel=0.012)
    b.box("upright-col", (0, 0, 2.06), (0.26, 0.26, 4.0), "steel_dk", bevel=0.014)
    b.box("upright-web", (0, 0, 2.06), (0.18, 0.34, 3.9), "tank", bevel=0.01)
    for z in (0.5, 1.2, 1.9, 2.6, 3.3):
        b.box("upright-brace", (0, 0, z), (0.32, 0.32, 0.05), "plate", bevel=0.006)
    b.box("upright-cap", (0, 0, 4.08), (0.34, 0.34, 0.07), "wall_cap", bevel=0.01)
    return b.count


def build_gantry_truss(col, m):
    b = B(col, m)
    b.box("truss-top", (0, 0, 0.26), (12.0, 0.14, 0.09), "steel_dk", bevel=0.008)
    b.box("truss-bot", (0, 0, -0.26), (12.0, 0.14, 0.09), "steel_dk", bevel=0.008)
    for i in range(-18, 18):
        x = i * CELL[0] / 8.0
        s = 1 if i % 2 == 0 else -1
        b.box("truss-diag", (x + CELL[0] / 16.0, 0, 0), (0.05, 0.08, 0.62), "tank", bevel=0.004, rot=(0, s * math.radians(32), 0))
        b.box("truss-vert", (x, 0, 0), (0.04, 0.08, 0.50), "steel_dk", bevel=0.004)
    return b.count


def build_gantry_lamp(col, m):
    b = B(col, m)
    b.box("glamp-stem", (0, 0, -0.10), (0.05, 0.05, 0.20), "steel_dk", bevel=0.006)
    b.box("glamp-hood", (0, 0, -0.26), (0.36, 0.24, 0.06), "paint_dk", bevel=0.012)
    b.box("glamp-housing", (0, 0, -0.35), (0.30, 0.20, 0.12), "tank", bevel=0.02)
    b.box("glamp-lens", (0, -0.105, -0.35), (0.20, 0.014, 0.08), "lens_dark", bevel=0.004)
    return b.count


def plate_iso(b, name, sx, sy, z0, z1, mat, bevel=0.03):
    b.box(name, (0, 0, (z0 + z1) / 2), (sx, sy, z1 - z0), mat, bevel=bevel, segments=2)


def build_slot_empty(col, m):
    b = B(col, m)
    plate_iso(b, "plate", PLATE[0], PLATE[1], -0.05, 0.03, "pad_dark")
    b.box("plate-inset", (0, 0, 0.032), (2.20, 2.50, 0.004), "deck_gap", bevel=0.0)
    for sx, sy in ((-1.08, -1.26), (1.08, -1.26), (-1.08, 1.26), (1.08, 1.26)):
        b.cyl("plate-bolt", (sx, sy, 0.038), 0.04, 0.016, "z", "bare", bevel=0.004, verts=10)
    return b.count


def build_slot_occupied(col, m):
    b = B(col, m)
    plate_iso(b, "plate", PLATE[0], PLATE[1], -0.05, 0.03, "pad_occ")
    for sx, sy in ((-1.08, -1.26), (1.08, -1.26), (-1.08, 1.26), (1.08, 1.26)):
        b.cyl("plate-bolt", (sx, sy, 0.038), 0.04, 0.016, "z", "bare", bevel=0.004, verts=10)
    return b.count


def build_slot_locked(col, m):
    b = B(col, m)
    plate_iso(b, "plate", PLATE[0], PLATE[1], -0.05, 0.03, "pad_occ")
    b.box("cover", (0, 0, 0.052), (2.12, 2.50, 0.04), "steel_dk", bevel=0.02, segments=2)
    for sx, sy in ((-0.92, -1.10), (0.92, -1.10), (-0.92, 1.10), (0.92, 1.10)):
        b.cyl("cover-bolt", (sx, sy, 0.078), 0.045, 0.016, "z", "bare", bevel=0.004, verts=10)
    b.box("cover-bar-a", (0, 0, 0.075), (1.7, 0.12, 0.018), "plate", bevel=0.004)
    b.box("cover-bar-b", (0, 0, 0.078), (0.12, 2.1, 0.018), "plate", bevel=0.004)
    return b.count


def build_deposit(stage):
    def fn(col, m):
        b = B(col, m)
        # the ore vein at rest: S1 a low scatter, S2 a heap, S3 a heap with a rise; fixed tables, no random numbers
        tables = [
            [(-0.55, -0.10, 0.07, 0.28, 0.3, 0.2), (0.25, -0.25, 0.08, 0.30, -0.2, 0.9), (0.05, 0.25, 0.06, 0.24, 0.1, 0.4), (0.60, 0.12, 0.05, 0.20, 0.0, 1.4), (-0.2, 0.05, 0.10, 0.26, 0.2, 2.0)],
            [(-0.60, -0.10, 0.10, 0.34, 0.3, 0.2), (0.30, -0.28, 0.11, 0.36, -0.2, 0.9), (0.05, 0.28, 0.10, 0.34, 0.1, 0.4), (0.70, 0.14, 0.07, 0.24, 0.0, 1.4),
             (-0.15, 0.0, 0.22, 0.36, 0.2, 2.0), (-0.5, 0.35, 0.07, 0.22, 0.1, 0.1), (0.4, 0.3, 0.09, 0.26, 0.2, 1.0)],
            [(-0.70, -0.10, 0.12, 0.38, 0.3, 0.2), (0.35, -0.30, 0.13, 0.40, -0.2, 0.9), (0.05, 0.30, 0.12, 0.38, 0.1, 0.4), (0.78, 0.14, 0.09, 0.28, 0.0, 1.4),
             (-0.15, 0.0, 0.30, 0.44, 0.2, 2.0), (-0.55, 0.38, 0.09, 0.26, 0.1, 0.1), (0.45, 0.34, 0.11, 0.30, 0.2, 1.0), (0.1, -0.05, 0.40, 0.30, 0.3, 0.6)],
        ]
        b.rocks("vein-rock", tables[stage], "rock")
        b.rocks("vein-ore", [(x + 0.03, y - 0.03, z + 0.17, s * 0.4, rx, rz) for (x, y, z, s, rx, rz) in tables[stage][:4]], "rock_lt")
        return b.count
    return fn


# name -> (builder, screen frame?, samples multiplier)
ASSETS = {
    "floor": (build_floor, True),
    "ground": (build_ground, True),
    "site-patch": (build_site_patch, True),
    "kerb-front": (build_kerb_front, True),
    "kerb-side": (build_kerb_side, True),
    "kerb-back": (build_kerb_back, True),
    "wall-back": (build_wall_back, True),
    "wall-side": (build_wall_side, True),
    "buttress": (build_buttress, True),
    "wall-corner": (build_wall_corner, True),
    "conduit": (build_conduit, True),
    "walkway": (build_walkway, True),
    "tank": (build_tank, True),
    "rail": (build_rail, True),
    "drain": (build_drain, True),
    "gantry-upright": (build_gantry_upright, True),
    "gantry-truss": (build_gantry_truss, True),
    "gantry-lamp": (build_gantry_lamp, True),
    "slot-empty": (build_slot_empty, True),
    "slot-occupied": (build_slot_occupied, True),
    "slot-locked": (build_slot_locked, True),
    "deposit-s1": (build_deposit(0), False),
    "deposit-s2": (build_deposit(1), False),
    "deposit-s3": (build_deposit(2), False),
}


def eargs():
    a = rc.args_after_dashes()
    o = {"out": "raw", "threads": None, "samples": 96, "seed": SEED, "asset": ",".join(ASSETS)}
    i = 0
    while i < len(a):
        k = a[i]
        if k in ("--out", "--threads", "--samples", "--seed", "--asset") and i + 1 < len(a):
            o[k[2:]] = a[i + 1]
            i += 2
        else:
            raise SystemExit("env_render.py: unknown or incomplete option " + k)
    o["samples"], o["seed"] = int(o["samples"]), int(o["seed"])
    o["asset"] = [x for x in o["asset"].split(",") if x]
    return o


def emain():
    opts = eargs()
    scene = bpy.context.scene
    bad = rc.check_rig_v3(scene)
    if bad:
        raise SystemExit("rig violates the contract:\n  " + "\n  ".join(bad))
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
    for role, ob in lights.items():
        ob.data.color = LIGHTS[role]["color"]
        ob.data.energy = LIGHTS[role]["energy"]
        ob.data.angle = LIGHTS[role]["angle"]
    bg = scene.world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = WORLD["color"]
    bg.inputs["Strength"].default_value = WORLD["strength"]
    scene.cycles.samples = opts["samples"]
    scene.cycles.sample_clamp_indirect = 3.0
    scene.cycles.blur_glossy = 1.0
    scene.cycles.caustics_reflective = False
    scene.cycles.caustics_refractive = False
    scene.cycles.seed = opts["seed"]
    scene.view_settings.view_transform = "Standard"
    scene.render.dither_intensity = 0.0
    if opts["threads"]:
        scene.render.threads_mode = "FIXED"
        scene.render.threads = int(opts["threads"])
    scene.render.resolution_x, scene.render.resolution_y = RES_ENV
    cam.data.ortho_scale = RES_ENV[0] / PPU
    out_dir = os.path.abspath(opts["out"])
    os.makedirs(out_dir, exist_ok=True)
    mats = env_mats()
    outputs = []
    parts = {}
    t0 = time.perf_counter()
    for name in opts["asset"]:
        build, screen = ASSETS[name]
        col = bpy.data.collections.new(name)
        scene.collection.children.link(col)
        new_frame(col, screen)
        # a bounce card below the piece that the camera never sees: it stands in for the ground the piece sits on, like the machines' card
        bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0.0, 0.0, -0.02))
        card = bpy.context.object
        card.name = "bounce-card"
        card.visible_camera = False
        bm_ = bpy.data.materials.new("bounce-floor-" + name)
        nt_, nodes_, links_ = _nodes(bm_)
        out_ = nodes_.new("ShaderNodeOutputMaterial")
        df_ = nodes_.new("ShaderNodeBsdfDiffuse")
        df_.inputs["Color"].default_value = rgb("floor_1")
        links_.new(df_.outputs["BSDF"], out_.inputs["Surface"])
        card.data.materials.append(bm_)
        parts[name] = build(col, mats)
        bpy.context.view_layer.update()
        path = os.path.join(out_dir, name + ".png")
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        outputs.append({"file": name + ".png", "sha256": sha256(path)})
        for ob in list(col.objects) + [card]:
            me = ob.data
            bpy.data.objects.remove(ob, do_unlink=True)
            if me is not None and getattr(me, "users", 1) == 0 and isinstance(me, bpy.types.Mesh):
                bpy.data.meshes.remove(me)
        bpy.data.collections.remove(col)
    seconds = round(time.perf_counter() - t0, 3)
    info = {
        "tools": {"blender": {"version": bpy.app.version_string, "hash": bpy.app.build_hash.decode(), "addons": []}},
        "parameters": {
            "assets": opts["asset"], "rigVersion": rc.RIG_V3_VERSION, "rigFile": os.path.basename(rig_path), "rigSha256": sha256(rig_path),
            "renderScript": "art-source/f007/prototype/C/environment/env_render_c.py", "renderScriptSha256": sha256(os.path.abspath(__file__)),
            "helperScript": "art-source/f007/prototype/B/miner/miner_render.py", "helperScriptSha256": sha256(_MINER),
            "projection": PROJECTION, "engine": "CYCLES/CPU", "seed": opts["seed"], "samples": opts["samples"], "denoiser": False, "adaptiveSampling": False,
            "viewTransform": "Standard", "ppu": PPU, "renderPx": list(RES_ENV), "threads": opts["threads"] or "auto",
            "lights": {k: {"color": list(v["color"]), "energy": v["energy"], "angleDeg": round(math.degrees(v["angle"]), 2)} for k, v in LIGHTS.items()},
            "world": {"color": list(WORLD["color"]), "strength": WORLD["strength"]},
            "parts": parts,
        },
        "renderSeconds": seconds, "outputs": outputs,
    }
    with open(os.path.join(out_dir, "render-info.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    print("RENDER-OK", out_dir, "%.1fs" % seconds)


emain()
