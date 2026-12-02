"""F007 direction B, T622: procedural models and headless renders of the remaining B machines (Smelter, Press, Assembler), the Depot with its fill states, the Miner at
build-out stage 1 and the Miner at finish tier 1. Blender 5.2.1, Cycles on the CPU, the same rig-v3 camera and neutral-cool dusk set as the T621 Miner.

  "$BLENDER_EXE" -b <rig-v3.blend> --factory-startup --python-exit-code 1 -P machines_render.py -- --family smelter|press|assembler|depot|miner-s1|miner-t1
                 --out <raw-dir> [--threads N] [--samples N] [--seed N] [--only base,overlay,emissive,shadow,mask] [--set-ppu192]

The materials, the geometry builder, the glow and holdout pass materials and the lighting come from `art-source/f007/prototype/B/miner/miner_render.py` (T621), which this script
executes up to its entry point (the file is read, never copied), so the look of the family stays one set of constants. Every family is a pure function of the two scripts and the
F004 palette: no external asset, no random number, no generated texture.

Per family the layers are those of the Miner: base (static body, lamps unlit), overlay frames (the moving assembly alone, the body a holdout), half-resolution emissive mask and
shadow. The Depot overlay is its three fill stills (LOW, HIGH, FULL; EMPTY is the base alone); the stage and tier variants are base layers on the Miner canvas.
Frames are written as overlay-NN.png; the 14 frame loops pose the assembly from a table of per-frame parameters (the beat of brief section 9.1).
"""
import math
import os
import sys

MY_DIR = os.path.dirname(os.path.abspath(__file__))
HERE = MY_DIR
_MINER = os.path.abspath(os.path.join(HERE, "..", "miner", "miner_render.py"))
# The same exec-load pattern as the A pipeline precedent: art-source/f007/prototype/A/machines/a_machines_render.py reads the T617 Miner script the same way.
_src = open(_MINER, encoding="utf-8").read()
assert _src.rstrip().endswith("main()")
_src = _src.rstrip()[: -len("main()")]
__file__ = _MINER                              # the helper constants (REPO) are computed from the file location of the Miner script
exec(compile(_src, _MINER, "exec"))            # noqa: S102 - defines the helpers, materials, Builder and pass materials; does not render
HERE = MY_DIR
__file__ = os.path.join(MY_DIR, "machines_render.py")


RING_FILL_ENERGY = 80.0            # a local fill like the Miner's, aimed at the indicator pad of the machine (clip-safe: the plinth top must stay below 250)
RING_FILL_CONE_DEG = 42.0


def rv(x, y, z):
    return Vector((x, y, z))


# ------------------------------------------------------------------------------------------------------------------ shared pieces

def plinth(b, cx, cy, sx, sy, front_kerb=True):
    b.box("plinth", (cx, cy, 0.07), (sx, sy, 0.14), "concr2", bevel=0.03, segments=3)
    b.box("seam-a", (cx, cy + 0.2, 0.141), (sx - 0.04, 0.012, 0.004), "paint_lt", bevel=0.0)
    b.box("seam-b", (cx + 0.25, cy, 0.141), (0.012, sy - 0.04, 0.004), "paint_lt", bevel=0.0)
    if front_kerb:
        yk = cy - sy / 2 + 0.05
        b.box("kerb", (cx, yk, 0.17), (sx - 0.06, 0.09, 0.06), "paint_dk", bevel=0.012)
        for i in range(6):
            b.cyl("kerb-bolt-%d" % i, (cx - sx / 2 + 0.2 + (sx - 0.4) * i / 5.0, yk - 0.046, 0.20), 0.016, 0.012, "y", "bare", bevel=0.003, verts=8)


def pad(b, x, y, z, sy, sz, name="indicator-pad"):
    """The clean light panel the state indicator is drawn over, on a +x wall at plane x (kept free of detail)."""
    b.box(name, (x, y, z), (0.016, sy, sz), "paint_lt", bevel=0.006)


def lamp(b, x, y, z, name="lamp"):
    """A bracket lamp facing -y: foot, post, housing, hood and an unlit lens (the lens is the emissive mask source)."""
    b.box(name + "-foot", (x, y, z - 0.26), (0.14, 0.14, 0.035), "cast", bevel=0.006)
    b.box(name + "-post", (x, y, z - 0.13), (0.07, 0.07, 0.24), "cast", bevel=0.01)
    b.box(name + "-housing", (x, y - 0.02, z), (0.20, 0.13, 0.15), "paint", bevel=0.02)
    b.box(name + "-hood", (x, y - 0.03, z + 0.09), (0.24, 0.17, 0.03), "paint_dk", bevel=0.008)
    b.box(name + "-lens", (x, y - 0.085, z), (0.15, 0.02, 0.10), "lens", bevel=0.006)
    return (x, y - 0.095, z)


def frame_mat(name, base_id, mul=1.0):
    return material(name, base_id, rough=0.5, metallic=0.1, grain=0.12, ao_dark=0.6, wear=1.0, cavity=0.4, base_mul=mul)


