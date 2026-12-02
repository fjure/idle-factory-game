"""F007 direction A, T618: procedural models and headless renders of the remaining A machines, Blender 5.2.1.

  "$BLENDER_EXE" -b <rig-v2.blend> --factory-startup --python-exit-code 1 -P a_machines_render.py -- --machine smelter --out <raw-dir> [--threads N]

Machines: smelter, press, assembler (stage 0, 8 run frames + the lamps-off still as frame 8), miner-s1 (build-out stage 1), miner-t1 (finish tier 1) and
depot (one frame per fill state: empty, low, high, full). Writes, for every frame NN:
  <out>/<machine>-NN.png          beauty: flat emission materials in the exact palette colours (the pixel pass does all shading decisions)
  <out>/<machine>-NN.moving.png   mask: white where a moving part covers the pixel
  <out>/render-info.json          tool versions, rig and script hashes, resolution, thread mode

The helpers (Part, extrude, flat, rect, ngon, beam, the ramps and the Miner model itself) are the ones of `../miner/miner_render.py`, loaded from its source
without running its `main()`, so the Miner (T617) stays one reviewed file and miner-s1 / miner-t1 are exactly the reviewed Miner plus extra parts. The model is a
pure function of this script, the Miner script and `palette-f007-a.json` (no external asset, no add-on, no randomness).

Screen geometry of the 2:1 camera at D48 (art px from the pivot, R right, U up) for a world point (x, y, z): R = 33.94 (x + y), U = 41.57 z + 16.97 (y - x).
The marker keep-out of look A (box columns 47..92, rows 31..52 of the 160 x 128 canvas, brief section 9) is R -33..+12, U 46..67: no machine part enters it, so a tall part
stands left of R -34 or right of R +13, and a beam that spans the machine passes above U 68.
"""
import hashlib
import json
import math
import os
import sys
import time

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
MINER_SCRIPT = os.path.join(HERE, "..", "miner", "miner_render.py")
REPO = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
sys.path.insert(0, os.path.join(REPO, "tools", "art-pipeline", "blender"))
import rig_common as rc  # noqa: E402


def load_miner_library():
    """The Miner script's definitions (everything above its trailing `main()` call), executed into a namespace."""
    with open(MINER_SCRIPT, encoding="utf-8") as fh:
        source = fh.read()
    head, tail = source.rsplit("\nmain()", 1)
    assert tail.strip() == "", "miner_render.py must end with the call main()"
    ns = {"__file__": os.path.abspath(MINER_SCRIPT), "__name__": "miner_render_library"}
    exec(compile(head, MINER_SCRIPT, "exec"), ns)  # noqa: S102 - our own committed script
    return ns


L = load_miner_library()
extrude, flat, rect, ngon, beam, Part = L["extrude"], L["flat"], L["rect"], L["ngon"], L["beam"], L["Part"]
tone_index, _outward = L["tone_index"], L["_outward"]
STEEL, COPPER = L["STEEL"], L["COPPER"]
# 6-slot lists for the 5-tone ramps: the helpers use slots 2..5 (slot 2 is the darkest body tone, 5 the lit trim), so a 5-tone ramp repeats its darkest slot.
BRICK = ["brick_0", "brick_m0", "brick_1", "brick_m1", "brick_2", "brick_3"]
TEAL = ["teal_0", "teal_0", "teal_m0", "teal_m1", "teal_m2", "teal_1"]
CONCRETE = ["conc_0", "conc_0", "conc_1", "conc_2", "conc_3", "conc_4"]

RENDER_PX = 512
FRAMES = 8
STILL = 8
PROJECTION = "isometric-2-1"
S2 = math.sqrt(0.5)


# ------------------------------------------------------------------------------------------------------------------ helpers

def prism(col, name, cap0, cap1, ramp, moving=False, shade=0):
    """Convex prism between two 3D polygons of equal length (a profile in a vertical plane that is not an axis plane): tones by normal like `extrude`."""
    p = Part(name, col, moving)
    allpts = cap0 + cap1
    centre = [sum(q[i] for q in allpts) / len(allpts) for i in range(3)]

    def tone(normal):
        return ramp[max(2, min(5, tone_index(normal) + shade))]

    n = len(cap0)
    for i in range(n):
        j = (i + 1) % n
        pts, nrm = _outward([cap0[i], cap0[j], cap1[j], cap1[i]], centre)
        p.face(pts, tone(nrm))
    for cap in (cap0, cap1):
        pts, nrm = _outward(cap, centre)
        p.face(pts, tone(nrm))
    return p.finish()


