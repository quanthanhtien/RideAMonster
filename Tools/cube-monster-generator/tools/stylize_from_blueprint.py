"""Style pass "chunky_lowpoly_block_v1" (config/style_lock/style_lock.json): fitted V6 block blueprint -> final game model.
Creates a NEW model from a reference-image-fitted blueprint; no sample mesh is used.

    blender --background --factory-startup --python tools/stylize_from_blueprint.py -- <blueprint.json> <out_dir> <ExportName> [voxel_H] [tris]

1. solve the blueprint; structural blocks -> one mesh -> voxel remesh (watertight union, size voxel_H x H) ->
   collapse-decimate to the triangle budget -> planar dissolve (box faces become clean quads/ngons, corners stay chamfered)
2. feature blocks (eyes, pupils, fangs, studs, claws, toe claws) stay as small crisp boxes on top (they would melt in step 1)
3. colour: every face gets ONE flat palette colour: family from the nearest block's material (purple ramp / cyan ramp /
   mouth / teeth / eye / yellow), tone from a light direction (top-front-left) + the block's own tone bias, cut at the
   locked tone shares (main 31/30/22/17 %, accent 37/28/35 %)
4. rig: 19-bone armature (rig_builder.build_armature); interior vertices 100 % on the nearest block's bone, border
   vertices shared by the bones of their faces; feature boxes 100 % on their block's bone
5. smoke poses (edge stretch, min Z), FBX export, re-import check, renders (three_quarter, gameplay, front, side)
"""
import json
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
BP_PATH, OUT, NAME = os.path.abspath(argv[0]), os.path.abspath(argv[1]), argv[2]
VOX_H = float(argv[3]) if len(argv) > 3 else 0.09
TRIS = int(argv[4]) if len(argv) > 4 else 1000
CHAMFER_H = float(argv[5]) if len(argv) > 5 else 0.0      # >0: bevel hard box edges (1 segment, width x H) then re-decimate
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [os.path.join(ROOT, "generator"), os.path.join(ROOT, "validation")]
import anatomy_solver, blueprint_loader, camera_builder, render_builder, material_builder, rig_builder, pose_validator   # noqa: E402,E401

os.makedirs(OUT, exist_ok=True)
bp = json.load(open(BP_PATH, encoding="utf-8"))
lock = json.load(open(os.path.join(ROOT, "config", "style_lock", "style_lock.json"), encoding="utf-8"))
style = blueprint_loader.load_config("style_config.json")
res = anatomy_solver.solve(bp, "final")
H = res["H_m"]
FEATURES = set(lock["colour_rules"]["features_kept_as_small_blocks"])
PAINTED = set(lock["colour_rules"].get("painted_features", []))
report = {"blueprint": BP_PATH, "style": lock["name"], "voxel_H": VOX_H, "triangle_budget": TRIS, "H_m": H}

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
col = bpy.data.collections.new(NAME); sc.collection.children.link(col)
helpers = bpy.data.collections.new(f"CMG_Helpers_{NAME}"); sc.collection.children.link(helpers)


