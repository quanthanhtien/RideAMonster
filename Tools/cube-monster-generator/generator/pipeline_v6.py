"""Spec 6.0 pipeline inside Blender (exposed as main.run_v6 / main.approve_v6).

    import sys; R = r"<repo>"; sys.path[:0] = [R + r"\\generator", R + r"\\validation"]
    import main; r = main.run_v6(R + r"\\blueprints\\examples\\purple_antler_brute_v6.json", stage="final"); print(r["report_text"])

Per stage: validate blueprint v6 -> anatomy_solver (resolved_blueprint.json) -> build scene CMG_<id>_v6 /
collection <IdPascal>_<version> -> cameras (ortho front/side/back/top shared with the QA raster, hero 3/4,
gameplay, face close-up) -> mask + role-ID pass (Workbench) and beauty renders (Cycles) -> qa_v6 (silhouette
IoU / NME vs the calibrated reference, anatomy, face, antler, connectivity, colour, pose) -> pivot smoke test
on the real empties -> candidate FBX + re-import check (final stage, only without hard failures).
Everything lands in output/working/<id>/v6_NN/. Nothing is ever marked APPROVED here: approve_v6() copies a
candidate to output/exports + references/approved_monsters ONLY when the user approved it.
"""
import hashlib
import json
import math
import os
import re
import shutil
import time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)


def _next_v6(monster_id):
    d = os.path.join(ROOT, "output", "working", monster_id)
    os.makedirs(d, exist_ok=True)
    nums = [int(m.group(1)) for n in os.listdir(d) if (m := re.match(r"v6_(\d+)$", n))]
    return f"v6_{(max(nums) + 1) if nums else 1:02d}"


def _sha(path):
    try:
        with open(path, "rb") as f: return hashlib.sha256(f.read()).hexdigest()[:16]
    except OSError: return None


def blender_smoke(res, objs):
    """Apply pose_validator.POSES to the REAL pivot empties; compare each mesh's world matrix with the pure-Python
    FK (proves hierarchy, pivot origins and rest matrices) and check connectivity on the posed objects."""
    import bpy
    from mathutils import Euler
    import geometry
    import pose_validator
    root = objs[res["root"]]
    out = {}
    try:
        for name, pose in pose_validator.poses_for(res).items():
            lift = pose.get("_lift", 0.0) * res["H_m"]
            root.location.z = lift
            for pv in res["pivots"]:
                objs[pv["name"]].rotation_euler = Euler([math.radians(a) for a in pose.get(pv["name"], [0, 0, 0])], 'XYZ')
            bpy.context.view_layer.update()
            fk = {p["id"]: p["matrix"] for p in pose_validator.posed_parts(res, pose, lift)}
            diff, boxes = 0.0, {}
            for p in res["parts"]:
                mw = objs[p["id"]].matrix_world
                diff = max(diff, max(abs(mw[i][j] - fk[p["id"]][i][j]) for i in range(3) for j in range(4)))
                boxes[p["id"]] = (list(mw.translation), [[mw[0][j], mw[1][j], mw[2][j]] for j in range(3)], [d / 2 for d in p["dimensions"]], p["role"])
            rep = geometry.joint_report(boxes, 0.0, ())
            out[name] = {"max_matrix_diff_vs_fk": round(diff, 7), "clusters": len(rep["clusters"]), "ok": diff < 1e-4 and len(rep["clusters"]) == 1}
    finally:
        root.location.z = 0.0
        for pv in res["pivots"]: objs[pv["name"]].rotation_euler = (0, 0, 0)
        bpy.context.view_layer.update()
    return out


