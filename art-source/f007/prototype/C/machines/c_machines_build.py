"""F007 direction C, T627: the remaining real-time machines of look C, built procedurally in Blender 5.2 and handed to `tools/art-pipeline/blender/export_mesh.py`.

One builder, one machine per run (`params["machine"]`): `smelter`, `press`, `assembler`, `depot-empty|low|high|full`, `miner-s1` (stage 1) and `miner-t1` (finish tier 1 of the stage 0 Miner).
Every machine is a few joined meshes on the ONE material of the T626 Miner: the swatch atlas, the emissive mask and the ramp are the Miner's files (`art-source/f007/prototype/C/miner/export`), so the
material list, the swatch order and the ramp rows are imported from `miner_mesh_build.py`, never copied. Nodes (exported as empties): `Body` (static), optionally `Carriage` (slides on the rail from `RailStart`
to `RailEnd`) and `Spinner` (turns about `SpinnerPivot` towards `SpinnerAxis`), always `LampWork` and `IndicatorAnchor`. Every machine type has its own motion, silhouette and parts; the Miner's silhouette is
reused only by its own stage and tier (same model, adapted per brief C section 7).

Coordinates are Direction B's (x right-down, y right-up on the 2:1 ground, z up, 1 Blender unit = 1 world unit, the front and the lamp lens face -y, the indicator pad is on +x). The footprint centre of the
whole subject lies at x = y = 0 and the lowest point at z = 0 (mesh-export pivot check); the Miner stage and tier keep the stage 0 shift so that they stay on the Miner's pivot.
Pure function of this script, `miner_mesh_build.py` and the F004 palette: no external asset, no add-on, no random number, no generated texture.
"""
import json
import math
import os
import sys

import bpy
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "miner"))
import miner_mesh_build as mb  # noqa: E402  (the T626 Miner: Parts, MATERIALS, the swatch and ramp layout, write_blob)

MAX_TRIANGLES = 3000
MINER_NODES = os.path.join(HERE, "..", "miner", "export", "f007-c-miner.nodes.json")


class VariantParts(mb.Parts):
    """Parts with a per-part material override (the finish tier recolours named parts)."""

    def __init__(self, group, recolor=None):
        super().__init__(group)
        self.recolor = recolor or {}

    def _finish(self, bm, name, mat, bevel, bevel_segments=1):
        return super()._finish(bm, name, self.recolor.get(name, mat), bevel, bevel_segments)


def unit(vec):
    v = Vector(vec)
    return v.normalized()


# ------------------------------------------------------------------------------------------------------------------ the machines (rest pose = frame 0 = the pose reduced motion and a stopped machine hold)

