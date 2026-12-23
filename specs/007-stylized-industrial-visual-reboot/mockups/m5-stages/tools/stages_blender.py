"""F007 build-out stage mockups (FR-027a): the X4 Miner and Smelter at stages 0 to 3 in three directions.

A "add-ons": the machine stays as it is and gains parts around it.
B "grows":   the same parts, and the machine itself gets taller and heavier.
C "rebuilt": stages 2 and 3 give the machine a new main body.
D "grows and is rebuilt": the owner's mix of B and C (2026-12-22): it grows at every stage and has the new main body from stage 2.

Run: blender -b --factory-startup -P stages_blender.py -- none <out_dir>     with X4_TOOL=<path of x4_blender.py>
Mockups only: no game asset is produced here.
"""
import os

X4 = os.path.abspath(os.environ["X4_TOOL"])
__file__ = X4                                             # the X4 tool resolves its own X3/D2 sources next to itself
exec(compile(open(X4, encoding="utf-8").read(), X4, "exec"), globals())   # noqa: S102 - committed project code
OUT = X4OUT
ONLY_CELLS = [c for c in os.environ.get("CELLS", "").split(",") if c]
MAST = ("leg", "brace", "diag", "rail", "crown", "cheek", "gearbox", "gear_band", "motor", "carriage", "hose", "lamp", "cable", "string")


def base_name(ob):
    return ob.name.split(".0")[0]


def railing(root, pts, z, h=0.24, mat="x4_brass"):
    for a in pts:
        tube("post", [(a[0], a[1], z), (a[0], a[1], z + h)], 0.016, mat, root, seg=6)
    for lv in (0.55, 1.0):
        tube("handrail", [(p[0], p[1], z + h * lv) for p in pts], 0.015, mat, root, seg=6)


def stretch(root, names, s, wheel=None):
    """Taller parts: tubes stretch along Z, placed parts move up."""
    for ob in list(root.children):
        if not base_name(ob).startswith(names):
            continue
        if ob.location.length > 1e-6:
            ob.location.z = 0.27 + (ob.location.z - 0.27) * s
        else:
            ob.scale.z = s
    for ob in root.children:
        if wheel and base_name(ob).startswith(wheel):
            ob.location.z = 0.27 + (ob.location.z - 0.27) * s


# ------------------------------------------------------------------ Miner parts
def miner_exhaust2(r):
    tube("ex2", [(0.62, 0.40, 1.08), (0.62, 0.40, 1.70), (0.70, 0.50, 1.86), (0.70, 0.50, 2.05)], 0.06, "x4_copper", r, seg=14, fillet=0.12)
    lathe("ex2cap", [(0.0, 0.0), (0.08, 0.0), (0.10, 0.08), (0.0, 0.10)], (0.70, 0.50, 2.03), "x4_soot", r, seg=14)


def miner_pipes(r):
    for i in range(3):
        tube(f"rod{i}", [(-0.05, -0.92 - 0.10 * (i % 2), 0.20 + 0.075 * i), (1.02, -0.92 - 0.10 * (i % 2), 0.20 + 0.075 * i)], 0.045, "x4_steel", r, seg=10)
    for x in (0.12, 0.85):
        rbox("rackfoot", 0.07, 0.34, 0.16, (x, -0.96, 0.0), "x4_steel_dk", r, r=0.02)


def miner_hopper(r, s=1.0):
    x, y = -1.0, -0.86
    lathe("hopper", [(0.10, 0.0), (0.16, 0.0), (0.42 * s, 0.34), (0.44 * s, 0.62 * s), (0.40 * s, 0.62 * s), (0.38 * s, 0.36), (0.10, 0.05)],
          (x, y, 0.42), "x4_teal", r, seg=20, closed=True)
    ring("hoprim", 0.43 * s, 0.03, 0.62 * s, (x, y, 0.42), "x4_brass", r, seg=24)
    lumpy("hopore", 0.36 * s, 0.22, (x, y, 0.42 + 0.50 * s), "x4_ore", r, seed=4, sub=2)
    for a in (45, 135, 225, 315):
        c, d = math.cos(math.radians(a)), math.sin(math.radians(a))
        tube("hopleg", [(x + 0.34 * c, y + 0.34 * d, 0.0), (x + 0.34 * c, y + 0.34 * d, 0.80)], 0.035, "x4_steel_dk", r, seg=8)
    tube("chute", [(-0.62, -0.10, 1.38), (-0.90, -0.66, 0.42 + 0.72 * s)], 0.09, "x4_steel", r, seg=10)


