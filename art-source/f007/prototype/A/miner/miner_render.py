"""F007 direction A, T617: procedural model and headless render of the first machine (Miner, stage 0), Blender 5.2.1.

  "$BLENDER_EXE" -b <rig-v2.blend> --factory-startup --python-exit-code 1 -P miner_render.py -- --out <raw-dir> [--threads N]

Writes, for every frame of the run loop (00..07) and the lamps-off still (08):
  <out>/miner-run-NN.png          beauty: flat emission materials in the exact palette colours (no shading is left to the renderer)
  <out>/miner-run-NN.moving.png   mask: white where a moving part (boom, joints, drill) covers the pixel, transparent elsewhere
  <out>/render-info.json          tool versions, rig and script hashes, resolution, thread mode

The model is a pure function of this script and `palette-f007-a.json` (no external asset, no add-on, no randomness). The route is the
F004 pixel route re-parameterised for density D48 (brief A section 2): the rig-v2 isometric 2:1 orthographic camera keeps its ortho scale
(5.3333 world units across), so one world unit is 48 art px at 256 px and 96 render px at the 512 px used here. The pixel pass reduces the
512 px render by 2 (mode vote), crops the 160 x 128 canvas around the projected origin and quantises to the A palette
(`tools/art-pipeline/art_pipeline/pixel_a.py`). The rig-v2 contract is checked as render.py does, before the resolution is raised.

Units: 1 world unit = 1 cell = 48 art px. The camera looks along (-x, +y, -z): the visible walls are the -y wall (screen left, toward the
viewer's left) and the +x wall (screen right). The boom and the drill point along -y (forward-left on screen).

Shading (brief A section 4): every material has a 6-tone ramp; the tone of a face is a pure function of its normal against the key light
(upper left): top and sloped tops take the light tones, left walls the middle, right and front walls the dark ones. Tone 0 (the darkest) is
only used for the one-step ambient-occlusion skirt at the base of a part. The lit rim of the silhouette and the selective outline are done
by the pixel pass, which knows the silhouette.
"""
import hashlib
import json
import math
import os
import sys
import time

import bmesh
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))
TOOLS_BLENDER = os.path.join(REPO, "tools", "art-pipeline", "blender")
sys.path.insert(0, TOOLS_BLENDER)
import rig_common as rc  # noqa: E402

PALETTE = json.load(open(os.path.join(HERE, "..", "palette-f007-a.json"), encoding="utf-8"))
HEX = {c["id"]: c["hex"] for g in PALETTE["groups"] for c in g["colors"]}

RENDER_PX = 512            # square render; ortho scale 5.3333 => 96 render px per world unit (= 48 art px at the 2x reduction)
FRAMES = 8
STILL = 8                  # the 9th frame: lamps off, boom home, flutes at phase 0
PROJECTION = "isometric-2-1"

STEEL = ["steel_0", "steel_m0", "steel_1", "steel_m1", "steel_2", "steel_3"]
COPPER = ["copper_0", "copper_m0", "copper_1", "copper_m1", "copper_2", "copper_3"]

# Key light direction toward the light in world space (screen upper left, from above); unit length.
LIGHT_TOWARD = (-0.4243, -0.4243, 0.8)

# Boom extension per frame (world units): lunge on frames 2-3 (the bit bites on 3-4), withdraw on 5-6, home on 7 and 0-1.
EXTENSION = [0.0, 0.0, 0.10, 0.20, 0.20, 0.12, 0.04, 0.0, 0.0]
FLUTE_STEP_DEG = 11.25     # 4 flutes repeat every 90 degrees; 8 frames x 11.25 = 90 degrees closes the loop exactly


def lin(c8):
    c = c8 / 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


_MATS = {}


def mat(cid):
    if cid in _MATS and _MATS[cid].name in bpy.data.materials:
        return _MATS[cid]
    h = HEX[cid].lstrip("#")
    m = bpy.data.materials.new("pal-" + cid)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    n = nt.nodes.new("ShaderNodeEmission")
    n.inputs["Color"].default_value = (lin(int(h[0:2], 16)), lin(int(h[2:4], 16)), lin(int(h[4:6], 16)), 1.0)
    nt.links.new(n.outputs["Emission"], out.inputs["Surface"])
    _MATS[cid] = m
    return m