def diag(s, t, z):
    """World point of the diagonal frame: s along the screen-right axis (1, 1) / sqrt 2, t toward the viewer (1, -1) / sqrt 2."""
    return (S2 * (s + t), S2 * (s - t), z)


def diag_rect_plan(s0, s1, t0, t1):
    return [(S2 * (s + t), S2 * (s - t)) for s, t in ((s0, t0), (s1, t0), (s1, t1), (s0, t1))]


def diag_prism(col, name, profile_sz, t0, t1, ramp, moving=False, shade=0):
    """A profile in the (s, z) plane (the plane of the screen-right axis and up) extruded between t0 and t1."""
    return prism(col, name, [diag(s, t0, z) for s, z in profile_sz], [diag(s, t1, z) for s, z in profile_sz], ramp, moving, shade)


def gear(col, name, cy, cz, r_out, r_in, teeth, phase_deg, x0, thickness, ramp, moving=True):
    """A gear (toothed prism, star-shaped) whose axis is world x: the wheel stands in the (y, z) plane at x0 .. x0 + thickness."""
    pts = []
    for k in range(teeth * 2):
        a = math.radians(phase_deg) + math.pi * k / teeth
        r = r_out if k % 2 == 0 else r_in
        pts.append((cy + r * math.cos(a), cz + r * math.sin(a)))
    cap0 = [(x0, y, z) for y, z in pts]
    cap1 = [(x0 + thickness, y, z) for y, z in pts]
    p = Part(name, col, moving)
    c0 = [sum(q[i] for q in cap0) / len(cap0) for i in range(3)]
    c1 = [sum(q[i] for q in cap1) / len(cap1) for i in range(3)]
    centre = [(a + b) / 2 for a, b in zip(c0, c1)]

    def tone(normal):
        return ramp[max(2, min(5, tone_index(normal)))]

    n = len(cap0)
    for i in range(n):
        j = (i + 1) % n
        q, nrm = _outward([cap0[i], cap0[j], cap1[j], cap1[i]], centre)
        p.face(q, tone(nrm))
    for cap, c in ((cap0, c0), (cap1, c1)):
        for i in range(n):
            j = (i + 1) % n
            q, nrm = _outward([c, cap[i], cap[j]], centre)
            p.face(q, tone(nrm))
    return p.finish()


# ------------------------------------------------------------------------------------------------------------------ smelter

GLOW_LEVEL = [0, 1, 2, 3, 3, 2, 1, 0, 0]          # mouth glow per frame, one amber step per frame at most; frame 8 (the still) is cold
PUFF_STEP_Z = 6.0 / 41.57                          # the plume rises 6 art px per frame
SMOKE = ["smoke_0", "smoke_0", "smoke_0", "smoke_1", "smoke_2", "smoke_2"]


