"""F007-X3.1 "production first": plates without machines + one image layer per slot, build stage and era.

Changes against X3 (owner brief 2026-12-18 and findings X3-02, X3-07):
  - machines 1.35x larger (MSCALE 1.55), wider bays and rows; the hall dominates the frame;
  - environment reduced to a thin ring: yard strip, road, one neighbour hall, water tower, hazed chimneys; no canal;
  - the factory plate is rendered WITHOUT machines; every machine is its own RGBA layer, rendered with the whole plate as
    holdout (correct occlusion), so a page shows exactly the machines that are built, at their real build stage;
  - one fixed world camera for all factory levels (the hall grows toward the viewer); the page frames and scrolls it.
Concept renders only (Blender 5.2 EEVEE), deterministic, no external assets.

  blender -b --factory-startup -P x31_blender.py -- E<era> <out_dir>      (plates L1..L5, 48 machine layers, 12 pits)
"""
import json
import math
import os

HERE31 = os.path.dirname(os.path.abspath(__file__))
X3SRC = os.path.normpath(os.path.join(HERE31, "..", "..", "x3", "tools", "x3_blender.py"))
_s = open(X3SRC, encoding="utf-8").read()
_s = _s[: _s.rindex("for _job in JOBS")]
for a, b in (
    ("ROWP3 = 3.6", "ROWP3 = 4.4"),
    ("XL, XR, XC = -3.9, 3.9, 2.25", "XL, XR, XC = -4.7, 4.7, 2.75"),
    ("env.box(3.6, 0.25, H, XL + 1.8, yfront - 0.05, 0.0, T[\"wall\"], bevel=0.01)",
     "env.box(3.6, 0.25, 0.9, XL + 1.8, yfront - 0.05, 0.0, T[\"wall\"], bevel=0.01)"),
    ("env.box(3.62, 0.27, 0.10, XL + 1.8, yfront - 0.05, H, T[\"sec\"], bevel=0)",
     "env.box(3.62, 0.27, 0.10, XL + 1.8, yfront - 0.05, 0.9, T[\"sec\"], bevel=0)"),
    ("    district(env, e, level, YQ, ydep + 4.0)", "    district_lite(env, e, level, yj(5) - ROWP3 / 2 - 0.3, ydep + 4.0)"),
    ("        maintenance_annex(env, XR + 0.3, yj(min(n_j - 1, 2)) - 1.0, ydep - 1.2, e, T)", "        pass"),
    ("    yard_props(env, e, level, XL, XR, yfront, YQ)", "    yard_props_lite(env, e, XL, XR, yfront)"),
):
    assert _s.count(a) == 1, a
    _s = _s.replace(a, b)
exec(compile(_s, X3SRC, "exec"), globals())          # noqa: S102 - committed project code

import bpy  # noqa: E402
from mathutils import Euler, Vector  # noqa: E402

MS = 1.55
ERA = int(ARGV[0][1:])
FULL = True                    # plates draw utility drops for every slot; machines and pits come as layers
REAL_PIT = build_pit


def _no_machine(*a, **k):
    return None


machine3 = _no_machine         # works() places no machines into the plate
build_pit = _no_machine


def district_lite(env, e, level, YF, yback):
    """Thin environment ring: yard strip, road, one neighbour hall behind, water tower, hazed chimneys."""
    env.box(30, yback - YF + 16, 0.06, 0, (YF + yback) / 2 + 2, -0.08, "cobbles", bevel=0)
    env.box(3.0, yback - YF + 10, 0.02, 9.4, (YF + yback) / 2, -0.06, "asphalt", bevel=0)
    env.box(0.15, yback - YF + 10, 0.08, 7.8, (YF + yback) / 2, -0.06, "quay", bevel=0)
    for i in range(4):
        y = YF + 2 + i * 6.0
        env.cyl(0.05, 2.4, 8.0, y, 0.0, "iron_dk", seg=8)
        env.box(0.22, 0.22, 0.24, 8.0, y, 2.4, "lamp" if e else "gaslamp", bevel=0.02)
    wx, wy, ww, wd, wh = -2.0, yback + 6.5, 16.0, 5.0, 4.6
    env.box(ww, wd, wh, wx, wy, 0.0, "brickwall" if e < 3 else "panel_grey", bevel=0.02)
    for t in range(int(ww / 1.6)):
        env.box(1.6, wd, 0.06, wx - ww / 2 + 0.8 + t * 1.6, wy, wh + 0.4, "roof", ry=math.radians(-28), bevel=0)
    for r in range(3):
        for c in range(int(ww / 1.2)):
            env.box(0.45, 0.04, 0.55, wx - ww / 2 + 0.6 + c * 1.2, wy - wd / 2 - 0.02, 0.5 + r * 1.2,
                    "window" if (r + c) % 3 == 0 else "glass_dk", bevel=0)
    m = Kit("wtower", cast_shadow=True, env=True)
    m.lattice(0.9, 0.65, 5.5, 0.0, "iron_dk", levels=4, xbrace=True, t=0.05)
    m.cyl(1.1, 1.5, 0, 0, 5.5, "rust" if e < 2 else ("teal_enamel" if e == 2 else "panel_white"), seg=20)
    m.cyl(1.2, 0.4, 0, 0, 7.0, "roof", seg=20, r2=0.15)
    m.root.location = (8.2, yback + 1.0, 0)
    for cx, h in ((-7.0, 9.0), (3.0, 11.0)):
        env.cyl(0.35, h, cx, yback + 14, 0.0, "brick_dk", seg=12, r2=0.25)
    env.box(60, 0.05, 6.0, 0, yback + 11, 0.0, "hazeband", bevel=0)


