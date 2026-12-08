"""Blender (headless) helper: dump a reference 3D model (e.g. an AI-generated FBX/GLB) as a shape target.

    blender --background --factory-startup --python tools/dump_mesh_target.py -- <model.fbx> <out.npz>

Writes world-space triangles (N x 3 x 3, metres, Blender axes) and the texture colour at every triangle's UV
centroid (N x 3, sRGB 0..1). The rest pose is used (armature modifiers disabled), so a broken auto-rig cannot
distort the target. Used by tools/mesh_target.py to build exact orthographic silhouettes and colour regions.
"""
import sys

import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
if src.lower().endswith(".fbx"): bpy.ops.import_scene.fbx(filepath=src)
else: bpy.ops.import_scene.gltf(filepath=src)
tris, cols = [], []
for ob in [o for o in bpy.data.objects if o.type == 'MESH']:
    for m in ob.modifiers:
        if m.type == 'ARMATURE': m.show_viewport = False
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles()
    img, px, w, h = None, None, 0, 0
    if ob.data.materials and ob.data.materials[0] and ob.data.materials[0].use_nodes:
        tex = next((n for n in ob.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
        if tex:
            img = tex.image; w, h = img.size
            px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)
    uv = me.uv_layers.active.data if me.uv_layers.active else None
    mw = ob.matrix_world
    for t in me.loop_triangles:
        tris.append([list(mw @ me.vertices[i].co) for i in t.vertices])
        if px is not None and uv is not None:
            u = sum(uv[l].uv[0] for l in t.loops) / 3; v = sum(uv[l].uv[1] for l in t.loops) / 3
            x, y = int((u % 1) * (w - 1)), int((v % 1) * (h - 1))
            c = px[y, x, :3]   # linear (Blender float images); convert to sRGB below
            cols.append([float(a) for a in c])
        else:
            cols.append([0.5, 0.5, 0.5])
    ev.to_mesh_clear()
cols = np.array(cols)
srgb = np.where(cols <= 0.0031308, cols * 12.92, 1.055 * np.power(np.clip(cols, 0, None), 1 / 2.4) - 0.055)
np.savez(out, tris=np.array(tris, np.float64), colors=np.clip(srgb, 0, 1))
print("DUMPED", len(tris), "triangles ->", out)