def build_smelter(col, frame):
    """Wide stepped brick furnace block with a tall steel stack at the right rear and a glowing mouth on the front wall at the left end (brief section 7).
    The plan stays inside x -1.00..0.82, y -0.74..0.95 so the front corner clears the canvas bottom, and the body back edge stays under U 45 inside the keep-out columns.
    Heat cue: the furnace mouth swells in four steps (dark, a small amber_2 core, the full opening with an amber_1 heart, amber_0 centre and a hearth spill) over the beat, one step per frame at most; the plume is smoke that rises 6 px per frame."""
    lamp_on = frame != STILL
    level = GLOW_LEVEL[frame]
    extrude(col, "plinth", rect(-1.00, 0.82, -0.74, 0.90), "z", 0.0, 0.16, STEEL, shade=-1, ao=0.04, lip=0.03)
    extrude(col, "body", rect(-0.92, 0.74, -0.66, 0.50), "z", 0.16, 0.46, BRICK, ao=0.06, lip=0.04)
    extrude(col, "step", rect(0.00, 0.74, -0.66, 0.80), "z", 0.46, 0.86, BRICK, ao=0.06, lip=0.04)
    extrude(col, "firebox-roof", rect(-0.70, -0.10, -0.56, 0.30), "z", 0.46, 0.60, BRICK, shade=-1, ao=0.04, lip=0.03)
    for zz in (0.30, 0.40):
        flat(col, "joint", [(-0.34, zz), (-0.02, zz), (-0.02, zz + 0.02), (-0.34, zz + 0.02)], "y", -0.675, -0.66, "brick_1")
    for zz in (0.55, 0.66, 0.77):
        flat(col, "joint-step", [(0.04, zz), (0.70, zz), (0.70, zz + 0.02), (0.04, zz + 0.02)], "y", -0.675, -0.66, "brick_1")
    for yy in (-0.45, -0.10, 0.25, 0.60):
        flat(col, "joint-side", [(yy - 0.02, 0.52), (yy + 0.02, 0.52), (yy + 0.02, 0.82), (yy - 0.02, 0.82)], "x", 0.74, 0.76, "brick_m1")
    extrude(col, "annex-left", diag_rect_plan(-1.62, -0.70, -0.30, 0.30), "z", 0.0, 0.58, BRICK, ao=0.06, lip=0.04)
    # Furnace mouth on the viewer-facing wall of the left annex (it stands left of the upgrade glyph box): a steel frame, the opening and the glow, flat palette tones.
    def face(name, s0, s1, z0, z1, tone, depth):
        diag_prism(col, name, [(s0, z0), (s1, z0), (s1, z1), (s0, z1)], 0.30, 0.30 + depth, [tone] * 6)

    face("mouth-frame", -1.54, -0.78, 0.07, 0.50, "steel_2", 0.02)
    face("mouth", -1.48, -0.84, 0.12, 0.45, "dim_0", 0.04)
    # The glow swells in steps (one amber step per frame at most): a small amber_2 core, the full opening in amber_2 with an amber_1 heart, then amber_0 in the middle and a spill on the hearth.
    if level == 1:
        face("mouth-glow", -1.36, -0.96, 0.19, 0.38, "amber_2", 0.05)
    if level >= 2:
        face("mouth-glow", -1.48, -0.84, 0.12, 0.45, "amber_2", 0.05)
        face("mouth-heart", -1.40, -0.92, 0.17, 0.40, "amber_1", 0.06)
    if level >= 3:
        face("mouth-core", -1.32, -1.00, 0.22, 0.35, "amber_0", 0.07)
    face("hearth", -1.54, -0.78, 0.07, 0.12, "steel_1", 0.07)
    if level >= 3:
        face("hearth-spill", -1.46, -0.86, 0.07, 0.11, "amber_2", 0.08)
    extrude(col, "annex-right", diag_rect_plan(0.70, 1.58, -0.30, 0.30), "z", 0.0, 0.50, BRICK, ao=0.06, lip=0.04)
    sx, sy = 0.94, 0.94
    extrude(col, "stack-collar", ngon(0.24, 10, sx, sy), "z", 0.50, 0.62, STEEL, lip=0.05)
    extrude(col, "stack", ngon(0.18, 10, sx, sy), "z", 0.62, 1.52, STEEL)
    for zz in (1.00, 1.24):
        extrude(col, "stack-band", ngon(0.205, 10, sx, sy), "z", zz, zz + 0.07, STEEL, lip=0.03)
    extrude(col, "stack-rim", ngon(0.24, 10, sx, sy), "z", 1.52, 1.62, STEEL, lip=0.05)
    for k in range(3):
        flat(col, "vent", rect(-0.62 + 0.18 * k, -0.50 + 0.18 * k, -0.42, -0.12), "z", 0.60, 0.62, "dim_0")
    extrude(col, "lamp-post", rect(-0.86, -0.80, -0.58, -0.52), "z", 0.46, 0.82, STEEL, shade=-1)
    body_id, core_id = ("lit_0", "lit_1") if lamp_on else ("steel_m1", "steel_2")
    flat(col, "lamp-body", rect(-0.90, -0.76, -0.62, -0.48), "z", 0.82, 0.94, body_id)
    flat(col, "lamp-core", rect(-0.87, -0.79, -0.59, -0.51), "z", 0.94, 0.99, core_id)
    if frame != STILL:
        # Exhaust: one smoke puff per half beat, born on the stack rim and rising 6 px per frame (four frames), growing; the stack itself never changes.
        age = frame % 4
        z0 = 1.60 + age * PUFF_STEP_Z
        extrude(col, "plume", ngon(0.11 + 0.025 * age, 8, sx, sy), "z", z0, z0 + 0.12 + 0.02 * age, SMOKE, shade=0)


# ------------------------------------------------------------------------------------------------------------------ press

PLATEN_Z = [1.50, 1.46, 1.22, 0.86, 0.50, 0.86, 1.22, 1.40, 1.50]   # platen underside: top (0-1), drops (2-3), strikes on 4, rises (5-7)
DUST = [0, 0, 0, 0, 0, 1, 1, 0, 0]                                   # a 2-frame dust puff after the strike


