"""Edit an AI sample model IN PLACE of its structure (Blender, headless):

    blender --background --factory-startup --python tools/edit_ai_model.py -- <model.fbx> <resolved_blueprint.json> <blueprint.json> <out_dir> <ExportName>

Keeps the sample's mesh exactly (same vertices / faces / shape - the user's rule: "keep the Tripo structure") and only:
  1. segments it into body parts: every face goes to the nearest block of a resolved V6 blueprint FITTED to the same
     sample (tools/fit_to_mesh_target.py), so the labels follow the real anatomy (antlers, head, jaw, arms, legs, tail);
     labels are cleaned with a neighbour majority vote;
  2. splits the mesh along part borders -> separate pieces that read as assembled blocks, flat shading, no normal map;
  3. recolours: the blurry texture is replaced by flat palette materials. Colour FAMILY per face comes from the sample's
     own texture (keeps its colour layout: where cyan / purple / yellow are), the TONE inside a family from its
     brightness, the palette itself from the reference (blueprint palette, k-means of the reference sheet);
     isolated single-face specks are absorbed by their neighbours;
  4. rigs it: a new armature (one bone per joint, generator/rig_builder.build_armature) replaces the broken humanoid
     auto-rig; every piece is weighted 100 % to its part's bone;
  5. checks: rest shape unchanged (max vertex move), seam opening per smoke pose, min Z, FBX re-import
     (1 armature, 1 mesh, bone count, rigid weights); renders the ORIGINAL and the EDITED model with the same cameras.
"""
import colorsys
import json
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index("--") + 1:]
SRC, RESOLVED, BLUEPRINT, OUT, NAME = argv[:5]
OUT = os.path.abspath(OUT); RESOLVED = os.path.abspath(RESOLVED); BLUEPRINT = os.path.abspath(BLUEPRINT)
SPLIT = "--split" in argv
FACE_COLORS = "--face-colors" in argv   # flat colour per face (loses details painted inside big faces); default: palette-quantized texture
TEX_RES = 1024      # rigid separate pieces (opens gaps at joints when posed); default: connected, shared border weights
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [os.path.join(ROOT, "generator"), os.path.join(ROOT, "validation")]
import blueprint_loader, camera_builder, render_builder, material_builder, rig_builder, pose_validator   # noqa: E402,E401

os.makedirs(OUT, exist_ok=True)
res = json.load(open(RESOLVED, encoding="utf-8"))
bp = json.load(open(BLUEPRINT, encoding="utf-8"))
style = blueprint_loader.load_config("style_config.json")
report = {"source": SRC, "segmentation_from": RESOLVED, "palette": bp["palette"]}

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=SRC)
ob = next(o for o in bpy.data.objects if o.type == 'MESH')
old_arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
report["original"] = {"vertices": len(ob.data.vertices), "faces": len(ob.data.polygons),
                      "bones": len(old_arm.data.bones) if old_arm else 0}
col = bpy.data.collections.new(NAME); sc.collection.children.link(col)
helpers = bpy.data.collections.new(f"CMG_Helpers_{NAME}"); sc.collection.children.link(helpers)
for c in list(ob.users_collection): c.objects.unlink(ob)
col.objects.link(ob)

# ---------------------------------------------------------------- 0. original renders (same cameras for both)
root = bpy.data.objects.new(f"{NAME}_Root", None); col.objects.link(root)
mw = ob.matrix_world.copy()
for m in list(ob.modifiers): ob.modifiers.remove(m)          # rest pose: the broken auto-rig must not distort it
ob.parent = root; ob.matrix_world = mw
if old_arm: bpy.data.objects.remove(old_arm, do_unlink=True)
bpy.context.view_layer.update()
rest_world = [ob.matrix_world @ v.co for v in ob.data.vertices]
cams, frame = camera_builder.build_cameras(sc, root, helpers, style, NAME)
views = ["three_quarter", "gameplay_view", "front", "side"]
orig_dir = os.path.join(OUT, "original"); os.makedirs(orig_dir, exist_ok=True)
paths_o = render_builder.render_views(sc, cams, orig_dir, style, views, frame.get("grounds"))

# ---------------------------------------------------------------- 1. sample colours per face
mat = ob.data.materials[0]
tex = next(n for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)
w, h = tex.image.size
px = np.empty(w * h * 4, np.float32); tex.image.pixels.foreach_get(px); px = px.reshape(h, w, 4)[..., :3]
if tex.image.colorspace_settings.name != 'sRGB':
    pass