def miner_platform(r, z):
    x0, x1, y0, y1 = -1.08, -0.04, -0.60, 0.56
    rbox("deck", x1 - x0, y1 - y0, 0.06, ((x0 + x1) / 2, (y0 + y1) / 2, z), "x4_steel", r, r=0.015, seg=2)
    railing(r, [(x1, y0, 0), (x0, y0, 0), (x0, y1, 0)], z + 0.06)


def miner_tank2(r):
    tube("drum", [(0.35, -0.86, 0.46), (0.98, -0.86, 0.46)], 0.20, "x4_copper", r, seg=20)
    for x in (0.42, 0.90):
        ring("drumband", 0.205, 0.02, 0.0, (x, -0.86, 0.46), "x4_steel_dk", r, seg=20).rotation_euler = (0, math.radians(90), 0)
        rbox("drumfoot", 0.08, 0.34, 0.26, (x, -0.86, 0.0), "x4_steel_dk", r, r=0.02)


def miner_lamps(r, top):
    for sx in (-0.30, 0.30):
        lathe("work", [(0.0, 0.0), (0.05, 0.0), (0.07, 0.08), (0.0, 0.08)], (-0.56 + sx, -0.30, top), "x4_steel_dk", r, seg=12, rot=(math.radians(120), 0, 0))
        lathe("worklens", [(0.0, 0.0), (0.06, 0.0), (0.0, 0.012)], (-0.56 + sx, -0.375, top - 0.045), "x4_bulb", r, seg=12, rot=(math.radians(120), 0, 0), bevel=None)


def miner_headframe(r, big, top=None, foot=1.35):
    top = top or (2.95 if big else 2.45)
    for sy in (-0.40, 0.40):
        tube("aleg", [(-0.66, sy * 0.55, top), (0.98, sy * foot, 0.30)], 0.085, "x4_teal", r, seg=14)
        tube("fleg", [(-0.66, sy * 0.55, top), (-1.02, sy * 1.35, 0.27)], 0.085, "x4_teal", r, seg=14)
    for f in (0.35, 0.65):
        x = -0.66 + 1.64 * f
        z = top + (0.30 - top) * f
        w = 0.22 + 0.32 * f
        tube("cross", [(x, -w, z), (x, w, z)], 0.04, "x4_steel_dk", r, seg=8)
    wr = 0.62 if big else 0.46
    w = empty("BigWheel", (-0.66, 0.0, top + 0.12), r)
    w.rotation_euler = (0, 0, math.radians(90))
    lathe("bigrim", [(wr - 0.10, -0.06), (wr, -0.06), (wr - 0.03, 0.0), (wr, 0.06), (wr - 0.10, 0.06)], (0, 0, 0), "x4_copper", w, seg=36,
          rot=(0, math.radians(90), 0), closed=True)
    for k in range(6):
        a = math.pi * k / 3
        tube("bigspoke", [(0, 0, 0), (0, (wr - 0.08) * math.cos(a), (wr - 0.08) * math.sin(a))], 0.028, "x4_copper", w, seg=8)
    lathe("bighub", [(0.0, -0.09), (0.09, -0.09), (0.09, 0.09), (0.0, 0.09)], (0, 0, 0), "x4_steel_dk", w, seg=16, rot=(0, math.radians(90), 0))


def drop(root, names):
    for ob in [o for o in bpy.data.objects if is_under(o, root) and base_name(o).startswith(names)]:
        bpy.data.objects.remove(ob, do_unlink=True)