def build_press(col, frame):
    """A portal press: two slim columns joined by a crossbeam that passes above the marker keep-out (underside above U 68), a platen on a ram left of the keep-out
    (screen R -52..-35) with a bed under it, a hydraulic cabinet at the right. The columns stand at R -63 and +27 on the diagonal x = y; the keep-out stays void."""
    lamp_on = frame != STILL
    c1, c2 = -0.93, 0.40
    extrude(col, "slab", diag_rect_plan(-1.58, 0.92, -0.66, 0.66), "z", 0.0, 0.16, STEEL, shade=-1, ao=0.04, lip=0.03)
    extrude(col, "bed", diag_rect_plan(-1.14, -0.68, -0.40, 0.40), "z", 0.16, 0.42, STEEL, ao=0.04, lip=0.04)
    flat(col, "bed-top", diag_rect_plan(-1.08, -0.74, -0.32, 0.32), "z", 0.42, 0.435, "steel_2")
    for cx, name in ((c1, "col-a"), (c2, "col-b")):
        extrude(col, name + "-foot", rect(cx - 0.17, cx + 0.17, cx - 0.17, cx + 0.17), "z", 0.16, 0.34, STEEL, shade=-1, ao=0.03, lip=0.03)
        extrude(col, name, rect(cx - 0.12, cx + 0.12, cx - 0.12, cx + 0.12), "z", 0.34, 2.00, STEEL, ao=0.05, lip=0.03)
        extrude(col, name + "-cap", rect(cx - 0.15, cx + 0.15, cx - 0.15, cx + 0.15), "z", 2.00, 2.10, STEEL, lip=0.04)
        for zz in (0.70, 1.15):
            extrude(col, name + "-band", rect(cx - 0.145, cx + 0.145, cx - 0.145, cx + 0.145), "z", zz, zz + 0.06, STEEL, shade=-1, lip=0.02)
    extrude(col, "beam", diag_rect_plan(-1.50, 0.62, -0.12, 0.12), "z", 1.76, 2.00, STEEL, ao=0.03, lip=0.03)
    flat(col, "beam-plate", diag_rect_plan(-1.30, 0.44, -0.13, 0.13), "z", 2.00, 2.015, "steel_2")
    for dt in (-0.12, 0.12):
        extrude(col, "rod", diag_rect_plan(-0.92, -0.86, dt - 0.02, dt + 0.02), "z", 0.44, 1.76, STEEL, shade=-1)
    pz = PLATEN_Z[frame]
    extrude(col, "ram", diag_rect_plan(-0.92, -0.84, -0.05, 0.05), "z", pz + 0.12, 1.76, COPPER, moving=True)
    extrude(col, "platen", diag_rect_plan(-1.00, -0.74, -0.30, 0.30), "z", pz, pz + 0.12, STEEL, moving=True, shade=1, lip=0.02)
    flat(col, "platen-face", diag_rect_plan(-0.98, -0.76, -0.28, 0.28), "z", pz - 0.02, pz, "copper_2", moving=True)
    if DUST[frame]:
        for sd in (-1.18, -0.64):
            flat(col, "dust", diag_rect_plan(sd - 0.05, sd + 0.05, -0.16, 0.16), "z", 0.435, 0.50 + 0.03 * frame, "steel_3")
    extrude(col, "cabinet", diag_rect_plan(0.56, 0.96, -0.30, 0.30), "z", 0.16, 0.66, STEEL, ao=0.04, lip=0.03)
    extrude(col, "cabinet-top", diag_rect_plan(0.62, 0.90, -0.22, 0.22), "z", 0.66, 0.78, COPPER, lip=0.03)
    extrude(col, "pump", diag_rect_plan(-0.30, 0.20, -0.28, 0.28), "z", 0.16, 0.46, STEEL, shade=-1, ao=0.04, lip=0.03)
    extrude(col, "lamp-post", diag_rect_plan(0.04, 0.10, 0.36, 0.42), "z", 0.16, 0.62, STEEL, shade=-1)
    body_id, core_id = ("lit_0", "lit_1") if lamp_on else ("steel_m1", "steel_2")
    flat(col, "lamp-body", diag_rect_plan(-0.02, 0.16, 0.30, 0.48), "z", 0.62, 0.74, body_id)
    flat(col, "lamp-core", diag_rect_plan(0.02, 0.12, 0.34, 0.44), "z", 0.74, 0.79, core_id)


# ------------------------------------------------------------------------------------------------------------------ assembler

ARM_THETA1 = [100, 108, 118, 128, 132, 132, 122, 108, 100]     # upper-arm angle from the screen-right axis (up positive): sweeps to the table on 0-3, holds, returns on 6-7
ARM_THETA2 = [-78, -80, -82, -84, -86, -86, -82, -79, -78]     # forearm angle: the tool tip stays left of screen R -40 (outside the keep-out columns)
SPARK = [0, 0, 0, 0, 1, 1, 0, 0, 0]
GEAR_STEP_DEG = 5.625                                          # eight teeth: one tooth per 1.0 s loop (45 degrees), an eighth of a tooth per frame, so every frame differs and the loop closes
ARM_S0, ARM_Z0, ARM_L1, ARM_L2 = -0.95, 0.80, 0.62, 0.50


