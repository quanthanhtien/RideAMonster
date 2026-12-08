"""Builds one monster from an expanded, validated blueprint into its own Blender scene.

Scene CMG_<id> contains two collections:
  <IdPascal>          the monster: root empty, pivot empties, cube meshes (what gets exported)
  CMG_Helpers_<id>    cameras / lights / ground plane (never part of the model)
The scene is rebuilt from scratch every time (deterministic: same blueprint -> same names, transforms,
materials, hierarchy).

Names: v2 blueprints use their names exactly (root "Monster_Root", "Pivot_Body", "Torso_Upper", ...);
a same-named object left over in ANOTHER CMG_ scene is removed first (each version is saved in its own
.blend, so nothing is lost). v1 blueprints get "<IdPascal>_<Name>" and root "<IdPascal>_Root".
After building, the model is grounded: every direct child of the root is shifted so the lowest vertex
sits at Z = 0 (the root itself stays at the origin).
"""
import bpy
from mathutils import Vector

import cube_builder
import geometry
from hierarchy_builder import build_order
from material_builder import build_materials
from pivot_builder import create_empty


def pascal(monster_id):
    return "".join(w.capitalize() for w in monster_id.split("_"))


def _remove_data(data):
    if data is None or data.users != 0: return
    if isinstance(data, bpy.types.Mesh): bpy.data.meshes.remove(data)
    elif isinstance(data, bpy.types.Camera): bpy.data.cameras.remove(data)
    elif isinstance(data, bpy.types.Light): bpy.data.lights.remove(data)


def _delete_object(ob):
    data = ob.data
    bpy.data.objects.remove(ob, do_unlink=True)
    _remove_data(data)


def _clear_scene(scene_name):
    sc = bpy.data.scenes.get(scene_name) or bpy.data.scenes.new(scene_name)
    for ob in list(sc.objects): _delete_object(ob)
    for c in list(sc.collection.children): bpy.data.collections.remove(c)
    return sc


def _collection(scene, name):
    c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if c.name not in scene.collection.children: scene.collection.children.link(c)
    return c


def configure_viewport(scene, style):
    vp = style.get("viewport", {})
    if not vp.get("configure") or bpy.context.window is None or bpy.context.window.scene != scene: return
    for area in bpy.context.window.screen.areas:
        if area.type != 'VIEW_3D': continue
        for space in area.spaces:
            if space.type == 'VIEW_3D':
                space.shading.type = vp.get("shading", "SOLID")
                try: space.shading.color_type = vp.get("color_type", "MATERIAL")
                except TypeError: pass


def mesh_min_z(root):
    zs = [(ob.matrix_world @ Vector(c)).z for ob in [root] + list(root.children_recursive) if ob.type == 'MESH' for c in ob.bound_box]
    return min(zs) if zs else 0.0


def ground(root):
    """Shift the root's direct children so the lowest vertex is at Z = 0. Returns the applied offset."""
    bpy.context.view_layer.update()
    dz = -mesh_min_z(root)
    if abs(dz) > 1e-5:
        for ch in root.children: ch.location.z += dz
        bpy.context.view_layer.update()
    return dz


def joint_check(root, min_ratio=geometry.JOINT_MIN_RATIO, accent_roles=geometry.ACCENT_ROLES):
    """Connectivity on the BUILT model (spec 5.0): every structural cube touches the main body; accents may float."""
    boxes = {}
    for ob in [o for o in root.children_recursive if o.type == 'MESH' and o.get("cmg_dimensions")]:
        mw = ob.matrix_world
        axes = [[mw[0][j], mw[1][j], mw[2][j]] for j in range(3)]
        boxes[ob.name] = (list(mw.translation), axes, [x / 2.0 for x in ob["cmg_dimensions"]], str(ob.get("cmg_role", "")))
    rep = geometry.joint_report(boxes, min_ratio, tuple(accent_roles))
    errors = []
    if rep["gaps"]: errors.append(f"{len(rep['gaps'])} cubes overlap < {int(min_ratio * 100)}%: " + ", ".join(n for n, _ in rep["gaps"][:10]))
    if len(rep["clusters"]) > 1: errors.append(f"{len(rep['clusters']) - 1} detached structural cube groups: " + "; ".join(c[0] for c in rep["clusters"][1:7]))
    return errors, [], {"clusters": len(rep["clusters"]), "min_ratio": min(rep["ratio"].values()) if rep["ratio"] else None}