def miner(root, v, s):
    x4_miner(root)
    k = 1.0
    if v in "BD":
        k = (1.0, 1.14, 1.28, 1.44)[s]
        stretch(root, MAST, k, wheel="Wheel")
    if v == "C" and s >= 2:
        drop(root, ("leg", "foot", "brace", "diag", "crown", "cheek", "lamp", "cable", "sheave", "hub", "spoke"))
        miner_headframe(root, s == 3)
    if v == "D" and s >= 2:
        drop(root, ("leg", "foot", "brace", "diag", "crown", "cheek", "lamp", "cable", "hose", "sheave", "hub", "spoke"))
        miner_headframe(root, s == 3, 3.0 if s == 2 else 3.45, 1.78)
    if s >= 1:
        miner_exhaust2(root)
        miner_pipes(root) if s < 3 or v == "A" else miner_tank2(root)
    if s >= 2:
        drop(root, ("ore_bed", "rock"))
        miner_hopper(root, 1.0 if v == "A" else (1.08 if s == 2 else 1.2))
    if s >= 3:
        miner_platform(root, 0.27 + 1.25 * k)
        if v in "AB":
            miner_lamps(root, 0.27 + 1.72 * k)
        if v in "BD":
            rbox("engine_up", 0.72, 0.72, 0.34, (0.42, 0.05, 1.14), "x4_teal", root, r=0.08, seg=3)
            rbox("engine_up_cap", 0.80, 0.80, 0.08, (0.42, 0.05, 1.46), "x4_cream", root, r=0.03, seg=3)


# ------------------------------------------------------------------ Smelter parts
def smelter_hopper(r, z):
    lathe("chg", [(0.12, 0.0), (0.18, 0.0), (0.40, 0.26), (0.40, 0.34), (0.36, 0.34), (0.35, 0.27), (0.12, 0.05)], (-0.58, 0.05, z), "x4_steel", r, seg=20, closed=True)
    lumpy("chgore", 0.32, 0.18, (-0.58, 0.05, z + 0.24), "x4_ore", r, seed=8, sub=2)
    tube("chgpipe", [(-0.58, 0.05, z + 0.04), (-0.44, 0.03, z - 0.24)], 0.10, "x4_iron", r, seg=12)
    for sy in (-0.12, 0.22):
        tube("skip", [(-1.22, sy, 0.10), (-0.72, sy, z + 0.20)], 0.028, "x4_steel_dk", r, seg=8)
    for f in (0.2, 0.4, 0.6, 0.8):
        x, zz = -1.22 + 0.50 * f, 0.10 + (z + 0.10) * f
        tube("tie", [(x, -0.12, zz), (x, 0.22, zz)], 0.018, "x4_steel_dk", r, seg=6)


def smelter_tower(r, h, rad=0.30):
    """The hot-blast stove takes the place of the hand bellows (left), with its hot-air line into the furnace."""
    drop(r, ("bellows", "board", "pleats", "air_pipe", "tuyere"))
    tx, ty = -0.92, 0.74
    lathe("stove", [(0.0, 0.0), (rad, 0.0), (rad, h - 0.22), (rad * 0.8, h - 0.08), (rad * 0.4, h), (0.0, h + 0.02)], (tx, ty, 0.0), "x4_steel", r, seg=24)
    for f in (0.3, 0.62, 0.9):
        ring("stoveband", rad + 0.012, 0.025, (h - 0.22) * f, (tx, ty, 0.0), "x4_brass", r, seg=24)
    tube("hotline", [(tx + 0.10, ty - 0.08, 1.12), (-0.40, 0.34, 1.12)], 0.09, "x4_copper", r, seg=12)


def smelter_platform(r, z, R):
    lathe("ringdeck", [(R - 0.22, 0.0), (R, 0.0), (R, 0.05), (R - 0.22, 0.05)], (0, 0, z), "x4_steel", r, seg=32, closed=True)
    pts = [(R * 0.97 * math.cos(math.radians(a)), R * 0.97 * math.sin(math.radians(a)), 0) for a in range(150, 391, 24)]
    railing(r, pts, z + 0.05)