def run_v6(blueprint_path, stage="final", version=None, render=True, export_candidate=True, revision_history=None):
    import bpy
    import anatomy_solver, qa_v6, img_io, projection, blueprint_loader
    import blueprint_validator as bv
    import monster_builder, camera_builder, render_builder, export_builder, export_validator
    config = blueprint_loader.load_config()
    style = blueprint_loader.load_config("style_config.json")
    export_cfg = blueprint_loader.load_config("export_config.json")
    with open(blueprint_path, encoding="utf-8") as f: bp = json.load(f)
    mid = bp.get("id", "unknown")
    version = version or _next_v6(mid)
    out = os.path.join(ROOT, "output", "working", mid, version); os.makedirs(out, exist_ok=True)
    report = {"run_id": f"{mid}_{version}_{stage}", "monster_id": mid, "version": version, "stage": stage, "time": time.strftime("%Y-%m-%d %H:%M:%S"),
              "blender_version": bpy.app.version_string, "generator_version": anatomy_solver.GENERATOR_VERSION, "seed": bp.get("seed"),
              "geometry_mode": bp.get("geometry_mode"), "approval_status": "NOT_APPROVED", "revision_history": revision_history or []}
    errs = bv.validate_v6(bp)
    report["blueprint_validation"] = {"errors": errs}
    if errs:
        report.update(status="FAILED", hard_failures=errs)
        return write_report(report, out)
    res = anatomy_solver.solve(bp, stage)
    manifest = bp.get("reference_manifest", {})
    report["input_hashes"] = {"blueprint": _sha(blueprint_path), "resolved": anatomy_solver.resolved_hash(res),
                              **{os.path.basename(p): _sha(os.path.join(ROOT, p)) for k in ("character_reference", "rejected_reference") for p in manifest.get(k, [])},
                              "calibration": _sha(os.path.join(ROOT, manifest.get("calibration", "")))}
    with open(os.path.join(out, "source_blueprint.json"), "w", encoding="utf-8") as f: json.dump(bp, f, indent=2)
    with open(os.path.join(out, "resolved_blueprint.json"), "w", encoding="utf-8") as f: json.dump(res, f, indent=2)

    built = monster_builder.build_resolved(res, style, config, version)
    sc, root, objs = built["scene"], built["root"], built["objects"]
    report.update(scene=sc.name, root=root.name, collection=built["collection"].name, grounding_check_m=built["grounding"])
    cams_def = qa_v6.ortho_cameras(res, extra=qa_v6.extra_views(bp, ROOT))     # + frozen three_quarter_ref camera
    cams, frame = camera_builder.build_v6_cameras(sc, root, built["helpers"], style, mid, cams_def, res["landmarks"]["head"], res["H_m"])
    report["camera_matrices"] = {v: [[round(x, 5) for x in row] for row in c.matrix_world] for v, c in cams.items()}
    report["camera_defs"] = cams_def
    blend = os.path.join(out, f"{mid}_{version}.blend")
    bpy.data.libraries.write(blend, {sc}, fake_user=True)
    report["blend"] = os.path.relpath(blend, ROOT)

    masks, hero, previews = None, None, {}
    if render:
        cols = projection.role_colors(len(res["parts"]))
        role_rgb = {p["id"]: tuple(float(c) / 255.0 for c in cols[i]) for i, p in enumerate(res["parts"])}
        passes = render_builder.render_passes(sc, cams, list(cams_def), out, role_rgb, 512)
        masks = {v: img_io.read(pth)[..., 3] > 0.5 for v, pth in passes.items()}
        raster = qa_v6.raster_masks(res, cams_def, out)
        report["mask_paths"] = {v: os.path.relpath(pth, ROOT) for v, pth in passes.items()}
        report["blender_vs_raster_mask_iou"] = {v: round(float((masks[v] & raster[v]).sum()) / max(1.0, float((masks[v] | raster[v]).sum())), 4) for v in masks}
        views = ["three_quarter", "gameplay_view", "front", "side", "back", "top", "face"] + (["three_quarter_ref"] if "three_quarter_ref" in cams else [])
        paths = render_builder.render_views(sc, cams, out, style, views, frame.get("grounds"))
        report["render_engine"] = paths.pop("_engine", None); report["turf_views"] = paths.pop("_turf", {})
        hero = img_io.read(paths["three_quarter"])
        labels = {"three_quarter": "Hero 3/4", "gameplay_view": "Gameplay view", "front": "Front ortho", "side": "Side ortho",
                  "back": "Back ortho", "top": "Top ortho", "face": "Face close-up", "three_quarter_ref": "3/4 reference cam"}
        paths["contact_sheet"] = render_builder.tile_sheet([(paths[v], labels[v]) for v in views], os.path.join(out, "contact_sheet.png"),
                                                           f"{bp.get('name', mid)} {version}", 4, style.get("preview", {}).get("background", "#9ED9F5"))
        previews = paths
    qa, _ = qa_v6.evaluate(bp, stage, ROOT, masks=masks, out_dir=out, hero_rgba=hero, res=res)
    if render:
        ref_dir = os.path.dirname(os.path.join(ROOT, manifest.get("calibration", "x/x")))
        items, bw = [], []
        model_view = {"front": "front", "side": "side", "top": "top", "three_quarter": "three_quarter_ref"}
        for v in ("front", "side", "top", "three_quarter"):
            iou = qa["validators"]["silhouette"]["views"].get(v, {}).get("iou")
            for path, label in ((os.path.join(ref_dir, f"{v}_crop.png"), f"reference {v}"), (os.path.join(out, f"{model_view[v]}.png"), f"model {v}"),
                                (os.path.join(out, f"overlay_{v}.png"), f"overlay iou {iou}"), (os.path.join(out, f"pass_{model_view[v]}.png"), f"role id {v}")):
                if os.path.exists(path): items.append((path, label))
            for tag in ("reference", "model", "diff"):        # black silhouettes on white (shape only, no colour)
                p = os.path.join(out, f"silhouette_{v}_{tag}.png")
                if os.path.exists(p): bw.append((p, f"{v} {tag}" + (f" iou {iou}" if tag == "diff" else "")))
        if items: previews["overlay_sheet"] = render_builder.tile_sheet(items, os.path.join(out, "overlay_sheet.png"), "Reference overlay", 4)
        if bw: previews["silhouette_compare"] = render_builder.tile_sheet(bw, os.path.join(out, "silhouette_compare.png"), "Silhouette compare  red = model only  blue = missing", 3, "#FFFFFF")
        pm = os.path.join(ref_dir, "proportion_map.png")
        if os.path.exists(pm): shutil.copyfile(pm, os.path.join(out, "reference_proportion_map.png")); shutil.copyfile(pm.replace(".png", ".json"), os.path.join(out, "reference_proportion_map.json"))
        report["previews"] = {k: os.path.relpath(v, ROOT) for k, v in previews.items()}
    smoke = blender_smoke(res, objs) if stage != "blockout" else {}
    report["blender_smoke_test"] = smoke
    if smoke and not all(x["ok"] for x in smoke.values()): qa["hard_failures"].append("Blender pivot smoke test differs from FK or detaches parts")
    for k in ("status", "total", "scores", "weights", "hard_failures", "stage_failures", "cube_count", "tri_count", "calibration"):
        report[k] = qa[k]
    v = qa["validators"]
    report.update(silhouette=v["silhouette"], landmarks=v["landmark"], proportions=v["anatomy"]["proportions"], anatomy_rules=v["anatomy"]["rules"],
                  face_checklist=v["face"].get("items"), antler_checklist=v["antler"].get("items"), topology_connectivity=v["connectivity"],
                  pose=v["pose"], color=v["color"])
    missing = []
    if v["silhouette"]["status"] == "approximate":
        missing.append("reference sheet is an illustration: calibration APPROXIMATE (IoU indicative; panel confidence front 0.6 / side 0.45)")
    if any(not x["verified_annotation"] for x in v["landmark"].get("nme", {}).values()):
        missing.append("reference landmarks annotated by Claude, not human-verified (NME is a fit residual)")
    missing += ["Unity import not verified (Unity MCP not connected)", "no separate style_reference / map_reference image supplied"]
    report["missing_evidence"] = missing
    if report["hard_failures"]: report["status"] = "NEEDS_REVISION"
    if stage == "final" and export_candidate and not report["hard_failures"]:
        cdir = os.path.join(out, "candidate_export")
        files = export_builder.export(sc, root, cdir, bp.get("name", mid), export_cfg, blend, bp, previews.get("contact_sheet"))
        shutil.copyfile(os.path.join(out, "resolved_blueprint.json"), os.path.join(cdir, "resolved_blueprint.json"))
        e, w, s = export_validator.check(files["fbx"], root)
        report["export"] = {"files": {k: os.path.relpath(x, ROOT) for k, x in files.items()}, "errors": e, "warnings": w, **s,
                            "unity_roundtrip": "NOT VERIFIED - Unity MCP (ai-game-developer) not connected",
                            "axis_preset": "legacy V5 preset (axis_forward -Y, axis_up Z, bake_space_transform false): Blender re-import checked; Unity forward/up not verified"}
        if e:
            report["hard_failures"] += [f"export: {x}" for x in e]; report["status"] = "NEEDS_REVISION"
    if stage == "final" and export_candidate and not report["hard_failures"] and bp.get("rig", {}).get("type") == "armature_rigid":
        rname = bp["rig"].get("export_name", bp.get("name", mid).replace(" ", ""))
        rr = export_rigged(res, style, os.path.join(out, "rigged"), rname, export_cfg)
        report["rigged_export"] = {k: (os.path.relpath(v, ROOT) if k in ("fbx", "blend") else v) for k, v in rr.items()}
        if rr["errors"]: report["hard_failures"] += [f"rig: {e}" for e in rr["errors"]]; report["status"] = "NEEDS_REVISION"
    return write_report(report, out)