def yard_props_lite(env, e, XL, XR, yfront):
    ym = yfront - 1.6
    for i in range(3):
        env.cyl(0.8 - i * 0.22, 0.45, XL + 0.9 + i * 0.25, ym, i * 0.3, "ore", seg=10, r2=0.45 - i * 0.1)
    for i in range(3):
        env.cyl(0.30, 0.34, XL + 2.8 + i * 0.7, ym - 0.2, 0.0, "steel_hi", seg=14, axis="Y")
    env.box(0.9, 0.9, 0.12, XR - 1.2, ym, 0.0, "wood", bevel=0)
    env.box(0.8, 0.8, 0.5, XR - 1.2, ym, 0.12, "copper", bevel=0.03)


def slot_xy(slot):
    j, c = divmod(slot, 2)
    sx = -1 if c == 0 else 1
    return sx * 2.75, (5 - j) * ROWP3 + (STAG if sx > 0 else 0.0) - 0.3


def build_world(level):
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    MATS.clear()
    sc, sun = reset((W, HH))
    sc.render.film_transparent = False
    if ERA == 3:
        sun.color = srgb("#fff0dc")[:3]
    lay = {"slots": []}
    fy = works(sc, level, ERA, [], lay)
    sky_backdrop(fy + 10)
    return sc


def world_camera(sc):
    """Fixed perspective camera framing the full level-5 hall: K-C angle (46 deg, 11 deg yaw), telephoto."""
    yfront5 = (5 - 5) * ROWP3 - ROWP3 / 2 - 0.3
    ydep = 5 * ROWP3 + 2.2
    pts = [(-5.6, yfront5 - 2.2, 0.0), (5.6, yfront5 - 2.2, 0.0), (-5.6, ydep + 2.4, 4.6), (5.6, ydep + 2.4, 4.6)]
    cam = bpy.data.objects.get("cam") or camera(sc, (0, 0, 0), 10.0, 0.0)
    yaw, elev = math.radians(11), 46
    cam.rotation_euler = Euler((math.radians(90 - elev), 0, yaw))
    R = cam.rotation_euler.to_matrix()
    right, up, fwd = R @ Vector((1, 0, 0)), R @ Vector((0, 1, 0)), R @ Vector((0, 0, -1))
    us = [Vector(p).dot(right) for p in pts]
    vs = [Vector(p).dot(up) for p in pts]
    width = (max(us) - min(us)) * 1.02
    D = 40.0
    cam.data.type = "PERSP"
    cam.data.sensor_fit = "HORIZONTAL"
    cam.data.sensor_width = 36
    cam.data.lens = 36 * D / width
    vis_h = width * HH / W
    c = right * (max(us) + min(us)) / 2 + up * ((max(vs) + min(vs)) / 2 + 0.06 * vis_h)
    cam.location = c - fwd * D
    cam.data.clip_end = 300
    sc.camera = cam
    bpy.context.view_layer.update()         # matrix_world must be current before project()
    return cam


W, HH = 1440, 3040
OUT31 = ARGV[1]
os.makedirs(OUT31, exist_ok=True)
meta = {"era": ERA, "size": [W, HH], "plates": {}, "layers": {}, "pits": {}, "cells": {}}

FIX = os.environ.get("X31_FIX")             # e.g. "0": re-render only this slot's layers and merge into the existing meta
if FIX:
    meta = json.load(open(os.path.join(OUT31, f"meta-E{ERA}.json")))
# ---- plates: one per factory level, no machines
for level in ([] if FIX else range(1, 6)):
    sc = build_world(level)
    cam = world_camera(sc)
    sc.render.use_border = False
    sc.render.filepath = os.path.join(OUT31, f"plate-L{level}-E{ERA}.png")
    bpy.ops.render.render(write_still=True)
    meta["plates"][level] = f"plate-L{level}-E{ERA}.png"

