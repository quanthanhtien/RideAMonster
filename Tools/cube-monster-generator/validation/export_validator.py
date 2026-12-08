"""Export checks: the FBX exists, re-imports cleanly into a throw-away scene, keeps the hierarchy
(root + pivots + every cube, same names and parents), has no cameras / lights / helper objects, and
round-trips scale + orientation (pivot world positions match the source within 1 mm)."""
import os

import bpy


def _strip(name):
    return name.split(".")[0] if name.count(".") and name.rsplit(".", 1)[1].isdigit() else name


def check(fbx_path, source_root):
    errors, warnings, stats = [], [], {}
    if not os.path.exists(fbx_path):
        return [f"FBX not found: {fbx_path}"], [], {}
    stats["size_kb"] = round(os.path.getsize(fbx_path) / 1024, 1)
    src = {o.name: o for o in [source_root] + list(source_root.children_recursive)}
    src_pos = {n: o.matrix_world.translation.copy() for n, o in src.items()}
    win = bpy.context.window
    prev = win.scene if win else None
    tmp = bpy.data.scenes.new("CMG_ExportCheck")
    mats_before = set(bpy.data.materials)
    try:
        if win: win.scene = tmp
        before = set(bpy.data.objects); mats_before = set(bpy.data.materials)
        bpy.ops.import_scene.fbx(filepath=fbx_path, axis_forward='-Y', axis_up='Z')
        imported = [o for o in bpy.data.objects if o not in before]
        bpy.context.view_layer.update()
        by_name = {_strip(o.name): o for o in imported}
        stats["imported_objects"] = len(imported)
        bad_types = [o.name for o in imported if o.type not in ('MESH', 'EMPTY')]
        if bad_types: errors.append(f"FBX contains non-model objects: {bad_types}")
        helpers = [o.name for o in imported if o.name.startswith("CMG_")]
        if helpers: errors.append(f"FBX contains helper objects: {helpers}")
        missing = [n for n in src if n not in by_name]
        if missing: errors.append(f"{len(missing)} objects missing from the FBX: {missing[:8]}")
        meshes = sum(1 for o in imported if o.type == 'MESH')
        stats["meshes"] = meshes
        if meshes != sum(1 for o in src.values() if o.type == 'MESH'): errors.append("Mesh count differs between scene and FBX.")
        wrong_parent = [n for n, o in src.items() if n in by_name and o.parent and (by_name[n].parent is None or _strip(by_name[n].parent.name) != o.parent.name)]
        if wrong_parent: errors.append(f"Parents changed in the FBX: {wrong_parent[:8]}")
        drift = max(((by_name[n].matrix_world.translation - p).length for n, p in src_pos.items() if n in by_name), default=0)
        stats["max_position_drift_m"] = round(drift, 5)
        if drift > 0.001: errors.append(f"Scale/orientation changed on re-import (max drift {drift:.4f} m).")
    except Exception as e:   # noqa: BLE001
        errors.append(f"FBX re-import failed: {e}")
    finally:
        for o in [o for o in tmp.objects]:
            data = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if data is not None and data.users == 0 and isinstance(data, bpy.types.Mesh): bpy.data.meshes.remove(data)
        for m in [m for m in bpy.data.materials if m not in mats_before and m.users == 0]: bpy.data.materials.remove(m)
        bpy.data.scenes.remove(tmp)
        if win and prev: win.scene = prev
    return errors, warnings, stats
