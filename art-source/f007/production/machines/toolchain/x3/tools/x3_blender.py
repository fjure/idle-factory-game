"""F007-X3 "Werkhalle im Anschnitt": portrait-only industrial cutaway concept renders.

Builds on X2 (`../../x2/tools/x2_blender.py`, itself on the D2 builders) and changes what the owner rejected in X2
(symmetric, flat, sterile, empty ground, conveyor-like trench):
  - an asymmetric cutaway hall: full-height side wall with windows on the left (cut edges shown as a section face),
    an open crane side on the right with a maintenance annex, roof kept only over the back as a diagonal cut;
  - staggered machine rows (right column half a row back) so less is hidden;
  - no centre trench: utilities drop from wall headers to each machine; the nave is a walkway with drains;
  - a layered district: cobbled yard, a canal quay in the foreground, brick warehouses, a water tower, haze layers;
  - five building stages with their own identity (L1 workshop ... L5 works) and four technology eras
    (E0 mechanical, E1 electrified, E2 automated, E3 precision) with machine-family add-ons;
  - three portrait cameras: KA (X2 ortho 30 deg), KB (steeper ortho, closer, scrolls), KC (perspective miniature).
Concept renders only (Blender 5.2 EEVEE), deterministic, no external assets.

  blender -b --factory-startup -P x3_blender.py -- <jobs> <out_dir>
  job: K<A|B|C>-L<1..5>-E<0..3>[-W<width>x<height>]   e.g. KC-L5-E1, KC-L3-E2-W1080x2340
"""
import json
import math
import os

HERE3 = os.path.dirname(os.path.abspath(__file__))
X2SRC = os.path.normpath(os.path.join(HERE3, "..", "..", "x2", "tools", "x2_blender.py"))
_s = open(X2SRC, encoding="utf-8").read()
_s = _s[: _s.rindex("for _job in JOBS")]
exec(compile(_s, X2SRC, "exec"), globals())          # noqa: S102 - committed project code

from mathutils import Euler, Vector  # noqa: E402

PAL.update({
    "cobble": "#7a6f66", "asphalt": "#4c4849", "section": "#8c3a2c", "panel_white": "#d6d3cb", "panel_grey": "#a9aaa8",
    "water": "#2f4a56", "quay": "#8e857a", "rust": "#8a4a2e", "iron_dk": "#34343a", "plank": "#8a6a4c",
    "fence": "#c9a23c", "tree": "#5e7a4a", "tree_dk": "#4a6440", "puddle": "#5a5f6a", "zinc": "#9aa3a8", "brick_red": "#a0523e", "brick_yel": "#b8925e", "tile": "#6a7470",
})
EMIT.update({"led": ("#e8f6ff", 2.2), "window": ("#ffc27a", 1.15), "signal_g": ("#5fe08a", 2.5), "signal_a": ("#ffb020", 2.5),
             "water_hi": ("#7fa4b0", 0.6), "gaslamp": ("#ffcf7a", 3.2)})
ROWP3 = 3.6
FULL = False
STAG = 0.45 * ROWP3


def patterned(key, a, b, mortar, scale, kind="brick"):
    """Toon material whose base colour comes from a brick/checker pattern in object space (deterministic)."""
    m = toon(key, a)
    nt = m.node_tree
    mix = [n for n in nt.nodes if n.bl_idname == "ShaderNodeMix" and n.blend_type == "MULTIPLY" and not n.inputs[6].is_linked][0]
    tc = nt.nodes.new("ShaderNodeTexCoord")
    if kind == "brick":
        t = nt.nodes.new("ShaderNodeTexBrick")
        t.inputs["Color1"].default_value = srgb(a)
        t.inputs["Color2"].default_value = srgb(b)
        t.inputs["Mortar"].default_value = srgb(mortar)
        t.inputs["Scale"].default_value = scale
        t.inputs["Mortar Size"].default_value = 0.035
        t.inputs["Bias"].default_value = 0.0
    else:
        t = nt.nodes.new("ShaderNodeTexChecker")
        t.inputs["Color1"].default_value = srgb(a)
        t.inputs["Color2"].default_value = srgb(b)
        t.inputs["Scale"].default_value = scale
    nt.links.new(tc.outputs["Object"], t.inputs["Vector"])
    nt.links.new(t.outputs["Color"], mix.inputs[6])
    MATS[key] = m


def setup_materials():
    patterned("brickwall", "#a65a42", "#8a4634", "#d0b8a0", 2.2)
    patterned("brickwall_y", "#bd9660", "#a07a4c", "#e0d0b4", 2.2)
    patterned("cobbles", "#80766c", "#74695f", "#5c544c", 4.0)
    patterned("floorplank", "#8e6c4c", "#74563c", "#4e3a2c", 1.2)
    patterned("floortile", "#5e6c68", "#566360", "#3e4846", 2.2, kind="checker")
    patterned("floortile3", "#3e4648", "#373e40", "#2a3032", 2.2, kind="checker")
    patterned("quaystone", "#958b80", "#7a7268", "#4e4a44", 1.4)
    MATS["glassbox"] = flat_alpha("glassbox", "#cfeef4", 0.16)
    MATS["hazeband"] = flat_alpha("hazeband", "#d9a48c", 0.30)
    MATS["hazeband2"] = flat_alpha("hazeband2", "#9a8aa4", 0.42)