def arm_points(frame):
    t1, t2 = math.radians(ARM_THETA1[frame]), math.radians(ARM_THETA2[frame])
    s1, z1 = ARM_S0 + ARM_L1 * math.cos(t1), ARM_Z0 + ARM_L1 * math.sin(t1)
    s2, z2 = s1 + ARM_L2 * math.cos(t2), z1 + ARM_L2 * math.sin(t2)
    return (ARM_S0, ARM_Z0), (s1, z1), (s2, z2)


def build_assembler(col, frame):
    """A compact teal cell (low box, centre and right), a work table and a jointed two-segment arm at the left (every arm point left of screen R -40, outside the
    keep-out columns), a gear wheel on the right flank and a work lamp on the roof."""
    lamp_on = frame != STILL
    extrude(col, "plinth", rect(-0.40, 0.84, -0.66, 0.56), "z", 0.0, 0.14, STEEL, shade=-1, ao=0.04, lip=0.03)
    extrude(col, "deck", diag_rect_plan(-1.58, -0.56, -0.46, 0.46), "z", 0.0, 0.14, STEEL, shade=-1, ao=0.04, lip=0.03)
    extrude(col, "cell", rect(-0.30, 0.76, -0.50, 0.46), "z", 0.14, 0.68, TEAL, ao=0.06, lip=0.04)
    extrude(col, "cell-roof", rect(0.12, 0.58, -0.26, 0.34), "z", 0.68, 0.84, TEAL, ao=0.04, lip=0.04)
    flat(col, "door", [(-0.24, 0.22), (0.10, 0.22), (0.10, 0.58), (-0.24, 0.58)], "y", -0.515, -0.50, "teal_m0")
    flat(col, "window", [(-0.18, 0.32), (0.02, 0.32), (0.02, 0.48), (-0.18, 0.48)], "y", -0.53, -0.50, "dim_0")
    for zz in (0.34, 0.42, 0.50):
        flat(col, "vent", [(-0.20, zz), (0.02, zz), (0.02, zz + 0.03), (-0.20, zz + 0.03)], "x", 0.76, 0.78, "dim_0")
    for ds in (-1.46, -1.12):
        for dt in (-0.26, 0.26):
            extrude(col, "table-leg", diag_rect_plan(ds - 0.04, ds + 0.04, dt - 0.04, dt + 0.04), "z", 0.14, 0.36, STEEL, shade=-1)
    extrude(col, "table", diag_rect_plan(-1.52, -1.06, -0.32, 0.32), "z", 0.36, 0.46, STEEL, lip=0.03)
    extrude(col, "workpiece", diag_rect_plan(-1.42, -1.20, -0.12, 0.12), "z", 0.46, 0.60, STEEL, shade=1, lip=0.02)
    extrude(col, "pedestal", diag_rect_plan(ARM_S0 - 0.10, ARM_S0 + 0.10, -0.10, 0.10), "z", 0.14, 0.76, TEAL, ao=0.05, lip=0.03)
    (s0, z0), (s1, z1), (s2, z2) = arm_points(frame)

    def seg(a, b, w):
        dx, dz = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dz)
        nx, nz = -dz / ln * w / 2.0, dx / ln * w / 2.0
        return [(a[0] + nx, a[1] + nz), (b[0] + nx, b[1] + nz), (b[0] - nx, b[1] - nz), (a[0] - nx, a[1] - nz)]

    def disc(cs, cz, r):
        return [(cs + r * math.cos(k * math.pi / 6), cz + r * math.sin(k * math.pi / 6)) for k in range(12)]

    diag_prism(col, "upper-arm", seg((s0, z0), (s1, z1), 0.17), -0.07, 0.07, TEAL, moving=True)
    diag_prism(col, "shoulder", disc(s0, z0, 0.12), -0.10, 0.10, STEEL, moving=True)
    diag_prism(col, "elbow", disc(s1, z1, 0.10), -0.10, 0.10, STEEL, moving=True)
    diag_prism(col, "forearm", seg((s1, z1), (s2, z2), 0.13), -0.05, 0.05, STEEL, moving=True)
    diag_prism(col, "tool", [(s2 - 0.05, z2), (s2 + 0.05, z2), (s2 + 0.03, z2 - 0.17), (s2 - 0.03, z2 - 0.17)], -0.04, 0.04, COPPER, moving=True)
    if SPARK[frame]:
        for ds, dz in ((-0.10, -0.20), (0.09, -0.15)):
            diag_prism(col, "spark", [(s2 + ds - 0.03, z2 + dz - 0.03), (s2 + ds + 0.03, z2 + dz - 0.03), (s2 + ds + 0.03, z2 + dz + 0.03), (s2 + ds - 0.03, z2 + dz + 0.03)],
                       -0.03, 0.03, ["steel_3"] * 6, moving=True)
    gear(col, "gear", 0.00, 0.40, 0.25, 0.19, 8, GEAR_STEP_DEG * frame, 0.78, 0.07, STEEL, moving=True)
    extrude(col, "gear-hub", ngon(0.07, 8, 0.0, 0.40), "x", 0.78, 0.90, COPPER, moving=True)
    extrude(col, "lamp-bracket", rect(0.40, 0.46, 0.06, 0.12), "z", 0.84, 0.96, STEEL, shade=-1)
    body_id, core_id = ("lit_0", "lit_1") if lamp_on else ("steel_m1", "steel_2")
    flat(col, "lamp-body", rect(0.37, 0.49, 0.03, 0.15), "z", 0.96, 1.08, body_id)
    flat(col, "lamp-core", rect(0.40, 0.46, 0.06, 0.12), "z", 1.08, 1.13, core_id)


