"""F007-X2 C3+ "Modular Living Industrial Complex": procedural Blender concept renders.

Reuses the D2 machine, depot, plinth, trench and lower-works builders from `../../d2/tools/d2_blender.py` (exec'd,
without its mode dispatch) and adds:
  - three C3+ site layouts (A Hof-Campus, B Hallenschiff, C Terrassenwerk), each one connected complex around the
    depot, with covered utility trenches that run only to the depot (FR-024, no machine-to-machine links);
  - architectural growth by factory level 1-5 (4/6/8/10/12 slots, F003 FR-008): workshop -> yard -> plant ->
    complex -> foundry, built from additive modules on one ground plate (no plate per level);
  - prestige eras 0-3 as a site-level identity (walls, columns, floor, lamps, depot house, foundations) plus one
    silhouette-level addition per machine family at era 3;
  - camera fitted to the built extent, portrait 1080x2400 or landscape 2400x1080, light B (Warm Industrial).
This is a CONCEPT render, not Unity. Deterministic: no random numbers, no network, no generated textures.

Run headless from anywhere:
  blender -b --factory-startup -P x2_blender.py -- <job> <out_dir>
  job: <variant>-L<level>-T<era>-<P|L>   e.g. B-L5-T1-P   (variant A|B|C, level 1-5, era 0-3, Portrait|Landscape)
       several jobs may be given comma-separated.
Writes <job>.png and <job>-layout.json (projected slot cells, machine anchors, depot rect, HUD-free fit box).
"""
import json
import math
import os
import sys

os.environ.setdefault("D2_LIGHT", "B")
HERE = os.path.dirname(os.path.abspath(__file__))
D2 = os.path.normpath(os.path.join(HERE, "..", "..", "d2", "tools", "d2_blender.py"))
_src = open(D2, encoding="utf-8").read()
_src = _src[: _src.rindex('{"tiles"')]
exec(compile(_src, D2, "exec"), globals())          # noqa: S102 - committed, deterministic project code

from mathutils import Vector  # noqa: E402

PAL.update({
    "stone": "#9a8e80", "stone_dk": "#7e7468", "timber": "#7c5c40", "timber_dk": "#5e4430",
    "era_dark": "#3a404c", "era_dark_hi": "#4c5462", "enamel_red": "#8a3a30", "slate": "#55505a",
    "epoxy_era3": "#3e4a4a", "glass_dk": "#3c4656",
})
EMIT.update({"clerestory": ("#ffc27a", 1.4), "bulb": ("#ffe2b0", 5.0), "sign": ("#ffb84a", 2.4)})

JOBS = MODE.split(",")
ROWP = 3.8            # row pitch inside the hall (D2 Gate A used 3.6 for a 3-wide grid; 2-wide rows occlude less)
FAMILY = ["smelter", "press", "miner", "assembler", "press", "miner", "smelter", "assembler", "miner", "press",
          "assembler", "smelter"]
SLOTS_BY_LEVEL = {1: 4, 2: 6, 3: 8, 4: 10, 5: 12}
STAGE_BY_LEVEL = {1: (0, 1), 2: (1, 1), 3: (1, 2), 4: (2, 3), 5: (2, 3)}
FILL_BY_LEVEL = {1: "low", 2: "low", 3: "high", 4: "high", 5: "full"}


# ------------------------------------------------------------------ era (prestige) material language
def era(t):
    """Site-level identity per prestige era. 0 Werkstatt (brick, timber), 1 Stahlbau (painted steel),
    2 Emaille (teal enamel, brass, glazing), 3 Gießerei-Ära (dark steel, brass, stone, lit clerestory)."""
    return {
        0: dict(wall="brick", wall_hi="brick_dk", col="timber", beam="timber_dk", floor="concrete", line="white_line",
                trim="steel", rail="hazard", lamp="bulb", found="concrete_hi", roof="roof", glass="glass"),
        1: dict(wall="cladding", wall_hi="steel_dk", col="steel_dk", beam="steel_xdk", floor="epoxy", line="line",
                trim="hazard", rail="hazard", lamp="lamp", found="concrete_hi", roof="roof", glass="glass"),
        2: dict(wall="teal_enamel", wall_hi="teal_dk", col="steel_dk", beam="steel_xdk", floor="epoxy", line="brass",
                trim="brass", rail="brass", lamp="lamp", found="concrete_hi", roof="slate", glass="warmglass"),
        3: dict(wall="era_dark", wall_hi="era_dark_hi", col="era_dark", beam="steel_xdk", floor="epoxy_era3",
                line="brass", trim="brass", rail="brass", lamp="lamp", found="stone", roof="slate", glass="clerestory"),
    }[t]


# ------------------------------------------------------------------ machines: era-3 silhouette additions (V07)
_BASE = dict(BUILD)