def smelter_shaft(r, big):
    h = 2.65 if big else 2.25
    prof = [(0.0, 0.22), (0.84, 0.22), (0.86, 0.62), (0.80, 0.95), (0.86, 1.10), (0.76, 1.45), (0.56, h - 0.32), (0.42, h), (0.0, h)]
    lathe("shaft", prof, (0, 0, 0), "x4_iron", r, seg=32, bevel=(0.02, 2, 30))
    lathe("hearth", [(0.0, 0.22), (0.90, 0.22), (0.90, 0.40), (0.88, 0.60), (0.0, 0.60)], (0, 0, 0), "x4_refractory", r, seg=32)
    for z, R in ((0.64, 0.90), (1.10, 0.89), (1.45, 0.79), (1.80 if not big else 2.05, 0.66)):
        ring("sband", R, 0.04, z, (0, 0, 0), "x4_brass", r, seg=32)
    ring("bustle", 0.93, 0.06, 1.22, (0, 0, 0), "x4_copper", r, seg=36)
    lathe("bell", [(0.0, 0.0), (0.44, 0.0), (0.30, 0.22), (0.20, 0.30), (0.0, 0.30)], (0, 0, h), "x4_steel", r, seg=24)
    tube("downcomer", [(0.0, 0.0, h + 0.20), (0.0, 0.0, h + 0.62), (0.70, 0.60, h + 0.42), (0.90, 0.86, 1.30)], 0.11, "x4_iron", r, seg=16, fillet=0.2)
    lathe("dust", [(0.0, 0.0), (0.10, 0.0), (0.27, 0.32), (0.27, 0.80), (0.12, 0.96), (0.0, 0.96)], (0.92, 0.88, 0.40), "x4_steel_dk", r, seg=20)
    return h


KILN = ("kiln", "band", "neck", "top_plate", "strap", "chimney", "cband")


def smelter_mix(r, s):
    """B and C together: the brick hearth and the tall chimney stay, the upper body becomes the banded iron shaft."""
    h, brick, stack = (2.25, 1.02, 3.95) if s == 2 else (2.55, 1.12, 4.45)
    lathe("hearth", [(0.0, 0.22), (0.90, 0.22), (0.90, 0.40), (0.87, brick), (0.0, brick)], (0, 0, 0), "x4_refractory", r, seg=32)
    lathe("shaft", [(0.0, brick), (0.86, brick), (0.78, brick + 0.40), (0.56, h - 0.24), (0.46, h), (0.0, h)], (0, 0, 0), "x4_iron", r, seg=32, bevel=(0.02, 2, 30))
    for z, R in ((0.30, 0.90), (brick, 0.90), (brick + 0.40, 0.80)):
        ring("sband", R, 0.04, z, (0, 0, 0), "x4_brass", r, seg=32)
    ring("bustle", 0.95, 0.06, brick + 0.16, (0, 0, 0), "x4_copper", r, seg=36)
    lathe("bell", [(0.0, 0.0), (0.48, 0.0), (0.30, 0.20), (0.0, 0.20)], (0, 0, h), "x4_steel", r, seg=24)
    tube("stack", [(0.0, 0.0, h + 0.10), (0.0, 0.0, stack)], 0.19, "x4_iron", r, seg=20)
    for z in (stack - 0.42, stack - 0.16):
        ring("stackband", 0.20, 0.02, z, (0, 0, 0), "x4_brass", r, seg=24)
    lathe("stackcap", [(0.0, 0.0), (0.24, 0.0), (0.30, 0.10), (0.26, 0.18), (0.0, 0.18)], (0, 0, stack), "x4_soot", r, seg=24)
    smelter_hopper(r, h - 0.42)
    drop(r, ("coal", "shovel"))
    smelter_tower(r, 1.95 if s == 2 else 2.45, 0.33)
    if s == 3:
        smelter_platform(r, brick + 0.46, 1.04)
        tube("downcomer", [(0.14, 0.10, h + 0.10), (0.34, 0.28, h + 0.40), (0.74, 0.62, h + 0.10), (0.92, 0.88, 1.30)], 0.10, "x4_copper", r, seg=16, fillet=0.2)
        lathe("dust", [(0.0, 0.0), (0.10, 0.0), (0.27, 0.32), (0.27, 0.80), (0.12, 0.96), (0.0, 0.96)], (0.92, 0.88, 0.40), "x4_steel_dk", r, seg=20)