def tech(e):
    """Technology era: mechanical, electrified, automated, precision (artistic direction only, no gameplay)."""
    return {
        0: dict(name="Mechanik", wall="brickwall", wall2="brick_dk", col="iron_dk", beam="iron_dk", floor="floorplank",
                roof="roof", trim="steel", glass="window", lamp="gaslamp", sec="section", rail="iron_dk", clad="brickwall"),
        1: dict(name="Elektrifizierung", wall="brickwall", wall2="cladding", col="steel_dk", beam="steel_xdk", floor="floortile",
                roof="zinc", trim="hazard", glass="window", lamp="lamp", sec="section", rail="hazard", clad="cladding"),
        2: dict(name="Automatisierung", wall="brickwall_y", wall2="teal_enamel", col="teal_dk", beam="steel_xdk", floor="floortile",
                roof="slate", trim="fence", glass="warmglass", lamp="lamp", sec="section", rail="fence", clad="teal_enamel"),
        3: dict(name="Präzision", wall="panel_white", wall2="panel_grey", col="era_dark", beam="era_dark", floor="floortile3",
                roof="era_dark", trim="brass", glass="led", lamp="led", sec="era_dark_hi", rail="era_dark", clad="panel_white"),
    }[e]


# ------------------------------------------------------------------ machine add-ons per technology era (local coords)
def era_addon(k, kind, e):
    if e == 0:            # flywheel pulley and flat belt up to the line shaft (power, not goods)
        k.wheel(0.20, 0.06, -0.52, 0.42, 0.62, "iron_dk", "steel_xdk", spokes=6, axis="X")
        k.box(0.05, 0.025, 1.55, -0.49, 0.42, 0.62, "rubber", bevel=0)
    elif e == 1:          # electric motor and conduit
        k.cyl(0.12, 0.28, -0.66, 0.44, 0.24, "steel_blue", seg=12, axis="X")
        k.box(0.10, 0.10, 0.12, -0.52, 0.44, 0.12, "steel_dk", bevel=0.01)
        k.box(0.03, 0.03, 1.5, -0.66, 0.50, 0.30, "steel_dk", bevel=0)
        k.box(0.08, 0.05, 0.10, -0.66, 0.50, 1.80, "white_line", bevel=0)       # insulator box
    elif e == 2:          # control cabinet with screen, signal tower, safety fence segments
        k.box(0.24, 0.14, 0.60, -0.56, 0.50, 0.10, "cladding", bevel=0.01)
        k.box(0.16, 0.01, 0.12, -0.56, 0.425, 0.52, "screen", bevel=0)
        k.cyl(0.025, 0.40, 0.52, 0.52, 0.10, "steel_dk", seg=6)
        k.box(0.06, 0.06, 0.06, 0.52, 0.52, 0.50, "signal_g", bevel=0)
        k.box(0.06, 0.06, 0.06, 0.52, 0.52, 0.56, "signal_a", bevel=0)
        for (a, b) in (((-0.75, 0.72), (0.75, 0.72)), ((0.75, 0.72), (0.75, -0.2))):
            k.railing([(a[0], a[1], 0.10), (b[0], b[1], 0.10)], h=0.42, mat="fence")
    else:                 # precision cell: glass enclosure with a dark frame and an LED sill
        k.box(1.30, 1.30, 1.28, 0.0, 0.0, 0.11, "glassbox", bevel=0.02)
        for sx in (-1, 1):
            for sy in (-1, 1):
                k.box(0.035, 0.035, 1.28, sx * 0.65, sy * 0.65, 0.11, "era_dark", bevel=0)
        k.box(1.32, 0.04, 0.04, 0, -0.65, 1.38, "era_dark", bevel=0)
        k.box(1.32, 0.04, 0.04, 0, 0.65, 1.38, "era_dark", bevel=0)
        k.box(1.20, 0.02, 0.025, 0, -0.67, 0.13, "led", bevel=0)


def machine3(sc, x, y, kind, stage, e, running, lamps):
    k = Kit(f"m3-{kind}-{x:.1f}-{y:.1f}", cast_shadow=False)
    BUILD[kind](k, stage, min(3, e + (1 if e >= 2 else 0)), running=running)
    era_addon(k, kind, e)
    k.blob(0.95 / MSCALE, 0.95 / MSCALE)
    k.root.location = (x, y, 0)
    k.root.rotation_euler = (0, 0, math.radians(45))
    k.root.scale = (MSCALE,) * 3
    pk = Kit("plinth", cast_shadow=False)
    plinth(pk, min(3, e))
    pk.root.location = (x, y, 0)
    if running:
        lamps.append((x, y, 0.0))
        grid_plane(Kit("pool", cast_shadow=False), 2.2, 1.7, x, y - 0.6, 0.03, "pool")