def _era3(kind):
    base = _BASE[kind]

    def build(k, s, t, running=True):
        base(k, s, t, running)
        if t < 3:
            return
        if kind == "miner":                   # second hoist frame with its own sheave wheel (twin-shaft head)
            for dx in (-0.46, -0.30):
                k.box(0.04, 0.04, 0.95, dx, 0.18, 0.22, "brass", bevel=0)
            k.box(0.22, 0.10, 0.06, -0.38, 0.18, 1.15, "steel_xdk")
            k.wheel(0.11, 0.04, -0.38, 0.18, 1.26, "brass", "steel_dk")
        elif kind == "smelter":               # twin brick stack with brass bands
            k.cyl(0.085, 1.25, -0.30, 0.28, 0.10, "brick", seg=12, r2=0.065)
            for z in (0.7, 1.05):
                k.cyl(0.09, 0.035, -0.30, 0.28, z, "brass", seg=12)
            k.cyl(0.07, 0.06, -0.30, 0.28, 1.35, "soot", seg=12)
        elif kind == "press":                 # overhead die-change gantry
            for sx in (-0.56, 0.56):
                k.box(0.05, 0.05, 1.05, sx, 0.30, 0.10, "brass", bevel=0)
            k.box(1.17, 0.07, 0.07, 0, 0.30, 1.15, "brass", bevel=0)
            k.box(0.14, 0.12, 0.10, 0.12, 0.30, 1.05, "steel_xdk")
        elif kind == "assembler":             # third robot arm at the back of the bench
            robot_arm(k, 0.0, 0.24, s, 0.35, "brass")
    return build


for _k in list(BUILD):
    BUILD[_k] = _era3(_k)


# ------------------------------------------------------------------ shared pieces
def machine_at(sc, x, y, z, kind, stage, tier, running, lamps, stopped_glyph=True):
    k = Kit(f"m-{kind}-{x:.1f}-{y:.1f}", cast_shadow=False)
    BUILD[kind](k, stage, tier, running=running)
    k.blob(0.95 / MSCALE, 0.95 / MSCALE)
    k.root.location = (x, y, z)
    k.root.rotation_euler = (0, 0, math.radians(45))
    k.root.scale = (MSCALE,) * 3
    pk = Kit("plinth", cast_shadow=False)
    plinth(pk, tier)
    pk.root.location = (x, y, z)
    if running:
        lamps.append((x, y, z))
        grid_plane(Kit("pool", cast_shadow=False), 2.0, 1.5, x, y - 0.6, z + 0.03, "pool")


def build_pit(env, x, y, z):
    """Unlocked, empty slot: open pit with a dashed outline (the build-in-place target)."""
    env.box(1.66, 1.66, 0.02, x, y, z - 0.005, "concrete_pit", bevel=0)
    for a_ in range(6):
        f = -0.75 + a_ * 0.30
        for (bx, by, w_, d_) in ((x + f + 0.09, y - 0.83, 0.16, 0.05), (x + f + 0.09, y + 0.83, 0.16, 0.05),
                                 (x - 0.83, y + f + 0.09, 0.05, 0.16), (x + 0.83, y + f + 0.09, 0.05, 0.16)):
            env.box(w_, d_, 0.02, bx, by, z + 0.01, "white_line", bevel=0)


def foundation_next(env, x0, x1, y0, y1, z):
    """The next module's foundation: raw pour, formwork, rebar starters (where the factory grows next)."""
    env.box(x1 - x0, y1 - y0, 0.03, (x0 + x1) / 2, (y0 + y1) / 2, z - 0.02, "concrete_pit", bevel=0)
    for sx in (x0 - 0.06, x1 + 0.06):
        env.box(0.08, y1 - y0, 0.10, sx, (y0 + y1) / 2, z, "wood", bevel=0.01)
    n = int((x1 - x0) / 0.6)
    for i in range(n):
        env.cyl(0.012, 0.20, x0 + 0.3 + i * 0.6, y1 - 0.25, z, "copper_dk", seg=5)
    for i in range(3):
        env.box(1.6, 0.14, 0.12, x0 + 1.2, y0 + 0.4 + i * 0.16, z + (i % 2) * 0.12, "steel_dk", bevel=0.01)


def column(env, x, y, z, h, E):
    if E["col"] == "timber":
        env.box(0.16, 0.16, h, x, y, z, "timber", bevel=0.01)
    else:
        env.box(0.14, 0.18, h, x, y, z, E["col"], bevel=0)
        env.box(0.20, 0.24, 0.05, x, y, z, E["col"], bevel=0)
        if E["trim"] == "brass":
            env.box(0.17, 0.21, 0.04, x, y, z + h - 0.30, "brass", bevel=0)


def wall_lamp(env, x, y, z, E, face=1):
    env.box(0.05, 0.22 * 0 + 0.06, 0.05, x, y, z, "steel_xdk", bevel=0)
    env.box(0.16, 0.12, 0.07, x + 0.10 * face, y, z - 0.04, "steel_xdk" if E["trim"] != "brass" else "brass", bevel=0)
    env.box(0.12, 0.08, 0.02, x + 0.10 * face, y, z - 0.06, E["lamp"], bevel=0)


def stack(env, x, y, z, h, E, r=0.22):
    m = "brick" if E["wall"] in ("brick",) else ("stone" if E["found"] == "stone" else "brick")
    env.cyl(r, h, x, y, z, m, seg=14, r2=r * 0.72)
    for zz in (0.35, 0.6, 0.85):
        env.cyl(r * (1 - 0.28 * zz) + 0.015, 0.05, x, y, z + h * zz, E["trim"] if E["trim"] == "brass" else "steel_dk", seg=14)
    env.cyl(r * 0.75, 0.12, x, y, z + h, "soot", seg=14)