def _norm(v):
    l = math.sqrt(sum(a * a for a in v)) or 1.0
    return tuple(a / l for a in v)


def tone_index(normal):
    """Ramp index 1..4 from the lambert term against the key light. Index 0 is reserved for the AO skirt, 5 for the lit trim."""
    d = sum(a * b for a, b in zip(_norm(normal), LIGHT_TOWARD))
    if d >= 0.55:
        return 4
    if d >= 0.25:
        return 3
    if d >= -0.10:
        return 2
    return 1


class Part:
    """One convex part: faces carry palette materials chosen by orientation. Mesh data is created in `finish`."""

    def __init__(self, name, col, moving=False):
        self.name, self.col, self.moving = name, col, moving
        self.bm = bmesh.new()
        self.mats = []
        self.points = []

    def mi(self, cid):
        m = mat(cid)
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)

    def face(self, pts, cid):
        vs = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(vs)
        f.material_index = self.mi(cid)
        self.points.extend(pts)

    def finish(self):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces[:])
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        self.col.objects.link(ob)
        ob["moving"] = bool(self.moving)
        return ob


def _newell(pts):
    n = [0.0, 0.0, 0.0]
    for i in range(len(pts)):
        a, b = pts[i], pts[(i + 1) % len(pts)]
        n[0] += (a[1] - b[1]) * (a[2] + b[2])
        n[1] += (a[2] - b[2]) * (a[0] + b[0])
        n[2] += (a[0] - b[0]) * (a[1] + b[1])
    return n


def _outward(pts, centre):
    """Orient a face outward from the part centre; returns (points, unit normal)."""
    n = _newell(pts)
    fc = [sum(p[i] for p in pts) / len(pts) for i in range(3)]
    if sum(n[i] * (fc[i] - centre[i]) for i in range(3)) < 0:
        pts = list(reversed(pts))
        n = [-a for a in n]
    return pts, _norm(n)


def _to3(poly, axis, a):
    if axis == "z":
        return [(x, y, a) for x, y in poly]
    if axis == "x":
        return [(a, y, z) for y, z in poly]
    return [(x, a, z) for x, z in poly]           # axis "y": poly is (x, z)


def extrude(col, name, poly, axis, a0, a1, ramp, moving=False, shade=0, ao=0.0, lip=0.0, ao_z0=None):
    """Convex prism: `poly` is a convex polygon in the plane perpendicular to `axis`, extruded from a0 to a1.

    shade shifts every tone (negative = darker). ao is the height (world units) of the one-step AO skirt at the base of the
    walls (axis z only). lip is the width of the lit upper-left trim strip on the top face (axis z only; the strip takes ramp tone 5).
    """
    p = Part(name, col, moving)
    cap0, cap1 = _to3(poly, axis, a0), _to3(poly, axis, a1)
    allpts = cap0 + cap1
    centre = [sum(q[i] for q in allpts) / len(allpts) for i in range(3)]

    def tone(normal, step=0):
        # Walls and their AO skirt never go below ramp tone 2: the darkest tones (0 and 1) stay unused on the body, so a plated indicator against the body keeps 3:1 (fill or ink).
        return ramp[max(2, min(5, tone_index(normal) + shade + step))]

    sides = []
    n = len(poly)
    for i in range(n):
        j = (i + 1) % n
        sides.append([cap0[i], cap0[j], cap1[j], cap1[i]])
    for pts in sides:
        pts, nrm = _outward(pts, centre)
        if axis == "z" and ao > 0.0 and (a1 - a0) > 2.0 * ao:
            # AO skirt: the lowest strip of the wall in the next darker tone; the wall above keeps its own tone.
            lo = [(q[0], q[1], a0 if abs(q[2] - a0) < 1e-9 else a0 + ao) for q in pts]
            hi = [(q[0], q[1], a0 + ao if abs(q[2] - a0) < 1e-9 else a1) for q in pts]
            p.face(lo, ramp[max(2, min(5, tone_index(nrm) + shade) - 1)])
            p.face(hi, tone(nrm))
        else:
            p.face(pts, tone(nrm))
    for cap in (cap0, cap1):
        cap, nrm = _outward(cap, centre)
        cid = tone(nrm)
        if axis == "z" and lip > 0.0 and nrm[2] > 0.5:
            # Top face: lit trim strips on the edges that face the light, the field inside.
            inner = _inset(poly, lip)
            p.face([(x, y, a1) for x, y in inner] if _ccw(inner) else [(x, y, a1) for x, y in reversed(inner)], cid)
            for i in range(n):
                j = (i + 1) % n
                ex, ey = poly[j][0] - poly[i][0], poly[j][1] - poly[i][1]
                length = math.hypot(ex, ey)
                if length < 1e-9:
                    continue
                orient = 1.0 if _ccw(poly) else -1.0
                out = (orient * ey / length, -orient * ex / length)
                lit = out[0] * LIGHT_TOWARD[0] + out[1] * LIGHT_TOWARD[1] > 0.25
                strip_id = ramp[5] if lit else cid
                strip = [(poly[i][0], poly[i][1], a1), (poly[j][0], poly[j][1], a1), (inner[j][0], inner[j][1], a1), (inner[i][0], inner[i][1], a1)]
                p.face(strip if _ccw([(s[0], s[1]) for s in strip]) else list(reversed(strip)), strip_id)
        else:
            p.face(cap, cid)
    return p.finish()


