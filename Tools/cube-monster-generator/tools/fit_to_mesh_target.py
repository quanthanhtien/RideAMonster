"""Fit a v6 blueprint by bounded coordinate descent to an exact 3D shape target (reference_manifest.mesh_target) OR,
without one, to the calibrated 2D reference-image masks (front / side / three-quarter) - the mode used to create new
monsters from a reference image only.

    python -I -X utf8 tools/fit_to_mesh_target.py <blueprint.json> [--sweeps 4] [--res 192] [--out fitted.json]

Objective: mean silhouette IoU over front, side, top and three_quarter, all rendered with the TARGET's metric
orthographic cameras (no alignment). Parameters: landmarks, primary block sizes, face cranium, antler nodes and
widths, tail. Each step changes ONE parameter by +-step (relative for sizes, absolute H for positions); a step is
kept only if the objective improves and the solver still accepts the blueprint. Steps halve after a sweep with no
gain. The fit log (every accepted change) is written next to the output; hard gates are NOT relaxed - run qa_v6
afterwards and fix connectivity / face rules by hand if a fitted change broke them.
"""
import copy
import json
import os
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [os.path.join(ROOT, "generator"), os.path.join(ROOT, "validation")]
import numpy as np            # noqa: E402
import anatomy_solver         # noqa: E402
import mesh_target as mt      # noqa: E402
import projection             # noqa: E402
import silhouette_validator as sv   # noqa: E402

VIEWS = ("front", "side", "top", "three_quarter")


def get(bp, path):
    cur = bp
    for k in path: cur = cur[k]
    return cur


def put(bp, path, val):
    cur = bp
    for k in path[:-1]: cur = cur[k]
    cur[path[-1]] = val


def parameters(bp):
    """[(path, index or None, kind 'pos'|'size', step)]"""
    P = []
    for name in ("head", "neck", "chest", "pelvis", "tail_base", "tail_tip"):          # jaw = hinge pivot, not shape
        for i in (1, 2): P.append((("landmarks", name), i, "pos", 0.12))
    for name in ("shoulder_L", "elbow_L", "wrist_L", "hip_L", "knee_L", "ankle_L"):
        for i in (0, 1, 2): P.append((("landmarks", name), i, "pos", 0.12))
    b = ("params", "blockout")
    for k, idxs in (("pelvis", (0, 1, 2)), ("chest", (0, 1, 2)), ("shoulder", (0, 1, 2)), ("fist", (0, 1, 2)), ("foot", (0, 1, 2))):
        for i in idxs: P.append((b + (k, "size"), i, "size", 0.1))
    for k in ("abdomen", "upper_arm", "thigh", "shin"):
        for f in ("width", "depth"): P.append((b + (k, f), None, "size", 0.1))
    for k in ("forearm_a", "forearm_b"):
        for f in ("width", "depth"): P.append((("params", "limbs", k, f), None, "size", 0.1))
    # the cranium is NOT fitted: growing it buries eyes / brow / mouth (the face is laid out on the cranium front)
    for n in bp["params"]["antlers"]["nodes"]:
        if n == bp["params"]["antlers"].get("root_node", "P0"): continue
        for i in (0, 1, 2): P.append((("params", "antlers", "nodes", n), i, "pos", 0.12))
    for i in range(len(bp["params"]["antlers"]["widths"])): P.append((("params", "antlers", "widths"), i, "size", 0.12))
    for i in range(len(bp["params"]["tail"]["segments"])):
        for f in ("width", "depth"): P.append((("params", "tail", "segments", i, f), None, "size", 0.12))
    return P


def prior_penalty(bp, res):
    """Style-lock body-plan priors (config/style_lock/style_lock.json): distance of the model's width/height and
    depth/height ratios outside the locked range (0 inside). Pulls ambiguous views (e.g. a compact illustrated side
    panel) towards the locked monster's proportions."""
    lock = json.load(open(os.path.join(ROOT, "config", "style_lock", "style_lock.json"), encoding="utf-8"))
    pri = lock.get("body_plan_priors", {}).get(bp.get("body_plan", ""))
    if not pri: return 0.0
    pts = np.array([c for p in res["parts"] for c in __import__("anatomy_math").corners(p["matrix"], p["dimensions"])])
    sx, sy, sz = pts.max(0) - pts.min(0)
    pen = 0.0
    for k, v in (("width_to_height", sx / sz), ("depth_to_height", sy / sz)):
        lo, hi = pri[k]
        pen += max(0.0, lo - v) + max(0.0, v - hi)
    return pen


