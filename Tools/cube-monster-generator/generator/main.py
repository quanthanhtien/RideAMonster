"""Cube Monster Generator - entry point (run inside Blender, e.g. through the Blender MCP).

    import sys; R = r"<repo>"; sys.path[:0] = [R + r"\\generator", R + r"\\validation"]
    import main; print(main.run(R + r"\\blueprints\\examples\\purple_antler_brute.json")["report_text"])

Pipeline: load -> validate blueprint -> build (scene CMG_<id>, grounded) -> technical validation
(cube-only, cube count, hierarchy, proportions) -> cameras + 3-point lights + framing check ->
render three_quarter / gameplay_view (turf) / front / side + contact sheet -> save output/working/<id>/vNN/ -> (if export=True or
auto_export_fbx and no errors) FBX export + export validation -> output/exports/<id>/ ->
reports/generation/<id>_vNN.{json,txt} (+ reports/validation/<id>_vNN.json).
Nothing is built if the blueprint has errors; nothing is exported if any check failed.
"""
import hashlib
import importlib
import json
import os
import re
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
for p in (HERE, os.path.join(ROOT, "validation")):
    if p not in sys.path: sys.path.insert(0, p)

import blueprint_loader, blueprint_validator   # noqa: E402

MODULES = ["geometry", "anatomy_math", "landmark_builder", "skeleton_builder", "face_generator", "antler_branch_generator", "limb_generator",
           "primary_mass_builder", "deformed_cube_builder", "anatomy_solver", "projection", "img_io", "joint_connector", "silhouette_optimizer",
           "anatomy_validator", "face_validator", "antler_validator", "connectivity_validator", "pose_validator", "silhouette_validator",
           "landmark_validator", "qa_v6",
           "blueprint_loader", "blueprint_validator", "material_builder", "cube_builder", "pivot_builder", "hierarchy_builder",
           "monster_builder", "camera_builder", "render_builder", "export_builder", "cube_only_validator", "cube_count_validator",
           "hierarchy_validator", "proportion_validator", "export_validator", "pipeline_v6"]


def _reload():
    """Pick up code edits without restarting Blender (dependency order)."""
    for name in MODULES:
        mod = sys.modules.get(name) or importlib.import_module(name)
        importlib.reload(mod)


def run_v6(blueprint_path, stage="final", version=None, render=True, export_candidate=True, revision_history=None):
    """Spec 6.0 stage run (see generator/pipeline_v6.py). Never approves; best status AWAITING_HUMAN_APPROVAL."""
    _reload()
    import pipeline_v6
    return pipeline_v6.run_v6(blueprint_path, stage, version, render, export_candidate, revision_history)


def approve_v6(monster_id, version, approved_by_user, note=""):
    """Call ONLY after the user explicitly approved this version (Golden Reference)."""
    import pipeline_v6
    return pipeline_v6.approve_v6(monster_id, version, approved_by_user, note)


def _next_version(monster_id):
    d = os.path.join(ROOT, "output", "working", monster_id)
    os.makedirs(d, exist_ok=True)
    nums = [int(m.group(1)) for n in os.listdir(d) if (m := re.match(r"v(\d+)$", n))]
    return f"v{(max(nums) + 1) if nums else 1:02d}"


def signature(root):
    """Hash of names, transforms, dimensions, materials and parents: equal for two builds = deterministic."""
    rows = []
    for o in sorted([root] + list(root.children_recursive), key=lambda o: o.name):
        mw = [round(x, 5) for row in o.matrix_world for x in row]
        dims = [round(x, 5) for x in o.get("cmg_dimensions", [])]
        mat = o.data.materials[0].name if o.type == 'MESH' and o.data.materials else ""
        rows.append((o.name, o.parent.name if o.parent else "", o.type, mw, dims, mat))
    return hashlib.sha1(json.dumps(rows).encode()).hexdigest()[:16]