def ground(env, x0, x1, y0, y1, YF):
    """One ground plate: raised works slab with retaining wall in front (as D2), wide enough for every level."""
    env.box(30, 8.0, 0.82, 0.0, YF - 4.0, -1.64, "concrete_dk", bevel=0)
    env.box(90, 90, 0.05, 0.0, (YF + y1) / 2, -0.12, "gravel", bevel=0)              # outer yard: no void at the edges
    env.box(x1 - x0, y1 - YF, 0.82, (x0 + x1) / 2, (YF + y1) / 2, -0.82, "concrete_dk", bevel=0.02)
    env.box(x1 - x0, y1 - YF, 0.06, (x0 + x1) / 2, (YF + y1) / 2, -0.06, "concrete_dk", bevel=0.02)
    for i in range(int((x1 - x0) / 1.0)):
        env.box(0.025, y1 - YF, 0.004, x0 + 0.5 + i * 1.0, (YF + y1) / 2, 0.0, "concrete_dk", bevel=0)
    for i in range(11):
        env.box(0.24, 0.10, 0.80, x0 + 0.8 + i * (x1 - x0 - 1.6) / 10, YF - 0.06, -0.82, "concrete", bevel=0.01)


def depot_house(env, sc, cx, cy, level, tier, E, lamps, w=2.2, d=3.2, z=0.0):
    """Depot with growth: L1 storeroom under a lean-to; L2 + loading canopy; L3 + high-bay rack building behind and
    the store crane; L4 + office/control house; L5 + the tall high-bay tower with the beacon and sign."""
    dk = Kit("depot", cast_shadow=False)
    depot(dk, FILL_BY_LEVEL[level], tier, w=w, d=d)
    dk.blob(w / 2 + 0.1, d / 2 + 0.1)
    dk.root.location = (cx, cy, z)
    yb = cy + d / 2 + 0.2
    # house frame around the depot (columns + eaves), material by era
    for sx in (-1, 1):
        for sy in (-1, 1):
            column(env, cx + sx * (w / 2 + 0.25), cy + sy * (d / 2 + 0.1), z, 2.2, E)
    env.box(w + 0.7, 0.14, 0.14, cx, cy + d / 2 + 0.1, z + 2.2, E["beam"], bevel=0)
    env.box(0.14, d + 0.3, 0.14, cx - w / 2 - 0.25, cy, z + 2.2, E["beam"], bevel=0)
    env.box(0.14, d + 0.3, 0.14, cx + w / 2 + 0.25, cy, z + 2.2, E["beam"], bevel=0)
    # back wall of the depot house
    env.box(w + 0.7, 0.20, 1.6 if level < 3 else 2.2, cx, yb, z, E["wall"], bevel=0.01)
    if level <= 2:          # lean-to roof over the back half only (keeps the racks visible)
        env.box(w + 0.9, 1.4, 0.06, cx, yb - 0.6, z + 2.3, E["roof"], rx=math.radians(-14), bevel=0.01)
    if level >= 2:          # loading canopy at the intake (front)
        env.box(w + 0.6, 0.9, 0.05, cx, cy - d / 2 - 0.2, z + 1.55, E["roof"], bevel=0.01)
        for sx in (-1, 1):
            env.box(0.06, 0.06, 1.55, cx + sx * (w / 2 + 0.2), cy - d / 2 - 0.6, z, E["col"], bevel=0)
        env.box(0.30, 0.08, 0.05, cx, cy - d / 2 - 0.62, z + 1.50, E["lamp"], bevel=0)
    if level >= 3:          # high-bay rack building behind, rack face shown as a lattice of pallets
        hb_h = 3.4 if level < 5 else 5.2
        hx, hy, hw, hd = cx, yb + 1.5, w + 2.4, 2.6
        env.box(hw, hd, hb_h, hx, hy, z, E["wall"], bevel=0.02)
        env.box(hw + 0.1, hd + 0.1, 0.10, hx, hy, z + hb_h, E["beam"], bevel=0)
        rows = int((hb_h - 0.5) / 0.42)
        for r in range(rows):
            for c in range(7):
                filled = (r * 7 + c * 3) % 5 != 0
                env.box(0.34, 0.04, 0.30, hx - hw / 2 + 0.45 + c * (hw - 0.9) / 6, hy - hd / 2 - 0.02, z + 0.35 + r * 0.42,
                        ("copper", "steel_hi", "copper_dk", "steel_blue", "wood")[(r + c) % 5] if filled else E["wall_hi"],
                        bevel=0)
            env.box(hw - 0.5, 0.05, 0.04, hx, hy - hd / 2 - 0.03, z + 0.30 + r * 0.42, E["trim"], bevel=0)
        # store crane rail on top of the rack face
        env.box(hw - 0.2, 0.08, 0.08, hx, hy - hd / 2 - 0.1, z + hb_h - 0.25, "hazard" if tier < 2 else "brass", bevel=0)
    if level >= 4:          # office / control house on the right of the depot
        ox, oy = cx + w / 2 + 1.3, cy + 0.4
        env.box(1.6, 1.6, 1.0, ox, oy, z, E["wall"], bevel=0.02)
        env.box(1.4, 0.02, 0.36, ox, oy - 0.81, z + 0.5, E["glass"] if E["glass"] != "glass" else "warmglass", bevel=0)
        env.box(1.7, 1.7, 0.08, ox, oy, z + 1.0, E["beam"], bevel=0)
        env.box(0.6, 0.6, 0.5, ox + 0.3, oy + 0.3, z + 1.08, E["wall_hi"], bevel=0.02)
    if level >= 5:          # tall tower: beacon and the works sign
        tx, ty = cx - w / 2 - 1.1, yb + 1.2
        env.box(1.2, 1.2, 6.2, tx, ty, z, E["wall"], bevel=0.02)
        for i in range(5):
            env.box(1.22, 0.02, 0.05, tx, ty - 0.6, z + 1.0 + i * 1.05, E["trim"], bevel=0)
        env.box(1.3, 1.3, 0.12, tx, ty, z + 6.2, E["beam"], bevel=0)
        env.box(0.16, 0.16, 0.22, tx, ty, z + 6.32, "beacon", bevel=0)
        env.box(1.0, 0.05, 0.30, tx, ty - 0.63, z + 5.3, "sign", bevel=0)