# ---- layers: level-5 plate as holdout, one machine (or pit) at a time
sc = build_world(5)
cam = world_camera(sc)
for ob in sc.objects:
    if ob.type == "MESH":
        ob.is_holdout = True
sc.render.film_transparent = True
for lt in [o for o in sc.objects if o.type == "LIGHT" and o.data.type == "POINT"]:
    bpy.data.objects.remove(lt, do_unlink=True)


def render_layer(build, x, y, name, reach=1.8, top=4.4):
    before = set(bpy.data.objects)
    build()
    new = [o for o in bpy.data.objects if o not in before]
    pts = [project(sc, cam, (x + dx * reach * MS / 1.55 * 1.0, y + dy * reach, z)) for dx in (-1, 1) for dy in (-1, 1) for z in (0.0, top)]
    x0, x1 = max(0, min(p[0] for p in pts) - 8), min(W, max(p[0] for p in pts) + 8)
    y0, y1 = max(0, min(p[1] for p in pts) - 8), min(HH, max(p[1] for p in pts) + 8)
    r = sc.render
    r.use_border, r.use_crop_to_border = True, True
    r.border_min_x, r.border_max_x = x0 / W, x1 / W
    r.border_min_y, r.border_max_y = 1 - y1 / HH, 1 - y0 / HH
    r.filepath = os.path.join(OUT31, name + ".png")
    bpy.ops.render.render(write_still=True)
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    return [round(x0), round(y0), round(x1), round(y1)]


def machine_kit(slot, stage):
    x, y = slot_xy(slot)
    kind = FAMILY[slot]

    def b():
        k = Kit(f"m-{slot}-{stage}", cast_shadow=False)
        BUILD[kind](k, stage, min(3, ERA + (1 if ERA >= 2 else 0)), running=True)
        era_addon(k, kind, ERA)
        k.blob(0.95 / MSCALE, 0.95 / MSCALE)
        k.root.location = (x, y, 0)
        k.root.rotation_euler = (0, 0, math.radians(45))
        k.root.scale = (MS,) * 3
        pk = Kit("plinth", cast_shadow=False)
        plinth(pk, min(3, ERA))
        pk.root.location = (x, y, 0)
        pk.root.scale = (MS / 1.15, MS / 1.15, 1.0)
        grid_plane(Kit("pool", cast_shadow=False), 2.6, 2.0, x, y - 0.7, 0.03, "pool")
    return b


for slot in ([int(v) for v in FIX.split(",")] if FIX else range(12)):
    x, y = slot_xy(slot)
    # tap cell: footprint and machine height projected (the page enlarges it to >= 44 pt)
    cs = [project(sc, cam, (x + dx, y + dy, z)) for dx in (-1.2, 1.2) for dy in (-1.2, 1.2) for z in (0.0, 2.4)]
    a = project(sc, cam, (x + 0.7, y - 0.3, 1.9))
    meta["cells"][str(slot)] = {"cell": [round(min(c[0] for c in cs), 1), round(min(c[1] for c in cs), 1), round(max(c[0] for c in cs), 1),
                                    round(max(c[1] for c in cs), 1)], "anchor": [round(a[0], 1), round(a[1], 1)], "family": FAMILY[slot]}
    for stage in range(4):
        nm = f"m-s{slot:02d}-st{stage}-E{ERA}"
        meta["layers"][f"{slot}-{stage}"] = {"file": nm + ".png", "box": render_layer(machine_kit(slot, stage), x, y, nm)}
    if ERA == 0:
        nm = f"pit-s{slot:02d}"
        meta["pits"][str(slot)] = {"file": nm + ".png", "box": render_layer(lambda: REAL_PIT(Kit("pit", cast_shadow=False, env=True), x, y, 0.0), x, y, nm, reach=1.1, top=0.2)}
ydep = 5 * ROWP3 + 2.2
ds = [project(sc, cam, (a, ydep + b, c)) for a in (-1.3, 1.3) for b in (-1.7, 1.7) for c in (0, 2.2)]
meta["depot_rect"] = [round(min(p[0] for p in ds), 1), round(min(p[1] for p in ds), 1), round(max(p[0] for p in ds), 1), round(max(p[1] for p in ds), 1)]
# visible hall per level: the front edge of the built hall (page framing)
meta["front_y"] = {str(lv): round(project(sc, cam, (0.0, (5 - (SLOTS_BY_LEVEL[lv] // 2 - 1)) * ROWP3 - ROWP3 / 2 - 2.0, 0.0))[1], 1) for lv in range(1, 6)}
json.dump(meta, open(os.path.join(OUT31, f"meta-E{ERA}.json"), "w"), indent=1)
