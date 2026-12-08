"""Measure the low-poly block style of a model (Blender headless) -> JSON.

    blender --background --factory-startup --python tools/measure_style.py -- <model.fbx|.blend> <out.json> [H_m]

Metrics (everything that makes the approved PurpleAntlerBrute_TripoEdit look the way it does):
  topology   vertices, faces, triangles, quads/ngons share
  facets     face area distribution in H^2 (H = head width), share of faces aligned to an axis (|n . axis| > 0.95),
             dihedral angle histogram between neighbouring faces (0-15 coplanar, 15-60 chamfer, 60-120 box edge, >120 fold)
  colour     share of surface area per palette family / tone (from the face material or the UV texture at face centres)
  bounds     size in metres and in H
  rig        bone count, names
"""
import colorsys
import json
import math
import sys

import bmesh
import bpy
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
H = float(argv[2]) if len(argv) > 2 else 0.177
if src.lower().endswith(".blend"):
    bpy.ops.wm.open_mainfile(filepath=src)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
ob = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.polygons))
arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
for m in ob.modifiers: m.show_viewport = False
me = ob.data
mw = ob.matrix_world
bm = bmesh.new(); bm.from_mesh(me); bm.transform(mw); bm.normal_update()
areas = np.array([f.calc_area() for f in bm.faces])
normals = np.array([list(f.normal) for f in bm.faces])
aligned = (np.abs(normals).max(1) > 0.95)
dih = []
for e in bm.edges:
    if len(e.link_faces) == 2:
        a = e.link_faces[0].normal.angle(e.link_faces[1].normal, 0.0)
        dih.append(math.degrees(a))
dih = np.array(dih)
bins = {"coplanar_0_15": float((dih < 15).mean()), "chamfer_15_60": float(((dih >= 15) & (dih < 60)).mean()),
        "box_edge_60_120": float(((dih >= 60) & (dih < 120)).mean()), "fold_120_180": float((dih >= 120).mean())}
# colour per face: material colour, or the UV texture at the face centre
fam_area = {}
tone_area = {}
tex = None
mat0 = me.materials[0] if me.materials else None
if mat0 and mat0.use_nodes:
    tn = next((n for n in mat0.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None)
    if tn:
        w, h = tn.image.size
        px = np.empty(w * h * 4, np.float32); tn.image.pixels.foreach_get(px); tex = (px.reshape(h, w, 4)[..., :3], w, h)
uv = me.uv_layers.active.data if me.uv_layers.active else None


def face_rgb(p):
    if tex is not None and uv is not None:
        img, w, h = tex
        u = sum(uv[l].uv[0] for l in p.loop_indices) / p.loop_total; v = sum(uv[l].uv[1] for l in p.loop_indices) / p.loop_total
        return img[int((v % 1) * (h - 1)), int((u % 1) * (w - 1))]
    m = me.materials[p.material_index]
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None) if m and m.use_nodes else None
    c = list(b.inputs["Base Color"].default_value)[:3] if b else [0.5, 0.5, 0.5]
    return np.array([(x * 12.92) if x <= 0.0031308 else 1.055 * x ** (1 / 2.4) - 0.055 for x in c])


def family(c):
    hh, s, v = colorsys.rgb_to_hsv(*c); hd = hh * 360
    if v < 0.22: return "dark"
    if s < 0.18 and v > 0.75: return "white"
    if 30 <= hd <= 75 and s > 0.35: return "yellow"
    if 170 <= hd < 222: return "cyan"
    return "purple"


hexes = {}
for p, a in zip(me.polygons, areas):
    c = np.clip(face_rgb(p), 0, 1)
    f = family(c)
    fam_area[f] = fam_area.get(f, 0) + a
    hx = "#%02X%02X%02X" % tuple(int(round(x * 255)) for x in c)
    hexes[hx] = hexes.get(hx, 0) + a
MAINK, ACCK = ("shadow", "base", "light", "highlight"), ("cyan_shadow", "cyan", "cyan_tip")
key_area = {"main": 0.0, "accent": 0.0, "feature": 0.0}
keyed = True
for p, a in zip(me.polygons, areas):
    m_ = me.materials[p.material_index] if me.materials else None
    k = m_.name.split(".")[0].rsplit("_", 1)[-1] if m_ else ""
    k2 = "_".join(m_.name.split(".")[0].rsplit("_", 2)[-2:]) if m_ else ""
    if k2 in ACCK: key_area["accent"] += a
    elif k in MAINK: key_area["main"] += a
    elif k in ACCK: key_area["accent"] += a
    elif k: key_area["feature"] += a
    else: keyed = False
if len(me.materials) <= 1: keyed = False                       # textured meshes (golden): fall back to hue families
tot = areas.sum()
pts = np.array([list(mw @ v.co) for v in me.vertices])
size = pts.max(0) - pts.min(0)
res = {
    "source": src, "H_m": H,
    "topology": {"vertices": len(me.vertices), "faces": len(me.polygons), "triangles": int(sum(len(p.vertices) - 2 for p in me.polygons)),
                 "tri_share": float(np.mean([len(p.vertices) == 3 for p in me.polygons]))},
    "facets": {"median_face_area_H2": float(np.median(areas) / H ** 2), "p90_face_area_H2": float(np.percentile(areas, 90) / H ** 2),
               "axis_aligned_area_share": float(areas[aligned].sum() / tot), "dihedral_share": bins},
    "colour": {"family_area_share": {k: round(v / tot, 4) for k, v in sorted(fam_area.items())},
               "key_family_share": {k: round(v / tot, 4) for k, v in key_area.items()} if keyed else None,
               "distinct_colours": len(hexes), "top_colours": {k: round(v / tot, 4) for k, v in sorted(hexes.items(), key=lambda kv: -kv[1])[:12]}},
    "bounds": {"size_m": [round(float(x), 4) for x in size], "size_H": [round(float(x) / H, 3) for x in size]},
    "rig": {"bones": len(arm.data.bones) if arm else 0, "names": [b.name for b in arm.data.bones] if arm else []},
}
json.dump(res, open(out, "w", encoding="utf-8"), indent=2)
print("STYLE" + json.dumps(res))