def smelter(S, C, P):
    """A furnace: a compact masonry block, a tall stack with a turning vent cap, the glowing mouth behind a sliding door (Carriage, vertical on the front face), a slag pot and a hopper."""
    S.box("plinth", (0, 0, 0.07), (1.10, 1.10, 0.14), "concrete", bevel=0.03)
    S.box("furnace", (0, 0.04, 0.50), (0.78, 0.74, 0.72), "concrete", bevel=0.022)
    S.box("furnace-base", (0, 0.04, 0.21), (0.84, 0.80, 0.14), "paint_dkk")
    for i, z in enumerate((0.42, 0.62, 0.80)):
        S.box("strap-%d" % i, (0, 0.04, z), (0.82, 0.78, 0.04), "cast")
    S.box("roof", (0, 0.04, 0.91), (0.72, 0.68, 0.06), "paint_dk")
    S.cyl("stack", (-0.18, 0.22, 1.50), 0.15, 1.2, "z", "cast", verts=10, r2=0.11)
    S.cyl("stack-ring", (-0.18, 0.22, 2.06), 0.18, 0.06, "z", "copper", verts=10)
    S.cyl("stack-ring-low", (-0.18, 0.22, 1.15), 0.17, 0.05, "z", "copper", verts=10)
    S.cyl("hopper", (0.15, 0.20, 1.10), 0.08, 0.34, "z", "paint_lt", verts=8, r2=0.20)
    S.box("hopper-lip", (0.15, 0.20, 1.29), (0.42, 0.42, 0.04), "paint_dk")
    S.box("feed-neck", (0.15, 0.20, 0.97), (0.14, 0.14, 0.12), "paint_dk")
    S.box("mouth-frame", (0, -0.335, 0.46), (0.54, 0.05, 0.46), "cast")
    S.box("mouth-glow", (0, -0.365, 0.46), (0.40, 0.02, 0.32), "lens")
    S.box("door-guide-l", (-0.29, -0.42, 0.66), (0.04, 0.05, 0.64), "cast")
    S.box("door-guide-r", (0.29, -0.42, 0.66), (0.04, 0.05, 0.64), "cast")
    S.box("door-head", (0, -0.42, 0.995), (0.62, 0.05, 0.05), "cast")
    S.cyl("slag-pot", (0.40, -0.30, 0.25), 0.10, 0.22, "z", "cast", verts=10, r2=0.12)
    S.cyl("slag-rim", (0.40, -0.30, 0.37), 0.13, 0.03, "z", "copper", verts=10)
    S.box("slag-chute", (0.40, -0.05, 0.40), (0.10, 0.40, 0.04), "copper")
    S.box("lamp-post", (0.42, -0.45, 0.50), (0.06, 0.06, 0.52), "cast")
    S.box("lamp-foot", (0.42, -0.45, 0.27), (0.12, 0.12, 0.03), "cast")
    S.box("lamp-housing", (0.42, -0.46, 0.84), (0.18, 0.12, 0.14), "paint", bevel=0.012)
    S.box("lamp-hood", (0.42, -0.47, 0.93), (0.22, 0.16, 0.03), "paint_dk")
    S.box("lamp-lens", (0.42, -0.525, 0.84), (0.12, 0.02, 0.08), "lens")
    S.box("indicator-pad", (0.395, -0.05, 0.52), (0.016, 0.36, 0.30), "paint_lt")
    C.box("door", (0, -0.45, 0.596), (0.46, 0.04, 0.36), "paint_dk", bevel=0.012)
    for i, dz in enumerate((-0.10, 0.0, 0.10)):
        C.box("door-slat-%d" % i, (0, -0.475, 0.596 + dz), (0.42, 0.012, 0.035), "bare")
    C.box("door-handle", (0.16, -0.48, 0.596), (0.05, 0.03, 0.18), "copper")
    for i in range(3):
        P.box("vane-%d" % i, (-0.18, 0.22, 2.145), (0.46, 0.07, 0.022), "bare", rot=(0, 0, math.radians(60 * i)))
    P.cyl("vane-hub", (-0.18, 0.22, 2.145), 0.055, 0.07, "z", "copper", verts=8)
    return {
        "RailStart": (0.0, -0.45, 0.46), "RailEnd": (0.0, -0.45, 0.80),
        "SpinnerPivot": (-0.18, 0.22, 2.145), "SpinnerAxis": (-0.18, 0.22, 2.645),
        "LampWork": (0.42, -0.525, 0.84), "IndicatorAnchor": (0.403, -0.05, 0.52),
        "motion": {"profile": "smelter", "sMin": 0.0, "sMax": 1.0, "sRest": 0.4, "spinRidesCarriage": False, "spinPeriodDegrees": 60.0},
    }


