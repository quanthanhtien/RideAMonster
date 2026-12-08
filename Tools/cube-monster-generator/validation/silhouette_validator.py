"""Spec 6.0 sections 13-14: silhouette IoU against the calibrated character reference + landmark NME.

Alignment (agreed in calibration.json): translation + uniform scale only. Both masks are reduced to their
bounding boxes; the reference is scaled so its bbox HEIGHT equals the model's and placed bottom-centre on
the model's bbox (feet on the same line). No affine stretch. IoU = |A and B| / |A or B| per view, same
projection only (orthographic model view vs the matching reference panel). The reference sheet is an
illustration: calibration status is carried into the result ("approximate" -> the IoU is indicative, its
confidence is the panel's confidence). Missing reference / calibration -> UNCALIBRATED, no IoU reported.

Landmark NME = mean(|model landmark - reference landmark|) / H_projected, using the same alignment; the
reference landmarks are hand annotations in calibration.json (annotator + verified flag are reported).
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "generator"))
import img_io       # noqa: E402
import projection   # noqa: E402
import silhouette_metrics as sm   # noqa: E402

GATED_VIEWS = ("front", "side")   # spec 14 gate; the three-quarter match is reported (perspective illustration, fitted ortho camera)


def bbox(mask):
    ys, xs = np.nonzero(mask)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def align(ref, model_shape, model_bb):
    """Resample the reference mask into the model canvas (nearest), height-matched, bottom-centre aligned.
    Returns (aligned ref mask, (scale model px per ref px, ref bottom-centre, model bottom-centre))."""
    rx0, ry0, rx1, ry1 = bbox(ref)
    mx0, my0, mx1, my1 = model_bb
    s = (my1 - my0) / float(ry1 - ry0)
    rc, mc = ((rx0 + rx1) / 2.0, ry1), ((mx0 + mx1) / 2.0, my1)
    H, W = model_shape
    yy, xx = np.mgrid[0:H, 0:W]
    sx = np.round((xx + 0.5 - mc[0]) / s + rc[0] - 0.5).astype(int)
    sy = np.round((yy + 0.5 - mc[1]) / s + rc[1] - 0.5).astype(int)
    ok = (sx >= 0) & (sx < ref.shape[1]) & (sy >= 0) & (sy < ref.shape[0])
    out = np.zeros(model_shape, bool)
    out[ok] = ref[sy[ok], sx[ok]]
    return out, (s, rc, mc)


def iou(model, ref):
    a, (s, rc, mc) = align(ref, model.shape, bbox(model))
    inter, union = np.logical_and(model, a).sum(), np.logical_or(model, a).sum()
    return float(inter) / float(union) if union else 0.0, a, (s, rc, mc)


def overlay(model, ref_aligned):
    """white = both, magenta = model only, cyan = reference only, dark = neither."""
    img = np.zeros(model.shape + (3,), np.float32) + 0.08
    img[model & ref_aligned] = 1.0
    img[model & ~ref_aligned] = (1.0, 0.2, 0.8)
    img[~model & ref_aligned] = (0.1, 0.85, 1.0)
    return img


def load_calibration(root, bp):
    rel = bp.get("reference_manifest", {}).get("calibration")
    if not rel or not os.path.exists(os.path.join(root, rel)): return None, None
    path = os.path.join(root, rel)
    return json.load(open(path, encoding="utf-8")), os.path.dirname(path)


def check(root, bp, masks, cams, res, out_dir=None, id_buffers=None):
    """masks: {view: bool HxW model mask} (Blender render or raster), cams: {view: projection camera dict}."""
    cal, cdir = load_calibration(root, bp)
    if cal is None:
        return {"status": "UNCALIBRATED", "errors": ["no character reference calibration: IoU not reported"], "views": {}, "score": None}
    views, errors, warnings = {}, [], []
    for view, panel in cal.get("panels", {}).items():
        mv = panel.get("model_view", view)
        mpath = os.path.join(cdir, f"{view}_mask.png")
        if mv not in masks or not os.path.exists(mpath):
            warnings.append(f"{view}: no model mask or reference mask"); continue
        ref = img_io.read(mpath)[..., 0] > 0.5
        model = masks[mv]
        v, aligned, (s, rc, mc) = iou(model, ref)
        rec = {"iou": round(v, 4), "pass_0_80": v >= 0.80, "target_0_85": v >= 0.85, "confidence": panel.get("confidence"),
               "scale_model_px_per_ref_px": round(s, 4), "alignment": "uniform scale by bbox height + bottom-centre translation"}
        lms = cal.get("landmarks_2d", {}).get(view)
        if lms and mv in cams:
            cam = cams[mv]
            Hpx_model = res["H_m"] / cam["ortho_scale"] * cam["res"]
            d = []
            for name, (rx, ry) in lms.get("points", {}).items():
                if name not in res["landmarks"]: continue
                px, py = projection.project_point(cam, res["landmarks"][name])
                gx, gy = (rx + 0.5 - rc[0]) * s + mc[0] - 0.5, (ry + 0.5 - rc[1]) * s + mc[1] - 0.5   # reference -> model pixels
                d.append((name, float(np.hypot(px - gx, py - gy)) / Hpx_model))
            if d:
                rec["nme"] = round(float(np.mean([x for _, x in d])), 4)
                rec["nme_pass_0_08"] = rec["nme"] <= 0.08
                rec["landmark_errors_H"] = {n: round(x, 3) for n, x in d}
                rec["landmark_annotation"] = {"annotator": lms.get("annotator"), "verified_by_human": lms.get("verified_by_human", False)}
        Hpx = res["H_m"] / cams[mv]["ortho_scale"] * cams[mv]["res"] if mv in cams else 1.0
        ids = (id_buffers or {}).get(mv)
        names = [p["id"] for p in res["parts"]]
        rec["comparison"] = sm.compare(model, aligned, ids if ids is not None and ids.shape == model.shape else None, names, Hpx)
        rec["gated"] = view in GATED_VIEWS
        if out_dir:
            p = os.path.join(out_dir, f"overlay_{view}.png"); img_io.write(p, overlay(model, aligned)); rec["overlay"] = p
            r_bw, m_bw, diff = sm.silhouette_images(model, aligned)
            for tag, img in (("reference", r_bw), ("model", m_bw), ("diff", diff)):
                q = os.path.join(out_dir, f"silhouette_{view}_{tag}.png"); img_io.write(q, img); rec[f"silhouette_{tag}"] = q
        views[view] = rec
    if not views: errors.append("no comparable views")
    gated = {k: v for k, v in views.items() if v.get("gated")}
    ious = [v["iou"] for v in gated.values()]
    mean = float(np.mean(ious)) if ious else 0.0
    score = round(100 * max(0.0, min(1.0, (mean - 0.55) / (0.85 - 0.55))), 1)
    if ious and min(ious) < 0.80: errors.append(f"silhouette IoU below 0.80 in {[k for k, v in gated.items() if v['iou'] < 0.80]}")
    if out_dir and views: write_mismatch_report(views, os.path.join(out_dir, "mismatch_report.md"))
    return {"status": cal.get("status", "approximate"), "errors": errors, "warnings": warnings, "views": views, "mean_iou": round(mean, 4), "score": score}


def write_mismatch_report(views, path):
    """Human-readable mismatch report: per view IoU, bbox ratio, feature deltas (H), worst height bands and the
    largest mismatched regions with the model parts responsible for them."""
    L = ["# Silhouette mismatch report", "", "Red = model only (too much), blue = reference only (missing). Bands are fractions of the",
         "monster height from the ground; deltas are in head widths H (model minus reference).", ""]
    for v, r in views.items():
        c = r.get("comparison", {})
        L += [f"## {v}  IoU {r['iou']}{'' if r.get('gated') else ' (reported, not gated)'}  confidence {r.get('confidence')}", "",
              f"- width/height ratio: model {c.get('bbox_ratio', {}).get('model')} vs reference {c.get('bbox_ratio', {}).get('reference')}"]
        if "nme" in r: L.append(f"- landmark NME {r['nme']} H (annotations not human-verified)")
        L += ["", "| feature | model H | reference H | delta |", "|---|---|---|---|"]
        for k, f in c.get("features", {}).items(): L.append(f"| {k} | {f['model']} | {f['reference']} | {f['delta']:+} |")
        worst = sorted(c.get("bands", []), key=lambda b: -abs(b["width_delta_H"]))[:4]
        L += ["", "Worst height bands:"] + [f"- {b['band'][0]:.2f}-{b['band'][1]:.2f}: width {b['width_delta_H']:+} H (left edge {b['left_edge_delta_H']:+}, right edge {b['right_edge_delta_H']:+})" for b in worst]
        L += ["", "Largest mismatched regions:"]
        for m in c.get("largest_mismatches", [])[:6]:
            L.append(f"- {m['zone']}: {m['action']} (model-only {m['model_only_px']} px, reference-only {m['reference_only_px']} px) -> parts {', '.join(m['responsible_parts']) or '-'}")
        L.append("")
    with open(path, "w", encoding="utf-8") as f: f.write("\n".join(L) + "\n")
    return path


MESH_VIEWS = ("front", "side", "back", "top")
MESH_EXTRA = {"three_quarter": (35.0, 18.0)}
MESH_GATED = ("front", "side", "top")


def check_mesh_target(root, bp, res, out_dir=None, res_px=512):
    """Exact comparison against a 3D shape target (reference_manifest.mesh_target, see generator/mesh_target.py):
    the cube model is ray-cast with the SAME orthographic cameras as the target (framed on the target), so the
    IoU needs no alignment and every delta is in metres / head widths. Front, side and top are gated (>= 0.80)."""
    import mesh_target as mt
    path = os.path.join(root, bp["reference_manifest"]["mesh_target"])
    T = mt.load(path)
    cams = mt.cameras(T, res=res_px, views=MESH_VIEWS, extra=MESH_EXTRA)
    names = [p["id"] for p in res["parts"]]
    views, errors = {}, []
    cache = os.path.splitext(path)[0] + f"_masks_{res_px}.npz"
    tm = dict(np.load(cache)) if os.path.exists(cache) and os.path.getmtime(cache) > os.path.getmtime(path) else {}
    for v, cam in cams.items():
        if v not in tm:
            ids_t, _ = mt.raster(T, cam); tm[v] = ids_t >= 0
        target = tm[v]
        ids, _ = projection.raycast(res["parts"], cam)
        model = ids >= 0
        Hpx = res["H_m"] / cam["ortho_scale"] * cam["res"]
        inter, union = (model & target).sum(), (model | target).sum()
        rec = {"iou": round(float(inter) / max(1.0, float(union)), 4), "gated": v in MESH_GATED, "confidence": 1.0,
               "alignment": "none (same metric orthographic camera as the 3D target)",
               "comparison": sm.compare(model, target, ids, names, Hpx)}
        if out_dir:
            r_bw, m_bw, diff = sm.silhouette_images(model, target)
            for tag, img in (("reference", r_bw), ("model", m_bw), ("diff", diff)):
                q = os.path.join(out_dir, f"silhouette_{v}_{tag}.png"); img_io.write(q, img); rec[f"silhouette_{tag}"] = q
        views[v] = rec
    np.savez(cache, **tm)
    gated = [r["iou"] for r in views.values() if r["gated"]]
    mean = float(np.mean(gated))
    if min(gated) < 0.80: errors.append(f"silhouette IoU below 0.80 in {[k for k, r in views.items() if r['gated'] and r['iou'] < 0.80]}")
    if out_dir: write_mismatch_report(views, os.path.join(out_dir, "mismatch_report.md"))
    return {"status": "exact_3d_target", "errors": errors, "warnings": [], "views": views, "mean_iou": round(mean, 4),
            "score": round(100 * max(0.0, min(1.0, (mean - 0.55) / (0.85 - 0.55))), 1), "cameras": cams}