def heat_material(strength, name):
    """An unlit-looking furnace interior that carries its own warmth in the beauty (copper_2 scaled; stays below the cue colours cue_warn and cue_alert)."""
    m = bpy.data.materials.new(name)
    nt, nodes, links = _nodes(m)
    out = nodes.new("ShaderNodeOutputMaterial")
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = rgb("copper_2", 0.55 + 0.45 * strength)
    em.inputs["Strength"].default_value = 1.0
    links.new(em.outputs["Emission"], out.inputs["Surface"])
    m["role"] = "body"
    return m


# ------------------------------------------------------------------------------------------------------------------ SMELTER (block and chimney)

SMELTER_FRAMES = [   # (hatch 0..1, glow 0..1, ladle yaw deg (pointing -y = -90), pour 0..1): charge 3, heat dwell 5, tap 4, rest 2 (brief 9.1); frame 0 = ladle over the mould
    (0.30, 0.60, -90.0, 0.0), (0.50, 0.50, -102.0, 0.0), (0.75, 0.46, -118.0, 0.0), (1.00, 0.42, -134.0, 0.0),
    (0.80, 0.52, -138.0, 0.0), (0.55, 0.66, -140.0, 0.0), (0.36, 0.80, -139.0, 0.0), (0.24, 0.93, -137.0, 0.0), (0.16, 1.00, -135.0, 0.0),
    (0.14, 0.90, -125.0, 0.0), (0.14, 0.82, -112.0, 0.35), (0.16, 0.74, -98.0, 0.85), (0.20, 0.68, -92.0, 0.55), (0.26, 0.64, -90.0, 0.0),
]
SM_POST = (1.00, -0.55)
SM_MOUTH = (0.65, -0.20, 0.52)      # the heat mouth on the +x face: the glyph spot (front left) stays free of moving parts


def build_smelter_static(col, m):
    b = Builder(col, "base", m)
    plinth(b, 0.425, -0.075, 2.15, 1.75)
    b.box("scorch-decal", (1.0, -0.20, 0.145), (0.80, 0.50, 0.004), "ink", bevel=0.0)
    b.box("furnace-low", (0.275, 0.075, 0.38), (0.75, 1.05, 0.48), "cop_lt", bevel=0.03)
    b.box("furnace-high", (0.275, 0.075, 0.735), (0.70, 1.00, 0.23), "cop_lt", bevel=0.03)
    for i in range(4):
        b.box("furnace-rib-%d" % i, (-0.115, -0.15 + 0.22 * i, 0.50), (0.016, 0.04, 0.34), "bare", bevel=0.004)
    for k in range(5):
        b.box("furnace-band-%d" % k, (0.275 + (-0.30 + 0.15 * k), -0.452, 0.74), (0.04, 0.012, 0.16), "cast", bevel=0.003)
    pad(b, 0.655, 0.40, 0.55, 0.34, 0.42)
    b.box("furnace-foot", (0.275, 0.075, 0.17), (0.78, 1.08, 0.06), "paint_dkk", bevel=0.01)          # a dark skirt: the hull separates from the plinth at the seam (brief B 15)
    mx = SM_MOUTH[0]
    b.box("mouth-recess", (mx - 0.01, SM_MOUTH[1], SM_MOUTH[2]), (0.04, 0.42, 0.30), "ink", bevel=0.004)
    b.box("lampm-frame-l", (mx + 0.01, SM_MOUTH[1] - 0.24, SM_MOUTH[2]), (0.05, 0.05, 0.36), "paint_lt", bevel=0.008)
    b.box("lampm-frame-r", (mx + 0.01, SM_MOUTH[1] + 0.24, SM_MOUTH[2]), (0.05, 0.05, 0.36), "paint_lt", bevel=0.008)
    b.box("lampm-frame-t", (mx + 0.01, SM_MOUTH[1], SM_MOUTH[2] + 0.18), (0.05, 0.54, 0.05), "paint_lt", bevel=0.008)
    b.box("lampm-frame-b", (mx + 0.01, SM_MOUTH[1], SM_MOUTH[2] - 0.17), (0.05, 0.54, 0.04), "paint_lt", bevel=0.008)
    b.box("lampm-lens", (mx + 0.022, SM_MOUTH[1], SM_MOUTH[2] - 0.13), (0.01, 0.30, 0.045), "lens", bevel=0.004)
    b.cyl("stack", (0.30, 0.34, 1.20), 0.125, 0.76, "z", "paint_lt", bevel=0.01, verts=22)
    for z in (0.95, 1.25, 1.52):
        b.cyl("stack-band-%.2f" % z, (0.30, 0.34, z), 0.14, 0.03, "z", "bare", bevel=0.004, verts=22)
    b.cyl("stack-cap", (0.30, 0.34, 1.60), 0.15, 0.05, "z", "copper", bevel=0.008, verts=22)
    b.box("stack-base", (0.30, 0.34, 0.90), (0.34, 0.34, 0.06), "paint_lt", bevel=0.012)
    b.box("shield", (-0.45, 0.42, 0.34), (0.05, 0.50, 0.40), "kick", bevel=0.008)
    b.cyl("ladle-post", (SM_POST[0], SM_POST[1], 0.34), 0.05, 0.40, "z", "paint_lt", bevel=0.006, verts=14)
    b.cyl("ladle-post-foot", (SM_POST[0], SM_POST[1], 0.16), 0.10, 0.04, "z", "paint_lt", bevel=0.006, verts=18)
    b.box("mould", (SM_POST[0] + 0.40, SM_POST[1], 0.19), (0.24, 0.30, 0.09), "paint_lt", bevel=0.02)
    b.box("mould-inner", (SM_POST[0] + 0.40, SM_POST[1], 0.24), (0.13, 0.20, 0.02), "ink", bevel=0.004)
    lamp(b, -0.02, -0.30, 0.96)
    return b.count