def _ccw(poly):
    return sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly))) > 0


def _inset(poly, d):
    """Inset a convex polygon by d toward its centroid direction along each vertex (adequate for the rectangles and n-gons used)."""
    cx = sum(p[0] for p in poly) / len(poly)
    cy = sum(p[1] for p in poly) / len(poly)
    out = []
    for x, y in poly:
        dx, dy = cx - x, cy - y
        l = math.hypot(dx, dy) or 1.0
        out.append((x + dx / l * d * 1.4142, y + dy / l * d * 1.4142) if len(poly) == 4 else (x + dx / l * d, y + dy / l * d))
    return out


def flat(col, name, poly, axis, a0, a1, cid, moving=False):
    """Part in exactly one palette tone on every face (lamp, window, rivets)."""
    p = Part(name, col, moving)
    cap0, cap1 = _to3(poly, axis, a0), _to3(poly, axis, a1)
    centre = [sum(q[i] for q in cap0 + cap1) / (2 * len(poly)) for i in range(3)]
    n = len(poly)
    for i in range(n):
        j = (i + 1) % n
        pts, _ = _outward([cap0[i], cap0[j], cap1[j], cap1[i]], centre)
        p.face(pts, cid)
    for cap in (cap0, cap1):
        pts, _ = _outward(cap, centre)
        p.face(pts, cid)
    return p.finish()