def box_mesh(parts, name):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    owner = []
    for k, p in parts:
        M = Matrix(p["matrix"]); hx, hy, hz = (d / 2 for d in p["dimensions"])
        vs = [bm.verts.new(M @ Vector((sx * hx, sy * hy, sz * hz))) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
        for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            bm.faces.new([vs[i] for i in f]); owner.append(k)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    return ob, owner


parts = res["parts"]
struct = [(k, p) for k, p in enumerate(parts) if p["role"] not in FEATURES | PAINTED]
painted = [(k, p) for k, p in enumerate(parts) if p["role"] in PAINTED]
feats = [(k, p) for k, p in enumerate(parts) if p["role"] in FEATURES]
feat_ob, feat_owner = box_mesh(feats, f"{NAME}_Features")

# ---------------------------------------------------------------- 1. per-segment union -> chunky low poly
# one segment per bone (antler L, forearm L, head, ...): unioned on its own so segments stay crisp separate chunks that
# overlap at the joints (assembled-blocks look; a global union melts antler tines and fuses the arms into the body)
segs = {}
for k, p in struct: segs.setdefault(p["owner"], []).append((k, p))
area = {o: sum(2 * (p["dimensions"][0] * p["dimensions"][1] + p["dimensions"][1] * p["dimensions"][2] + p["dimensions"][0] * p["dimensions"][2]) for _, p in lst)
        for o, lst in segs.items()}
budget = TRIS - 12 * len(feats)
seg_obs, seg_owner = [], []
for o, lst in segs.items():
    ob_, _ = box_mesh(lst, f"{NAME}_{rig_builder.bone_name(o)}")
    bpy.context.view_layer.objects.active = ob_
    m = ob_.modifiers.new("Remesh", 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = VOX_H * H; m.adaptivity = 0.0
    bpy.ops.object.modifier_apply(modifier=m.name)
    t_now = sum(len(q.vertices) - 2 for q in ob_.data.polygons)
    t_want = max(24, budget * area[o] / sum(area.values()))
    d = ob_.modifiers.new("Decimate", 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.ratio = max(0.005, min(1.0, t_want / max(1, t_now)))
    bpy.ops.object.modifier_apply(modifier=d.name)
    d = ob_.modifiers.new("Planar", 'DECIMATE'); d.decimate_type = 'DISSOLVE'; d.angle_limit = math.radians(4.0); d.delimit = {'NORMAL'}
    bpy.ops.object.modifier_apply(modifier=d.name)
    if CHAMFER_H > 0:                                     # golden-like chamfered corners instead of flat axis-aligned boxes
        bv = ob_.modifiers.new("Chamfer", 'BEVEL'); bv.width = CHAMFER_H * H; bv.segments = 1; bv.limit_method = 'ANGLE'
        bv.angle_limit = math.radians(55); bv.harden_normals = False
        bpy.ops.object.modifier_apply(modifier=bv.name)
        t2 = sum(len(q.vertices) - 2 for q in ob_.data.polygons)
        if t2 > t_want:
            d = ob_.modifiers.new("Decimate2", 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.ratio = max(0.05, t_want / t2)
            bpy.ops.object.modifier_apply(modifier=d.name)
        d = ob_.modifiers.new("Planar2", 'DECIMATE'); d.decimate_type = 'DISSOLVE'; d.angle_limit = math.radians(4.0); d.delimit = {'NORMAL'}
        bpy.ops.object.modifier_apply(modifier=d.name)
    seg_obs.append(ob_); seg_owner += [o] * len(ob_.data.polygons)
for o_ in bpy.context.view_layer.objects: o_.select_set(False)
for o_ in seg_obs: o_.select_set(True)
bpy.context.view_layer.objects.active = seg_obs[0]
bpy.ops.object.join()
body = seg_obs[0]; body.name = f"{NAME}_Body"
report["segments"] = len(seg_obs)

# ---------------------------------------------------------------- 2+3. colour per face
pal = bp["palette"]
MAIN, ACC = lock["colour_rules"]["tone_ramps"]["main"], lock["colour_rules"]["tone_ramps"]["accent"]
SH = lock["colour_rules"]["tone_shares"]
BIAS = {"shadow": -0.45, "base": -0.1, "light": 0.2, "highlight": 0.4, "cyan_shadow": -0.4, "cyan": 0.0, "cyan_tip": 0.4}
L = Vector((0.35, -0.55, 0.76)).normalized()
inv = [np.array(Matrix(p["matrix"]).inverted()) for p in parts]
half = [np.array(p["dimensions"]) / 2 for p in parts]


def nearest_part(pt, ids):
    best, bk = 1e9, None
    h4 = np.array([pt[0], pt[1], pt[2], 1.0])
    for k in ids:
        loc = (inv[k] @ h4)[:3]; q = np.abs(loc) - half[k]
        dd = np.linalg.norm(np.maximum(q, 0)) + min(q.max(), 0)
        if dd < best: best, bk = dd, k
    return bk


me = body.data
by_owner = {}
for k, p in struct: by_owner.setdefault(p["owner"], []).append(k)
face_part = [nearest_part(list(p.center), by_owner[seg_owner[i]]) for i, p in enumerate(me.polygons)]
fam, score = [], []
for p, k in zip(me.polygons, face_part):
    key = parts[k]["material"]
    if key in MAIN: f = "main"
    elif key in ACC: f = "accent"
    else: f = key                                   # mouth / teeth / eye / yellow keep their own colour
    rnd = ((p.index * 2654435761) % 1000) / 1000.0 - 0.5          # deterministic per-facet variation (scattered tones)
    fam.append(f); score.append(0.2 * p.normal.dot(L) + 0.9 * rnd + BIAS.get(key, 0.0))   # tones mostly per-facet scatter (golden look), light term small
score = np.array(score)
keys = []
cuts = {}
areas = np.array([p.area for p in me.polygons])
for f, names in (("main", MAIN), ("accent", ACC)):            # AREA-weighted cuts: tone shares are shares of surface
    idx = [i for i, x in enumerate(fam) if x == f]
    if not idx: cuts[f] = []; continue
    o = np.argsort(score[idx]); sc_ = score[idx][o]; cw = np.cumsum(areas[idx][o]) / areas[idx].sum()
    cuts[f] = [sc_[min(len(sc_) - 1, int(np.searchsorted(cw, q)))] for q in np.cumsum(SH[f])[:-1]]
for i, f in enumerate(fam):
    if f in ("main", "accent"):
        names = MAIN if f == "main" else ACC
        keys.append(names[int(np.searchsorted(cuts[f], score[i], side="right"))])
    else:
        keys.append(f)
# painted features: body faces whose centre lies inside the feature block (inflated painted_inflate_H) take its colour
for k, p in painted:
    hp = half[k] + lock["colour_rules"].get("painted_inflate_H", 0.03) * H
    for i, poly in enumerate(me.polygons):
        loc = (inv[k] @ np.array([*poly.center, 1.0]))[:3]
        if np.all(np.abs(loc) <= hp): keys[i] = p["material"]
report["painted_faces"] = sum(1 for i in range(len(keys)) if any(keys[i] == p["material"] for _, p in painted))
fkeys = [parts[k]["material"] for k in feat_owner]

# join features into the body mesh (keeps them as crisp boxes)
st = dict(style); mc = dict(st.get("material", {})); mc["emission"] = bp.get("emission", {"eye": 0.18}); st["material"] = mc
mats = material_builder.build_materials(NAME, pal, st)
used = sorted(set(keys) | set(fkeys))
for ob_, ks in ((body, keys), (feat_ob, fkeys)):
    ob_.data.materials.clear()
    for k in used: ob_.data.materials.append(mats[k])
    for p, k in zip(ob_.data.polygons, ks): p.material_index = used.index(k); p.use_smooth = False
n_body_faces = len(me.polygons)
for o in bpy.context.view_layer.objects: o.select_set(False)
body.select_set(True); feat_ob.select_set(True); bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
me = body.data
face_owner = list(seg_owner) + [parts[k]["owner"] for k in feat_owner]

# ---------------------------------------------------------------- 4. rig
root = bpy.data.objects.new(f"{NAME}_Root", None); col.objects.link(root)
arm = rig_builder.build_armature(res, col, NAME)
vb = {}
for p in me.polygons:
    for vi in p.vertices: vb.setdefault(vi, set()).add(face_owner[p.index])
groups = {}
for vi, s in vb.items():
    for b in sorted(s):
        g = groups.get(b) or body.vertex_groups.new(name=rig_builder.bone_name(b)); groups[b] = g
        g.add([vi], 1.0 / len(s), 'REPLACE')
body.parent = arm
mod = body.modifiers.new("Armature", 'ARMATURE'); mod.object = arm
report["mesh"] = {"vertices": len(me.vertices), "faces": len(me.polygons), "triangles": sum(len(p.vertices) - 2 for p in me.polygons),
                  "feature_boxes": len(feats), "materials": used, "border_vertices": sum(1 for s in vb.values() if len(s) > 1)}

# ---------------------------------------------------------------- 5. smoke, renders, export, re-import
R0 = np.array([list(body.matrix_world @ v.co) for v in me.vertices])
E = np.array([list(e.vertices) for e in me.edges])
smoke = {}
dg = bpy.context.evaluated_depsgraph_get
for pname, pose in pose_validator.poses_for(res).items():
    lift = pose.get("_lift", 0.0) * H
    rig_builder.pose_world(arm, pose, lift)
    ev = body.evaluated_get(dg()); vm = ev.to_mesh()
    P = np.array([list(body.matrix_world @ v.co) for v in vm.vertices])
    L0 = np.linalg.norm(R0[E[:, 0]] - R0[E[:, 1]], axis=1); L1 = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1)
    smoke[pname] = {"max_edge_stretch_pct": round(float(np.max(np.abs(L1 - L0) / np.maximum(L0, 1e-6))) * 100, 1),
                    "min_z_cm": round(float(P[:, 2].min()) * 100, 2)}
    ev.to_mesh_clear()
rig_builder.rest(arm)
report["smoke"] = smoke
report["rest_min_z_cm"] = round(float(R0[:, 2].min()) * 100, 3)
arm.parent = root
cams, frame = camera_builder.build_cameras(sc, root, helpers, style, NAME)
views = ["three_quarter", "gameplay_view", "front", "side"]
paths = render_builder.render_views(sc, cams, os.path.join(OUT, "renders"), style, views, frame.get("grounds"))
report["renders"] = {v: paths[v] for v in views}
fbx = os.path.join(OUT, f"{NAME}.fbx")
for o in sc.objects: o.select_set(False)
arm.select_set(True); body.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, global_scale=1.0, axis_forward='-Y', axis_up='Z', apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, object_types={'ARMATURE', 'MESH'},
                         use_armature_deform_only=True, add_leaf_bones=False, mesh_smooth_type='FACE', bake_anim=False, path_mode='AUTO')
blend = os.path.join(OUT, f"{NAME}.blend")
bpy.data.libraries.write(blend, {sc}, fake_user=True)
report["fbx"], report["blend"] = fbx, blend
bpy.ops.wm.read_factory_settings(use_empty=True)          # re-import into a CLEAN file (same names would clash)
bpy.ops.import_scene.fbx(filepath=fbx)
new = list(bpy.data.objects)
arms = [o for o in new if o.type == 'ARMATURE']; meshes = [o for o in new if o.type == 'MESH']
report["reimport"] = {"armatures": len(arms), "meshes": len(meshes), "bones": len(arms[0].data.bones) if arms else 0,
                      "dimensions_m": [round(x, 4) for x in meshes[0].dimensions] if meshes else None,
                      "unweighted_vertices": sum(1 for v in meshes[0].data.vertices if not v.groups) if meshes else None}
errs = []
if report["reimport"]["armatures"] != 1 or report["reimport"]["meshes"] != 1: errs.append("re-import object count")
if report["reimport"]["bones"] != len(res["pivots"]): errs.append("bone count")
if report["reimport"]["unweighted_vertices"]: errs.append("unweighted vertices")
report["errors"] = errs
json.dump(report, open(os.path.join(OUT, "stylize_report.json"), "w", encoding="utf-8"), indent=2, default=str)
print("STYLIZE" + json.dumps(report, default=str))