def press(S, C, P):
    """A stamping press, long in x: a tall portal frame with a crown, two polished columns, the ram (Carriage, vertical) and a flywheel on the left (Spinner about the x axis)."""
    S.box("plinth", (0, 0, 0.07), (1.90, 0.90, 0.14), "concrete", bevel=0.03)
    S.box("bed", (-0.05, 0.0, 0.27), (1.30, 0.66, 0.24), "cast", bevel=0.02)
    S.box("die-plate", (-0.05, -0.05, 0.41), (0.62, 0.40, 0.04), "bare")
    S.box("back-frame", (-0.05, 0.27, 0.845), (1.30, 0.16, 1.41), "paint", bevel=0.02)
    S.box("crown", (-0.05, 0.06, 1.55), (1.30, 0.60, 0.30), "paint_lt", bevel=0.022)
    S.box("crown-trim", (-0.05, 0.06, 1.71), (1.34, 0.64, 0.03), "bare")
    for sx in (-1, 1):
        S.cyl("column-%+d" % sx, (-0.05 + 0.50 * sx, -0.10, 0.915), 0.055, 0.97, "z", "bare", verts=8)
        S.box("column-foot-%+d" % sx, (-0.05 + 0.50 * sx, -0.10, 0.45), (0.16, 0.16, 0.06), "cast")
        S.box("column-cap-%+d" % sx, (-0.05 + 0.50 * sx, -0.10, 1.37), (0.16, 0.16, 0.05), "cast")
    S.cyl("hyd", (-0.05, 0.0, 1.88), 0.11, 0.32, "z", "copper", verts=12)
    S.cyl("hyd-cap", (-0.05, 0.0, 2.05), 0.13, 0.04, "z", "bare", verts=12)
    S.box("cabinet", (0.80, -0.30, 0.36), (0.28, 0.26, 0.44), "paint_lt", bevel=0.015)
    S.box("cabinet-top", (0.80, -0.30, 0.595), (0.32, 0.30, 0.03), "paint_dk")
    S.box("indicator-pad", (0.925, -0.30, 0.40), (0.016, 0.20, 0.28), "paint_lt")
    S.box("lamp-post", (0.80, -0.30, 0.74), (0.05, 0.05, 0.26), "cast")
    S.box("lamp-housing", (0.80, -0.32, 0.90), (0.16, 0.12, 0.12), "paint", bevel=0.012)
    S.box("lamp-lens", (0.80, -0.385, 0.90), (0.11, 0.02, 0.07), "lens")
    S.box("hazard-l", (-0.55, -0.36, 0.18), (0.18, 0.04, 0.08), "oxide")
    S.box("hazard-r", (-0.25, -0.36, 0.18), (0.18, 0.04, 0.08), "oxide")
    S.box("flywheel-mount", (-0.62, 0.27, 0.80), (0.08, 0.16, 1.30), "cast")
    C.box("ram", (-0.05, -0.10, 1.10), (1.00, 0.44, 0.30), "paint_dk", bevel=0.018)
    C.box("ram-die", (-0.05, -0.10, 0.89), (0.50, 0.32, 0.12), "bare")
    for sx in (-1, 1):
        C.box("ram-sleeve-%+d" % sx, (-0.05 + 0.50 * sx, -0.10, 1.10), (0.14, 0.14, 0.32), "cast")
    C.box("ram-stripe", (-0.05, -0.325, 1.10), (0.80, 0.012, 0.06), "copper")
    P.cyl("wheel-rim", (-0.72, 0.27, 1.30), 0.34, 0.09, "x", "cast", verts=14)
    P.box("wheel-spoke-a", (-0.675, 0.27, 1.30), (0.05, 0.60, 0.07), "bare")
    P.box("wheel-spoke-b", (-0.675, 0.27, 1.30), (0.05, 0.07, 0.60), "bare")
    P.cyl("wheel-hub", (-0.68, 0.27, 1.30), 0.10, 0.12, "x", "copper", verts=10)
    return {
        "RailStart": (-0.05, -0.10, 1.10), "RailEnd": (-0.05, -0.10, 0.68),
        "SpinnerPivot": (-0.72, 0.27, 1.30), "SpinnerAxis": (-0.22, 0.27, 1.30),
        "LampWork": (0.80, -0.385, 0.90), "IndicatorAnchor": (0.933, -0.30, 0.40),
        "motion": {"profile": "press", "sMin": 0.0, "sMax": 1.0, "sRest": 0.0, "spinRidesCarriage": False, "spinPeriodDegrees": 90.0},
    }


