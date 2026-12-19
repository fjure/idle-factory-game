"""F007 variant D (T689 follow-up): Blender views of the REAL game meshes of look C (R1).

Geometry is the committed FBX the game uses (Assets/IdleFactory/Art/F007/Prototype/C/Mesh/). Colour comes from the
committed swatch atlas (f007-c-miner.albedo.png), shaded with a 4-step toon ramp in Eevee as an approximation of the
game's ramp shader. This is a Blender render of the game's models, NOT a Unity rendering: light, ramp and colours are
approximated. No network, no generated texture, no random numbers.

Run headless from the repository root:
  blender -b --factory-startup -P specs/007-stylized-industrial-visual-reboot/mockups/r1-1/tools/render_machines_blender.py -- <out_dir>
"""
import math
import os
import sys

import bpy
from mathutils import Vector

REPO = os.getcwd()
MESH = os.path.join(REPO, "Assets/IdleFactory/Art/F007/Prototype/C/Mesh")
ALBEDO = os.path.join(MESH, "f007-c-miner.albedo.png")
MODELS = ["miner", "miner-s1", "miner-t1", "smelter", "press", "assembler", "depot-low", "depot-full"]
OUT = sys.argv[sys.argv.index("--") + 1]
SIZE = 720


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = sc.render.resolution_y = SIZE
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.5, 0.55, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.35
    sc.world = world
    return sc


def toon_material():
    mat = bpy.data.materials.new("toon")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(ALBEDO)
    tex.interpolation = "Closest"
    diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = 0.0, (0.42, 0.42, 0.48, 1)
    els[1].position, els[1].color = 0.18, (0.66, 0.64, 0.66, 1)
    e = els.new(0.45)
    e.color = (0.86, 0.84, 0.82, 1)
    e = els.new(0.75)
    e.color = (1.0, 0.97, 0.92, 1)
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = "RGBA"
    mul.blend_type = "MULTIPLY"
    mul.inputs[0].default_value = 1.0
    emit = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(diff.outputs[0], s2r.inputs[0])
    nt.links.new(s2r.outputs[0], ramp.inputs[0])
    nt.links.new(tex.outputs[0], mul.inputs[6])
    nt.links.new(ramp.outputs[0], mul.inputs[7])
    nt.links.new(mul.outputs[2], emit.inputs[0])
    nt.links.new(emit.outputs[0], out.inputs[0])
    return mat


def render(model):
    sc = reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(MESH, f"f007-c-{model}.fbx"))
    meshes = [o for o in sc.objects if o.type == "MESH"]
    mat = toon_material()
    for o in meshes:
        o.data.materials.clear()
        o.data.materials.append(mat)
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    centre = (lo + hi) / 2
    radius = (hi - lo).length / 2
    sun = bpy.data.lights.new("key", "SUN")
    sun.energy = 3.2
    sun.color = (1.0, 0.9, 0.78)
    so = bpy.data.objects.new("key", sun)
    so.rotation_euler = (math.radians(50), 0, math.radians(-35))
    sc.collection.objects.link(so)
    cam = bpy.data.cameras.new("cam")
    cam.type = "ORTHO"
    cam.ortho_scale = radius * 2.25
    co = bpy.data.objects.new("cam", cam)
    d = radius * 6
    co.location = centre + Vector((d * 0.7071, -d * 0.7071, d * 0.7071 * 2 * math.tan(math.radians(30))))
    sc.collection.objects.link(co)
    target = bpy.data.objects.new("t", None)
    target.location = centre
    sc.collection.objects.link(target)
    c = co.constraints.new("TRACK_TO")
    c.target = target
    c.track_axis = "TRACK_NEGATIVE_Z"
    c.up_axis = "UP_Y"
    sc.camera = co
    sc.render.filepath = os.path.join(OUT, f"blender-{model}.png")
    bpy.ops.render.render(write_still=True)


os.makedirs(OUT, exist_ok=True)
for m in MODELS:
    render(m)