# ------------------------------------------------------------------------------------------------------------------ miner stage 1 and finish tier 1

def build_miner_s1(col, frame):
    """Build-out stage 1 of the Miner (FR-027a): the reviewed stage-0 Miner plus a second exhaust stack on the cab, a rear coolant tank and a gusset on the boom shoulder."""
    L["build_miner"](col, frame)
    extrude(col, "stack2", ngon(0.075, 10, 0.44, 0.62), "z", 1.04, 1.36, STEEL, shade=-1)
    extrude(col, "stack2-cap", ngon(0.115, 10, 0.44, 0.62), "z", 1.36, 1.43, COPPER, lip=0.04)
    extrude(col, "tank", rect(0.02, 0.50, 0.84, 1.10), "z", 0.20, 0.62, STEEL, ao=0.05, lip=0.04)
    for xx in (0.12, 0.28, 0.42):
        flat(col, "tank-rib", [(xx - 0.02, 0.24), (xx + 0.02, 0.24), (xx + 0.02, 0.58), (xx - 0.02, 0.58)], "y", 1.10, 1.12, "steel_2")
    j0 = (-0.46, 0.62)
    flat(col, "gusset", [(j0[0] - 0.02, j0[1] - 0.08), (j0[0] - 0.30, j0[1] - 0.02), (j0[0] - 0.04, j0[1] + 0.30)], "x", 0.19, 0.215, "copper_1", moving=True)


def build_miner_t1(col, frame):
    """Finish tier 1 of the Miner (FR-027c): the same machine and silhouette with a refined finish that reads at half scale: a lit steel rail along the plinth and the hull front, copper
    trim bands on the hull front, the cab and the right wall, a nameplate, a brass ring on the stack and a polished boom band."""
    L["build_miner"](col, frame)
    ext = L["EXTENSION"][frame]
    flat(col, "trim-plinth", rect(-0.36, 0.68, -0.66, -0.62), "z", 0.20, 0.215, "steel_3")
    flat(col, "trim-plinth-side", rect(0.64, 0.68, -0.66, 0.86), "z", 0.20, 0.215, "steel_3")
    flat(col, "trim-hull", [(-0.58, 0.215), (0.80, 0.215), (0.80, 0.265), (-0.58, 0.265)], "y", -0.625, -0.60, "steel_3")
    flat(col, "trim-hull-copper", [(-0.58, 0.40), (0.80, 0.40), (0.80, 0.44), (-0.58, 0.44)], "y", -0.625, -0.60, "copper_2")
    flat(col, "plaque", [(0.28, 0.30), (0.48, 0.30), (0.48, 0.38), (0.28, 0.38)], "y", -0.635, -0.60, "steel_3")
    flat(col, "trim-cab", rect(0.22, 0.58, 0.22, 0.26), "z", 1.04, 1.055, "steel_3")
    flat(col, "trim-cab-copper", [(0.24, 0.90), (0.56, 0.90), (0.56, 0.94), (0.24, 0.94)], "y", 0.205, 0.225, "copper_2")
    flat(col, "trim-side", [(-0.40, 0.46), (0.80, 0.46), (0.80, 0.50), (-0.40, 0.50)], "x", 0.62, 0.65, "copper_2")
    extrude(col, "stack-ring", ngon(0.105, 10, 0.06, 0.62), "z", 0.74, 0.80, COPPER, lip=0.03)
    flat(col, "boom-band", beam((-0.46, 0.62), (-1.72 - 0.8 * ext, 1.95 - 1.0 * ext), 0.10), "x", 0.17, 0.19, "copper_3", moving=True)