def assembler(S, C, P):
    """An assembly cell, long in y: a low cabinet with a belt and a turntable, a gantry along y whose trolley (Carriage, along y) carries a pick arm, and a console."""
    S.box("plinth", (0, 0, 0.07), (0.96, 1.90, 0.14), "concrete", bevel=0.03)
    S.box("base", (0, 0.0, 0.34), (0.74, 1.62, 0.40), "paint", bevel=0.02)
    for i in range(4):
        S.box("base-vent-%d" % i, (0.0, -0.60 + 0.40 * i, 0.30), (0.012, 0.22, 0.14), "ink")
    S.box("table", (0, 0, 0.565), (0.80, 1.68, 0.05), "bare")
    S.box("belt", (0.14, -0.10, 0.60), (0.24, 1.30, 0.03), "ink")
    for i in range(6):
        S.box("roller-%d" % i, (0.14, -0.70 + 0.28 * i, 0.625), (0.26, 0.06, 0.03), "cast")
    S.box("belt-rail", (0.27, -0.10, 0.62), (0.03, 1.32, 0.05), "paint_lt")
    for sy in (-1, 1):
        S.box("post-%+d" % sy, (-0.30, 0.74 * sy, 0.95), (0.14, 0.12, 0.76), "paint_lt", bevel=0.012)
    S.box("beam", (-0.30, 0.0, 1.38), (0.16, 1.70, 0.16), "paint_lt", bevel=0.015)
    S.box("beam-rail", (-0.215, 0.0, 1.38), (0.03, 1.60, 0.06), "bare")
    S.box("beam-cap", (-0.30, 0.0, 1.475), (0.20, 1.74, 0.03), "paint_dk")
    S.box("console", (0.18, -0.80, 0.30), (0.28, 0.20, 0.32), "paint_lt", bevel=0.012)
    S.box("console-screen", (0.327, -0.80, 0.34), (0.012, 0.16, 0.12), "ink")
    S.box("indicator-pad", (0.378, 0.20, 0.36), (0.016, 0.62, 0.26), "paint_lt")
    S.box("lamp-housing", (-0.30, -0.74, 1.58), (0.12, 0.16, 0.12), "paint", bevel=0.012)
    S.box("lamp-lens", (-0.30, -0.825, 1.58), (0.07, 0.02, 0.11), "lens")
    S.box("pipe-run", (-0.30, 0.74, 0.58), (0.05, 0.05, 0.62), "copper")
    C.box("trolley", (-0.12, -0.55, 1.38), (0.20, 0.26, 0.22), "paint", bevel=0.015)
    C.cyl("quill", (-0.02, -0.55, 1.02), 0.045, 0.52, "z", "bare", verts=8)
    C.box("trolley-arm", (-0.07, -0.55, 1.28), (0.12, 0.10, 0.06), "cast")
    C.box("gripper", (-0.02, -0.55, 0.76), (0.10, 0.17, 0.06), "cast")
    for sy in (-1, 1):
        C.box("finger-%+d" % sy, (-0.02, -0.55 + 0.07 * sy, 0.71), (0.07, 0.025, 0.07), "bare")
    C.box("trolley-motor", (-0.20, -0.55, 1.38), (0.10, 0.16, 0.12), "copper")
    P.cyl("turntable", (0.10, 0.40, 0.625), 0.26, 0.05, "z", "cast", verts=12)
    P.cyl("turntable-hub", (0.10, 0.40, 0.68), 0.06, 0.06, "z", "bare", verts=8)
    for i in range(4):
        a = math.radians(90 * i)
        P.box("fixture-%d" % i, (0.10 + 0.16 * math.cos(a), 0.40 + 0.16 * math.sin(a), 0.69), (0.10, 0.10, 0.08), "copper", rot=(0, 0, a))
    return {
        "RailStart": (-0.12, -0.55, 1.38), "RailEnd": (-0.12, 0.55, 1.38),
        "SpinnerPivot": (0.10, 0.40, 0.65), "SpinnerAxis": (0.10, 0.40, 1.15),
        "LampWork": (-0.30, -0.825, 1.58), "IndicatorAnchor": (0.386, 0.20, 0.36),
        "motion": {"profile": "assembler", "sMin": 0.0, "sMax": 1.0, "sRest": 0.0, "spinRidesCarriage": False, "spinPeriodDegrees": 90.0},
    }


DEPOT_FILLS = {"empty": 0, "low": 1, "high": 2, "full": 3}