def smelter(root, v, s):
    x4_smelter(root)
    k, zt = 1.0, 1.45
    if v == "D" and s >= 2:
        drop(root, KILN)
        smelter_mix(root, s)
        return
    if v in "BD":
        k = (1.0, 1.12, 1.26, 1.42)[s]
        for ob in list(root.children):
            n = base_name(ob)
            if n.startswith(KILN):
                if n.startswith("chimney_cap"):
                    ob.location.z = 0.22 + (ob.location.z - 0.22) * k
                elif n.startswith("cband"):
                    ob.location.z *= 1.0
                    ob.scale.z = 1.0
                    ob.location.z = ob.location.z + (2.85 - 0.22) * (k - 1.0)
                else:
                    ob.scale.z = k
                    ob.location.z -= 0.22 * (k - 1.0)
    if v == "C" and s >= 2:
        drop(root, KILN)
        h = smelter_shaft(root, s == 3)
        if s == 3:
            smelter_tower(root, 2.45, 0.34)
            smelter_platform(root, h - 0.34, 0.86)
        return
    if s >= 1:
        smelter_hopper(root, zt * k)
    if s >= 2:
        drop(root, ("coal", "shovel"))
        smelter_tower(root, 1.75 if v == "A" else (1.95 if s == 2 else 2.35), 0.28 if v == "A" else 0.33)
    if s >= 3:
        smelter_platform(root, 0.22 + (1.24 - 0.22) * k, 0.98)
        if v == "B":
            tube("stack2", [(0.10, -0.12, 1.6 * k), (0.10, -0.12, 3.05 * k * 0.9)], 0.10, "x4_iron", root, seg=16)
            lathe("stack2cap", [(0.0, 0.0), (0.13, 0.0), (0.16, 0.08), (0.0, 0.10)], (0.10, -0.12, 3.05 * k * 0.9), "x4_soot", root, seg=16)


# ------------------------------------------------------------------ Press (direction D)
def raise_top(root, names, dz):
    for ob in list(root.children):
        if base_name(ob).startswith(names):
            ob.location.z += dz


def press_cylinder(r, x, y, z, rad, h, mat="x4_steel"):
    lathe("pcyl", [(0.0, 0.0), (rad * 1.25, 0.0), (rad * 1.25, 0.10), (rad, 0.14), (rad, h - 0.12), (rad * 1.15, h - 0.08), (rad * 1.15, h), (0.0, h + 0.03)],
          (x, y, z), mat, r, seg=24, bevel=(0.015, 2, 35))
    ring("pcylband", rad + 0.012, 0.025, z + h * 0.5, (x, y, 0.0), "x4_brass", r, seg=24)


def press(root, v, s):
    x4_press(root)
    if s == 0:
        return
    dz = (0.0, 0.08, 0.30, 0.36)[s]
    raise_top(root, ("crown", "cyl", "hpipe", "lamp_top"), dz)
    raise_top(root, ("Flywheel",), dz * 0.6)
    for ob in bpy.data.objects:
        if is_under(ob, root) and base_name(ob).startswith("piston"):
            ob.scale.z = (0.95 + dz) / 0.95
    for ob in list(root.children):
        if base_name(ob).startswith("col_") and not base_name(ob).startswith(("col_rib", "col_ring")):
            ob.scale.z = (1.92 + dz) / 1.92
    # stage 1: a pressure bottle and a stack of finished plates
    lathe("bottle", [(0.0, 0.0), (0.17, 0.0), (0.17, 0.62), (0.10, 0.76), (0.0, 0.78)], (-0.82, -0.62, 0.24), "x4_copper", root, seg=20)
    for z in (0.40, 0.72):
        ring("bottleband", 0.178, 0.018, z, (-0.82, -0.62, 0.0), "x4_steel_dk", root, seg=20)
    for i in range(3 + s):
        rbox("plate", 0.40, 0.34, 0.045, (0.76, -0.68, 0.24 + 0.055 * i), "x4_brass", root, r=0.012, seg=2, rot=(0, 0, 0.10 * (i % 2)))
    if s < 2:
        return
    # stage 2: the new main body, a four-post press with a teal crown housing and two cylinders
    drop(root, ("col_", "crown", "cyl", "hpipe"))
    raise_top(root, ("lamp_top",), 0.27)
    top = 2.22 + dz
    for sx in (-0.72, 0.72):
        for sy in (-0.24, 0.50):
            tube("post4", [(sx, sy, 0.34), (sx, sy, top + 0.05)], 0.11, "x4_steel", root, seg=18)
            for z in (0.36, top - 0.12):
                lathe("collar", [(0.0, 0.0), (0.18, 0.0), (0.18, 0.10), (0.0, 0.10)], (sx, sy, z), "x4_brass", root, seg=18)
    rbox("housing", 1.98, 1.00, 0.44, (0.0, 0.13, top), "x4_teal", root, r=0.12, seg=4)
    rbox("housing_cap", 2.06, 1.08, 0.09, (0.0, 0.13, top + 0.42), "x4_cream", root, r=0.04, seg=3)
    rivets("house_rivs", [((x, -0.375, top + 0.22), (0, -1, 0)) for x in (-0.80, -0.40, 0.40, 0.80)], "x4_brass", root, r=0.026)
    n = 2 if s == 2 else 3
    for i in range(n):
        x = (i - (n - 1) / 2) * 0.56
        press_cylinder(root, x, 0.13, top + 0.49, 0.22, 0.72 if s == 2 else 0.80)
    tube("mani", [(-0.60, -0.20, top + 0.62), (0.60, -0.20, top + 0.62)], 0.045, "x4_copper", root, seg=12)
    tube("mani_dn", [(-0.60, -0.20, top + 0.62), (-0.98, -0.30, top + 0.56), (-0.98, -0.45, 1.40), (-0.82, -0.62, 1.00)], 0.045, "x4_copper", root, seg=12, fillet=0.14)
    if s == 3:
        # stage 3: a walkway in front of the crown and an accumulator tower at the back
        z = top - 0.04
        rbox("walk", 2.10, 0.42, 0.05, (0.0, -0.68, z), "x4_steel", root, r=0.015, seg=2)
        railing(root, [(1.05, -0.88, 0), (-1.05, -0.88, 0), (-1.05, -0.48, 0)], z + 0.05)
        lathe("tower", [(0.0, 0.0), (0.24, 0.0), (0.24, 2.2), (0.16, 2.36), (0.0, 2.40)], (-0.76, 0.86, 0.24), "x4_steel", root, seg=24)
        for f in (0.7, 1.35, 2.0):
            ring("towerband", 0.25, 0.022, 0.24 + f, (-0.76, 0.86, 0.0), "x4_brass", root, seg=24)