def write_report(report, out):
    report.setdefault("approval_status", "NOT_APPROVED")
    sil = report.get("silhouette", {}).get("views", {})
    L = [f"V6 run {report['run_id']}  status: {report.get('status')}  approval: {report['approval_status']}",
         f"internal rubric total {report.get('total')} (meaningful only after calibration + all hard gates)", f"scores {report.get('scores')}",
         f"cubes {report.get('cube_count')} / tris {report.get('tri_count')}  calibration: {report.get('calibration')}",
         "silhouette: " + ", ".join(f"{k} IoU {x['iou']} NME {x.get('nme')}" for k, x in sil.items())]
    L += [f"HARD: {e}" for e in report.get("hard_failures", [])] + [f"STAGE: {e}" for e in report.get("stage_failures", [])]
    if report.get("blender_vs_raster_mask_iou"): L.append(f"Blender mask vs raster IoU {report['blender_vs_raster_mask_iou']}")
    if report.get("blender_smoke_test"): L.append("Blender smoke: " + ", ".join(f"{k} {'ok' if x['ok'] else 'FAIL'}" for k, x in report["blender_smoke_test"].items()))
    if report.get("rigged_export"):
        rr = report["rigged_export"]; L.append(f"rigged FBX: {rr.get('fbx')} bones {rr.get('bones')} blocks {rr.get('blocks')} pose drift {rr.get('pose_test_max_block_drift_m')} m re-import {rr.get('reimport')}")
    if report.get("export"): L.append(f"candidate FBX: {report['export']['files'].get('fbx')} drift {report['export'].get('max_position_drift_m')} m, errors {report['export']['errors']}")
    L += [f"missing evidence: {m}" for m in report.get("missing_evidence", [])]
    report["report_text"] = "\n".join(L)
    with open(os.path.join(out, "validation_report.json"), "w", encoding="utf-8") as f: json.dump(report, f, indent=2, default=str)
    with open(os.path.join(out, "revision_log.json"), "w", encoding="utf-8") as f: json.dump(report.get("revision_history", []), f, indent=2)
    with open(os.path.join(out, "report.txt"), "w", encoding="utf-8") as f: f.write(report["report_text"] + "\n")
    d = os.path.join(ROOT, "reports", "generation"); os.makedirs(d, exist_ok=True)
    with open(os.path.join(d, f"{report['run_id']}.json"), "w", encoding="utf-8") as f: json.dump(report, f, indent=2, default=str)
    return report