me = ob.data
uv = me.uv_layers.active.data
face_rgb = []
for p in me.polygons:
    u = sum(uv[l].uv[0] for l in p.loop_indices) / p.loop_total; v = sum(uv[l].uv[1] for l in p.loop_indices) / p.loop_total
    c = px[int((v % 1) * (h - 1)), int((u % 1) * (w - 1))]
    face_rgb.append(np.clip(c, 0, 1))
face_rgb = np.array(face_rgb)
srgb = np.where(face_rgb <= 0.0031308, face_rgb * 12.92, 1.055 * np.power(face_rgb, 1 / 2.4) - 0.055) if bpy.data.images[tex.image.name].is_float else face_rgb


def family(c):
    hh, s, v = colorsys.rgb_to_hsv(*c)
    hd = hh * 360
    if v < 0.22: return "dark"
    if s < 0.18 and v > 0.75: return "white"
    if 30 <= hd <= 75 and s > 0.35: return "yellow"
    if 170 <= hd < 222: return "cyan"
    return "purple"


fam = [family(c) for c in srgb]
val = np.array([colorsys.rgb_to_hsv(*c)[2] for c in srgb])

# ---------------------------------------------------------------- 2. part labels from the fitted blueprint
parts = res["parts"]
inv = [np.array(Matrix(p["matrix"]).inverted()) for p in parts]
half = [np.array(p["dimensions"]) / 2 for p in parts]
cent = np.array([list(mw @ p.center) for p in me.polygons])
D = np.empty((len(cent), len(parts)))
H4 = np.c_[cent, np.ones(len(cent))]
for k in range(len(parts)):
    loc = (H4 @ inv[k].T)[:, :3]
    q = np.abs(loc) - half[k]
    outside = np.linalg.norm(np.maximum(q, 0), axis=1); inside = np.minimum(q.max(1), 0)
    D[:, k] = outside + inside
part_of = D.argmin(1)
bone_of = [parts[k]["owner"] for k in part_of]
role_of = [parts[k]["role"] for k in part_of]
bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
nbr = [[e2.index for e in f.edges for e2 in e.link_faces if e2.index != f.index] for f in bm.faces]
for _ in range(2):                                            # neighbour majority vote on bones
    new = list(bone_of)
    for i, ns in enumerate(nbr):
        votes = {}
        for j in ns + [i]: votes[bone_of[j]] = votes.get(bone_of[j], 0) + (1.5 if j == i else 1)
        new[i] = max(votes, key=votes.get)
    bone_of = new
for i, ns in enumerate(nbr):                                  # absorb isolated purple/cyan specks only:
    if fam[i] in ("yellow", "white", "dark"): continue        # eyes, studs, teeth, mouth are tiny features - keep them
    if ns and all(fam[j] != fam[i] for j in ns):
        fs = [fam[j] for j in ns]; fam[i] = max(set(fs), key=fs.count)


# ---------------------------------------------------------------- 3. tones -> palette keys
# tone inside a family = brightness RANK of the face in the sample's texture, cut at the reference's own tone shares
# (k-means of the reference sheet: purple 31/30/22/17 %, cyan 36/29/35 %), so the sample's light/dark layout is kept
TONES = {"purple": (["shadow", "base", "light", "highlight"], [0.31, 0.30, 0.22, 0.17]),
         "cyan": (["cyan_shadow", "cyan", "cyan_tip"], [0.36, 0.29, 0.35])}
cuts = {}
for f, (names, shares) in TONES.items():
    vs = np.sort(val[[i for i in range(len(fam)) if fam[i] == f]])
    cuts[f] = [vs[min(len(vs) - 1, int(len(vs) * q))] for q in np.cumsum(shares)[:-1]] if len(vs) else []


def tone_key(f, v, role, bone):
    if f == "yellow": return "eye" if bone == "Pivot_Head" else "yellow"
    if f == "white": return "teeth"
    if f == "dark": return "mouth"
    names = TONES[f][0]
    return names[int(np.searchsorted(cuts[f], v, side="right"))]


keys = [tone_key(fam[i], val[i], role_of[i], bone_of[i]) for i in range(len(fam))]
for i, ns in enumerate(nbr):                                  # one smoothing pass of tones inside the same family
    same = [keys[j] for j in ns if fam[j] == fam[i]]
    if len(same) >= 2 and keys[i] not in same: keys[i] = max(set(same), key=same.count)
report["colour_counts"] = {k: keys.count(k) for k in sorted(set(keys))}
report["part_face_counts"] = {rig_builder.bone_name(b): bone_of.count(b) for b in sorted(set(bone_of))}

