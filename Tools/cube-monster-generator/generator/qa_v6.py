"""Spec 6.0 section 14: quantitative QA + hard gates for one stage (pure Python; Blender optional).

evaluate(bp, stage, root, masks=None, out_dir=None) solves the blueprint, runs every validator and returns
the stage report. Silhouettes come from `masks` (Blender ortho mask renders, preferred) or, offline, from the
exact orthographic raster of the resolved boxes (generator/projection.py, same camera definition).

Weights: silhouette 25, anatomy 20, face 20, antler 15, geometry 10, color 5, pose 5. The total is an internal
quality rubric, NOT a probability of matching the picture, and it only counts once every hard gate passed
and the reference calibration exists. The final status is never APPROVED: at best AWAITING_HUMAN_APPROVAL.
"""
import colorsys
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
for p in (HERE, os.path.join(ROOT, "validation")):
    if p not in sys.path: sys.path.insert(0, p)

import anatomy_solver                                                           # noqa: E402
import projection                                                               # noqa: E402
import img_io                                                                   # noqa: E402
import anatomy_validator, face_validator, antler_validator, connectivity_validator, pose_validator, silhouette_validator, landmark_validator  # noqa: E402,E401

WEIGHTS = {"silhouette": 25, "anatomy": 20, "face": 20, "antler": 15, "geometry": 10, "color": 5, "pose": 5}
ORTHO_VIEWS = ("front", "side", "back", "top")


def extra_views(bp, root=ROOT):
    """Frozen reference-matching cameras from calibration.json camera_fit, e.g. three_quarter_ref -> (az, el)."""
    cal, _ = silhouette_validator.load_calibration(root, bp)
    return {k: (c["azimuth_deg"], c["elevation_deg"]) for k, c in (cal or {}).get("camera_fit", {}).items()}


def ortho_cameras(res, res_px=512, margin=1.2, extra=None):
    """Shared ortho camera definitions (also used to place the Blender ortho cameras): 8-12 % padding.
    extra: {name: (azimuth, elevation)} frozen reference cameras (orthographic)."""
    cams = {v: projection.camera(res["parts"], v, res=res_px, margin=margin) for v in ORTHO_VIEWS}
    for name, ae in (extra or {}).items():
        cams[name] = projection.camera(res["parts"], tuple(ae), res=res_px, margin=margin)
        cams[name]["view"] = name
    return cams


def raster_masks(res, cams, out_dir=None, id_buffers=None):
    masks = {}
    cols = projection.role_colors(len(res["parts"]))
    for v, cam in cams.items():
        ids, _ = projection.raycast(res["parts"], cam)
        masks[v] = ids >= 0
        if id_buffers is not None: id_buffers[v] = ids
        if out_dir:
            img = cols[ids.clip(0)]; img[ids < 0] = 20
            img_io.write(os.path.join(out_dir, f"roleid_{v}.png"), img)
    return masks