def approve_v6(monster_id, version, approved_by_user, note=""):
    """Only after the USER said so: copy a candidate to output/exports/<id>/ and store the Golden Reference in
    references/approved_monsters/<id>/ (hashes, cameras, module config, palette, approval date are in the report)."""
    if approved_by_user is not True: raise ValueError("approve_v6 needs approved_by_user=True from the user (never set it on your own)")
    src = os.path.join(ROOT, "output", "working", monster_id, version)
    with open(os.path.join(src, "validation_report.json"), encoding="utf-8") as f: rep = json.load(f)
    if rep.get("hard_failures"): raise ValueError(f"{version} has hard failures; it cannot be approved")
    rep.update(approval_status="APPROVED", approved_date=time.strftime("%Y-%m-%d"), approval_note=note)
    # separate _v6 folders: never overwrite the V5 export that was approved earlier
    for dst in (os.path.join(ROOT, "output", "exports", f"{monster_id}_v6"), os.path.join(ROOT, "references", "approved_monsters", monster_id, "v6")):
        os.makedirs(dst, exist_ok=True)
        for base in (src, os.path.join(src, "candidate_export")):
            if not os.path.isdir(base): continue
            for name in os.listdir(base):
                p = os.path.join(base, name)
                if os.path.isfile(p): shutil.copyfile(p, os.path.join(dst, name))
        with open(os.path.join(dst, "validation_report.json"), "w", encoding="utf-8") as f: json.dump(rep, f, indent=2, default=str)
    with open(os.path.join(src, "validation_report.json"), "w", encoding="utf-8") as f: json.dump(rep, f, indent=2, default=str)
    return rep