def smelter_pos():
    return [(-0.02, -0.395, 0.96), (SM_MOUTH[0] + 0.03, SM_MOUTH[1], SM_MOUTH[2] - 0.13)]


def build_smelter_moving(col, m, f):
    hatch, glow, yaw, pour = SMELTER_FRAMES[f]
    b = Builder(col, "moving", m)
    mx, my, mz = SM_MOUTH
    heat = heat_material(glow, "heat-%d" % f)
    b.box("heat-plate", (mx + 0.002, my, mz), (0.01, 0.34, 0.22), heat, bevel=0.0)
    hz = mz + 0.30 * hatch
    b.box("hatch", (mx + 0.05, my, hz), (0.03, 0.40, 0.26), "paint_lt", bevel=0.01)
    b.box("hatch-handle", (mx + 0.072, my, hz - 0.02), (0.02, 0.18, 0.03), "bare", bevel=0.004)
    a = math.radians(-(yaw + 90.0) * 1.7)
    d = Vector((math.cos(a), math.sin(a), 0.0))
    p = Vector((SM_POST[0], SM_POST[1], 0.52))
    tip = p + d * 0.40
    b.cyl_between("ladle-arm", p, tip, 0.032, "bare", bevel=0.004, verts=12)
    b.cyl("ladle-hub", (p.x, p.y, p.z), 0.062, 0.06, "z", "paint_lt", bevel=0.006, verts=16)
    b.cyl("ladle-cup", (tip.x, tip.y, tip.z - 0.02), 0.095, 0.09, "z", "cop_lt", bevel=0.008, verts=18, r2=0.07)
    if pour > 0.0:
        mol = heat_material(0.9, "pour-%d" % f)
        n = 0.36 * pour
        b.box("pour", (tip.x, tip.y, tip.z - 0.06 - n / 2), (0.035, 0.035, n), mol, bevel=0.0)
    return b


# ------------------------------------------------------------------------------------------------------------------ PRESS (portal)

PRESS_X, PRESS_Y = 0.40, 0.65
PRESS_RAM_Z = [1.18, 1.24, 0.85, 0.36, 0.35, 0.33, 0.45, 0.62, 0.78, 0.92, 1.05, 1.14, 1.16, 1.17]   # lift 2, strike 2, dwell 2, return 6, pause 2 (brief 9.1)