# ------------------------------------------------------------------------------------------------------------------ depot

DEPOT_LEVELS = ["empty", "low", "high", "full"]


def build_depot(col, level_index):
    """The Depot (WB purpose list item 11): a concrete housing on a steel slab with an open hopper, a copper collar, vents, a ladder rail and a work lamp.
    The fill state is the SHAPE of the contents (never colour alone): empty bin, a low heap, crates to the rim, crates heaped above the rim."""
    extrude(col, "slab", rect(-1.30, 1.22, -1.00, 1.04), "z", 0.0, 0.12, STEEL, shade=-1, ao=0.03, lip=0.03)
    extrude(col, "housing", rect(-1.12, 1.12, -0.86, 0.86), "z", 0.12, 0.74, CONCRETE, ao=0.07, lip=0.05)
    flat(col, "bin-floor", rect(-0.84, 0.84, -0.58, 0.58), "z", 0.74, 0.76, "dim_0")
    extrude(col, "collar-back", rect(-0.90, 0.90, 0.52, 0.64), "z", 0.74, 0.88, COPPER, lip=0.03)
    extrude(col, "collar-left", rect(-0.90, -0.78, -0.64, 0.64), "z", 0.74, 0.88, COPPER, lip=0.03)
    extrude(col, "collar-front", rect(-0.90, 0.90, -0.64, -0.52), "z", 0.74, 0.88, COPPER, lip=0.03)
    extrude(col, "collar-right", rect(0.78, 0.90, -0.64, 0.64), "z", 0.74, 0.88, COPPER, lip=0.03)
    crates = {
        0: [],
        1: [(-0.30, 0.00, 0.78, 0.30)],
        2: [(-0.55, -0.15, 0.78, 0.30), (0.05, 0.15, 0.78, 0.30), (-0.25, 0.05, 1.08, 0.30)],
        3: [(-0.62, -0.20, 0.78, 0.34), (0.00, 0.20, 0.78, 0.34), (-0.40, 0.10, 1.12, 0.34), (-0.05, -0.02, 1.46, 0.34)],
    }[level_index]
    for k, (cx, cy, z0, h) in enumerate(crates):
        half = 0.26
        extrude(col, "crate%d" % k, rect(cx - half, cx + half, cy - half, cy + half), "z", z0, z0 + h, STEEL, shade=1 if k % 2 else 0, lip=0.03)
    for k in range(4):
        flat(col, "vent", [(-0.80 + 0.30 * k, 0.30), (-0.62 + 0.30 * k, 0.30), (-0.62 + 0.30 * k, 0.60), (-0.80 + 0.30 * k, 0.60)], "y", -0.88, -0.86, "conc_1")
    for k in range(5):
        zz = 0.20 + 0.10 * k
        flat(col, "rung", [(-0.90, zz), (-0.70, zz), (-0.70, zz + 0.03), (-0.90, zz + 0.03)], "y", -0.89, -0.86, "steel_3")
    extrude(col, "rail-a", rect(-0.93, -0.89, -0.92, -0.86), "z", 0.12, 0.98, STEEL, shade=-1)
    extrude(col, "rail-b", rect(-0.71, -0.67, -0.92, -0.86), "z", 0.12, 0.98, STEEL, shade=-1)
    extrude(col, "lamp-post", rect(0.92, 0.98, 0.70, 0.76), "z", 0.74, 1.30, STEEL, shade=-1)
    flat(col, "lamp-body", rect(0.88, 1.02, 0.66, 0.80), "z", 1.30, 1.42, "lit_0")
    flat(col, "lamp-core", rect(0.91, 0.99, 0.69, 0.77), "z", 1.42, 1.47, "lit_1")


# ------------------------------------------------------------------------------------------------------------------ driver

KEEP_CLEAR = {
    "smelter": ("mouth", "hearth"),
    "press": ("bed", "platen", "ram", "col-a-foot", "dust"),
    "assembler": ("table", "workpiece"),
}

MACHINES = {
    "smelter": (build_smelter, FRAMES + 1),
    "press": (build_press, FRAMES + 1),
    "assembler": (build_assembler, FRAMES + 1),
    "miner-s1": (build_miner_s1, FRAMES + 1),
    "miner-t1": (build_miner_t1, FRAMES + 1),
    "depot": (build_depot, len(DEPOT_LEVELS)),
}


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        h.update(f.read())
    return h.hexdigest()


