"""Unity FBX export (spec 2.0 section 18).

Exports ONLY the root and its descendants (cameras, lights, ground plane excluded) with
use_selection=True, global_scale=1.0, axis_forward='-Y', axis_up='Z', apply_unit_scale=True,
bake_space_transform (config, default False: True flips the model on re-import), apply_scale_options FBX_SCALE_ALL, flat faces, no leaf bones. Then copies the deliverables to
output/exports/<id>/: <MonsterName>.fbx, <MonsterName>.blend, blueprint.json, contact_sheet.png.
(validation_report.json is written by main.py after the export validator runs.)
"""
import json
import os
import shutil

import bpy


def pascal_name(name):
    return "".join(w[:1].upper() + w[1:] for w in "".join(ch if ch.isalnum() else " " for ch in name).split())


def export(scene, root, out_dir, monster_name, export_cfg, blend_path=None, blueprint=None, contact_sheet=None):
    os.makedirs(out_dir, exist_ok=True)
    base = pascal_name(monster_name)
    fbx = os.path.join(out_dir, base + ".fbx")
    win = bpy.context.window
    if win: win.scene = scene
    view_layer = scene.view_layers[0]
    for o in scene.objects: o.select_set(False)
    members = [root] + list(root.children_recursive)
    for o in members:
        o.hide_set(False); o.select_set(True)
    view_layer.objects.active = root
    kinds = set()
    if export_cfg.get("export_meshes", True): kinds.add('MESH')
    if export_cfg.get("export_empties", True): kinds.add('EMPTY')
    with bpy.context.temp_override(scene=scene, view_layer=view_layer):
        bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, global_scale=export_cfg.get("scale", 1.0),
                                 axis_forward=export_cfg.get("forward_axis", "-Y"), axis_up=export_cfg.get("up_axis", "Z"),
                                 apply_unit_scale=True, apply_scale_options=export_cfg.get("apply_scale_options", "FBX_SCALE_ALL"),
                                 bake_space_transform=export_cfg.get("bake_space_transform", False), object_types=kinds,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='AUTO')
    out = {"fbx": fbx}
    if blend_path and os.path.exists(blend_path):
        out["blend"] = os.path.join(out_dir, base + ".blend"); shutil.copyfile(blend_path, out["blend"])
    if blueprint is not None:
        out["blueprint"] = os.path.join(out_dir, "blueprint.json")
        with open(out["blueprint"], "w", encoding="utf-8") as f: json.dump(blueprint, f, indent=2)
    if contact_sheet and os.path.exists(contact_sheet):
        out["contact_sheet"] = os.path.join(out_dir, "contact_sheet.png"); shutil.copyfile(contact_sheet, out["contact_sheet"])
    return out