def depot(S, C, P, fill):
    """The Depot: a three-sided ore bunker with a low front kerb, so that the heap is seen from the front. Fill states: 0 EMPTY (crumbs on the floor), 1 LOW (a knee-high heap), 2 HIGH (a heap just below the
    rim), 3 FULL (a heap above the rim, lumps spilling over the kerb onto the plinth and a lit full lamp). The bunker, its lamp and its indicator pad are the same in every state."""
    S.box("plinth", (0, 0, 0.07), (1.70, 1.70, 0.14), "concrete", bevel=0.03)
    S.box("floor", (0, 0, 0.17), (1.40, 1.40, 0.06), "cast")
    S.box("wall-r", (0.66, 0, 0.55), (0.12, 1.44, 0.70), "paint", bevel=0.015)
    S.box("wall-l", (-0.66, 0, 0.55), (0.12, 1.44, 0.70), "paint", bevel=0.015)
    S.box("wall-b", (0, 0.66, 0.55), (1.20, 0.12, 0.70), "paint", bevel=0.015)
    S.box("kerb", (0, -0.66, 0.34), (1.44, 0.12, 0.28), "paint_dk", bevel=0.012)
    S.box("kerb-trim", (0, -0.725, 0.34), (1.44, 0.012, 0.06), "oxide")
    for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        S.box("post-%+d%+d" % (sx, sy), (0.72 * sx, 0.72 * sy, 0.59), (0.14, 0.14, 0.90), "cast")
    S.box("rim-r", (0.66, 0, 0.92), (0.16, 1.48, 0.04), "bare")
    S.box("rim-l", (-0.66, 0, 0.92), (0.16, 1.48, 0.04), "bare")
    S.box("rim-b", (0, 0.66, 0.92), (1.24, 0.16, 0.04), "bare")
    S.box("indicator-pad", (0.728, 0.0, 0.52), (0.016, 0.70, 0.34), "paint_lt")
    S.box("lamp-post", (0.72, -0.72, 1.22), (0.06, 0.06, 0.34), "cast")
    S.box("lamp-housing", (0.72, -0.74, 1.46), (0.18, 0.12, 0.14), "paint", bevel=0.012)
    S.box("lamp-hood", (0.72, -0.75, 1.55), (0.22, 0.16, 0.03), "paint_dk")
    S.box("lamp-lens", (0.72, -0.805, 1.46), (0.12, 0.02, 0.08), "lens")
    if fill == 0:
        for i, (x, y, s) in enumerate(((-0.30, -0.10, 0.10), (0.18, 0.22, 0.08), (0.30, -0.28, 0.07))):
            S.box("crumb-%d" % i, (x, y, 0.20 + s * 0.35), (s, s * 0.8, s * 0.7), "rock", rot=(0.2, 0.3, 0.4 + i))
    else:
        base, height, top = ((0.54, 0.42, 0.24), (0.58, 0.66, 0.30), (0.60, 0.84, 0.30))[fill - 1]
        S.cyl("heap", (0.0, 0.0, 0.20 + height / 2.0), base, height, "z", "rock_lt", verts=9, r2=top)
        S.cyl("heap-cap", (0.0, 0.0, 0.20 + height + 0.03), top * 0.9, 0.07, "z", "copper", verts=9, r2=top * 0.55)
        for i, (a, rr, sz) in enumerate(((0.4, 0.55, 0.14), (2.2, 0.50, 0.13), (3.6, 0.52, 0.12), (5.0, 0.55, 0.13))):
            S.box("heap-lump-%d" % i, (rr * math.cos(a) * 0.8, rr * math.sin(a) * 0.8, 0.20 + sz * 0.45 + 0.02), (sz, sz * 0.85, sz * 0.7), "rock_lt", rot=(0.1 * i, 0.2, 0.5 * i))
    if fill == 3:
        # overspill: lumps over the kerb and on the plinth in front, and the lit full lamp on the front kerb
        for i, (x, y, z, s, a) in enumerate(((-0.40, -0.73, 0.19, 0.17, 0.3), (-0.05, -0.75, 0.18, 0.19, 1.1), (0.36, -0.72, 0.19, 0.16, 2.0), (-0.22, -0.64, 0.45, 0.17, 0.7),
                                              (0.16, -0.70, 0.40, 0.18, 1.7), (0.52, -0.58, 0.45, 0.13, 0.4))):
            S.box("spill-%d" % i, (x, y, z), (s, s * 0.85, s * 0.7), "rock_lt" if i % 2 else "copper", rot=(0.2, 0.3, a))
        S.box("full-lamp", (0.0, -0.735, 0.42), (0.30, 0.02, 0.07), "lens")
        # the full beacon: a mast on the front left corner with a lit head, which also breaks the silhouette above the bunker
        S.box("beacon-mast", (-0.72, -0.72, 1.28), (0.06, 0.06, 0.56), "cast")
        S.box("beacon-head", (-0.72, -0.73, 1.64), (0.20, 0.14, 0.16), "paint", bevel=0.012)
        S.box("beacon-lens", (-0.72, -0.805, 1.64), (0.14, 0.02, 0.10), "lens")
    return {
        "RailStart": None, "RailEnd": None, "SpinnerPivot": None, "SpinnerAxis": None,
        "LampWork": (0.72, -0.805, 1.46), "IndicatorAnchor": (0.736, 0.0, 0.52),
        "motion": {"profile": "none"},
    }