def main():
    args = rc.args_after_dashes()
    opts = {"machine": None, "out": "raw", "threads": None}
    i = 0
    while i < len(args):
        if args[i] in ("--machine", "--out", "--threads") and i + 1 < len(args):
            opts[args[i][2:]] = args[i + 1]
            i += 2
        else:
            raise SystemExit("a_machines_render.py: unknown or incomplete option " + args[i])
    if opts["machine"] not in MACHINES:
        raise SystemExit("a_machines_render.py: --machine one of " + ", ".join(sorted(MACHINES)))
    builder, count = MACHINES[opts["machine"]]
    scene = bpy.context.scene
    bad = rc.check_rig(scene)
    if bad:
        raise SystemExit("a_machines_render.py: rig violates the contract:\n  " + "\n  ".join(bad))
    rig_path = bpy.data.filepath
    for proj in rc.CAMERAS:
        scene.objects[rc.key_name(proj)].hide_render = True
    scene.camera = scene.objects[rc.CAMERAS[PROJECTION]["name"]]
    scene.render.resolution_x = scene.render.resolution_y = RENDER_PX
    scene.view_settings.view_transform = "Standard"
    scene.render.dither_intensity = 0.0
    if opts["threads"]:
        scene.render.threads_mode = "FIXED"
        scene.render.threads = int(opts["threads"])
    out_dir = os.path.abspath(opts["out"])
    os.makedirs(out_dir, exist_ok=True)
    holdout, white = L["holdout_mat"](), L["white_mat"]()
    t0 = time.perf_counter()
    outputs = []
    for frame in range(count):
        col = bpy.data.collections.new("subject-%02d" % frame)
        scene.collection.children.link(col)
        builder(col, frame)
        name = "%s-%02d" % (opts["machine"], frame)
        png = os.path.join(out_dir, name + ".png")
        scene.render.filepath = png
        bpy.ops.render.render(write_still=True)
        for ob in col.objects:
            for k in range(len(ob.data.materials)):
                ob.data.materials[k] = white if ob.get("moving") else holdout
        mask = os.path.join(out_dir, name + ".moving.png")
        scene.render.filepath = mask
        bpy.ops.render.render(write_still=True)
        # Keep-clear mask: the parts the upgrade glyph must not hide (the animated parts, the Press bed and foot, the Assembler table, the Smelter mouth).
        for ob in col.objects:
            clear = ob.get("moving") or ob.name.startswith(KEEP_CLEAR.get(opts["machine"], ()))
            for k in range(len(ob.data.materials)):
                ob.data.materials[k] = white if clear else holdout
        keep = os.path.join(out_dir, name + ".keep.png")
        scene.render.filepath = keep
        bpy.ops.render.render(write_still=True)
        outputs.append({"frame": frame, "beauty": os.path.basename(png), "beautySha256": sha256(png),
                        "moving": os.path.basename(mask), "movingSha256": sha256(mask),
                        "keep": os.path.basename(keep), "keepSha256": sha256(keep)})
        for ob in list(col.objects):
            data = ob.data
            bpy.data.objects.remove(ob, do_unlink=True)
            bpy.data.meshes.remove(data)
        bpy.data.collections.remove(col)
    seconds = round(time.perf_counter() - t0, 3)
    cam = scene.objects[rc.CAMERAS[PROJECTION]["name"]].data
    info = {
        "tools": {"blender": {"version": bpy.app.version_string, "hash": bpy.app.build_hash.decode(), "addons": []}},
        "parameters": {"rigVersion": rc.RIG_VERSION, "rigFile": os.path.basename(rig_path), "rigSha256": sha256(rig_path),
                       "renderScript": "art-source/f007/prototype/A/machines/a_machines_render.py", "renderScriptSha256": sha256(os.path.abspath(__file__)),
                       "libraryScript": "art-source/f007/prototype/A/miner/miner_render.py", "libraryScriptSha256": sha256(os.path.abspath(MINER_SCRIPT)),
                       "machine": opts["machine"], "projection": PROJECTION, "engine": "CYCLES/CPU", "seed": rc.SEED, "samples": rc.SAMPLES, "denoiser": False,
                       "renderPx": RENDER_PX, "orthoScale": round(cam.ortho_scale, 5), "renderPxPerWorldUnit": round(RENDER_PX / cam.ortho_scale, 4),
                       "threads": opts["threads"] or "auto", "materials": "emission, exact palette colours"},
        "renderSeconds": seconds, "outputs": outputs,
    }
    with open(os.path.join(out_dir, "render-info.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    print("RENDER-OK", out_dir, "%.3fs" % seconds)


main()