def build_press_static(col, m):
    b = Builder(col, "base", m)
    plinth(b, 0.30, 0.0, 1.90, 1.70)
    b.box("pad-plate", (PRESS_X, PRESS_Y, 0.165), (1.10, 0.40, 0.05), "tread", bevel=0.01)
    b.box("bed", (PRESS_X, PRESS_Y, 0.235), (0.72, 0.40, 0.10), "paint_lt", bevel=0.02)
    b.box("bed-top", (PRESS_X, PRESS_Y, 0.292), (0.60, 0.30, 0.016), "bare", bevel=0.004)
    for xs in (PRESS_X - 0.40, PRESS_X + 0.40):
        b.box("post-%.1f" % xs, (xs, PRESS_Y, 0.78), (0.18, 0.24, 1.28), "paint_lt", bevel=0.026)
        b.box("post-plinth-%.1f" % xs, (xs, PRESS_Y, 0.20), (0.24, 0.30, 0.12), "paint_dk", bevel=0.02)
        for k in range(4):
            b.cyl("post-bolt-%.1f-%d" % (xs, k), (xs + (0.096 if xs > PRESS_X else -0.096), PRESS_Y + (0.06 if k % 2 else -0.06), 0.5 + 0.2 * (k // 2) + 0.2), 0.016, 0.012, "x", "bare", bevel=0.003, verts=8)
    b.box("crown", (PRESS_X, PRESS_Y, 1.30), (0.96, 0.30, 0.18), "paint_lt", bevel=0.03)
    b.box("crown-cap", (PRESS_X, PRESS_Y, 1.405), (0.86, 0.26, 0.035), "paint_lt", bevel=0.012)
    b.cyl("hydraulic-cylinder", (PRESS_X, PRESS_Y, 1.56), 0.15, 0.32, "z", "copper", bevel=0.012, verts=26)
    b.cyl("hydraulic-cap", (PRESS_X, PRESS_Y, 1.74), 0.115, 0.05, "z", "bare", bevel=0.008, verts=22)
    for k in range(3):
        b.cyl("hydraulic-band-%d" % k, (PRESS_X, PRESS_Y, 1.46 + 0.1 * k), 0.158, 0.014, "z", "cast", bevel=0.003, verts=26)
    b.box("cabinet", (1.00, 0.18, 0.495), (0.34, 0.36, 0.71), "paint_lt", bevel=0.026)
    pad(b, 1.178, 0.18, 0.56, 0.30, 0.36)
    for i in range(4):
        b.box("rail-post-%d" % i, (-0.50 + 0.28 * i, -0.62, 0.34), (0.045, 0.045, 0.34), "paint_dk", bevel=0.006)
    b.box("rail-top", (-0.08, -0.62, 0.52), (0.92, 0.04, 0.04), "paint_dk", bevel=0.006)
    b.box("rail-mid", (-0.08, -0.62, 0.40), (0.92, 0.03, 0.03), "paint_dk", bevel=0.006)
    lamp(b, -0.30, -0.12, 0.62, name="lamp")
    return b.count


def press_pos():
    return [(-0.30, -0.215, 0.62)]


def build_press_moving(col, m, f):
    z = PRESS_RAM_Z[f]
    b = Builder(col, "moving", m)
    b.box("ram-head", (PRESS_X, PRESS_Y, z), (0.52, 0.26, 0.16), "paint_lt", bevel=0.02)
    b.box("ram-die", (PRESS_X, PRESS_Y, z - 0.10), (0.44, 0.20, 0.05), "bare", bevel=0.006)
    b.cyl("ram-stem", (PRESS_X, PRESS_Y, (z + 0.08 + 1.36) / 2), 0.065, 1.36 - (z + 0.08), "z", "bare", bevel=0.004, verts=16)
    for s in (-1, 1):
        b.box("ram-guide-%d" % s, (PRESS_X + s * 0.27, PRESS_Y, z), (0.03, 0.22, 0.10), "paint_lt", bevel=0.006)
    return b


# ------------------------------------------------------------------------------------------------------------------ ASSEMBLER (platform and arm)

AS_SHOULDER = Vector((0.45, 0.62, 0.66))
AS_WORK = Vector((0.15, 0.05, 0.60))
AS_HOME = Vector((0.50, -0.38, 0.80))
AS_L1, AS_L2 = 0.50, 0.50


def assembler_target(f):
    """Frames 0..3 work over the workpiece (a small dip), 4..8 return to the home reach, 9..13 reach back (brief 9.1: reach 5, work 4, return 5, rotated so frame 0 is the work pose)."""
    if f < 4:
        t = f / 3.0
        return AS_WORK + rv(0.012 * f, 0.0, -0.05 * math.sin(math.pi * t))
    if f < 9:
        t = (f - 3) / 5.0
        s = t * t * (3 - 2 * t)
        return AS_WORK.lerp(AS_HOME, s) + rv(0.0, 0.0, 0.10 * math.sin(math.pi * s))
    t = (f - 8) / 6.0
    s = t * t * (3 - 2 * t)
    return AS_HOME.lerp(AS_WORK, s) + rv(0.0, 0.0, 0.08 * math.sin(math.pi * s))


def build_assembler_static(col, m):
    b = Builder(col, "base", m)
    plinth(b, 0.10, -0.075, 1.80, 1.55)
    tt = "teal"
    b.cyl("turntable", (0.15, 0.05, 0.26), 0.52, 0.24, "z", tt, bevel=0.012, verts=36)
    b.cyl("turntable-top", (0.15, 0.05, 0.395), 0.46, 0.03, "z", "bare", bevel=0.006, verts=36)
    for i in range(16):
        a = 2 * math.pi * i / 16.0
        b.box("tooth-%d" % i, (0.15 + 0.54 * math.cos(a), 0.05 + 0.54 * math.sin(a), 0.30), (0.07, 0.07, 0.10), "paint_lt", bevel=0.008, rot=(0, 0, a))
    b.box("workpiece", (0.15, 0.05, 0.47), (0.26, 0.26, 0.12), "paint_lt", bevel=0.02)
    b.cyl("workpiece-boss", (0.15, 0.05, 0.56), 0.075, 0.08, "z", "copper", bevel=0.008, verts=18)
    b.box("cabinet", (0.62, 0.36, 0.49), (0.30, 0.50, 0.70), "paint_lt", bevel=0.026)
    pad(b, 0.775, 0.36, 0.56, 0.36, 0.40)
    b.cyl("arm-column", (AS_SHOULDER.x - 0.10, AS_SHOULDER.y, 0.40), 0.13, 0.50, "z", tt, bevel=0.012, verts=22)
    b.cyl("arm-turret", (AS_SHOULDER.x - 0.10, AS_SHOULDER.y, 0.66), 0.15, 0.06, "z", "bare", bevel=0.008, verts=22)
    b.box("stand", (-0.55, -0.35, 0.30), (0.30, 0.30, 0.32), "paint_dk", bevel=0.02)
    b.box("stand-top", (-0.55, -0.35, 0.47), (0.34, 0.34, 0.03), "bare", bevel=0.008)
    lamp(b, -0.55, -0.20, 0.70)
    return b.count


def assembler_pos():
    return [(-0.55, -0.295, 0.70)]


def build_assembler_moving(col, m, f):
    t = assembler_target(f)
    s = Vector((AS_SHOULDER.x - 0.10, AS_SHOULDER.y, AS_SHOULDER.z + 0.04))
    d = t - s
    dist = min(max(d.length, 0.25), AS_L1 + AS_L2 - 0.02)
    u = d.normalized()
    bias = Vector((0, 0, 1)) + Vector((0.5, 0.5, 0.0))        # the elbow folds up and to the rear right (keeps the marker keep-out free)
    n = (bias - u * bias.dot(u)).normalized()
    a = (AS_L1 ** 2 - AS_L2 ** 2 + dist ** 2) / (2.0 * dist)
    h = math.sqrt(max(AS_L1 ** 2 - a ** 2, 0.0))
    e = s + u * a + n * h
    tip = s + u * dist
    b = Builder(col, "moving", m)
    tt = "teal"
    b.cyl("shoulder-joint", tuple(s), 0.085, 0.16, "x", "cast", bevel=0.008, verts=18)
    b.cyl_between("upper-arm", s, e, 0.055, tt, bevel=0.006, verts=16)
    b.cyl("elbow-joint", tuple(e), 0.075, 0.14, "y", "cast", bevel=0.008, verts=18)
    b.cyl_between("forearm", e, tip, 0.042, "bare", bevel=0.005, verts=14)
    b.box("wrist", tuple(tip), (0.11, 0.11, 0.07), "paint_lt", bevel=0.01)
    b.cyl("tool", (tip.x, tip.y, tip.z - 0.09), 0.03, 0.12, "z", "cop_lt", bevel=0.005, verts=10, r2=0.012)
    return b


# ------------------------------------------------------------------------------------------------------------------ DEPOT (bunker, hopper, fill window)

FILL_LEVELS = {"LOW": 0.44, "HIGH": 0.58, "FULL": 0.72}
DP_WALL_X = 0.755                       # the +x wall that carries the recessed fill window (opening y -0.45..0.20, z .24..0.52); the glyph spot at the front left stays free of the fill


def build_depot_static(col, m):
    b = Builder(col, "base", m)
    plinth(b, 0.10, -0.075, 2.10, 1.75)
    b.box("bunker-rear", (0.25, 0.20, 0.48), (0.60, 1.40, 0.68), "concr2", bevel=0.03, segments=3)
    wx = DP_WALL_X
    b.box("bunker-foot", (0.25, 0.20, 0.17), (0.62, 1.44, 0.06), "paint_dkk", bevel=0.01)
    b.box("wall-foot", (DP_WALL_X, 0.20, 0.17), (0.22, 1.44, 0.06), "paint_dkk", bevel=0.01)
    b.box("wall-f", (wx, -0.435, 0.49), (0.20, 0.10, 0.70), "paint", bevel=0.012)
    b.box("wall-below", (wx, -0.065, 0.24), (0.20, 0.63, 0.20), "paint", bevel=0.01)
    b.box("wall-above", (wx, -0.065, 0.78), (0.20, 0.63, 0.12), "paint", bevel=0.02)
    b.box("wall-rear", (wx, 0.58, 0.49), (0.20, 0.64, 0.70), "paint", bevel=0.02)
    b.box("bin-back", (0.545, -0.065, 0.52), (0.012, 0.63, 0.36), "ink", bevel=0.0)
    b.box("bin-floor", (0.64, -0.065, 0.345), (0.19, 0.63, 0.02), "ink", bevel=0.004)
    b.box("window-frame-b", (wx + 0.105, -0.065, 0.335), (0.04, 0.68, 0.04), "bare", bevel=0.008)
    b.box("window-frame-t", (wx + 0.105, -0.065, 0.705), (0.04, 0.68, 0.04), "bare", bevel=0.008)
    for ys in (-0.385, 0.255):
        b.box("window-frame-%+.2f" % ys, (wx + 0.105, ys, 0.52), (0.04, 0.04, 0.38), "bare", bevel=0.008)
    b.box("body-trim", (0.33, 0.20, 0.83), (0.76, 1.45, 0.03), "paint_lt", bevel=0.012)
    pad(b, wx + 0.108, 0.60, 0.70, 0.50, 0.30)
    b.prism_x("hopper", [(-0.95, 0.20), (0.0, 0.20), (0.0, 0.62), (-0.95, 0.46)], -0.78, -0.18, "paint_dk", bevel=0.02)
    b.box("hopper-inner", (-0.48, -0.40, 0.50), (0.46, 0.80, 0.02), "ink", bevel=0.0, rot=(math.atan2(0.16, 0.95), 0, 0))
    b.box("hopper-rim", (-0.48, -0.93, 0.47), (0.64, 0.05, 0.05), "bare", bevel=0.01)
    b.box("mast-house", (0.60, 0.62, 0.80), (0.30, 0.30, 0.52), "paint_lt", bevel=0.026)
    b.cyl("mast", (0.60, 0.62, 1.20), 0.045, 0.60, "z", "paint_lt", bevel=0.006, verts=14)
    b.box("lamp-mast-housing", (0.60, 0.62, 1.50), (0.22, 0.14, 0.14), "paint", bevel=0.02)
    b.box("lamp-mast-lens", (0.60, 0.545, 1.50), (0.16, 0.02, 0.09), "lens", bevel=0.006)
    b.box("lamp-hopper-bracket", (-0.18, -0.86, 0.60), (0.05, 0.05, 0.22), "cast", bevel=0.006)
    b.box("lamp-hopper-housing", (-0.18, -0.90, 0.74), (0.12, 0.09, 0.09), "cast", bevel=0.012)
    b.box("lamp-hopper-lens", (-0.18, -0.948, 0.74), (0.08, 0.014, 0.05), "lens_s", bevel=0.004)
    return b.count


def depot_pos():
    return [(0.60, 0.535, 1.50), (-0.18, -0.956, 0.74)]


def build_depot_moving(col, m, f):
    """Fill stills (f = 0, 1, 2 for LOW, HIGH, FULL): a heap of rock inside the recessed window of the +x wall."""
    level = list(FILL_LEVELS.values())[f]
    b = Builder(col, "moving", m)
    rows = []
    z = 0.40
    ri = 0
    while z <= level - 0.02:
        span = 0.36 - 0.04 * ri
        n = max(2, int(span / 0.14))
        for k in range(n):
            y = -0.02 + (k - (n - 1) / 2.0) * (span / max(n - 1, 1))
            rows.append((0.64 + 0.04 * ((k + ri) % 2), y, z, 0.125 + 0.012 * ((k * 3 + ri) % 3), 0.2 * k, 0.5 * ri + k))
        z += 0.10
        ri += 1
    b.rocks("heap", rows, "rock_lt")
    return b


# ------------------------------------------------------------------------------------------------------------------ Miner variants (stage 1 and finish tier 1)

def build_miner_s1_static(col, m):
    n = build_static(col, m)                       # the Miner of T621, unchanged
    b = Builder(col, "base", m)
    # stage 1 (level 10): bolted-on parts on the fixed base silhouette: a hood over the engine, an exhaust, a guard-rail frame along the +x deck edge
    b.box("hood", (0.40, 0.29, 0.90), (0.50, 0.14, 0.05), "paint_lt", bevel=0.012)
    b.box("hood-lip", (0.40, 0.255, 0.865), (0.50, 0.03, 0.05), "bare", bevel=0.006)
    b.cyl("exhaust", (0.67, 0.30, 0.62), 0.045, 0.56, "z", "paint_lt", bevel=0.006, verts=16)
    b.cyl("exhaust-cap", (0.67, 0.30, 0.91), 0.060, 0.03, "z", "copper", bevel=0.004, verts=16)
    for i in range(3):
        b.box("frame-post-%d" % i, (0.78, -0.30 + 0.45 * i, 0.38), (0.045, 0.045, 0.42), "paint_dkk", bevel=0.006)
    b.box("frame-top", (0.78, 0.15, 0.58), (0.04, 1.00, 0.04), "paint_dkk", bevel=0.006)
    b.box("frame-brace", (0.78, 0.15, 0.40), (0.03, 1.00, 0.03), "paint_dkk", bevel=0.006)
    return n + b.count


def build_miner_t1_static(col, m):
    n = build_static(col, m)
    b = Builder(col, "base", m)
    # finish tier 1: copper trim and bands on the unchanged geometry (material tint and trim, brief 13.6)
    for nm, c, s in (("lip-front", (0.10, -0.80, 0.162), (1.30, 0.03, 0.03)), ("lip-back", (0.10, 0.93, 0.162), (1.30, 0.03, 0.03)), ("lip-right", (0.77, 0.06, 0.162), (0.03, 1.70, 0.03)),
                     ("hull-foot", (0.563, 0.10, 0.215), (0.02, 1.40, 0.04)), ("engine-trim", (0.40, 0.56, 1.018), (0.47, 0.51, 0.012)), ("engine-band", (0.605, 0.56, 0.93), (0.012, 0.40, 0.045)),
                     ("hull-band", (0.563, 0.10, 0.455), (0.012, 1.0, 0.05))):
        b.box("trim-" + nm, c, s, "copper", bevel=0.004)
    for i in range(3):
        b.box("trim-plate-%d" % i, (0.10, -0.40 + 0.38 * i, 0.5 + 0.17 * i + 0.01), (0.40, 0.04, 0.012), "copper", bevel=0.003, rot=(math.atan2(0.34, 1.46), 0, 0))
    return n + b.count


# ------------------------------------------------------------------------------------------------------------------ pass machinery

FAMILIES = {
    "smelter": dict(static=build_smelter_static, moving=build_smelter_moving, frames=14, lamps=smelter_pos, name="smelter"),
    "press": dict(static=build_press_static, moving=build_press_moving, frames=14, lamps=press_pos, name="press"),
    "assembler": dict(static=build_assembler_static, moving=build_assembler_moving, frames=14, lamps=assembler_pos, name="assembler"),
    "depot": dict(static=build_depot_static, moving=build_depot_moving, frames=3, lamps=depot_pos, name="depot"),
    "miner": dict(static=build_static, moving=None, frames=0, lamps=None, name="miner"),                    # the T621 Miner, only for the one-machine 192 px test (base layer at --set-ppu192)
    "miner-s1": dict(static=build_miner_s1_static, moving=None, frames=0, lamps=None, name="miner-s1"),
    "miner-t1": dict(static=build_miner_t1_static, moving=None, frames=0, lamps=None, name="miner-t1"),
}


def fargs():
    a = rc.args_after_dashes()
    o = {"out": "raw", "threads": None, "samples": SAMPLES, "seed": SEED, "only": "base,overlay,emissive,shadow", "ppu192": False, "family": "smelter", "frames": ""}
    i = 0
    while i < len(a):
        k = a[i]
        if k == "--set-ppu192":
            o["ppu192"] = True
            i += 1
        elif k in ("--out", "--threads", "--samples", "--seed", "--only", "--family", "--frames") and i + 1 < len(a):
            o[k[2:]] = a[i + 1]
            i += 2
        else:
            raise SystemExit("machines_render.py: unknown or incomplete option " + k)
    o["samples"], o["seed"] = int(o["samples"]), int(o["seed"])
    o["only"] = o["only"].split(",")
    return o


RING_TARGET = {"smelter": (0.655, 0.40, 0.55), "press": (1.17, 0.18, 0.56), "assembler": (0.775, 0.36, 0.56), "depot": (0.863, 0.60, 0.66)}


def fmain():
    opts = fargs()
    fam = FAMILIES[opts["family"]]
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
    out_dir = os.path.abspath(opts["out"])
    os.makedirs(out_dir, exist_ok=True)
    col = bpy.data.collections.new(fam["name"])
    scene.collection.children.link(col)
    mats = MAT()
    mats["teal"] = frame_mat("b-teal-body", "teal_1", 0.55)
    mats["concr2"] = concrete_material("b-concrete-lt", "steel_3", 0.78)
    mats["cop_lt"] = material("b-copper-light", "copper_2", rough=0.55, metallic=0.1, grain=0.10, ao_dark=0.85, wear=1.0, cavity=0.3, base_mul=0.85, wear_to="copper_2")
    fam["static"](col, mats)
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
    sp = bpy.data.lights.new("ring-fill", "SPOT")
    sp.color = (0.80, 0.85, 1.0)
    sp.energy = RING_FILL_ENERGY
    sp.spot_size = math.radians(RING_FILL_CONE_DEG)
    sp.spot_blend = 0.6
    sp.shadow_soft_size = 0.25
    ringfill = bpy.data.objects.new("ring-fill", sp)
    col.objects.link(ringfill)
    ringfill.location = (1.3, -0.5, 1.7)
    ringfill.rotation_euler = (Vector(RING_TARGET.get(opts["family"], (0.38, 0.36, 0.55))) - Vector(ringfill.location)).to_track_quat("-Z", "Y").to_euler()
    base_objs = [o for o in col.objects if o.type == "MESH" and o.get("layer") == "base"]
    holdout = holdout_mat()
    bpy.context.view_layer.update()
    from bpy_extras.object_utils import world_to_camera_view

    state = {"moving": []}

    def set_res(ppu_px):
        scene.render.resolution_x = int(RES[0] * ppu_px / PPU)
        scene.render.resolution_y = int(RES[1] * ppu_px / PPU)
        cam.data.ortho_scale = RES[0] / PPU

    def clear_moving():
        for o in state["moving"]:
            me = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.meshes.remove(me)
        state["moving"] = []

    def pose(f):
        clear_moving()
        if fam["moving"] is None:
            return
        before = set(o.name for o in col.objects)
        fam["moving"](col, mats, f)
        state["moving"] = [o for o in col.objects if o.name not in before and o.type == "MESH"]
        bpy.context.view_layer.update()

    def render(path):
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        return {"file": os.path.basename(path), "sha256": sha256(path)}

    outputs = []
    t0 = time.perf_counter()
    tool = opts["only"]
    set_res(PPU)
    anchors = {}
    for i, p in enumerate(fam["lamps"]() if fam["lamps"] else []):
        v = world_to_camera_view(scene, cam, Vector(p))
        anchors["lamp%d" % i] = [round(v.x * scene.render.resolution_x, 3), round((1.0 - v.y) * scene.render.resolution_y, 3)]

    def beauty(prefix, ppu_px, do_base=True, do_overlay=True):
        set_res(ppu_px)
        res = []
        clear_moving()
        for o in base_objs:
            o.hide_render = False
            o.is_holdout = False
        if do_base:
            res.append(render(os.path.join(out_dir, prefix + "base.png")))
        if do_overlay and fam["moving"] is not None:
            for o in base_objs:
                o.is_holdout = True
            for f in (sorted(int(x) for x in opts["frames"].split(",")) if opts["frames"] else range(fam["frames"])):
                pose(f)
                res.append(render(os.path.join(out_dir, "%soverlay-%02d.png" % (prefix, f))))
            clear_moving()
            for o in base_objs:
                o.is_holdout = False
        return res

    if "base" in tool or "overlay" in tool:
        outputs += beauty("", PPU, "base" in tool, "overlay" in tool)
    if opts["ppu192"]:
        outputs += beauty("ppu192-", 192.0)

    if "emissive" in tool and fam["lamps"]:
        set_res(PPU / 2.0)
        clear_moving()
        bounce.hide_render = True
        ringfill.hide_render = True
        glow, lens = glow_mat([Vector(p) for p in fam["lamps"]()]), lens_emit_mat()
        lamp_parts = [o for o in base_objs if o.name.startswith("lamp") and o.data.materials[0].get("role") != "lens"]
        saved = swap([o for o in base_objs if o not in lamp_parts], lambda mt: lens if mt.get("role") == "lens" else glow)
        saved += swap(lamp_parts, lambda mt: holdout)
        sky = bg.inputs["Strength"].default_value
        bg.inputs["Strength"].default_value = 0.0
        for ob in lights.values():
            ob.hide_render = True
        scene.cycles.transparent_max_bounces = 256
        outputs.append(render(os.path.join(out_dir, "emissive.png")))
        restore(saved)
        bg.inputs["Strength"].default_value = sky
        for ob in lights.values():
            ob.hide_render = False
        bounce.hide_render = False
        ringfill.hide_render = False

    if "mask" in tool:
        ringfill.hide_render = True
        set_res(PPU)
        bounce.hide_render = True
        clear_moving()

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
            if ob.name.startswith(("plinth", "kerb", "seam", "tread", "scorch", "pad-plate")):
                pick = m_plate
            elif ob.name.startswith(("rock", "vein", "mould", "hopper-inner", "bin")):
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
        bounce.hide_render = False
        ringfill.hide_render = False

    if "shadow" in tool:
        set_res(PPU / 2.0)
        bounce.hide_render = True
        ringfill.hide_render = True
        if fam["moving"] is not None:
            pose(0 if fam["frames"] == 14 else fam["frames"] - 1)
        bpy.ops.mesh.primitive_plane_add(size=40.0, location=(0.0, 0.0, 0.0))
        ground = bpy.context.object
        ground.name = "shadow-catcher"
        ground.is_shadow_catcher = True
        for o in base_objs + state["moving"]:
            o.is_holdout = True
        for role, ob in lights.items():
            ob.hide_render = role != "key"
        lights["key"].data.angle = math.radians(5.0)
        bg.inputs["Strength"].default_value = 0.6
        bg.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
        outputs.append(render(os.path.join(out_dir, "shadow.png")))

    seconds = round(time.perf_counter() - t0, 3)
    info = {
        "tools": {"blender": {"version": bpy.app.version_string, "hash": bpy.app.build_hash.decode(), "addons": []}},
        "parameters": {
            "family": opts["family"], "rigVersion": rc.RIG_V3_VERSION, "rigFile": os.path.basename(rig_path), "rigSha256": sha256(rig_path),
            "renderScript": "art-source/f007/prototype/B/machines/machines_render.py", "renderScriptSha256": sha256(os.path.abspath(__file__)),
            "helperScript": "art-source/f007/prototype/B/miner/miner_render.py", "helperScriptSha256": sha256(_MINER),
            "projection": PROJECTION, "engine": "CYCLES/CPU", "seed": opts["seed"], "samples": opts["samples"], "denoiser": False, "adaptiveSampling": False,
            "viewTransform": "Standard", "ppu": PPU, "renderPx": list(RES), "frames": fam["frames"], "threads": opts["threads"] or "auto",
            "lights": {k: {"color": list(v["color"]), "energy": v["energy"], "angleDeg": round(math.degrees(v["angle"]), 2)} for k, v in LIGHTS.items()},
            "world": {"color": list(WORLD["color"]), "strength": WORLD["strength"]},
            "triangles": {"base": sum(len(o.data.polygons) for o in base_objs)}, "parts": {"base": len(base_objs)}, "anchorsRenderPx": anchors,
        },
        "renderSeconds": seconds, "outputs": outputs,
    }
    with open(os.path.join(out_dir, "render-info.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    print("RENDER-OK", out_dir, "%.1fs" % seconds)


fmain()