def miner_variant(S, C, P, tier):
    """Miner stage 1 (tier 0) or finish tier 1 (tier 1): the stage 0 model and its motion (same rail, same nodes), plus the stage-1 parts or the tier-1 finish."""
    mb.build_static(S)
    mb.build_carriage(C)
    mb.build_spinner(P)
    if tier == "s1":
        # stage 1: a taller engine with a twin exhaust stack and a canopy, a rear radiator, a skirt plate on the visible side, a second lamp on the mast
        for xs in (0.30, 0.50):
            S.cyl("stack-%d" % int(xs * 10), (xs, 0.56, 1.30), 0.045, 0.60, "z", "cast", verts=8)
            S.cyl("stack-cap-%d" % int(xs * 10), (xs, 0.56, 1.62), 0.062, 0.03, "z", "bare", verts=8)
        S.box("canopy", (0.40, 0.56, 1.13), (0.56, 0.60, 0.04), "paint_dk")
        for sx, sy in ((0.14, 0.30), (0.66, 0.30), (0.14, 0.82), (0.66, 0.82)):
            S.box("canopy-post-%d%d" % (sx * 10, sy * 10), (sx, sy, 1.06), (0.04, 0.04, 0.16), "cast")
        S.box("radiator", (0.10, 0.80, 0.62), (0.50, 0.10, 0.34), "paint_dk", bevel=0.012)
        for i in range(5):
            S.box("radiator-fin-%d" % i, (-0.10 + 0.10 * i, 0.865, 0.62), (0.05, 0.02, 0.28), "bare")
        S.box("skirt", (0.568, -0.20, 0.27), (0.02, 1.10, 0.20), "paint_dk")
        S.box("skirt-trim", (0.58, -0.20, 0.38), (0.02, 1.10, 0.025), "copper")
        S.box("mast-lamp", (0.10, 0.40, 1.02), (0.14, 0.10, 0.10), "paint")
        S.box("mast-lamp-lens", (0.10, 0.345, 1.02), (0.09, 0.02, 0.06), "lens")
    else:
        # tier 1: the copper finish. Named parts change material; nothing else moves.
        pass


MINER_TIER1 = {"engine": "copper", "engine-cap": "oxide", "mast": "oxide", "mast-head": "copper", "hull-trim": "copper", "bumper": "copper", "kerb": "copper", "hatch": "copper", "indicator-pad": "paint_lt",
               "hull-front": "oxide", "lamp-housing": "copper", "plinth": "concrete", "rail-beam": "oxide", "bit-guide": "copper", "engine-rib-0": "copper", "engine-rib-1": "copper",
               "front-rib-0": "copper", "front-rib-1": "copper", "front-rib-2": "copper", "front-rib-3": "copper"}


# ------------------------------------------------------------------------------------------------------------------ build

def empty(name, location):
    return mb.empty(name, location)