def gantry(env, x0, x1, y, z, tier, E):
    """Hero element: an overhead gantry crane parked at the depot intake (store machinery, not transport between
    machines). End trucks sit on the runway beams; the hoist hangs a pallet fork over the intake."""
    col = "hazard" if tier < 2 else ("teal_enamel" if tier == 2 else "brass")
    env.box(x1 - x0, 0.22, 0.26, (x0 + x1) / 2, y, z, col, bevel=0.01)
    env.box(x1 - x0, 0.22, 0.04, (x0 + x1) / 2, y, z + 0.26, "steel_xdk", bevel=0)
    for sx in (x0, x1):
        env.box(0.30, 0.80, 0.22, sx, y, z - 0.02, "steel_xdk", bevel=0.01)
    hx = (x0 + x1) / 2 + 0.6
    env.box(0.44, 0.42, 0.24, hx, y, z - 0.24, "steel_dk", bevel=0.02)
    env.cyl(0.012, 0.9, hx - 0.08, y, z - 1.15, "steel_xdk", seg=5)
    env.cyl(0.012, 0.9, hx + 0.08, y, z - 1.15, "steel_xdk", seg=5)
    env.box(0.40, 0.36, 0.08, hx, y, z - 1.22, "steel_dk", bevel=0)
    env.box(0.34, 0.34, 0.24, hx, y, z - 1.50, "copper", bevel=0.02)
    env.box(0.10, 0.06, 0.06, (x0 + x1) / 2 - 1.0, y - 0.13, z + 0.06, "beacon", bevel=0)


def vent_fan(env, x, y, z, E):
    env.box(0.62, 0.10, 0.62, x, y, z, E["wall_hi"], bevel=0.01)
    env.cyl(0.25, 0.04, x, y - 0.06, z + 0.31, "steel_xdk", seg=16, axis="Y")
    for i in range(4):
        env.box(0.46, 0.02, 0.06, x, y - 0.08, z + 0.29, "steel", rz=0, ry=i * math.pi / 4, bevel=0)


def pipe_rack(env, x, y0, y1, z, n, E, tier):
    """Utility pipe rack along the outside of the hall (to the depot house only)."""
    for i in range(int((y1 - y0) / 1.65) + 1):
        y = y0 + i * 1.65
        env.box(0.10, 0.10, z, x, y, 0.0, E["col"] if E["col"] != "timber" else "steel_dk", bevel=0)
        env.box(0.7, 0.12, 0.10, x, y, z, "steel_dk", bevel=0)
    for j, (dx, r, m) in enumerate(((-0.22, 0.10, "steel_hi"), (0.0, 0.08, "copper"), (0.2, 0.07, "teal"))[:n]):
        env.cyl(r, y1 - y0, x + dx, y0, z + 0.1 + r, m, seg=12, axis="Y")