# ---------------------------------------------------------------- 3b. palette-quantized texture (default)
def hsv_np(rgb):
    mx, mn = rgb.max(-1), rgb.min(-1); d = mx - mn
    hh = np.zeros_like(mx)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bmk = m & ~rm & ~gm
    hh[rm] = ((g - b)[rm] / d[rm]) % 6; hh[gm] = (b - r)[gm] / d[gm] + 2; hh[bmk] = (r - g)[bmk] / d[bmk] + 4
    return hh * 60, np.where(mx > 0, d / np.maximum(mx, 1e-6), 0), mx


def uv_face_map(res_px):
    """Texel -> polygon index (-1 = unused), by rasterizing every UV triangle (row 0 = bottom, like Blender pixels)."""
    fm = np.full((res_px, res_px), -1, np.int32)
    for poly in me.polygons:
        uvs = [np.array(uv[l].uv) * res_px - 0.5 for l in poly.loop_indices]
        for t in range(1, len(uvs) - 1):
            a, b, c = uvs[0], uvs[t], uvs[t + 1]
            x0, x1 = int(max(0, np.floor(min(a[0], b[0], c[0])))), int(min(res_px - 1, np.ceil(max(a[0], b[0], c[0]))))
            y0, y1 = int(max(0, np.floor(min(a[1], b[1], c[1])))), int(min(res_px - 1, np.ceil(max(a[1], b[1], c[1]))))
            if x1 < x0 or y1 < y0: continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
            d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-12: continue
            l1 = ((b[1] - c[1]) * (gx - c[0]) + (c[0] - b[0]) * (gy - c[1])) / d
            l2 = ((c[1] - a[1]) * (gx - c[0]) + (a[0] - c[0]) * (gy - c[1])) / d
            ins = (l1 >= -0.02) & (l2 >= -0.02) & (1 - l1 - l2 >= -0.02)
            sub = fm[y0:y1 + 1, x0:x1 + 1]; sub[ins] = poly.index
    return fm


def quantize_texture(px):
    f = px.shape[0] // TEX_RES
    small = px[:f * TEX_RES, :f * TEX_RES].reshape(TEX_RES, f, TEX_RES, f, 3).mean((1, 3))   # area downsample, row 0 = bottom (Blender)
    hd, sat, v = hsv_np(small)
    fam_t = np.full(hd.shape, "purple", dtype=object)
    fam_t[(hd >= 170) & (hd < 222)] = "cyan"
    fam_t[(hd >= 30) & (hd <= 75) & (sat > 0.35)] = "yellow"
    fam_t[(sat < 0.18) & (v > 0.75)] = "white"
    fam_t[v < 0.22] = "dark"
    names = ["shadow", "base", "light", "highlight", "cyan_shadow", "cyan", "cyan_tip", "yellow", "teeth", "mouth"]
    lab = np.zeros(hd.shape, np.int32)
    for fname, (tn, shares) in TONES.items():
        msk = fam_t == fname
        if not msk.any(): continue
        cs = np.quantile(v[msk], np.cumsum(shares)[:-1])
        idx = np.searchsorted(cs, v[msk], side="right")
        lab[msk] = [names.index(tn[i]) for i in idx]
    lab[fam_t == "yellow"] = names.index("yellow"); lab[fam_t == "white"] = names.index("teeth"); lab[fam_t == "dark"] = names.index("mouth")
    keep = np.isin(lab, [names.index(k) for k in ("yellow", "teeth", "mouth")])
    # block look: ONE tone per face and family (texel tones vary with the AI texture's soft gradients -> camo noise);
    # small painted features (yellow / white / dark) keep their texel detail, a second family inside a face (cyan strip
    # on a purple face) keeps its shape but gets that face's representative tone of the family
    fm = uv_face_map(TEX_RES)
    fam_id = np.zeros(lab.shape, np.int8); fam_id[np.isin(lab, [4, 5, 6])] = 1; fam_id[keep] = 2
    flat = lab.copy()
    for fi in range(len(me.polygons)):
        msk = fm == fi
        if not msk.any(): continue
        for fid, tones in ((0, [0, 1, 2, 3]), (1, [4, 5, 6])):
            mm = msk & (fam_id == fid)
            if mm.sum() == 0: continue
            vals, cnts = np.unique(lab[mm], return_counts=True)
            flat[mm] = vals[cnts.argmax()]
    lab = np.where(fm >= 0, flat, lab)
    for _ in range(1):                                                    # 3x3 majority filter (features exempt)
        pad = np.pad(lab, 1, mode="edge")
        cnt = np.zeros((len(names),) + lab.shape, np.int16)
        for dy in range(3):
            for dx in range(3):
                sh = pad[dy:dy + lab.shape[0], dx:dx + lab.shape[1]]
                for k in range(len(names)): cnt[k] += (sh == k)
        maj = cnt.argmax(0)
        lab = np.where(keep, lab, maj)
    pal = np.array([[int(bp["palette"][n][i:i + 2], 16) / 255 for i in (1, 3, 5)] for n in names])
    rgb = pal[lab]
    return rgb, {n: round(float((lab == i).mean()), 4) for i, n in enumerate(names)}