def run(blueprint_path, version=None, render=True, save=True, export=None):
    _reload()
    import bpy
    import monster_builder, camera_builder, render_builder, export_builder, cube_builder
    import cube_only_validator, cube_count_validator, hierarchy_validator, proportion_validator, export_validator
    config = blueprint_loader.load_config()
    style = blueprint_loader.load_config("style_config.json")
    export_cfg = blueprint_loader.load_config("export_config.json")
    report = {"blueprint": os.path.relpath(blueprint_path, ROOT), "time": time.strftime("%Y-%m-%d %H:%M:%S"), "status": "FAILED"}

    raw = blueprint_loader.load_blueprint(blueprint_path)
    res = blueprint_validator.validate(raw, config)
    report["blueprint_validation"] = {"valid": res.ok, "format": f"v{res.version}", "errors": res.errors, "warnings": res.warnings, "cube_count": res.cube_count}
    monster_id = raw.get("id", "unknown")
    report["monster_id"] = monster_id; report["name"] = raw.get("name", monster_id)
    version = version or _next_version(monster_id)
    report["version"] = version
    if not res.ok:
        return _write_report(report)
    ex = res.expanded

    built = monster_builder.build(ex, style, config)
    sc, root = built["scene"], built["root"]
    report.update(scene=sc.name, root=root.name, grounding_offset_m=built["grounding"])
    checks = {}
    e, w, s = cube_only_validator.check(sc, root, cube_builder.registry(), ex["cube_count_max"]); checks["cube_only"] = {"errors": e, "warnings": w, **s}
    e, w, s = cube_count_validator.check(root, ex["cube_count_min"], ex["cube_count_target"], ex["cube_count_max"]); checks["cube_count"] = {"errors": e, "warnings": w, **s}
    req = config.get("v2_required_pivots", []) if ex["_v2"] else [p["name"] for p in ex["pivots"] if p["category"] in ("head", "body")]
    name_of = (lambda n: n) if ex["_v2"] else (lambda n: f"{built['prefix']}_{n}")
    e, w, s = hierarchy_validator.check(root, built["collection"], req, name_of); checks["hierarchy"] = {"errors": e, "warnings": w, **s}
    if ex["_v2"]:
        e, w, s = monster_builder.joint_check(root, config.get("joint_min_overlap_ratio", 0.0), config.get("accent_roles", ["stud", "surface_plate"]))
        checks["joints"] = {"errors": e, "warnings": w, **s}
    pivots = {p["name"]: built["objects"][p["name"]] for p in ex["pivots"]}
    e, w, s = proportion_validator.check(root, pivots, raw.get("body_plan", "")); checks["proportion"] = {"errors": e, "warnings": w, **s}

    cams, frame = camera_builder.build_cameras(sc, root, built["helpers"], style, monster_id)
    views = style.get("render", {}).get("render_views", ["three_quarter", "gameplay_view", "front", "side"])
    framing = camera_builder.check_framing(sc, cams, root, style.get("render", {}).get("clip_safe_margin", 0.02))
    clipped = [v for v in views if not framing[v]["ok"]]
    checks["framing"] = {"errors": [f"Monster is clipped in views: {clipped}"] if clipped else [], "warnings": [],
                         "monster_size_m": frame["size"], "views": {v: framing[v] for v in views}}
    report["checks"] = checks
    report["signature"] = signature(root)
    errors = [f"{k}: {x}" for k, c in checks.items() for x in c["errors"]]

    blend = None
    if save:
        d = os.path.join(ROOT, "output", "working", monster_id, version); os.makedirs(d, exist_ok=True)
        blend = os.path.join(d, f"{monster_id}.blend")
        bpy.data.libraries.write(blend, {sc}, fake_user=True)
        with open(os.path.join(d, "blueprint.json"), "w", encoding="utf-8") as f: json.dump(raw, f, indent=2)
        report["blend"] = os.path.relpath(blend, ROOT)
    paths = {}
    if render and config.get("create_preview", True) and not clipped:
        out = os.path.join(ROOT, "output", "previews", monster_id, version)
        paths = render_builder.render_views(sc, cams, out, style, views, frame.get("grounds"))
        report["render_engine"] = paths.pop("_engine", None)
        turf = paths.pop("_turf", {})
        bad_turf = [v for v, ok in turf.items() if not ok]
        checks["framing"]["turf_views"] = turf
        if bad_turf: checks["framing"]["errors"].append(f"Gameplay turf missing in views: {bad_turf}"); errors.append(f"framing: turf missing in {bad_turf}")
        if config.get("create_contact_sheet", True):
            paths["contact_sheet"] = render_builder.contact_sheet(paths, os.path.join(out, "contact_sheet.png"), raw.get("name", monster_id),
                                                                  style.get("render", {}).get("contact_sheet_columns", 2), style.get("preview", {}).get("background", "#A8C8F0"))
        report["previews"] = {k: os.path.relpath(v, ROOT) for k, v in paths.items()}

    do_export = config.get("auto_export_fbx", False) if export is None else export
    if do_export and not errors and config.get("require_visual_qa", False):
        report["export_skipped"] = "awaiting visual QA: review the contact sheet, then main.approve(blueprint, version, scores)"
        report["visual_qa"] = "PENDING"
        do_export = False
    if do_export and not errors:
        out_dir = os.path.join(ROOT, "output", "exports", monster_id)
        files = export_builder.export(sc, root, out_dir, raw.get("name", monster_id), export_cfg, blend, raw, paths.get("contact_sheet"))
        e, w, s = export_validator.check(files["fbx"], root)
        checks["export"] = {"errors": e, "warnings": w, **s}
        errors += [f"export: {x}" for x in e]
        report["exports"] = {k: os.path.relpath(v, ROOT) for k, v in files.items()}
        vr = os.path.join(out_dir, "validation_report.json")
        with open(vr, "w", encoding="utf-8") as f: json.dump({"monster_id": monster_id, "version": version, "checks": checks}, f, indent=2)
        report["exports"]["validation_report"] = os.path.relpath(vr, ROOT)
    elif do_export:
        report["export_skipped"] = "technical validation failed"
    report["errors"] = errors
    report["status"] = "SUCCESS" if not errors else "FAILED"
    vdir = os.path.join(ROOT, "reports", "validation"); os.makedirs(vdir, exist_ok=True)
    with open(os.path.join(vdir, f"{monster_id}_{version}.json"), "w", encoding="utf-8") as f: json.dump(checks, f, indent=2)
    return _write_report(report)