# ------------------------------------------------------------------ environment layers
def district(env, e, level, YQ, yback, xmin=-14, xmax=14):
    """Cobbled yard, canal quay in front (foreground frame), warehouses and a water tower behind, haze layers."""
    env.box(xmax - xmin + 12, yback - YQ + 30, 0.06, (xmin + xmax) / 2, (YQ + yback) / 2 + 10, -0.08, "cobbles", bevel=0)
    # canal in the foreground: quay wall, water, bollards, a moored pontoon (static)
    env.box(40, 0.9, 1.0, 0, YQ, -1.0, "quaystone", bevel=0.02)
    env.box(40, 0.30, 0.10, 0, YQ + 0.30, 0.0, "quay", bevel=0.01)
    env.box(80, 40.0, 0.02, 0, YQ - 20.4, -0.9, "water", bevel=0)
    env.box(80, 2.0, 0.6, 0, YQ - 14.0, -0.9, "quaystone", bevel=0)                                   # far bank
    env.box(80, 20.0, 0.05, 0, YQ - 25.0, -0.35, "gravel", bevel=0)
    for i in range(14):
        env.box(1.0 + (i % 3) * 0.6, 0.05, 0.003, -12 + i * 1.9, YQ - 1.0 - (i % 4) * 0.7, -0.875, "water_hi", bevel=0)
    for i in range(9):
        env.cyl(0.10, 0.24, -10 + i * 2.6, YQ + 0.15, 0.0, "iron_dk", seg=10)
        env.cyl(0.13, 0.05, -10 + i * 2.6, YQ + 0.15, 0.24, "iron_dk", seg=10)
    env.railing([(-16, YQ + 0.42, 0.0), (16, YQ + 0.42, 0.0)], h=0.36, mat="iron_dk")
    # road band on the right, kerb, lamp posts (gas lamps early, electric later)
    env.box(3.0, yback - YQ, 0.02, 10.2, (YQ + yback) / 2, -0.06, "asphalt", bevel=0)
    env.box(0.15, yback - YQ, 0.08, 8.6, (YQ + yback) / 2, -0.06, "quay", bevel=0)
    for i in range(5):
        y = YQ + 2.5 + i * 5.0
        env.cyl(0.05, 2.4, 8.8, y, 0.0, "iron_dk", seg=8)
        env.box(0.22, 0.22, 0.24, 8.8, y, 2.4, "lamp" if e else "gaslamp", bevel=0.02)
        grid_plane(Kit("rpool", cast_shadow=False), 2.4, 2.4, 9.4, y - 0.4, -0.03, "pool")
    # neighbouring warehouses (left back) with sawtooth roofs, darker and hazed: depth layer 1
    for i, (wx, wy, ww, wd, wh) in enumerate(((-11.0, yback - 6, 5.0, 8.0, 3.2), (-11.5, yback + 4, 6.0, 6.0, 4.2),
                                              (-4.0, yback + 7, 7.0, 4.0, 3.6), (5.5, yback + 8, 6.0, 5.0, 3.0))):
        m = "brickwall" if i % 2 == 0 else "brickwall_y"
        env.box(ww, wd, wh, wx, wy, 0.0, m, bevel=0.02)
        for t in range(int(ww / 1.4)):
            env.box(1.4, wd, 0.06, wx - ww / 2 + 0.7 + t * 1.4, wy, wh + 0.35, "roof", ry=math.radians(-28), bevel=0)
            env.box(0.06, wd - 0.2, 0.5, wx - ww / 2 + 1.38 + t * 1.4, wy, wh, "glass", bevel=0)
        for r in range(3):
            for c in range(int(ww / 1.0)):
                env.box(0.4, 0.04, 0.5, wx - ww / 2 + 0.5 + c * 1.0, wy - wd / 2 - 0.02, 0.5 + r * 0.9,
                        "window" if (r + c + i) % 4 == 0 else "glass_dk", bevel=0)
    # water tower hero (right back)
    tx, ty = 7.5, yback - 1.0
    m = Kit("wtower", cast_shadow=True, env=True)
    m.lattice(1.1, 0.8, 6.0, 0.0, "iron_dk", levels=5, xbrace=True, t=0.06)
    m.cyl(1.4, 1.8, 0, 0, 6.0, "rust" if e < 2 else ("teal_enamel" if e == 2 else "panel_white"), seg=24)
    m.cyl(1.5, 0.5, 0, 0, 7.8, "roof", seg=24, r2=0.2)
    m.cyl(1.42, 0.08, 0, 0, 6.9, "iron_dk", seg=24)
    m.root.location = (tx, ty, 0)
    # distant chimneys and gasholder: depth layer 2, behind a haze band
    for cx, h in ((-8.0, 9.0), (-2.0, 11.0), (11.0, 8.0)):
        env.cyl(0.35, h, cx, yback + 16, 0.0, "brick_dk", seg=12, r2=0.25)
    env.cyl(3.0, 4.0, 2.0, yback + 18, 0.0, "steel_dk", seg=28)
    env.box(60, 0.05, 6.0, 0, yback + 12, 0.0, "hazeband", bevel=0)
    env.box(60, 0.05, 9.0, 0, yback + 20, 0.0, "hazeband2", bevel=0)