# ------------------------------------------------------------------ variant B: Hallenschiff (nave), depot at the back
def variant_B(sc, level, tier, lamps, lay):
    E = era(tier)
    n_j = SLOTS_BY_LEVEL[level] // 2
    XC, XW = 2.35, 3.85                      # machine column x, outer wall x
    ydep = 5 * ROWP + 2.3                    # depot centre (fixed at the back)
    yj = lambda j: (5 - j) * ROWP            # noqa: E731 - joch j centre (0 = next to the depot)
    yfront = yj(n_j - 1) - ROWP / 2
    YF = yj(5) - ROWP / 2 - 3.6              # front edge of the works slab (fixed for every level)
    env = Kit("site", cast_shadow=True, env=True)
    ground(env, -11, 11, 0, ydep + 9, YF)
    # yard ahead of the hall front: gravel and the next foundation
    if n_j < 6:
        foundation_next(env, -XW, XW, yfront - ROWP, yfront - 0.15, 0.0)
    # hall floor per built joch, epoxy aisle lines, columns, side walls, windows, lamps
    for j in range(n_j):
        y = yj(j)
        y0, y1 = y - ROWP / 2, y + ROWP / 2
        env.box(2 * XW, ROWP, 0.04, 0, y, -0.02, E["floor"], bevel=0)
        for e in (-1.25, 1.25):
            env.box(0.04, ROWP, 0.008, e, y, 0.02, E["line"], bevel=0)
        for sx in (-1, 1):
            column(env, sx * XW, y0 + 0.05, 0.0, 3.2, E)
            wall_h = 0.9 if E["wall"] != "brick" else 1.1
            env.box(0.20, ROWP - 0.2, wall_h, sx * (XW + 0.05), y, 0.0, E["wall"], bevel=0.01)
            env.box(0.22, ROWP - 0.2, 0.06, sx * (XW + 0.05), y, wall_h, E["trim"] if E["trim"] == "brass" else E["wall_hi"], bevel=0)
            # clerestory glazing band on the outer wall (tall), lit from era 2
            env.box(0.06, ROWP - 0.5, 0.7, sx * (XW + 0.1), y, 2.1, E["glass"], bevel=0)
            env.box(0.08, ROWP - 0.2, 0.08, sx * (XW + 0.1), y, 2.85, E["beam"], bevel=0)
            wall_lamp(env, sx * (XW - 0.08), y0 + 0.08, 2.55, E, face=-sx)
        # lean-to roofs outside the walls (the hall reads as a hall without covering the machines)
        for sx in (-1, 1):
            env.box(0.7, ROWP + 0.02, 0.05, sx * (XW + 0.45), y, 3.05, E["roof"], ry=sx * math.radians(18), bevel=0)
            env.box(1.2, ROWP - 0.3, 0.004, sx * (XW + 1.0), y, 0.0, "concrete", bevel=0)
        # machines (two per joch) and stubs to the spine
        for c, sx in enumerate((-1, 1)):
            slot = 2 * j + c
            x = sx * XC
            lay["slots"].append(dict(slot=slot, x=x, y=y, z=0.0))
            stage_lo, stage_hi = STAGE_BY_LEVEL[level]
            stage = stage_hi if (slot % 3) != 1 else stage_lo
            empty = slot == SLOTS_BY_LEVEL[level] - 1          # the newest slot is free: build here
            stopped = slot in (5, 10) and not empty
            if empty:
                build_pit(env, x, y, 0.0)
                lay["slots"][-1].update(state="build")
            else:
                machine_at(sc, x, y, 0.0, FAMILY[slot], stage, tier, not stopped, lamps)
                lay["slots"][-1].update(state="stopped" if stopped else "running", machine=FAMILY[slot], stage=stage)
                env.box(0.95, 0.20, 0.035, sx * (XC - 1.3), y - 0.45, 0.02, "steel", bevel=0.01)   # covered stub
        # column ties at roof height along the walls (crane runway)
    yr0, yr1 = yfront, ydep - 1.0
    for sx in (-1, 1):
        env.box(0.20, yr1 - yr0, 0.22, sx * XW, (yr0 + yr1) / 2, 3.2, E["beam"], bevel=0)
        env.box(0.06, yr1 - yr0, 0.06, sx * (XW - 0.1), (yr0 + yr1) / 2, 3.42, "steel_hi", bevel=0)
    # spine trench in the nave, front of hall -> depot intake (the only utility route, FR-024)
    utility_trench(env, yfront + 0.3, ydep - 1.9, 0.0, along="Y")
    # gable at the back around the depot: tall end wall with the depot house in front of it
    for sx in (-1, 1):                                       # low gable walls either side of the depot house
        env.box(XW - 1.6, 0.25, 1.2, sx * (XW + 1.6) / 2, ydep + 1.9, 0.0, E["wall"], bevel=0.02)
        column(env, sx * XW, ydep + 1.9, 0.0, 3.4, E)
    depot_house(env, sc, 0.0, ydep, level, tier, E, lamps, w=2.5, d=3.4)
    if level >= 3:
        gantry(env, -XW, XW, ydep - 2.6, 3.42, tier, E)
    # outside the hall: tank left, pipe rack right (L2+), vent fans (L2+), stacks (L4+), stair tower (L3+)
    tx = -XW - 2.2
    env.cyl(0.65, 1.9, tx, ydep - 1.0, 0.0, ("primer", "steel", "teal_enamel", "era_dark")[tier], seg=20)
    env.cyl(0.67, 0.2, tx, ydep - 1.0, 1.9, "steel_dk", seg=20, r2=0.3)
    for z in (0.5, 1.0, 1.5):
        env.cyl(0.66, 0.04, tx, ydep - 1.0, z, E["trim"] if E["trim"] == "brass" else "steel_dk", seg=20)
    if level >= 2:
        pipe_rack(env, XW + 1.9, yfront + 0.4, ydep + 1.0, 2.0, 1 + min(2, level - 2), E, tier)
        for j in range(n_j):
            vent_fan(env, -XW - 0.2, yj(j) + 0.6, 1.15, E) if j % 2 == 0 else None
    if level >= 3:
        sx_, sy_ = -XW - 2.0, yj(min(n_j - 1, 2))
        env.box(1.3, 1.3, 4.2, sx_, sy_, 0.0, E["wall_hi"], bevel=0.02)
        for i in range(7):
            env.box(1.32, 0.03, 0.05, sx_, sy_ - 0.66, 0.4 + i * 0.55, E["trim"], bevel=0)
        env.box(0.5, 0.02, 0.9, sx_ + 0.3, sy_ - 0.66, 3.0, E["glass"] if E["glass"] != "glass" else "warmglass", bevel=0)
    if level >= 4:
        stack(env, XW + 2.6, ydep + 2.6, 0.0, 5.0 + (1.0 if level == 5 else 0), E)
    if level >= 5:
        stack(env, XW + 3.6, ydep + 1.6, 0.0, 4.0, E, r=0.18)
        for j in range(n_j):                                  # cable tray along the runway
            env.box(0.30, ROWP - 0.1, 0.05, XW - 0.35, yj(j), 3.0, "copper_dk", bevel=0)
    # foreground: front railing and a dark pipe run along the slab edge (framing)
    env.railing([(-10, YF + 0.35, 0.0), (10, YF + 0.35, 0.0)], h=0.34, mat=E["rail"])
    env.cyl(0.22, 22, -11, YF + 0.0, 0.25, "steel_xdk", seg=14, axis="X")
    env.cyl(0.14, 22, -11, YF + 0.45, 0.20, "copper_dk", seg=12, axis="X")
    lower_works(env, min(2, level - 1 if level < 4 else 2), min(tier, 3), YF)
    lay["depot"] = (0.0, ydep, 2.5, 3.4)
    lay["fit"] = [(-XW - 0.9, yfront - 1.2, 0.0), (XW + 0.9, yfront - 1.2, 0.0), (-XW - 0.9, ydep + 3.0, 3.6),
                  (XW + 0.9, ydep + 3.0, 3.6)]
    ycut = yj(min(n_j - 1, 2)) - ROWP / 2
    lay["fit_land"] = [(-XW - 0.9, ycut, 0.0), (XW + 0.9, ycut, 0.0), (-XW - 0.9, ydep + 1.0, 2.6), (XW + 0.9, ydep + 1.0, 2.6)]
    return ydep + 3.0