def color_check(bp, res, hero_rgba=None):
    pal, items = bp.get("palette", {}), []

    def item(n, ok, ev): items.append({"name": n, "ok": bool(ok), "evidence": ev})

    used = {p["material"] for p in res["parts"]}
    item("every material is a palette key", used <= set(pal), sorted(used - set(pal)) or sorted(used))
    em = bp.get("emission", {})
    item("emission <= 0.2 (no blown glow)", all(v <= 0.2 for v in em.values()), em)
    sat = []
    for k in ("base", "cyan", "yellow"):
        if k in pal:
            r, g, b = (int(pal[k][i:i + 2], 16) / 255 for i in (1, 3, 5)); sat.append(colorsys.rgb_to_hsv(r, g, b)[1])
    item("saturated daylight palette", sat and min(sat) >= 0.6, [round(s, 2) for s in sat])
    if hero_rgba is not None:
        a = hero_rgba[..., :3]
        blown = float(((a > 0.985).all(-1)).mean())
        item("no blown highlights in the hero render (< 0.5 % pure white)", blown < 0.005, round(blown, 5))
    return {"items": items, "errors": [f"color check failed: {i['name']} ({i['evidence']})" for i in items if not i["ok"]],
            "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}


def evaluate(bp, stage, root=ROOT, masks=None, out_dir=None, hero_rgba=None, res=None):
    res = res or anatomy_solver.solve(bp, stage)
    if out_dir: os.makedirs(out_dir, exist_ok=True)
    budget = dict(bp.get("budget", {"min": 45, "max": 115}))
    if stage == "blockout": budget = {"min": 18, "max": 30}
    cams = ortho_cameras(res, extra=extra_views(bp, root))
    ids = {}
    raster = raster_masks(res, cams, out_dir, ids)
    masks = dict(raster, **(masks or {}))          # Blender mask renders win where they exist
    cal_ranges = {k: v for k, v in bp.get("proportion_ranges", {}).items() if not k.startswith("_")}
    v = {}
    v["anatomy"] = anatomy_validator.check(res, cal_ranges or None)
    v["connectivity"] = connectivity_validator.check(res, budget)
    v["pose"] = pose_validator.check(res)
    v["antler"] = antler_validator.check(bp, res, v["connectivity"])
    v["face"] = face_validator.check(res) if stage != "blockout" else {"errors": [], "items": [], "score": None, "skipped": "blockout stage"}
    if bp.get("reference_manifest", {}).get("mesh_target"):       # exact 3D target wins over 2D calibration
        v["silhouette"] = silhouette_validator.check_mesh_target(root, bp, res, out_dir)
    else:
        v["silhouette"] = silhouette_validator.check(root, bp, masks, cams, res, out_dir, ids)
    v["landmark"] = landmark_validator.check(res, v["silhouette"])
    v["color"] = color_check(bp, res, hero_rgba)

    an = v["anatomy"]
    props = list(an["proportions"].values())
    a_score = 100 * (0.5 * sum(p["ok"] for p in props) / max(1, len(props)) + 0.25 * sum(r["ok"] for r in an["rules"]) / max(1, len(an["rules"])))
    nmes = [x["nme"] for x in v["landmark"]["nme"].values()]
    if nmes:
        nme = sum(nmes) / len(nmes)
        a_score += 25 * max(0.0, min(1.0, 1 - (nme - 0.08) / 0.08))
    else:
        a_score = a_score / 0.75
    scores = {"silhouette": v["silhouette"].get("score"), "anatomy": round(a_score, 1), "face": v["face"].get("score"),
              "antler": v["antler"].get("score"), "geometry": v["connectivity"]["score"], "color": v["color"]["score"], "pose": v["pose"]["score"]}
    present = {k: s for k, s in scores.items() if s is not None}
    total = round(sum(present[k] * WEIGHTS[k] for k in present) / sum(WEIGHTS[k] for k in present), 1)

    hard = []
    if v["silhouette"]["status"] == "UNCALIBRATED": hard.append("reference calibration missing")  # mesh targets report exact_3d_target
    hard += v["connectivity"]["errors"] + v["pose"]["errors"] + v["antler"]["errors"]
    hard += [e for e in v["landmark"]["errors"] if "NME" not in e]
    hard += [e for e in v["face"]["errors"] if "roles present" in e or "eyes visible front" in e]
    hard += [e for e in an["errors"] if e.startswith(("antler_span ", "head_height ")) or "rule failed" in e]
    stage_fail = [e for e in an["errors"] if e not in hard] + v["face"]["errors"] + v["silhouette"]["errors"] + v["color"]["errors"] \
        + [e for e in v["landmark"]["errors"] if "NME" in e]
    stage_fail = [e for e in stage_fail if e not in hard]
    if hard or stage_fail: status = "NEEDS_REVISION"
    elif total < 90: status = "NEEDS_REVISION"
    else: status = "BLOCKOUT_READY_FOR_USER_LOCK" if stage == "blockout" else "AWAITING_HUMAN_APPROVAL"
    return {"stage": stage, "status": status, "total": total, "scores": scores, "weights": WEIGHTS, "hard_failures": hard,
            "stage_failures": stage_fail, "hard_pass": not hard, "stage_pass": not stage_fail, "validators": v, "cameras": cams,
            "cube_count": res["cube_count"], "tri_count": res["tri_count"], "calibration": v["silhouette"]["status"],
            "approval_status": "NOT_APPROVED"}, res