def build(bp, style, config):
    """bp = expanded blueprint. Returns dict(scene, root, objects, prefix, materials, collection, helpers, grounding)."""
    v2, space = bp.get("_v2", False), bp.get("_coords", "world")
    prefix = pascal(bp["id"])
    scene_name = config.get("scene_prefix", "CMG_") + bp["id"]
    sc = _clear_scene(scene_name)
    sc["cmg_monster"] = bp["id"]
    if bpy.context.window is not None: bpy.context.window.scene = sc
    col = _collection(sc, prefix)
    helpers = _collection(sc, f"CMG_Helpers_{bp['id']}")
    mats = build_materials(prefix, bp["colors"], style)
    cube_builder.reset_registry()

    def obj_name(n): return n if v2 else f"{prefix}_{n}"
    root_name = bp["_root"] if v2 else f"{prefix}_Root"
    if v2:   # free names held by other monster scenes (each saved in its own .blend)
        wanted = {root_name} | {it["name"] for it in bp["pivots"] + bp["parts"]}
        for ob in list(bpy.data.objects):
            if ob.name in wanted: _delete_object(ob)

    root = create_empty(root_name, (0, 0, 0), None, col, "root")
    root["cmg_root"] = bp["id"]
    objs = {bp["_root"]: root}
    items = [dict(it, _kind="pivot") for it in bp.get("pivots", [])] + [dict(it, _kind="part") for it in bp["parts"]]
    for it in build_order(items, bp["_root"]):
        parent = objs[it["parent"]]
        if it["_kind"] == "pivot":
            objs[it["name"]] = create_empty(obj_name(it["name"]), it["position"], parent, col, it["category"], space)
        else:
            ob = cube_builder.create_cube(obj_name(it["name"]), it["position"], it.get("rotation", [0, 0, 0]), it["scale"],
                                          mats[it["material"]], parent, it["role"], col, space)
            if it.get("visible") is False: ob.hide_render = True; ob.hide_viewport = True
            objs[it["name"]] = ob
    dz = ground(root)
    configure_viewport(sc, style)
    return {"scene": sc, "root": root, "objects": objs, "prefix": prefix, "materials": mats, "collection": col,
            "helpers": helpers, "grounding": round(dz, 4)}


def build_resolved(res, style, config, version):
    """Spec 6.0: build a resolved blueprint (anatomy_solver output) into scene CMG_<id>_v6, collection
    <IdPascal>_<version>. Pivots are EMPTYs at the joints (rest rotation identity); each part's root matrix is
    converted to pivot-local exactly once (local = inverse(owner rest matrix) @ root matrix). The resolved data is
    already grounded; the measured min Z is returned as a check (expected ~0)."""
    import anatomy_math as am
    mid = res["id"]
    prefix = pascal(mid)
    sc = _clear_scene(config.get("scene_prefix", "CMG_") + mid + "_v6")
    sc["cmg_monster"] = mid; sc["cmg_version"] = version
    if bpy.context.window is not None: bpy.context.window.scene = sc
    col = _collection(sc, f"{prefix}_{version}")
    helpers = _collection(sc, f"CMG_Helpers_{mid}")
    st = dict(style); mat_cfg = dict(st.get("material", {})); mat_cfg["emission"] = res.get("emission", {}); st["material"] = mat_cfg
    mats = build_materials(prefix + "V6", res["palette"], st)
    cube_builder.reset_registry()
    wanted = {res["root"]} | {p["name"] for p in res["pivots"]} | {p["id"] for p in res["parts"]}
    for ob in list(bpy.data.objects):          # free names held by other generator scenes (each saved in its own .blend)
        if ob.name in wanted: _delete_object(ob)
    root = create_empty(res["root"], (0, 0, 0), None, col, "root")
    root["cmg_root"] = mid; root["cmg_version"] = version
    objs, pos = {res["root"]: root}, {res["root"]: [0.0, 0.0, 0.0]}
    for pv in res["pivots"]:
        pos[pv["name"]] = pv["position"]
        objs[pv["name"]] = create_empty(pv["name"], am.sub(pv["position"], pos[pv["parent"]]), objs[pv["parent"]], col, pv["name"], "local")
    for p in res["parts"]:
        local = am.mul(am.inv_rigid(am.translation(pos[p["owner"]])), p["matrix"])
        ob = cube_builder.create_cube_matrix(p["id"], local, p["dimensions"], mats[p["material"]], objs[p["owner"]], p["role"], col)
        ob["cmg_owner"] = p["owner"]; ob["cmg_module"] = p["source_module"]
        objs[p["id"]] = ob
    bpy.context.view_layer.update()
    configure_viewport(sc, style)
    return {"scene": sc, "root": root, "objects": objs, "prefix": prefix, "materials": mats, "collection": col,
            "helpers": helpers, "grounding": round(-mesh_min_z(root), 5)}