def build(scene, params):
    machine = params["machine"]
    mat = bpy.data.materials.new("c-miner-toon")
    mat.use_nodes = True
    recolor = MINER_TIER1 if machine == "miner-t1" else {}
    S, C, P = VariantParts("static", recolor), VariantParts("carriage", recolor), VariantParts("spinner", recolor)
    miner = machine in ("miner-s1", "miner-t1")
    if machine == "smelter":
        meta = smelter(S, C, P)
    elif machine == "press":
        meta = press(S, C, P)
    elif machine == "assembler":
        meta = assembler(S, C, P)
    elif machine.startswith("depot-"):
        meta = depot(S, C, P, DEPOT_FILLS[machine.split("-", 1)[1]])
    elif miner:
        miner_variant(S, C, P, "s1" if machine == "miner-s1" else "t1")
        meta = None
    else:
        raise SystemExit("c_machines_build.py: unknown machine " + machine)

    body = mb.join(S, "Body")
    carriage = mb.join(C, "Carriage") if C.objects else None
    spinner = mb.join(P, "Spinner") if P.objects else None
    objects = [ob for ob in (body, carriage, spinner) if ob is not None]

    if miner:
        stage0 = json.load(open(MINER_NODES, encoding="utf-8"))
        shift = Vector(stage0["shift"])
        rail_p0, rail_p1 = mb.RAIL_P0, mb.RAIL_P1
        rest = rail_p0 + mb.RAIL_DIR * (mb.S_MAX * mb.RAIL_LEN)
        place = Matrix.Translation(rest) @ Euler((mb.TILT, 0, 0)).to_matrix().to_4x4()
        carriage.data.transform(place)
        pivot_local = Vector((0, -0.40, 0.09))
        spinner.data.transform(place @ Matrix.Translation(pivot_local))
        spin_pivot = place @ pivot_local
        nodes = {"RailStart": rail_p0.copy(), "RailEnd": rail_p1.copy(), "SpinnerPivot": spin_pivot.copy(), "LampWork": Vector((0.30, -0.375, 0.76)), "IndicatorAnchor": Vector((0.548, 0.50, 0.42))}
        motion = {"profile": "miner", "sMin": mb.S_MIN, "sMax": mb.S_MAX, "sRest": mb.S_MAX, "spinRidesCarriage": True, "spinPeriodDegrees": 90.0}
    else:
        nodes = {k: Vector(v) for k, v in meta.items() if k not in ("motion",) and v is not None}
        motion = meta["motion"]
        lo = [1e9] * 3
        hi = [-1e9] * 3
        for ob in objects:
            for v in ob.data.vertices:
                for i in range(3):
                    lo[i] = min(lo[i], v.co[i])
                    hi[i] = max(hi[i], v.co[i])
        shift = Vector((-(lo[0] + hi[0]) / 2.0, -(lo[1] + hi[1]) / 2.0, -lo[2]))
        if machine.startswith("depot-"):
            # the four fill states share one pivot: the plinth is centred on the origin with its top face on the ground, so no shift (the overspill must not move the centre)
            shift = Vector((0.0, 0.0, 0.0))

    lo = [1e9] * 3
    hi = [-1e9] * 3
    for ob in objects:
        ob.data.transform(Matrix.Translation(shift))
        for v in ob.data.vertices:
            for i in range(3):
                lo[i] = min(lo[i], v.co[i])
                hi[i] = max(hi[i], v.co[i])
    empties = [empty(name, pos + shift) for name, pos in nodes.items()]
    tris = S.tris + C.tris + P.tris
    if tris > MAX_TRIANGLES:
        raise SystemExit("c_machines_build.py: %d triangles exceed the budget of %d" % (tris, MAX_TRIANGLES))
    info = {"machine": machine, "shift": list(shift), "triangles": tris, "boundsMin": list(lo), "boundsMax": list(hi), "motion": motion,
            "nodes": {name: list(pos + shift) for name, pos in nodes.items()}}
    if "RailStart" in nodes and nodes.get("RailEnd") is not None:
        a, b = nodes["RailStart"] + shift, nodes["RailEnd"] + shift
        info["rail"] = {"start": list(a), "end": list(b), "length": (b - a).length, "sMin": motion["sMin"], "sMax": motion["sMax"], "sRest": motion["sRest"]}
    scene["c_machine_info"] = json.dumps(info)
    return objects + empties


# ------------------------------------------------------------------------------------------------------------------ outputs (the FBX Unity imports, the blob, the node data)

def post_export(params, out_dir, subject):
    info = json.loads(bpy.context.scene["c_machine_info"])
    outputs = []
    fbx = os.path.join(out_dir, params["assetId"] + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             axis_forward="-Z", axis_up="Y", object_types={"MESH", "EMPTY"}, use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             path_mode="STRIP", embed_textures=False, bake_anim=False)
    outputs.append(fbx)
    lo, hi = info["boundsMin"], info["boundsMax"]
    margin = float(params.get("blobMargin", 0.35))
    blob = os.path.join(out_dir, params["assetId"] + ".blob.png")
    size = mb.write_blob(blob, (hi[0] - lo[0]) / 2 + margin, (hi[1] - lo[1]) / 2 * 0.5 + margin * 0.5)
    outputs.append(blob)
    info["blobPx"] = list(size)
    nodes_path = os.path.join(out_dir, params["assetId"] + ".nodes.json")
    with open(nodes_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    outputs.append(nodes_path)
    return [{"path": os.path.basename(p), "sha256": mb.sha256(p)} for p in outputs]