def approve(blueprint_path, version, scores, notes=None):
    """Spec 5.0 visual QA gate. scores = {"face": 0-100, "silhouette": .., "spacing": .., "map": ..} judged by
    comparing output/previews/<id>/<version>/contact_sheet.png with references/style_reference.png.
    Weighted score >= visual_qa_threshold -> APPROVED and the FBX export runs on the scene built for that
    version (the build signature must still match); otherwise NEEDS_REVISION with the notes saved."""
    _reload()
    import bpy
    import export_builder, export_validator
    config = blueprint_loader.load_config()
    export_cfg = blueprint_loader.load_config("export_config.json")
    raw = blueprint_loader.load_blueprint(blueprint_path)
    mid = raw["id"]
    base = os.path.join(ROOT, "reports", "generation", f"{mid}_{version}")
    with open(base + ".json", encoding="utf-8") as f: report = json.load(f)
    weights = config.get("visual_qa_weights", {"face": 35, "silhouette": 30, "spacing": 20, "map": 15})
    total = round(sum(scores.get(k, 0) * w for k, w in weights.items()) / sum(weights.values()), 1)
    status = "APPROVED" if total >= config.get("visual_qa_threshold", 90) else "NEEDS_REVISION"
    qa = {"monster_id": mid, "version": version, "scores": scores, "weights": weights, "total": total, "status": status, "notes": notes or [],
          "contact_sheet": report.get("previews", {}).get("contact_sheet"), "reference": raw.get("reference", "references/style_reference.png")}
    with open(base + "_qa.json", "w", encoding="utf-8") as f: json.dump(qa, f, indent=2)
    report.update(visual_qa=status, visual_qa_score=total)
    if status == "APPROVED" and report.get("status") == "SUCCESS":
        sc = bpy.data.scenes.get(report["scene"])
        root = bpy.data.objects.get(report["root"])
        if sc is None or root is None or signature(root) != report.get("signature"):
            report["export_skipped"] = "scene no longer matches this version; rebuild it with main.run(..., version=...) first"
        else:
            out_dir = os.path.join(ROOT, "output", "exports", mid)
            blend = os.path.join(ROOT, report["blend"]) if report.get("blend") else None
            sheet = os.path.join(ROOT, report["previews"]["contact_sheet"]) if report.get("previews") else None
            files = export_builder.export(sc, root, out_dir, raw.get("name", mid), export_cfg, blend, raw, sheet)
            e, w, s = export_validator.check(files["fbx"], root)
            report.setdefault("checks", {})["export"] = {"errors": e, "warnings": w, **s}
            report["exports"] = {k: os.path.relpath(v, ROOT) for k, v in files.items()}
            with open(os.path.join(out_dir, "visual_qa.json"), "w", encoding="utf-8") as f: json.dump(qa, f, indent=2)
            vr = os.path.join(out_dir, "validation_report.json")
            with open(vr, "w", encoding="utf-8") as f: json.dump({"monster_id": mid, "version": version, "checks": report["checks"], "visual_qa": qa}, f, indent=2)
            report["exports"]["validation_report"] = os.path.relpath(vr, ROOT)
            report.pop("export_skipped", None)
            if e: report["status"] = "FAILED"; report.setdefault("errors", []).extend(f"export: {x}" for x in e)
    elif status != "APPROVED":
        report["export_skipped"] = "visual QA below threshold (NEEDS_REVISION)"
    return _write_report(report)