# ---------------------------------------------------------------- 4. split into pieces, materials, flat
st = dict(style); mc = dict(st.get("material", {})); mc["emission"] = bp.get("emission", {"eye": 0.18}); st["material"] = mc
if FACE_COLORS:
    mats = material_builder.build_materials(NAME, bp["palette"], st)
    used = sorted(set(keys))
    me.materials.clear()
    for k in used: me.materials.append(mats[k])
    for f in bm.faces:
        f.material_index = used.index(keys[f.index]); f.smooth = False
else:
    qrgb, shares = quantize_texture(px)
    report["texture_palette_shares"] = shares
    img = bpy.data.images.new(f"{NAME}_Palette", TEX_RES, TEX_RES, alpha=False)
    img.pixels.foreach_set(np.concatenate([qrgb, np.ones(qrgb.shape[:2] + (1,))], -1).astype(np.float32).ravel())
    tex_path = os.path.join(OUT, f"{NAME}_Palette.png")
    img.filepath_raw = tex_path; img.file_format = 'PNG'; img.save()
    img.filepath = tex_path
    m = bpy.data.materials.new(f"{NAME}_Mat"); m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    tn = m.node_tree.nodes.new("ShaderNodeTexImage"); tn.image = img; tn.interpolation = 'Closest'
    m.node_tree.links.new(tn.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = st["material"].get("roughness", 0.72)
    for nm in ("Specular IOR Level", "Specular"):
        if nm in bsdf.inputs: bsdf.inputs[nm].default_value = st["material"].get("specular_ior_level", 0.25); break
    me.materials.clear(); me.materials.append(m)
    for f in bm.faces: f.material_index = 0; f.smooth = False
    used = [m.name]
    report["texture"] = tex_path
border = [e for e in bm.edges if len(e.link_faces) == 2 and bone_of[e.link_faces[0].index] != bone_of[e.link_faces[1].index]]
face_bone = {f: bone_of[f.index] for f in bm.faces}
if SPLIT: bmesh.ops.split_edges(bm, edges=border)
bm.to_mesh(me); bm.free()
if me.has_custom_normals: me.free_normals_split() if hasattr(me, "free_normals_split") else None
try: me.shade_flat()
except AttributeError: pass
report["edited"] = {"vertices": len(me.vertices), "faces": len(me.polygons), "split_edges": len(border), "materials": used}

# rest shape unchanged?
moved = 0.0
orig_pts = np.array([list(p) for p in rest_world])
new_pts = np.array([list(ob.matrix_world @ v.co) for v in me.vertices])
# every new vertex must coincide with an original vertex (splits only duplicate)
from math import inf
o_round = {tuple(np.round(p, 5)) for p in orig_pts}
report["rest_shape_unchanged"] = all(tuple(np.round(p, 5)) in o_round for p in new_pts)

# ---------------------------------------------------------------- 5. new rig
arm = rig_builder.build_armature(res, col, NAME)
arm.parent = root
for g in list(ob.vertex_groups): ob.vertex_groups.remove(g)
groups = {}
poly_bone = {}
for p in me.polygons: poly_bone[p.index] = bone_of[p.index] if p.index < len(bone_of) else None
vb = {}
for p in me.polygons:
    for vi in p.vertices: vb.setdefault(vi, set()).add(bone_of[p.index])
conflict = sum(1 for s in vb.values() if len(s) > 1)
for vi, s in vb.items():                       # interior: 100 % one bone; border vertex: shared equally by its parts
    for b in sorted(s):
        g = groups.get(b) or ob.vertex_groups.new(name=rig_builder.bone_name(b)); groups[b] = g
        g.add([vi], 1.0 / len(s), 'REPLACE')
mwo = ob.matrix_world.copy(); ob.parent = arm; ob.matrix_world = mwo
mod = ob.modifiers.new("Armature", 'ARMATURE'); mod.object = arm
report["rig"] = {"bones": len(arm.data.bones), "mode": "split rigid pieces" if SPLIT else "connected, border vertices shared", "border_vertices": conflict}

# ---------------------------------------------------------------- 6. seam / ground check per smoke pose
pairs = {}
for v in me.vertices:
    pairs.setdefault(tuple(np.round(list(ob.matrix_world @ v.co), 5)), []).append(v.index)
seams = [ids for ids in pairs.values() if len(ids) > 1]
R0 = np.array([list(ob.matrix_world @ v.co) for v in me.vertices])
smoke = {}
dg = bpy.context.evaluated_depsgraph_get
for pname, pose in pose_validator.poses_for(res).items():
    lift = pose.get("_lift", 0.0) * res["H_m"]
    rig_builder.pose_world(arm, pose, lift)
    ev = ob.evaluated_get(dg()); vm = ev.to_mesh()
    P = np.array([list(ob.matrix_world @ v.co) for v in vm.vertices])
    gap = max((np.linalg.norm(P[ids] - P[ids].mean(0), axis=1).max() * 2 for ids in seams), default=0.0)
    E = np.array([list(e.vertices) for e in me.edges])
    L0 = np.linalg.norm(R0[E[:, 0]] - R0[E[:, 1]], axis=1); L1 = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1)
    stretch = float(np.max(np.abs(L1 - L0) / np.maximum(L0, 1e-6)))
    smoke[pname] = {"max_seam_opening_cm": round(float(gap) * 100, 2), "max_edge_stretch_pct": round(stretch * 100, 1),
                    "min_z_cm": round(float(P[:, 2].min()) * 100, 2)}
    ev.to_mesh_clear()