def export_rigged(res, style, out_dir, name, export_cfg):
    """Rigid-block skinned version (generator/rig_builder.py) in its own scene, FBX export (armature + one mesh,
    Unity Generic rig), then checks: re-import (armature, bone count, mesh, every vertex weighted 100 % to one bone)
    and a pose test - for every smoke pose the evaluated skinned mesh must match the pivot FK per block."""
    import bpy
    from mathutils import Vector
    import material_builder, rig_builder, pose_validator, export_builder
    import anatomy_math as am
    sc = bpy.data.scenes.get(f"CMG_{res['id']}_rig") or bpy.data.scenes.new(f"CMG_{res['id']}_rig")
    for o in list(sc.objects): bpy.data.objects.remove(o, do_unlink=True)
    if bpy.context.window is not None: bpy.context.window.scene = sc
    col = bpy.data.collections.get(f"{name}_Rigged") or bpy.data.collections.new(f"{name}_Rigged")
    if col.name not in sc.collection.children: sc.collection.children.link(col)
    for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
    st = dict(style); mc = dict(st.get("material", {})); mc["emission"] = res.get("emission", {}); st["material"] = mc
    mats = material_builder.build_materials(name, res["palette"], st)
    with bpy.context.temp_override(scene=sc, view_layer=sc.view_layers[0]):
        arm, mesh = rig_builder.build(res, col, mats, name)
    report = {"bones": len(arm.data.bones), "mesh_vertices": len(mesh.data.vertices), "blocks": len(res["parts"])}
    # pose test on the skinned mesh
    dg = bpy.context.evaluated_depsgraph_get
    worst = 0.0
    smoke = {}
    for pname, pose in pose_validator.poses_for(res).items():
        lift = pose.get("_lift", 0.0) * res["H_m"]
        rig_builder.pose_world(arm, pose, lift)
        ev = mesh.evaluated_get(dg()); vm = ev.to_mesh()
        fk = pose_validator.posed_parts(res, pose, lift)
        diff = 0.0
        for k, part in enumerate(fk):
            cen_fk = Vector(am.pos(part["matrix"]))
            cen_sk = sum((vm.vertices[k * 8 + i].co for i in range(8)), Vector()) / 8
            cen_sk = mesh.matrix_world @ cen_sk
            diff = max(diff, (cen_fk - cen_sk).length)
        ev.to_mesh_clear()
        smoke[pname] = round(diff, 6); worst = max(worst, diff)
    rig_builder.rest(arm)
    report["pose_test_max_block_drift_m"] = round(worst, 6)
    report["pose_test"] = smoke
    # export armature + mesh
    os.makedirs(out_dir, exist_ok=True)
    fbx = os.path.join(out_dir, f"{name}.fbx")
    vl = sc.view_layers[0]
    for o in sc.objects: o.select_set(False)
    arm.select_set(True); mesh.select_set(True); vl.objects.active = arm
    with bpy.context.temp_override(scene=sc, view_layer=vl):
        bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, global_scale=1.0, axis_forward=export_cfg.get("forward_axis", "-Y"),
                                 axis_up=export_cfg.get("up_axis", "Z"), apply_unit_scale=True, apply_scale_options=export_cfg.get("apply_scale_options", "FBX_SCALE_ALL"),
                                 bake_space_transform=False, object_types={'ARMATURE', 'MESH'}, use_armature_deform_only=True, add_leaf_bones=False,
                                 primary_bone_axis='Y', secondary_bone_axis='X', mesh_smooth_type='FACE', bake_anim=False, path_mode='AUTO')
    report["fbx"] = fbx
    # re-import check
    tmp = bpy.data.scenes.new("CMG_RigCheck")
    before = set(bpy.data.objects)
    try:
        if bpy.context.window: bpy.context.window.scene = tmp
        with bpy.context.temp_override(scene=tmp, view_layer=tmp.view_layers[0]):
            bpy.ops.import_scene.fbx(filepath=fbx)
        new = [o for o in bpy.data.objects if o not in before]
        arms = [o for o in new if o.type == 'ARMATURE']; meshes = [o for o in new if o.type == 'MESH']
        report["reimport"] = {"armatures": len(arms), "meshes": len(meshes), "bones": len(arms[0].data.bones) if arms else 0,
                              "other_objects": [o.name for o in new if o.type not in ('ARMATURE', 'MESH')]}
        if meshes:
            m = meshes[0]
            bad = sum(1 for v in m.data.vertices if len(v.groups) != 1 or abs(v.groups[0].weight - 1.0) > 1e-4)
            report["reimport"]["vertices_not_rigid"] = bad
            lo = min((m.matrix_world @ v.co).z for v in m.data.vertices)
            report["reimport"]["min_z_m"] = round(lo, 5)
            dims = [round(x, 4) for x in m.dimensions]
            report["reimport"]["mesh_dimensions_m"] = dims
    finally:
        for o in [o for o in bpy.data.objects if o not in before]:
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.scenes.remove(tmp)
    errs = []
    if worst > 1e-4: errs.append(f"skinned pose test drift {worst:.5f} m")
    ri = report.get("reimport", {})
    if ri.get("armatures") != 1 or ri.get("meshes") != 1: errs.append(f"re-import found {ri}")
    if ri.get("bones") != len(res["pivots"]): errs.append("bone count changed on re-import")
    if ri.get("vertices_not_rigid"): errs.append(f"{ri['vertices_not_rigid']} vertices not 100 % on one bone")
    report["errors"] = errs
    blend = os.path.join(out_dir, f"{name}.blend")
    bpy.data.libraries.write(blend, {sc}, fake_user=True)
    report["blend"] = blend
    return report