class Objective2D:
    """Reference-image mode (no 3D sample): IoU against the calibrated 2D reference masks (front, side, three-quarter),
    with the agreed alignment (uniform scale by bbox height + bottom-centre). Used to create NEW monsters from an image."""
    def __init__(self, bp, res_px):
        import img_io
        cal, cdir = sv.load_calibration(ROOT, bp)
        if cal is None: raise SystemExit("blueprint has neither mesh_target nor a reference calibration")
        self.views = {}
        for view, panel in cal["panels"].items():
            mv = panel.get("model_view", view)
            ae = cal.get("camera_fit", {}).get(mv)
            cam_view = (ae["azimuth_deg"], ae["elevation_deg"]) if ae else mv
            ref = img_io.read(os.path.join(cdir, f"{view}_mask.png"))[..., 0] > 0.5
            self.views[view] = (cam_view, ref)
        self.res_px, self.n = res_px, 0

    def __call__(self, bp):
        self.n += 1
        try: res = anatomy_solver.solve(bp, "final")
        except Exception: return -1.0, {}   # noqa: BLE001
        out = {}
        for v, (cv, ref) in self.views.items():
            cam = projection.camera(res["parts"], cv, res=self.res_px, margin=1.2)
            m = projection.raycast(res["parts"], cam)[0] >= 0
            out[v] = sv.iou(m, ref)[0]
        pen = prior_penalty(bp, res)
        out["prior_penalty"] = round(pen, 4)
        return float(np.mean([x for k, x in out.items() if k != "prior_penalty"])) - 1.5 * pen, out


class Objective:
    def __init__(self, bp, res_px):
        T = mt.load(os.path.join(ROOT, bp["reference_manifest"]["mesh_target"]))
        self.cams = mt.cameras(T, res=res_px, views=sv.MESH_VIEWS, extra=sv.MESH_EXTRA)
        self.cams = {v: self.cams[v] for v in VIEWS}
        self.tm = {v: mt.raster(T, c)[0] >= 0 for v, c in self.cams.items()}
        self.n = 0

    def __call__(self, bp):
        self.n += 1
        try: res = anatomy_solver.solve(bp, "final")
        except Exception: return -1.0, {}   # noqa: BLE001
        out = {}
        for v, cam in self.cams.items():
            m = projection.raycast(res["parts"], cam)[0] >= 0
            out[v] = float((m & self.tm[v]).sum()) / max(1.0, float((m | self.tm[v]).sum()))
        return float(np.mean(list(out.values()))), out


def violations(bp):
    """Cheap hard-rule count (no rendering): proportion ranges, anatomy rules, antler graph rules, landmark order,
    feet on the ground. A fitting step may never increase it - the silhouette must not be bought with broken anatomy."""
    import anatomy_validator, antler_validator, landmark_validator, pose_validator
    try: res = anatomy_solver.solve(bp, "final")
    except Exception: return 10 ** 6   # noqa: BLE001
    rng = {k: v for k, v in bp.get("proportion_ranges", {}).items() if not k.startswith("_")}
    n = len(anatomy_validator.check(res, rng or None)["errors"])
    n += sum(1 for i in antler_validator.check(bp, res).get("items", []) if not i["ok"])
    n += len([e for e in landmark_validator.check(res)["errors"]])
    n += sum(1 for i in pose_validator.check(dict(res, stage="blockout"))["items"] if not i["ok"])
    n += face_violations(res)
    return n