# ------------------------------------------------------------------ variant A: Hof-Campus, depot hub in the middle
def variant_A(sc, level, tier, lamps, lay):
    E = era(tier)
    n_m = SLOTS_BY_LEVEL[level] // 2
    # six two-bay workshop modules around the depot courtyard; growth order front pair, then back, then outer
    MODS = [(-3.3, 0.0), (3.3, 0.0), (-3.3, 4.4), (3.3, 4.4), (-3.3, 8.8), (3.3, 8.8)]
    cx, cy = 0.0, 4.4
    YF = -3.6
    env = Kit("site", cast_shadow=True, env=True)
    ground(env, -11, 11, 0, 16, YF)
    env.box(2.6, 12.0, 0.04, 0, 4.4, -0.02, E["floor"], bevel=0)            # courtyard
    for m in range(6):
        mx, my = MODS[m]
        sx = -1 if mx < 0 else 1
        if m >= n_m:
            if m == n_m:
                foundation_next(env, mx - 2.0, mx + 2.0, my - 1.6, my + 1.6, 0.0)
            continue
        env.box(4.2, 3.6, 0.05, mx, my, -0.02, E["floor"], bevel=0.01)
        # module shell: back wall and outer wall, four columns, a low-pitch roof frame over the back strip only
        env.box(4.2, 0.2, 1.1, mx, my + 1.75, 0.0, E["wall"], bevel=0.01)
        env.box(0.2, 3.6, 1.1, mx + sx * 2.1, my, 0.0, E["wall"], bevel=0.01)
        for ex in (-2.05, 2.05):
            for ey in (-1.7, 1.7):
                column(env, mx + ex, my + ey, 0.0, 2.6, E)
        env.box(4.4, 1.2, 0.06, mx, my + 2.1, 2.7, E["roof"], rx=math.radians(-10), bevel=0)
        env.box(0.06, 3.0, 0.6, mx + sx * 2.15, my, 1.6, E["glass"], bevel=0)
        wall_lamp(env, mx - sx * 1.9, my - 1.6, 2.35, E, face=sx)
        for c, ox in enumerate((-1.05, 1.05)):
            slot = 2 * m + c
            x, y = mx + ox, my - 0.15
            lay["slots"].append(dict(slot=slot, x=x, y=y, z=0.0))
            stage = STAGE_BY_LEVEL[level][1 if slot % 3 != 1 else 0]
            empty = slot == SLOTS_BY_LEVEL[level] - 1
            stopped = slot in (5, 10) and not empty
            if empty:
                build_pit(env, x, y, 0.0)
                lay["slots"][-1].update(state="build")
            else:
                machine_at(sc, x, y, 0.0, FAMILY[slot], stage, tier, not stopped, lamps)
                lay["slots"][-1].update(state="stopped" if stopped else "running", machine=FAMILY[slot], stage=stage)
        # covered trench from the module into the hub
        if abs(my - cy) < 0.1:
            utility_trench(env, -1.3 if sx > 0 else mx + 2.0, 1.3 if sx < 0 else mx - 2.0, my - 1.2, along="X")
        else:
            utility_trench(env, min(sx * 1.3, mx - sx * 2.0), max(sx * 1.3, mx - sx * 2.0), my - 1.2, along="X")
    utility_trench(env, -1.0, cy - 1.9, 0.0, along="Y")
    if n_m > 4:
        utility_trench(env, cy + 1.9, 8.8 - 1.2, 0.0, along="Y")
    depot_house(env, sc, cx, cy, level, tier, E, lamps, w=2.0, d=3.0)
    if level >= 3:          # gantry spans the courtyard on two portal frames
        for sx in (-1, 1):
            for yy in (cy - 2.3, cy - 0.3):
                column(env, sx * 1.25, yy, 0.0, 3.3, E)
            env.box(0.2, 2.2, 0.2, sx * 1.25, cy - 1.3, 3.3, E["beam"], bevel=0)
        gantry(env, -1.25, 1.25, cy - 2.0, 3.5, tier, E)
    if level >= 2:
        pipe_rack(env, 7.2, -1.2, 10.0, 2.0, 1 + min(2, level - 2), E, tier)
    if level >= 4:
        stack(env, -7.0, 10.5, 0.0, 5.5, E)
    env.railing([(-10, YF + 0.35, 0.0), (10, YF + 0.35, 0.0)], h=0.34, mat=E["rail"])
    env.cyl(0.22, 22, -11, YF + 0.0, 0.25, "steel_xdk", seg=14, axis="X")
    lower_works(env, min(2, max(0, level - 2)), tier, YF)
    lay["depot"] = (cx, cy, 2.0, 3.0)
    ext = 8.8 if n_m > 4 else (4.4 if n_m > 2 else 0.0)
    lay["fit"] = [(-6.0, -2.4, 0.0), (6.0, -2.4, 0.0), (-6.0, max(ext, 6.5) + 3.0, 3.0), (6.0, max(ext, 6.5) + 3.0, 3.0)]
    return 14.0