def rect(x0, x1, y0, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def ngon(r, n, cx=0.0, cy=0.0, start=0.0):
    return [(cx + r * math.cos(start + 2 * math.pi * i / n), cy + r * math.sin(start + 2 * math.pi * i / n)) for i in range(n)]


def beam(p0, p1, t):
    """Quad in the (y, z) plane around the segment p0-p1 with thickness t."""
    dy, dz = p1[0] - p0[0], p1[1] - p0[1]
    l = math.hypot(dy, dz)
    ny, nz = -dz / l * t / 2.0, dy / l * t / 2.0
    return [(p0[0] + ny, p0[1] + nz), (p1[0] + ny, p1[1] + nz), (p1[0] - ny, p1[1] - nz), (p0[0] - ny, p0[1] - nz)]


def drill(col, base_y, length, radius, z, x, phase_deg):
    """Fluted, tapered drill bit along -y: a 4-flute star profile that twists along the axis (spiral flutes). Faces take copper tones by normal."""
    p = Part("drill-bit", col, moving=True)
    rings = 12
    flutes = 4
    twist = math.radians(150.0)
    ph = math.radians(phase_deg)

    def ring(i):
        t = i / rings
        r = radius * (1.0 - 0.92 * t)
        pts = []
        for k in range(flutes * 2):
            a = ph + twist * t + math.pi * k / flutes
            rr = r if k % 2 == 0 else r * 0.58
            pts.append((x + rr * math.cos(a), base_y - length * t, z + rr * math.sin(a)))
        return pts

    centre = (x, base_y - length * 0.5, z)
    rs = [ring(i) for i in range(rings + 1)]
    for i in range(rings):
        a, b = rs[i], rs[i + 1]
        for k in range(len(a)):
            kk = (k + 1) % len(a)
            pts, nrm = _outward([a[k], a[kk], b[kk], b[k]], centre)
            p.face(pts, COPPER[tone_index(nrm)])
    tip = (x, base_y - length * 1.02, z)
    last = rs[-1]
    for k in range(len(last)):
        kk = (k + 1) % len(last)
        pts, nrm = _outward([last[k], last[kk], tip], centre)
        p.face(pts, COPPER[tone_index(nrm)])
    return p.finish()


def hull_top(y):
    """Height of the sloped hull top at plan position y (the hull profile runs from (y -0.60, z 0.36) to (y 0.82, z 0.66))."""
    return 0.36 + (y + 0.60) / 1.42 * 0.30


def build_miner(col, frame):
    """The Miner, stage 0: a low steel wedge hull rising to the rear with panel ribs and louvres, a low rear cab with a vent, a short exhaust stub, one amber
    work lamp on a bracket, and a large copper articulated boom that carries a fluted drill bit forward-left. The boom lunges on frames 2 to 3 and withdraws on 5 to 6."""
    ext = EXTENSION[frame]
    lamp_on = frame != STILL
    phase = FLUTE_STEP_DEG * frame if frame != STILL else 0.0

    # Base plinth and the hull wedge: profile in (y, z) extruded along x. The tall rear stays right of the marker keep-out band (screen x -33..+13 px of the pivot).
    extrude(col, "plinth", rect(-0.36, 0.68, -0.66, 0.86), "z", 0.0, 0.20, STEEL, shade=-1, ao=0.05, lip=0.03)
    extrude(col, "hull", [(-0.60, 0.20), (0.82, 0.20), (0.82, 0.66), (-0.60, 0.36)], "x", -0.30, 0.62, STEEL)
    # Front wall (-y): raised panel ribs in the next lighter tone and a row of rivets (2 px features are the minimum, brief section 2).
    for cx in (-0.20, 0.16, 0.52):
        flat(col, "front-rib", [(cx - 0.025, 0.22), (cx + 0.025, 0.22), (cx + 0.025, 0.40), (cx - 0.025, 0.40)], "y", -0.625, -0.60, "steel_2")
    for i in range(5):
        cx = -0.10 + 0.14 * i
        flat(col, "rivet", [(cx - 0.03, 0.25), (cx + 0.03, 0.25), (cx + 0.03, 0.31), (cx - 0.03, 0.31)], "y", -0.635, -0.60, "steel_3")
    # Right wall (+x): vertical ribs and a louvre block break the large dark plane (lighter than the wall, so the plate contrast near them only improves).
    for yy in (-0.38, 0.02, 0.42, 0.72):
        flat(col, "side-rib", [(yy - 0.025, 0.24), (yy + 0.025, 0.24), (yy + 0.025, hull_top(yy) - 0.06), (yy - 0.025, hull_top(yy) - 0.06)], "x", 0.62, 0.645, "steel_m1")
    for k in range(4):
        z0 = 0.27 + 0.065 * k
        flat(col, "louvre", [(-0.20, z0), (0.30, z0), (0.30, z0 + 0.03), (-0.20, z0 + 0.03)], "x", 0.62, 0.64, "steel_m1")

    # Low rear cab (steel) with a window and a vent on its +x face, and a short exhaust stub with a copper cap and rim.
    extrude(col, "cab", rect(0.22, 0.58, 0.22, 0.74), "z", 0.56, 1.04, STEEL, ao=0.06, lip=0.05)
    flat(col, "window", [(0.28, 0.70), (0.52, 0.70), (0.52, 0.90), (0.28, 0.90)], "y", 0.205, 0.225, "dim_0")
    for k in range(3):
        z0 = 0.66 + 0.10 * k
        flat(col, "cab-vent", [(0.30, z0), (0.66, z0), (0.66, z0 + 0.04), (0.30, z0 + 0.04)], "x", 0.58, 0.60, "dim_0")
    extrude(col, "stack", ngon(0.09, 10, 0.06, 0.62), "z", 0.58, 0.98, STEEL, shade=-1)
    extrude(col, "stack-cap", ngon(0.135, 10, 0.06, 0.62), "z", 0.98, 1.06, COPPER, lip=0.04)

    # Amber work lamp on a bracket bolted to the cab front wall; the pass bakes the glow onto the adjacent faces.
    extrude(col, "lamp-bracket", rect(0.37, 0.43, 0.04, 0.22), "z", 0.82, 0.88, STEEL, shade=-1)
    extrude(col, "lamp-stem", rect(0.37, 0.43, 0.04, 0.10), "z", 0.62, 0.88, STEEL, shade=-1)
    body_id, core_id = ("lit_0", "lit_1") if lamp_on else ("steel_m1", "steel_2")
    flat(col, "lamp-body", rect(0.34, 0.46, -0.04, 0.10), "z", 0.88, 1.00, body_id)
    flat(col, "lamp-core", rect(0.37, 0.43, -0.01, 0.07), "z", 1.00, 1.05, core_id)

    # AO under the boom (the shoulder sits on the hull top): one dark step, away from the indicator plate.
    flat(col, "boom-ao", ngon(0.27, 12, 0.10, -0.46), "z", hull_top(-0.46) - 0.02, hull_top(-0.46) + 0.012, "steel_m0")

    # Boom (about 1.3x): shoulder on the hull top, upper arm up to the elbow, forearm down to the drill motor. The elbow and the drill move with `ext`.
    bx0, bx1 = 0.03, 0.17
    j0 = (-0.46, 0.62)
    j1 = (-1.72 - 0.8 * ext, 1.95 - 1.0 * ext)
    j2 = (-1.22 - 1.0 * ext, 0.80 - 0.2 * ext)
    extrude(col, "shoulder", ngon(0.19, 12, j0[0], j0[1]), "x", bx0 - 0.05, bx1 + 0.05, STEEL, moving=True)
    extrude(col, "upper-arm", beam(j0, j1, 0.30), "x", bx0, bx1, COPPER, moving=True)
    extrude(col, "elbow", ngon(0.16, 12, j1[0], j1[1]), "x", bx0 - 0.05, bx1 + 0.05, STEEL, moving=True)
    extrude(col, "forearm", beam(j1, j2, 0.28), "x", bx0, bx1, COPPER, moving=True)
    # Raised ribs along the +x face of both arms (a lit one and a dark one) break the large copper plane and give the arm structure.
    for (pa_, pb_) in ((j0, j1), (j1, j2)):
        for dz, tone in ((0.075, "copper_3"), (-0.075, "copper_m0")):
            flat(col, "arm-rib", beam((pa_[0], pa_[1] + dz), (pb_[0], pb_[1] + dz), 0.05), "x", bx1, bx1 + 0.025, tone, moving=True)
    xc = (bx0 + bx1) / 2.0
    extrude(col, "drill-motor", ngon(0.20, 12, xc, j2[1]), "y", j2[0] - 0.02, j2[0] + 0.30, STEEL, moving=True)
    extrude(col, "drill-shaft", ngon(0.125, 8, xc, j2[1]), "y", j2[0] - 0.20, j2[0] - 0.02, STEEL, moving=True, shade=-1)
    drill(col, j2[0] - 0.20, 0.58, 0.26, j2[1], xc, phase)


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        h.update(f.read())
    return h.hexdigest()


def holdout_mat():
    m = bpy.data.materials.new("pass-holdout")
    m.use_nodes = True
    m.node_tree.nodes.clear()
    h = m.node_tree.nodes.new("ShaderNodeHoldout")
    out = m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    m.node_tree.links.new(h.outputs["Holdout"], out.inputs["Surface"])
    return m


def white_mat():
    m = bpy.data.materials.new("pass-white")
    m.use_nodes = True
    m.node_tree.nodes.clear()
    e = m.node_tree.nodes.new("ShaderNodeEmission")
    e.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    out = m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    m.node_tree.links.new(e.outputs["Emission"], out.inputs["Surface"])
    return m


def main():
    args = rc.args_after_dashes()
    opts = {"out": "raw", "threads": None}
    i = 0
    while i < len(args):
        if args[i] in ("--out", "--threads") and i + 1 < len(args):
            opts[args[i][2:]] = args[i + 1]
            i += 2
        else:
            raise SystemExit("miner_render.py: unknown or incomplete option " + args[i])
    scene = bpy.context.scene
    bad = rc.check_rig(scene)
    if bad:
        raise SystemExit("miner_render.py: rig violates the contract:\n  " + "\n  ".join(bad))
    rig_path = bpy.data.filepath
    for proj in rc.CAMERAS:
        scene.objects[rc.key_name(proj)].hide_render = True       # emission-only materials: no light is needed
    scene.camera = scene.objects[rc.CAMERAS[PROJECTION]["name"]]
    scene.render.resolution_x = scene.render.resolution_y = RENDER_PX   # ortho scale is untouched: 96 render px per world unit
    scene.view_settings.view_transform = "Standard"
    scene.render.dither_intensity = 0.0        # exact palette colours: no 8-bit dither noise
    if opts["threads"]:
        scene.render.threads_mode = "FIXED"
        scene.render.threads = int(opts["threads"])
    out_dir = os.path.abspath(opts["out"])
    os.makedirs(out_dir, exist_ok=True)
    holdout, white = holdout_mat(), white_mat()
    t0 = time.perf_counter()
    outputs = []
    for frame in range(FRAMES + 1):
        col = bpy.data.collections.new("subject-%02d" % frame)
        scene.collection.children.link(col)
        build_miner(col, frame)
        name = "miner-run-%02d" % frame
        png = os.path.join(out_dir, name + ".png")
        scene.render.filepath = png
        bpy.ops.render.render(write_still=True)
        saved = []
        for ob in col.objects:
            saved.append((ob, list(ob.data.materials)))
            for k in range(len(ob.data.materials)):
                ob.data.materials[k] = white if ob.get("moving") else holdout
        mask = os.path.join(out_dir, name + ".moving.png")
        scene.render.filepath = mask
        bpy.ops.render.render(write_still=True)
        outputs.append({"frame": frame, "beauty": os.path.basename(png), "beautySha256": sha256(png),
                        "moving": os.path.basename(mask), "movingSha256": sha256(mask)})
        for ob in list(col.objects):
            data = ob.data
            bpy.data.objects.remove(ob, do_unlink=True)
            bpy.data.meshes.remove(data)
        bpy.data.collections.remove(col)
    seconds = round(time.perf_counter() - t0, 3)
    info = {
        "tools": {"blender": {"version": bpy.app.version_string, "hash": bpy.app.build_hash.decode(), "addons": []}},
        "parameters": {"rigVersion": rc.RIG_VERSION, "rigFile": os.path.basename(rig_path), "rigSha256": sha256(rig_path),
                       "renderScript": "art-source/f007/prototype/A/miner/miner_render.py", "renderScriptSha256": sha256(os.path.abspath(__file__)),
                       "projection": PROJECTION, "engine": "CYCLES/CPU", "seed": rc.SEED, "samples": rc.SAMPLES, "denoiser": False,
                       "renderPx": RENDER_PX, "orthoScale": round(scene.objects[rc.CAMERAS[PROJECTION]["name"]].data.ortho_scale, 5),
                       "renderPxPerWorldUnit": round(RENDER_PX / scene.objects[rc.CAMERAS[PROJECTION]["name"]].data.ortho_scale, 4),
                       "threads": opts["threads"] or "auto", "materials": "emission, exact palette colours",
                       "extension": EXTENSION, "fluteStepDeg": FLUTE_STEP_DEG},
        "renderSeconds": seconds, "outputs": outputs,
    }
    with open(os.path.join(out_dir, "render-info.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(info, f, indent=2, sort_keys=True)
        f.write("\n")
    print("RENDER-OK", out_dir, "%.3fs" % seconds)


main()