# ------------------------------------------------------------------ Assembler (direction D)
def assembler(root, v, s):
    x4_assembler(root)
    if s == 0:
        return
    k = (1.0, 1.16, 1.0, 1.0)[s]
    if s == 1:
        for ob in list(root.children):
            if base_name(ob).startswith(("gantry", "hose")):
                ob.scale.z = k
                ob.location.z -= 0.82 * (k - 1.0)
    # stage 1: part bins at the front and a cable drum
    for i, m in enumerate(("x4_copper", "x4_teal")):
        rbox("bin", 0.34, 0.30, 0.24, (0.34 + 0.40 * i, -0.78, 0.22), m, root, r=0.03, seg=2)
        lumpy("binparts", 0.14, 0.10, (0.34 + 0.40 * i, -0.78, 0.45), "x4_steel", root, seed=5 + i, sub=2)
    lathe("drum", [(0.0, -0.13), (0.22, -0.13), (0.22, -0.10), (0.13, -0.09), (0.13, 0.09), (0.22, 0.10), (0.22, 0.13), (0.0, 0.13)],
          (-0.86, 0.62, 1.10), "x4_copper", root, seg=24, rot=(0, math.radians(90), 0))
    if s < 2:
        return
    # stage 2: the new main body, two big teal arches with a cream spine, a hoist under it and braced feet; the round arch stays the mark of the Assembler
    drop(root, ("gantry", "hose", "drum"))
    spring, rad = 1.94, 1.00
    for sy in (-0.50, 0.20):
        pts = [(-rad, sy, 0.20)] + [(-rad * math.cos(a), sy, spring + rad * math.sin(a)) for a in [math.pi * i / 14 for i in range(15)]] + [(rad, sy, 0.20)]
        tube("parch", pts, 0.085, "x4_teal", root, seg=14)
        for sx in (-rad, rad):
            lathe("pfoot", [(0.0, 0.0), (0.16, 0.0), (0.15, 0.05), (0.10, 0.09), (0.0, 0.09)], (sx, sy, 0.21), "x4_brass", root, seg=16)
            lathe("pcollar", [(0.0, 0.0), (0.125, 0.0), (0.125, 0.09), (0.0, 0.09)], (sx, sy, spring - 0.10), "x4_brass", root, seg=16)
    for a in (0.0, 0.28 * math.pi, 0.72 * math.pi, math.pi):
        tube("ptie", [(-rad * math.cos(a), -0.50, spring + rad * math.sin(a)), (-rad * math.cos(a), 0.20, spring + rad * math.sin(a))], 0.04, "x4_steel_dk", root, seg=8)
    rbox("spine", 0.26, 1.02, 0.14, (0.0, -0.15, spring + rad - 0.03), "x4_cream", root, r=0.05, seg=3)
    rbox("trolley", 0.26, 0.24, 0.18, (0.0, -0.15, spring + rad - 0.24), "x4_brass", root, r=0.04, seg=3)
    tube("hoistline", [(0.0, -0.15, spring + rad - 0.24), (0.0, -0.15, spring + 0.38)], 0.018, "x4_steel_dk", root, seg=6)
    rbox("hoistload", 0.26, 0.22, 0.14, (0.0, -0.15, spring + 0.26), "x4_copper", root, r=0.03, seg=2)
    if s == 3:
        # stage 3: a control cabin on the parts rack at the back and a slewing jib crane above it
        drop(root, ("lamp_top",))
        rbox("cabdeck", 0.92, 0.66, 0.06, (0.52, 0.58, 1.82), "x4_steel", root, r=0.02, seg=2)
        rbox("cabin", 0.74, 0.52, 0.52, (0.54, 0.62, 1.88), "x4_teal", root, r=0.08, seg=3)
        rbox("cabinroof", 0.84, 0.62, 0.08, (0.54, 0.62, 2.38), "x4_cream", root, r=0.03, seg=3)
        rbox("cabinwin", 0.46, 0.03, 0.22, (0.54, 0.355, 2.04), "x4_glow", root, r=0.02, seg=2)
        tube("jibmast", [(0.66, 0.66, 2.44), (0.66, 0.66, 3.28)], 0.06, "x4_steel", root, seg=12)
        tube("jib", [(0.98, 0.66, 3.12), (-0.86, 0.66, 3.12)], 0.05, "x4_brass", root, seg=10)
        tube("jibstay", [(-0.70, 0.66, 3.14), (0.66, 0.66, 3.32), (0.96, 0.66, 3.14)], 0.018, "x4_steel_dk", root, seg=6)
        rbox("jibweight", 0.20, 0.22, 0.22, (0.92, 0.66, 2.98), "x4_iron", root, r=0.03, seg=2)
        tube("jibline", [(-0.72, 0.66, 3.12), (-0.72, 0.66, 2.20)], 0.018, "x4_steel_dk", root, seg=6)
        lathe("jibdrum", [(0.0, -0.13), (0.22, -0.13), (0.22, -0.10), (0.13, -0.09), (0.13, 0.09), (0.22, 0.10), (0.22, 0.13), (0.0, 0.13)],
              (-0.72, 0.66, 2.00), "x4_copper", root, seg=24, rot=(0, math.radians(90), 0))
        lathe("cablamp", [(0.0, 0.0), (0.075, 0.0), (0.075, 0.11), (0.0, 0.14)], (0.28, 0.50, 2.45), "x4_glow", root, seg=14)