# ------------------------------------------------------------------ variant C: Terrassenwerk, depot as the gate house
def variant_C(sc, level, tier, lamps, lay):
    E = era(tier)
    n = SLOTS_BY_LEVEL[level]
    YF = -3.2
    env = Kit("site", cast_shadow=True, env=True)
    ground(env, -11, 11, 0, 20, YF)
    STEP = 0.45
    rows = (n + 2) // 3
    for r in range(4):
        y = 1.2 + r * 3.5
        z = r * STEP
        built = r < rows
        # terrace: retaining face + floor
        env.box(8.6, 3.5, z + 0.04, -0.6, y + 1.75 - 1.75, 0.0, E["floor"] if built else "concrete_pit", bevel=0.01)
        if r:
            env.box(8.6, 0.12, z, -0.6, y - 1.75, 0.0, E["found"], bevel=0.01)
        if not built:
            if r == rows:
                foundation_next(env, -4.6, 3.4, y - 1.6, y + 1.6, z)
            continue
        for sx in (-4.9, 3.7):
            column(env, sx, y + 1.6, z, 2.8, E)
        env.box(8.8, 0.2, 0.9, -0.6, y + 1.7, z, E["wall"], bevel=0.01)
        env.box(8.4, 0.05, 0.5, -0.6, y + 1.78, z + 1.6, E["glass"], bevel=0)
        wall_lamp(env, -0.6, y + 1.5, z + 2.4, E)
        for c in range(3):
            slot = r * 3 + c
            if slot >= 12:
                continue
            x = -2.8 + c * 2.2
            lay["slots"].append(dict(slot=slot, x=x, y=y, z=z))
            if slot >= n:
                build_pit(env, x, y, z) if slot == n else None
                lay["slots"][-1].update(state="build" if slot == n else "locked")
                continue
            stage = STAGE_BY_LEVEL[level][1 if slot % 3 != 1 else 0]
            empty = slot == n - 1
            stopped = slot in (5, 10) and not empty
            if empty:
                build_pit(env, x, y, z)
                lay["slots"][-1].update(state="build")
            else:
                machine_at(sc, x, y, z, FAMILY[slot], stage, tier, not stopped, lamps)
                lay["slots"][-1].update(state="stopped" if stopped else "running", machine=FAMILY[slot], stage=stage)
        # trench along the terrace front edge to the right side spine
        utility_trench(env, -4.3, 3.6, y - 1.25, along="X")
    utility_trench(env, -0.6, 1.2 + (rows - 1) * 3.5 - 1.25, 4.3, along="Y")
    # depot gate house at the front right, on the lower slab: the first thing you see
    depot_house(env, sc, 6.2, 1.0, level, tier, E, lamps, w=2.2, d=3.2)
    # lift/stair tower on the left joins the terraces (L2+)
    if level >= 2:
        env.box(1.2, 1.2, 2.2 + rows * STEP + 1.0, -6.0, 3.0, 0.0, E["wall_hi"], bevel=0.02)
        for i in range(6):
            env.box(1.22, 0.03, 0.05, -6.0, 2.39, 0.5 + i * 0.55, E["trim"], bevel=0)
    if level >= 3:
        gantry(env, 3.9, 8.5, 1.0 - 2.3, 3.2, tier, E)
        for sx in (3.9, 8.5):
            column(env, sx, -1.3, 0.0, 3.2, E)
            column(env, sx, 2.9, 0.0, 3.2, E)
            env.box(0.18, 4.4, 0.18, sx, 0.8, 3.2, E["beam"], bevel=0)
    if level >= 4:
        stack(env, 6.5, 15.0, 0.0, 6.0, E)
    env.railing([(-10, YF + 0.35, 0.0), (10, YF + 0.35, 0.0)], h=0.34, mat=E["rail"])
    lower_works(env, min(2, max(0, level - 2)), tier, YF)
    lay["depot"] = (6.2, 1.0, 2.2, 3.2)
    top = 1.2 + (rows - 1) * 3.5 + 2.2
    lay["fit"] = [(-6.8, -2.0, 0.0), (9.0, -2.0, 0.0), (-6.8, top, 3.5), (9.0, top, 3.5)]
    return top + 2.0