def maintenance_annex(env, x0, y0, y1, e, T):
    """Lean-to maintenance bay on the open right side: workbench, tool wall, spare parts, chain hoist."""
    w = 2.6
    env.box(w, y1 - y0, 0.04, x0 + w / 2, (y0 + y1) / 2, -0.02, "floortile" if e else "floorplank", bevel=0)
    env.box(0.18, y1 - y0, 2.4, x0 + w, (y0 + y1) / 2, 0.0, T["clad"], bevel=0.01)
    for i in range(int((y1 - y0) / 1.1)):                                                       # roof as purlins + sheets with gaps (we look in)
        env.box(w + 0.3, 0.06, 0.08, x0 + w / 2 + 0.1, y0 + 0.5 + i * 1.1, 2.5, T["beam"], bevel=0)
    env.box(w + 0.3, (y1 - y0) * 0.45, 0.05, x0 + w / 2 + 0.1, y1 - (y1 - y0) * 0.225, 2.62, "roof", bevel=0)
    # cut edge of the lean-to roof (section face) where we look in
    env.box(w + 0.3, 0.10, 0.12, x0 + w / 2 + 0.1, y0, 2.5, T["sec"], bevel=0)
    yb = y0 + 0.8
    env.box(1.6, 0.6, 0.85, x0 + w - 0.5, yb + 0.6, 0.0, "plank" if e < 2 else "steel_dk", bevel=0.02)    # bench
    env.box(0.4, 0.3, 0.2, x0 + w - 0.8, yb + 0.6, 0.85, "steel_blue", bevel=0.02)                       # vice/part
    env.box(0.05, 1.8, 1.2, x0 + w - 0.12, yb + 1.6, 0.9, "steel_dk", bevel=0)                         # tool wall
    for i in range(6):
        env.box(0.04, 0.10, 0.35, x0 + w - 0.16, yb + 0.9 + i * 0.28, 1.2 + (i % 2) * 0.3, ("hazard", "steel_hi", "copper")[i % 3], bevel=0)
    for i in range(3):                                                                                   # spare parts rack
        env.box(0.9, 0.5, 0.04, x0 + 0.7, y1 - 0.8, 0.2 + i * 0.55, "steel_dk", bevel=0)
        env.box(0.3, 0.3, 0.3, x0 + 0.5, y1 - 0.8, 0.24 + i * 0.55, ("copper", "steel_blue", "wood")[i], bevel=0.02)
        env.cyl(0.13, 0.4, x0 + 0.95, y1 - 0.8, 0.24 + i * 0.55, "steel_hi", seg=10)
    env.box(0.06, 0.06, 2.4, x0 + 0.3, y1 - 0.2, 0.0, T["col"], bevel=0)
    env.box(0.06, 0.06, 2.4, x0 + 0.3, y0 + 0.2, 0.0, T["col"], bevel=0)
    env.box(0.10, y1 - y0 - 0.4, 0.10, x0 + 0.3, (y0 + y1) / 2, 2.3, T["beam"], bevel=0)              # hoist rail
    env.box(0.2, 0.16, 0.18, x0 + 0.3, yb + 1.2, 2.12, "hazard", bevel=0.01)
    env.box(0.012, 0.012, 1.1, x0 + 0.3, yb + 1.2, 1.0, "steel_xdk", bevel=0)
    env.box(0.18, 0.12, 0.08, x0 + 0.3, yb + 1.2, 0.95, "hazard", bevel=0)
    wall_lamp(env, x0 + w - 0.2, yb + 0.6, 2.1, dict(trim="steel", lamp="lamp"), face=-1)


def yard_props(env, e, level, XL, XR, yfront, YQ):
    """Life on the yard between the hall and the quay: material piles, pallets, a hand cart or forklift, trees, puddles."""
    ym = (yfront + YQ) / 2
    for i in range(3):                                                                          # ore heap (cone) and coils
        env.cyl(0.9 - i * 0.25, 0.5, XL + 0.8 + i * 0.3, ym + 0.2, i * 0.35, "ore", seg=10, r2=0.5 - i * 0.12)
    for i in range(3):
        env.cyl(0.32, 0.36, XL + 2.6 + i * 0.75, ym - 0.3, 0.0, "steel_hi", seg=14, axis="Y")
        env.cyl(0.12, 0.38, XL + 2.6 + i * 0.75, ym - 0.31, 0.0, "steel_xdk", seg=10, axis="Y")
    for i in range(2):
        env.box(0.9, 0.9, 0.12, 1.4 + i * 1.1, ym + 0.4, 0.0, "wood", bevel=0)
        env.box(0.8, 0.8, 0.5, 1.4 + i * 1.1, ym + 0.4, 0.12, "copper" if i else "tarp", bevel=0.03)
    if e >= 1:                                                                                 # forklift (electric era on)
        env.box(0.7, 1.0, 0.45, XR - 0.6, ym - 0.2, 0.12, "hazard", bevel=0.04)
        env.box(0.6, 0.5, 0.6, XR - 0.6, ym - 0.05, 0.57, "steel_xdk", bevel=0.02)
        env.box(0.06, 0.06, 1.3, XR - 0.85, ym - 0.75, 0.0, "steel_dk", bevel=0)
        env.box(0.06, 0.06, 1.3, XR - 0.35, ym - 0.75, 0.0, "steel_dk", bevel=0)
        env.box(0.6, 0.5, 0.04, XR - 0.6, ym - 1.0, 0.1, "steel_dk", bevel=0)
    else:                                                                                      # hand cart with ore
        env.box(1.0, 0.6, 0.35, XR - 0.6, ym - 0.2, 0.3, "plank", bevel=0.02)
        env.cyl(0.28, 0.06, XR - 0.6, ym - 0.2, 0.28, "iron_dk", seg=12, axis="X")
        env.cyl(0.35, 0.2, XR - 0.6, ym - 0.2, 0.62, "ore", seg=8, r2=0.1)
    for i, (tx, ty) in enumerate(((XR + 4.6, YQ + 1.2), (XR + 4.6, yfront + 3.5), (XL - 3.0, YQ + 1.0), (XL - 4.6, ym + 2.0))):
        env.cyl(0.07, 0.9, tx, ty, 0.0, "timber_dk", seg=6)
        env.cyl(0.55 + 0.1 * (i % 2), 1.0, tx, ty, 0.8, "tree" if i % 2 else "tree_dk", seg=10, r2=0.25)
    for i in range(4):
        env.box(0.6 + 0.3 * (i % 2), 0.4, 0.004, XL + 1.0 + i * 1.7, YQ + 0.9 + (i % 3) * 0.4, -0.015, "puddle", bevel=0)


