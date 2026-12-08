"""Blender preview of parts.json (Roblox space -> Blender space without mirroring: b = (-x, z, y)).
    blender --background --factory-startup --python render_preview.py -- <out_dir>
Renders hero 3/4, front, side, back, top and a 3x2 contact sheet (preview_sheet.png). Neon parts glow (emission)."""
import json
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

out = os.path.abspath(sys.argv[sys.argv.index("--") + 1])
here = os.path.dirname(os.path.abspath(__file__))
parts = json.load(open(os.path.join(here, "parts.json")))
M = np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0]], float)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
mats = {}


def mat(hexc, neon):
    key = (hexc, neon)
    if key in mats: return mats[key]
    m = bpy.data.materials.new(f"{hexc}_{neon}"); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    c = [int(hexc[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    lin = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c] + [1]
    b.inputs["Base Color"].default_value = lin; b.inputs["Roughness"].default_value = 0.6
    if neon:
        b.inputs["Emission Color"].default_value = lin; b.inputs["Emission Strength"].default_value = 2.0
    mats[key] = m
    return m


for p in parts:
    me = bpy.data.meshes.new(p["name"]); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * p["size"][0], v.co.y * p["size"][1], v.co.z * p["size"][2]))
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(p["name"], me); sc.collection.objects.link(ob)
    Rb = M @ np.array(p["R"]); tb = M @ np.array(p["pos"])   # world axes converted; the part keeps its own local axes (sizes)
    ob.matrix_world = Matrix([[*Rb[0], tb[0]], [*Rb[1], tb[1]], [*Rb[2], tb[2]], [0, 0, 0, 1]])
    me.materials.append(mat(p["color"], p["material"] == "Neon"))
    for f in me.polygons: f.use_smooth = False
# ground + world + light
bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=40); g = bpy.data.meshes.new("ground"); bm.to_mesh(g); bm.free()
go = bpy.data.objects.new("ground", g); sc.collection.objects.link(go); go.data.materials.append(mat("#7CC86A", False))
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (0.55, 0.78, 0.95, 1); bg.inputs[1].default_value = 1.3
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sc.collection.objects.link(sun)
sun.data.energy = 4.5; sun.rotation_euler = (math.radians(50), 0, math.radians(-35))
try: sc.render.engine = "BLENDER_EEVEE_NEXT"
except TypeError:
    try: sc.render.engine = "BLENDER_EEVEE"
    except TypeError: sc.render.engine = "CYCLES"
sc.render.resolution_x = sc.render.resolution_y = 700
try: sc.view_settings.view_transform = "Standard"
except TypeError: pass
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
centre = Vector((0, 0.5, 5.6))
views = {"hero": ((-0.9, -1.0, 0.4), "PERSP"), "front": ((0, -1, 0.05), "ORTHO"), "side": ((1, 0, 0.05), "ORTHO"),
         "back": ((0, 1, 0.05), "ORTHO"), "top": ((0, -0.0001, 1), "ORTHO")}
paths = []
os.makedirs(out, exist_ok=True)
for name, (d, kind) in views.items():
    v = Vector(d).normalized()
    cam.data.type = kind
    if kind == "ORTHO": cam.data.ortho_scale = 17.5
    else: cam.data.lens = 40
    cam.location = centre + v * 30
    up = Vector((0, 1, 0)) if name == "top" else Vector((0, 0, 1))
    cam.rotation_euler = (centre - cam.location).to_track_quat('-Z', 'Y' if name != "top" else 'Y').to_euler()
    if name == "top": cam.rotation_euler = (0, 0, 0)
    sc.render.filepath = os.path.join(out, f"{name}.png")
    bpy.ops.render.render(write_still=True)
    paths.append(sc.render.filepath)
print("RENDERED", paths)