rig_builder.rest(arm)
report["smoke"] = smoke

# ---------------------------------------------------------------- 7. edited renders + comparison sheet
edit_dir = os.path.join(OUT, "edited"); os.makedirs(edit_dir, exist_ok=True)
paths_e = render_builder.render_views(sc, cams, edit_dir, style, views, frame.get("grounds"))
items = []
for v in views: items += [(paths_o[v], f"tripo {v}"), (paths_e[v], f"edited {v}")]
report["compare_sheet"] = render_builder.tile_sheet(items, os.path.join(OUT, "tripo_vs_edited.png"), f"{NAME} tripo vs edited", 4)

# ---------------------------------------------------------------- 8. export + re-import check
fbx = os.path.join(OUT, f"{NAME}.fbx")
for o in sc.objects: o.select_set(False)
arm.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = arm
root_mw = root.matrix_world.copy()
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, global_scale=1.0, axis_forward='-Y', axis_up='Z', apply_unit_scale=True,
                         apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, object_types={'ARMATURE', 'MESH'},
                         use_armature_deform_only=True, add_leaf_bones=False, mesh_smooth_type='FACE', bake_anim=False,
                         path_mode='COPY', embed_textures=False)
report["fbx"] = fbx
bpy.data.libraries.write(os.path.join(OUT, f"{NAME}.blend"), {sc}, fake_user=True)
tmp = bpy.data.scenes.new("Check"); bpy.context.window_manager.windows[0].scene = tmp if bpy.context.window_manager.windows else None
before = set(bpy.data.objects)
with bpy.context.temp_override(scene=tmp, view_layer=tmp.view_layers[0]):
    bpy.ops.import_scene.fbx(filepath=fbx)
new = [o for o in bpy.data.objects if o not in before]
arms = [o for o in new if o.type == 'ARMATURE']; meshes = [o for o in new if o.type == 'MESH']
ri = {"armatures": len(arms), "meshes": len(meshes), "bones": len(arms[0].data.bones) if arms else 0,
      "other": [o.name for o in new if o.type not in ('ARMATURE', 'MESH')]}
if meshes:
    m = meshes[0]
    ri["vertices"] = len(m.data.vertices)
    ri["not_rigid"] = sum(1 for v in m.data.vertices if len(v.groups) != 1 or abs(v.groups[0].weight - 1) > 1e-4)
    ri["dimensions_m"] = [round(x, 4) for x in m.dimensions]
    ri["materials"] = [s.material.name for s in m.material_slots if s.material]
report["reimport"] = ri
errs = []
if not report["rest_shape_unchanged"]: errs.append("rest shape changed")
if ri["armatures"] != 1 or ri["meshes"] != 1: errs.append(f"re-import {ri}")
if ri.get("bones") != len(res["pivots"]): errs.append("bone count changed")
if SPLIT and ri.get("not_rigid"): errs.append(f"{ri['not_rigid']} vertices not rigid")
report["errors"] = errs
json.dump(report, open(os.path.join(OUT, "edit_report.json"), "w", encoding="utf-8"), indent=2, default=str)
print("EDITREPORT" + json.dumps(report, default=str))