# ------------------------------------------------------------------ the cutaway works
def works(sc, level, e, lamps, lay):
    T = tech(e)
    setup_materials()
    n_j = SLOTS_BY_LEVEL[level] // 2
    XL, XR, XC = -3.9, 3.9, 2.25
    ydep = 5 * ROWP3 + 2.2
    yj = lambda j: (5 - j) * ROWP3              # noqa: E731
    yfront = yj(n_j - 1) - ROWP3 / 2 - 0.3
    YQ = yfront - (4.6 if level >= 4 else 3.4)
    env = Kit("site", cast_shadow=True, env=True)
    district(env, e, level, YQ, ydep + 4.0)
    big = level >= 3
    H = 4.2 if big else 2.7
    # floor of the built part (wood early era, tiles later), walkway and drains in the nave
    env.box(XR - XL, ydep + 2.0 - yfront, 0.05, (XL + XR) / 2, (yfront + ydep + 2.0) / 2, -0.02, T["floor"], bevel=0)
    env.box(1.6, ydep - 2.0 - yfront, 0.006, 0.0, (yfront + ydep - 2.0) / 2, 0.035, "epoxy_dk", bevel=0)
    for sx in (-0.8, 0.8):
        env.box(0.05, ydep - 2.0 - yfront, 0.008, sx, (yfront + ydep - 2.0) / 2, 0.04, "line", bevel=0)
    for j in range(n_j):
        env.box(0.5, 0.18, 0.01, 0.0, yj(j) - 0.5, 0.04, "steel_xdk", bevel=0)                      # floor drain
    # LEFT: full-height side wall (cut at the top with a section face), windows, pilasters, header pipes
    L = ydep + 2.0 - yfront
    env.box(0.35, L, H, XL - 0.18, (yfront + ydep + 2.0) / 2, 0.0, T["wall"], bevel=0)
    env.box(0.37, L, 0.10, XL - 0.18, (yfront + ydep + 2.0) / 2, H, T["sec"], bevel=0)               # section face
    nwin = int(L / 1.8)
    for i in range(nwin):
        wy = yfront + 0.9 + i * 1.8
        env.box(0.06, 1.0, H * 0.45, XL + 0.0, wy, H * 0.30, T["glass"], bevel=0)
        env.box(0.40, 0.22, H, XL - 0.18, wy + 0.9, 0.0, T["wall2"], bevel=0.01)                   # pilaster
    # front gable cut: the wall's front end shows its section
    env.box(0.37, 0.10, H, XL - 0.18, yfront, 0.0, T["sec"], bevel=0)
    # header pipe along the left wall, drops to each left machine (utilities, never machine-to-machine)
    hz = H - 0.7 if big else H - 0.4
    env.cyl(0.09, L - 0.4, XL + 0.25, yfront + 0.2, hz, "copper" if e < 3 else "steel_hi", seg=12, axis="Y")
    env.cyl(0.06, L - 0.4, XL + 0.45, yfront + 0.2, hz + 0.1, "steel_hi" if e < 3 else "led", seg=10, axis="Y")
    # RIGHT: open crane side: columns, runway beam, low parapet; annex beyond from L3
    for j in range(n_j + 1):
        y = yj(min(j, n_j - 1)) + ROWP3 / 2 if j < n_j else yfront + 0.3
        column(env, XR, y, 0.0, H, dict(col=T["col"], trim=T["trim"]))
    env.box(0.22, L - 1.0, 0.24, XR, (yfront + ydep + 1.0) / 2, H - 0.25, T["beam"], bevel=0)
    env.box(0.18, L - 2.0, 0.55, XR + 0.05, (yfront + ydep) / 2, 0.0, T["wall2"], bevel=0.01)
    if big:
        maintenance_annex(env, XR + 0.3, yj(min(n_j - 1, 2)) - 1.0, ydep - 1.2, e, T)
    # BACK: depot house with roof; the hall roof survives only over the back, cut diagonally (section edge)
    depot_house(env, sc, 0.0, ydep, level, min(3, e), dict(wall=T["clad"], wall_hi=T["wall2"], col=T["col"], beam=T["beam"],
                trim=T["trim"] if T["trim"] in ("brass", "hazard") else "steel", roof=T["roof"],
                glass="warmglass" if e else "glass", lamp=T["lamp"] if T["lamp"] != "gaslamp" else "lamp", found="concrete_hi"),
                lamps, w=2.6, d=3.4)
    roof_y0 = ydep - 3.6
    nstrip = 8
    for i in range(nstrip):
        x0 = XL + i * (XR - XL) / nstrip
        x1 = x0 + (XR - XL) / nstrip
        ycut = roof_y0 + (i * 0.55 if i < nstrip - 2 else 2.6)          # diagonal cut, deeper on the right
        ylen = ydep + 2.2 - ycut
        if ylen < 0.6:
            continue
        zt = H + 0.9
        env.box(x1 - x0 - 0.04, ylen, 0.07, (x0 + x1) / 2, ycut + ylen / 2, H + 0.45, T["roof"], rx=math.radians(-9), bevel=0)
        env.box(x1 - x0, 0.10, 0.16, (x0 + x1) / 2, ycut, H + 0.25, T["sec"], bevel=0)            # cut edge
        if big:
            env.beam(((x0 + x1) / 2, ycut + 0.1, H), ((x0 + x1) / 2, ydep + 2.0, zt), 0.05, T["beam"])   # rafter
    if big:                                                                                      # trusses at the back only
        for ty in (ydep - 2.4, ydep + 0.4):
            env.box(XR - XL, 0.14, 0.14, 0, ty, H, T["beam"], bevel=0)
            env.box(XR - XL, 0.10, 0.10, 0, ty, H + 0.85, T["beam"], bevel=0)
            for i in range(9):
                xa = XL + i * (XR - XL) / 8
                env.beam((xa, ty, H), (xa + (XR - XL) / 16, ty, H + 0.85), 0.04, T["beam"])
        gantry(env, XL + 0.1, XR, ydep - 2.9, H - 0.02, min(3, e), dict(trim=T["trim"]))
    # ERA infrastructure
    if e == 0:            # line shafts above each machine column, with hangers; boiler house with stack (left back)
        for x in (-XC, XC):
            env.cyl(0.05, L - 1.0, x - 0.55, yfront + 0.5, 2.25, "steel_hi", seg=10, axis="Y")
            for j in range(n_j):
                env.box(0.05, 0.05, H - 2.25, x - 0.55, yj(j) + 0.2, 2.25, T["beam"], bevel=0)
        env.box(2.6, 2.6, 2.0, XL - 2.4, ydep - 1.0, 0.0, "brickwall", bevel=0.02)
        env.box(2.7, 2.7, 0.10, XL - 2.4, ydep - 1.0, 2.0, "roof", bevel=0)
        stack(env, XL - 2.0, ydep - 0.2, 0.0, 6.5, dict(wall="brick", found="concrete", trim="steel"), r=0.28)
        for i in range(3):
            env.box(0.3, 0.04, 0.5, XL - 3.2 + i * 0.6, ydep - 2.31, 0.6, "window", bevel=0)
    if e == 1:            # transformer kiosk, cable on insulators along the right runway, enamel pendant lamps
        env.box(1.6, 1.4, 1.8, XL - 2.2, ydep - 1.0, 0.0, "brickwall", bevel=0.02)
        env.box(1.7, 1.5, 0.3, XL - 2.2, ydep - 1.0, 1.8, "roof", rx=0, bevel=0.02)
        for i in range(3):
            env.cyl(0.04, 0.35, XL - 2.7 + i * 0.5, ydep - 1.0, 2.1, "white_line", seg=8)
        env.cyl(0.03, L - 1.5, XR - 0.1, yfront + 0.8, H - 0.5, "rubber", seg=8, axis="Y")
    if e == 2:            # cable trays, signal beacons, control room box above the depot
        env.box(0.40, L - 1.5, 0.08, XR - 0.4, (yfront + ydep) / 2, H - 0.8, "steel_dk", bevel=0)
        env.box(2.2, 1.4, 1.1, -XL - 1.2, ydep + 1.3, 2.4, "teal_enamel", bevel=0.02)
        env.box(2.0, 0.04, 0.5, -XL - 1.2, ydep + 0.59, 2.75, "screen", bevel=0)
    if e == 3:            # LED light lines on the trusses' lines, clean panel annex, glass bridge
        for x in (-XC, XC):
            env.box(0.06, L - 1.5, 0.04, x, (yfront + ydep) / 2, H - 0.3, "led", bevel=0)
        env.box(2.6, 4.0, 3.0, XL - 2.2, ydep - 1.0, 0.0, "panel_white", bevel=0.02)
        env.box(2.5, 0.04, 0.6, XL - 2.2, ydep - 3.02, 1.8, "led", bevel=0)
    # LEVEL identity beyond the hall size
    if level <= 2:        # complete small workshop: front gable wall with doors on the left half, yard with stock
        env.box(3.6, 0.25, H, XL + 1.8, yfront - 0.05, 0.0, T["wall"], bevel=0.01)
        env.box(3.62, 0.27, 0.10, XL + 1.8, yfront - 0.05, H, T["sec"], bevel=0)
        env.box(1.4, 0.06, 1.9, XL + 2.1, yfront - 0.2, 0.0, "plank", bevel=0)
        env.box(0.2, 0.12, 0.08, XL + 2.1, yfront - 0.3, 2.0, T["lamp"] if T["lamp"] != "led" else "led", bevel=0)
        for i in range(4):                                                                       # stock pallets in the yard
            env.box(0.8, 0.8, 0.10, XR + 1.2 + (i % 2) * 1.0, yfront + 0.6 + (i // 2) * 1.0, 0.0, "wood", bevel=0)
            env.box(0.7, 0.7, 0.45, XR + 1.2 + (i % 2) * 1.0, yfront + 0.6 + (i // 2) * 1.0, 0.10, ("copper", "steel_hi")[i % 2], bevel=0.02)
        if level == 2:     # open steel canopy that extends the shed (the next stage visibly starting)
            for sx in (XL + 0.2, XR):
                env.box(0.12, 0.12, H, sx, yfront + 0.2, 0.0, "steel_dk", bevel=0)
            env.box(XR - XL, 1.2, 0.05, 0, yfront + 0.6, H, "zinc", bevel=0)
    if level >= 4:        # utility tower (stair + tank) on the left, office block at the front right
        ux, uy = XL - 2.0, yj(min(n_j - 1, 3))
        env.box(1.6, 1.6, 6.0, ux, uy, 0.0, T["wall2"], bevel=0.02)
        for i in range(9):
            env.box(0.5, 0.04, 0.5, ux + 0.3, uy - 0.82, 0.6 + i * 0.6, T["glass"] if i % 2 else "glass_dk", bevel=0)
        env.cyl(0.9, 1.2, ux, uy, 6.0, "steel_dk" if e < 3 else "panel_white", seg=20)
        env.box(2.6, 2.0, 2.2, XR + 1.8, yfront + 1.2, 0.0, T["clad"], bevel=0.02)
        for i in range(4):
            env.box(0.45, 0.04, 0.7, XR + 0.9 + i * 0.6, yfront + 0.18, 1.0, T["glass"], bevel=0)
        env.box(2.7, 2.1, 0.12, XR + 1.8, yfront + 1.2, 2.2, T["beam"], bevel=0)
    if level >= 5:
        stack(env, XL - 1.4, ydep + 3.5, 0.0, 9.0, dict(wall="brick", found="stone" if e >= 2 else "concrete", trim="brass" if e >= 2 else "steel"), r=0.32)
    # machines: staggered rows; one free slot at the front of the newest row; two stopped for the indicators
    for j in range(n_j):
        for c, sx in enumerate((-1, 1)):
            slot = 2 * j + c
            x, y = sx * XC, yj(j) + (STAG if sx > 0 else 0.0) - 0.3
            lay["slots"].append(dict(slot=slot, x=x, y=y, z=0.0))
            stage_lo, stage_hi = STAGE_BY_LEVEL[level]
            stage = stage_hi if (slot % 3) != 1 else stage_lo
            empty = slot == SLOTS_BY_LEVEL[level] - 1 and not FULL
            stopped = slot in (5, 10) and not empty
            if empty:
                build_pit(env, x, y, 0.0)
                lay["slots"][-1].update(state="build")
                continue
            machine3(sc, x, y, FAMILY[slot], stage, e, not stopped, lamps)
            lay["slots"][-1].update(state="stopped" if stopped else "running", machine=FAMILY[slot], stage=stage)
            # utility drop from the wall header (left) or the runway (right), into a floor box at the plinth
            hx = XL + 0.25 if sx < 0 else XR - 0.15
            env.box(abs(x - hx) - 0.7, 0.06, 0.06, (hx + x - sx * 0.7) / 2, y + 0.4, hz if sx < 0 else H - 0.4, "steel_dk", bevel=0)
            env.box(0.06, 0.06, (hz if sx < 0 else H - 0.4) - 0.1, x - sx * 0.7, y + 0.4, 0.1, "copper_dk" if e < 3 else "steel_hi", bevel=0)
            env.box(0.22, 0.16, 0.16, x - sx * 0.7, y + 0.4, 0.0, T["wall2"], bevel=0.01)
    lay["depot"] = (0.0, ydep, 2.6, 3.4)
    yard_props(env, e, level, XL, XR, yfront, YQ)
    lay["extent"] = dict(hl=XL - 0.6, hr=XR + 0.4, xl=XL - 2.6, xr=XR + 3.2, yf=yfront - 1.6, yb=ydep + 3.0, H=H, YQ=YQ)
    return ydep + 6.0


def camera_rig(sc, kind, lay, W, H):
    """KA ortho 30 deg (X2); KB ortho 40 deg with 12 deg yaw, framed on the back three joch (the view scrolls);
    KC perspective 42 deg with 14 deg yaw, telephoto 'miniature' with shallow depth of field."""
    ex = lay["extent"]
    pts = [(ex["xl"], ex["yf"], 0.0), (ex["xr"], ex["yf"], 0.0), (ex["xl"], ex["yb"], ex["H"] + 1.0), (ex["xr"], ex["yb"], ex["H"] + 1.0)]
    pad_top, pad_bot = 0.085, 0.15
    if kind == "KA":
        return fit_camera(sc, pts, W, H, pad_top, pad_bot, pad_x=0.0)
    hall = [(ex["hl"], ex["yf"] + 1.0, 0.0), (ex["hr"], ex["yf"] + 1.0, 0.0), (ex["hl"], ex["yb"] - 1.5, ex["H"]), (ex["hr"], ex["yb"] - 1.5, ex["H"])]
    pts = hall
    yaw = math.radians(12 if kind == "KB" else 14)
    elev = 40 if kind == "KB" else 42
    cam = fit_camera(sc, pts, W, H, pad_top, pad_bot, pad_x=0.0, rot_z=yaw)
    cam.rotation_euler = Euler((math.radians(90 - elev), 0, yaw))
    R = cam.rotation_euler.to_matrix()
    right, up, fwd = R @ Vector((1, 0, 0)), R @ Vector((0, 1, 0)), R @ Vector((0, 0, -1))
    us = [Vector(p).dot(right) for p in pts]
    vs = [Vector(p).dot(up) for p in pts]
    if kind == "KB":
        ortho = (max(us) - min(us)) * 0.74          # close zoom: the hall is wider than the screen, the view scrolls
        cam.data.ortho_scale = ortho
        vis_h = ortho * H / W
        c = right * ((max(us) + min(us)) / 2 + 0.05 * ortho) + up * ((max(vs) + min(vs)) / 2 + 0.12 * vis_h)
        cam.location = c - fwd * 60
        return cam
    # perspective: same framing width at the target plane, telephoto distance
    width = max((max(us) - min(us)) * 1.04, (max(vs) - min(vs)) / (1 - pad_top - pad_bot) * W / H)
    D = 34.0
    cam.data.type = "PERSP"
    cam.data.sensor_fit = "HORIZONTAL"
    cam.data.sensor_width = 36
    cam.data.lens = 36 * D / width
    vis_h = width * H / W
    c = right * (max(us) + min(us)) / 2 + up * ((max(vs) + min(vs)) / 2 - (pad_bot - pad_top) / 2 * vis_h - 0.4)
    cam.location = c - fwd * D
    cam.data.clip_end = 300
    cam.data.dof.use_dof = True
    cam.data.dof.focus_distance = D
    cam.data.dof.aperture_fstop = 1.2
    return cam


def run3(job):
    parts = job.split("-")
    kind, level, e = parts[0], int(parts[1][1:]), int(parts[2][1:])
    W, H = 1080, 2400
    global FULL
    FULL = "F" in parts[3:]
    for p in parts[3:]:
        if p.startswith("W"):
            W, H = (int(v) for v in p[1:].split("x"))
    sc, sun = reset((W, H))
    sc.render.film_transparent = False
    if e == 3:
        sun.color = srgb("#fff0dc")[:3]
    lamps, lay = [], {"job": job, "slots": []}
    fy = works(sc, level, e, lamps, lay)
    sky_backdrop(fy + 10)
    cam = camera_rig(sc, kind, lay, W, H)
    ex = lay.pop("extent")
    lamps.sort(key=lambda p: abs(p[0]) + abs(p[1] - (ex["yf"] + ex["yb"]) / 2))
    for x, y, z in lamps[:4]:
        point_lamp(sc, (x + 0.5, y - 1.0, z + 1.4), energy=80)
    sc.render.filepath = os.path.join(OUT, f"{job}.png")
    bpy.ops.render.render(write_still=True)
    widths = []
    for s in lay["slots"]:
        x, y, z = s["x"], s["y"], s["z"]
        cs = [project(sc, cam, (x + dx, y + dy, z)) for dx in (-0.95, 0.95) for dy in (-0.95, 0.95)]
        top = project(sc, cam, (x, y, z + 1.5))
        s["cell"] = [min(c[0] for c in cs), min(min(c[1] for c in cs), top[1]), max(c[0] for c in cs), max(c[1] for c in cs)]
        s["anchor"] = list(project(sc, cam, (x + 0.6, y - 0.2, z + 1.2)))
        if 0 <= s["cell"][1] and s["cell"][3] <= H:
            widths.append(s["cell"][2] - s["cell"][0])
    dx, dy, dw, dd = lay["depot"]
    ds = [project(sc, cam, (dx + a, dy + b, c)) for a in (-dw / 2, dw / 2) for b in (-dd / 2, dd / 2) for c in (0, 2.2)]
    lay["depot_rect"] = [min(p[0] for p in ds), min(p[1] for p in ds), max(p[0] for p in ds), max(p[1] for p in ds)]
    lay["size"] = [W, H]
    lay["cell_width_px"] = dict(mean=sum(widths) / max(1, len(widths)), min=min(widths or [0]), visible=len(widths),
                                total=len([s for s in lay["slots"]]))
    json.dump(lay, open(os.path.join(OUT, f"{job}-layout.json"), "w"), indent=1)


for _job in JOBS:
    run3(_job)