VARIANTS = {"A": variant_A, "B": variant_B, "C": variant_C}


def fit_camera(sc, pts, W, H, pad_top, pad_bot, pad_x=0.04, rot_z=0.0):
    """Orthographic camera at the game's angle, fitted so the given world points fill the HUD-free area."""
    cam = camera(sc, (0, 0, 0), 10.0, rot_z)
    R = cam.rotation_euler.to_matrix()
    right, up = R @ Vector((1, 0, 0)), R @ Vector((0, 1, 0))
    us = [Vector(p).dot(right) for p in pts]
    vs = [Vector(p).dot(up) for p in pts]
    bw, bh = max(us) - min(us), max(vs) - min(vs)
    usable_h = 1.0 - pad_top - pad_bot
    ortho = max(bw / (1 - 2 * pad_x), bh / usable_h * W / H)
    cam.data.ortho_scale = ortho
    vis_h = ortho * H / W
    uc = (max(us) + min(us)) / 2
    # place the box centre in the middle of the usable band
    vc_screen = (pad_bot - pad_top) / 2 * vis_h               # offset of the band centre from the frame centre
    vc = (max(vs) + min(vs)) / 2 - vc_screen
    fwd = R @ Vector((0, 0, -1))
    centre = right * uc + up * vc
    cam.location = centre - fwd * 60
    return cam


def run(job):
    var, lv, tr, ori = job.split("-")
    level, tier = int(lv[1:]), int(tr[1:])
    W, H = (1080, 2400) if ori == "P" else (2400, 1080)
    sc, sun = reset((W, H))
    sc.render.film_transparent = False
    lamps, lay = [], {"job": job, "slots": []}
    fy = VARIANTS[var](sc, level, tier, lamps, lay)
    sky_backdrop(fy)
    if ori == "L" and "fit_land" in lay:      # landscape: a crop at portrait machine size; the hall scrolls vertically
        lay["fit"] = lay.pop("fit_land")
    lay.pop("fit_land", None)
    # local light strategy for the concept: decal pools everywhere, 4 real lamps at the most central running machines
    cx = sum(p[0] for p in lay["fit"]) / len(lay["fit"])
    cy = sum(p[1] for p in lay["fit"]) / len(lay["fit"])
    lamps.sort(key=lambda p: abs(p[0] - cx) + abs(p[1] - cy))
    for x, y, z in lamps[:4]:
        point_lamp(sc, (x + 0.5, y - 1.0, z + 1.3), energy=70)
    pad_top, pad_bot = (0.075, 0.13) if ori == "P" else (0.10, 0.12)
    cam = fit_camera(sc, lay["fit"], W, H, pad_top, pad_bot, pad_x=0.03 if ori == "P" else 0.22)
    sc.render.filepath = os.path.join(OUT, f"{job}.png")
    bpy.ops.render.render(write_still=True)
    for s in lay["slots"]:
        x, y, z = s["x"], s["y"], s["z"]
        cs = [project(sc, cam, (x + dx, y + dy, z)) for dx in (-0.95, 0.95) for dy in (-0.95, 0.95)]
        top = project(sc, cam, (x, y, z + 1.5))
        s["cell"] = [min(c[0] for c in cs), min(min(c[1] for c in cs), top[1]), max(c[0] for c in cs), max(c[1] for c in cs)]
        s["anchor"] = list(project(sc, cam, (x + 0.6, y - 0.2, z + 1.2)))
    dx, dy, dw, dd = lay["depot"]
    ds = [project(sc, cam, (dx + a, dy + b, c)) for a in (-dw / 2, dw / 2) for b in (-dd / 2, dd / 2) for c in (0, 2.2)]
    lay["depot_rect"] = [min(p[0] for p in ds), min(p[1] for p in ds), max(p[0] for p in ds), max(p[1] for p in ds)]
    lay["size"] = [W, H]
    lay["hud_free"] = [0, pad_top * H, W, (1 - pad_bot) * H]
    del lay["fit"]
    json.dump(lay, open(os.path.join(OUT, f"{job}-layout.json"), "w"), indent=1)


for _job in JOBS:
    run(_job)