def face_violations(res, px=128):
    """Eyes >= 60 % visible from the front and a visible mouth gap (low-res raster: only run on improving steps)."""
    import face_validator
    eyes = [p["id"] for p in res["parts"] if p["role"] == "eye"]
    if not eyes: return 0
    vis, buf, _ = face_validator._visible_fraction(res["parts"], eyes, "front", res=px)
    n = sum(1 for v in vis.values() if v < 0.6)
    mouth = [i for i, p in enumerate(res["parts"]) if p["role"] == "mouth"]
    if mouth and np.isin(buf, mouth).sum() < 0.002 * buf.size: n += 1
    return n


def fit(bp, sweeps=4, res_px=192, log=None):
    obj = Objective(bp, res_px) if bp.get("reference_manifest", {}).get("mesh_target") else Objective2D(bp, res_px)
    best, views = obj(bp)
    viol = violations(bp)
    t0 = time.time()
    print(f"start rule violations: {viol}", flush=True)
    print(f"start {best:.4f} {({k: round(v, 3) for k, v in views.items()})}", flush=True)
    P = parameters(bp)
    steps = {i: p[3] for i, p in enumerate(P)}
    seed_bp = copy.deepcopy(bp)
    POS_BOUND, SIZE_BOUND = 0.4, (0.75, 1.35)   # spec 6.0 "bounded": never drift far from the analysed seed
    log = log if log is not None else []
    for sw in range(sweeps):
        gained = False
        for i, (path, idx, kind, _) in enumerate(P):
            for sign in (1, -1):
                cand = copy.deepcopy(bp)
                old = get(cand, path)
                cur = old[idx] if idx is not None else old
                new = cur + sign * steps[i] if kind == "pos" else cur * (1 + sign * steps[i])
                if kind == "size" and new <= 0.02: continue
                s0 = get(seed_bp, path); s0 = s0[idx] if idx is not None else s0
                if kind == "pos" and abs(new - s0) > POS_BOUND: continue
                if kind == "size" and not (SIZE_BOUND[0] * s0 <= new <= SIZE_BOUND[1] * s0): continue
                if path[1] in ("shoulder_L", "elbow_L", "wrist_L", "hip_L", "knee_L", "ankle_L") and idx == 0 and new <= 0.05: continue
                val = list(old) if idx is not None else new
                if idx is not None: val[idx] = round(new, 4)
                else: val = round(new, 4)
                put(cand, path, val)
                if path == ("landmarks", "head") and "jaw" in cand["landmarks"]:   # the jaw hinge rides with the head
                    cand["landmarks"]["jaw"] = [cand["landmarks"]["jaw"][i] + (val[i] - old[i]) for i in range(3)]
                score, vv = obj(cand)
                if score > best + 1e-4 and (cv := violations(cand)) <= viol:
                    viol = cv
                    log.append({"sweep": sw, "param": "/".join(map(str, path)) + (f"[{idx}]" if idx is not None else ""), "old": round(cur, 4),
                                "new": round(new, 4), "score": round(score, 4)})
                    bp, best, views, gained = cand, score, vv, True
                    break
        print(f"sweep {sw}: violations {viol} {best:.4f} {({k: round(v, 3) for k, v in views.items()})} evals {obj.n} {time.time() - t0:.0f}s", flush=True)
        if not gained:
            steps = {k: v / 2 for k, v in steps.items()}
    return bp, best, views, log


if __name__ == "__main__":
    a = sys.argv[1:]
    src = a[0]
    sweeps = int(a[a.index("--sweeps") + 1]) if "--sweeps" in a else 4
    res_px = int(a[a.index("--res") + 1]) if "--res" in a else 192
    out = a[a.index("--out") + 1] if "--out" in a else src
    bp = json.load(open(src, encoding="utf-8"))
    log = []
    bp, best, views, log = fit(bp, sweeps, res_px, log)
    bp.setdefault("fit_history", []).append({"tool": "fit_to_mesh_target", "time": time.strftime("%Y-%m-%d %H:%M"), "objective": round(best, 4),
                                             "views": {k: round(v, 4) for k, v in views.items()}, "accepted_steps": len(log)})
    json.dump(bp, open(out, "w", encoding="utf-8"), indent=2)
    json.dump(log, open(os.path.splitext(out)[0] + "_fitlog.json", "w", encoding="utf-8"), indent=1)
    print("saved", out, "accepted steps", len(log))