def _write_report(report):
    d = os.path.join(ROOT, "reports", "generation"); os.makedirs(d, exist_ok=True)
    base = os.path.join(d, f"{report.get('monster_id', 'unknown')}_{report.get('version', 'v00')}")
    with open(base + ".json", "w", encoding="utf-8") as f: json.dump(report, f, indent=2)
    bv = report.get("blueprint_validation", {})
    L = ["Monster Generation Report", "", f"Monster ID: {report.get('monster_id')}", f"Version: {report.get('version')}",
         f"Status: {report['status']}", "", "Blueprint:", f"- Valid: {'YES' if bv.get('valid') else 'NO'} ({bv.get('format')})", "- Geometry Mode: Cube Only"]
    L += [f"  ERROR: {e}" for e in bv.get("errors", [])] + [f"  WARNING: {w}" for w in bv.get("warnings", [])]
    ch = report.get("checks", {})
    if ch:
        cc = ch.get("cube_count", {})
        L += ["", "Geometry:", f"- Cube Count: {cc.get('cubes')} (min {cc.get('min')}, target {cc.get('target')}, max {cc.get('max')})",
              f"- Cube-only: {'PASS' if not ch['cube_only']['errors'] else 'FAIL'}", f"- Grounding offset applied: {report.get('grounding_offset_m')} m"]
        jt = ch.get("joints")
        if jt: L += [f"- Connectivity (structural cubes all touch the body): {'PASS' if not jt['errors'] else 'FAIL'}"]
        L += ["", "Hierarchy:", f"- Root: {ch['hierarchy'].get('root')}", f"- Pivots: {len(ch['hierarchy'].get('pivots', []))}",
              f"- Result: {'PASS' if not ch['hierarchy']['errors'] else 'FAIL'}"]
        pr = ch.get("proportion", {})
        L += ["", "Proportions / stance:", f"- {'PASS' if not pr.get('errors') else 'FAIL'}" + (f" ({len(pr.get('warnings', []))} notes)" if pr.get("warnings") else "")]
        L += [f"  NOTE: {w}" for w in pr.get("warnings", [])]
        fr = ch.get("framing", {})
        if fr: L += ["", "Views:"] + [f"- {v}: {'PASS' if f['ok'] else 'CLIPPED'}" for v, f in fr.get("views", {}).items()]
        if "export" in ch:
            ex = ch["export"]
            L += ["", "Export:", f"- FBX: {'SUCCESS' if not ex['errors'] else 'FAIL'} ({ex.get('size_kb')} KB, {ex.get('meshes')} meshes, drift {ex.get('max_position_drift_m')} m)"]
    if report.get("visual_qa"):
        L += ["", f"Visual QA: {report['visual_qa']}" + (f" ({report.get('visual_qa_score')}%)" if report.get("visual_qa_score") is not None else "")]
    if report.get("export_skipped"): L += [f"Export: skipped ({report['export_skipped']})"]
    for e in report.get("errors", []): L.append(f"ERROR: {e}")
    if report.get("render_engine"): L += ["", f"Render engine: {report['render_engine']}"]
    if report.get("signature"): L += [f"Build signature: {report['signature']}"]
    if report.get("exports"): L += ["Output: " + os.path.dirname(report["exports"]["fbx"])]
    elif report.get("previews"): L += ["Previews: " + os.path.dirname(report["previews"].get("contact_sheet", ""))]
    text = "\n".join(L)
    with open(base + ".txt", "w", encoding="utf-8") as f: f.write(text + "\n")
    report["report_text"] = text
    return report
