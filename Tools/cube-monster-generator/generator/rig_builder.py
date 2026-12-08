"""Skinned, rigid-block rig for Unity (bpy): one Armature bone per V6 pivot, all cubes joined into ONE mesh whose
vertices are weighted 100 % to the bone that owns their block (rigid "assembled blocks" deformation: blocks never
bend or stretch, they turn around their joints).

build(res, collection, materials, name) -> (armature object, mesh object)
  bones   : names without the "Pivot_" prefix (Pelvis, Spine, Chest, Neck, Head, Jaw, Shoulder_L, Elbow_L, Wrist_L,
            Hip_L, Knee_L, Ankle_L, Tail, ...), head at the joint, tail towards the (first) child joint, leaves get a
            short tail along their parent direction; the hierarchy is exactly the pivot hierarchy.
  mesh    : every resolved part as an 8-vertex box (sizes baked, flat shading), one material slot per palette key.
pose_world(arm, {pivot: euler_deg}) applies WORLD-axis rotations (same convention as the pivot empties and
pose_validator) by converting them into each bone's local frame, so the FK check can compare like for like.
"""
import math

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

import anatomy_math as am


def bone_name(pivot):
    return pivot[len("Pivot_"):] if pivot.startswith("Pivot_") else pivot


def build(res, collection, materials, name="Monster"):
    arm = build_armature(res, collection, name)
    return arm, build_block_mesh(res, collection, materials, arm, name)


def build_armature(res, collection, name="Monster"):
    """Armature only: one bone per pivot (also used to re-rig an existing mesh, see tools/edit_ai_model.py)."""
    pos = {p["name"]: Vector(p["position"]) for p in res["pivots"]}
    children = {}
    for p in res["pivots"]: children.setdefault(p["parent"], []).append(p["name"])
    arm_data = bpy.data.armatures.new(f"{name}_RigData")
    arm = bpy.data.objects.new(f"{name}_Rig", arm_data)
    collection.objects.link(arm)
    view_layer = bpy.context.view_layer
    for o in view_layer.objects: o.select_set(False)
    view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    min_len = 0.06 * res["H_m"]
    for p in res["pivots"]:                                    # parents first (resolved order)
        b = arm_data.edit_bones.new(bone_name(p["name"]))
        head = pos[p["name"]]
        kids = [k for k in children.get(p["name"], []) if (pos[k] - head).length > min_len]
        if kids:
            tail = pos[kids[0]] if len(kids) == 1 else sum((pos[k] for k in kids), Vector()) / len(kids)
            if (tail - head).length < min_len: tail = head + Vector((0, 0, 0.3 * res["H_m"]))
        else:
            par = pos.get(p["parent"])
            d = (head - par) if par is not None and (head - par).length > 1e-6 else Vector((0, 0, 1))
            tail = head + d.normalized() * 0.35 * res["H_m"]
        b.head, b.tail, b.roll = head, tail, 0.0
        if p["parent"] in eb: b.parent = eb[p["parent"]]; b.use_connect = False
        eb[p["name"]] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    arm["cmg_rig"] = "rigid_blocks_v6"
    return arm


def build_block_mesh(res, collection, materials, arm, name="Monster"):
    """All resolved parts as one mesh, every vertex 100 % on the bone that owns its block."""
    me = bpy.data.meshes.new(f"{name}_Mesh")
    ob = bpy.data.objects.new(f"{name}_Mesh", me)
    collection.objects.link(ob)
    keys = sorted({p["material"] for p in res["parts"]})
    for k in keys: me.materials.append(materials[k])
    bm = bmesh.new()
    deform = bm.verts.layers.deform.verify()
    groups = {p["name"]: ob.vertex_groups.new(name=bone_name(p["name"])) for p in res["pivots"]}
    for part in res["parts"]:
        M = Matrix(part["matrix"])
        hx, hy, hz = (d / 2 for d in part["dimensions"])
        vs = [bm.verts.new(M @ Vector((sx * hx, sy * hy, sz * hz))) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
        gi = groups[part["owner"]].index
        for v in vs: v[deform][gi] = 1.0
        mi = keys.index(part["material"])
        for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            face = bm.faces.new([vs[i] for i in f]); face.material_index = mi; face.smooth = False
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    ob.parent = arm
    mod = ob.modifiers.new("Armature", 'ARMATURE'); mod.object = arm
    ob["cmg_rigid_blocks"] = len(res["parts"])
    return ob


def pose_world(arm, pose_deg, lift=0.0):
    """pose_deg: {pivot name: [x, y, z] Euler degrees about WORLD axes at the joint} (pivot convention)."""
    arm.location.z = lift
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
    for pivot, e in pose_deg.items():
        if pivot.startswith("_"): continue
        pb = arm.pose.bones.get(bone_name(pivot))
        if pb is None: continue
        B = pb.bone.matrix_local.to_3x3()                          # bone rest orientation in armature space
        Rw = Euler([math.radians(a) for a in e], 'XYZ').to_matrix()
        pb.rotation_quaternion = (B.inverted() @ Rw @ B).to_quaternion()
    bpy.context.view_layer.update()


def rest(arm):
    pose_world(arm, {}, 0.0)