tri = {}
for kind, build in (("miner", miner), ("smelter", smelter), ("press", press), ("assembler", assembler)):
    for v in "ABCD" if kind in ("miner", "smelter") else "D":
        if ONLY_CELLS and f"{kind}-{v}" not in ONLY_CELLS:
            continue
        configure("soft", "new")
        sc, sun = setup_scene((2000, 800))
        setup_materials()
        ground_plane(sc)
        roots = []
        for s in range(4):
            root = empty(f"M{s}", ((s - 1.5) * 4.1 * math.cos(math.radians(11)), (s - 1.5) * 4.1 * math.sin(math.radians(11)), 0.0))
            root.rotation_euler = (0, 0, math.radians(45 + 11 - 11))
            body = empty("body", (0, 0, 0.14), root)
            body.scale = (1.08,) * 3
            build(body, v, s)
            pl = empty("plinth", (0, 0, 0), root)
            x4_plinth(pl)
            roots.append(root)
        finalize_x4(roots)
        for s, root in enumerate(roots):
            tri[f"{kind}-{v}-{s}"] = tris_under(root)
        apply_lighting_rules(sc)
        cam_x31(sc, (0.0, 0.0, 1.45), 16.6)
        render(sc, os.path.join(OUT, f"{kind}-{v}.png"))
json.dump(tri, open(os.path.join(OUT, "tris.json"), "w", newline="\n"), indent=1)
print("STAGES DONE", tri, flush=True)
