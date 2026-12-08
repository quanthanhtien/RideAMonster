"""Spec 6.0 sections 09 / 14 (pose): rest-pose grounding + animation smoke test.

Rest pose: lowest vertex at Z = 0, both feet on the ground (<= 0.04 H), fists not below the ground.
Smoke poses (Idle, Walk, Run, Jump, Attack, Roar) rotate pivots rigidly (forward kinematics over the pivot
tree, pure Python). Each pose must keep every part connected (one cluster) and must not push anything deeper
than 0.15 H into the ground. main.run_v6 applies the same poses to the real Blender empties and compares the
world matrices with this FK (hierarchy / rest-matrix check). No animation clips are created.
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "generator"))
import anatomy_math as am     # noqa: E402
import joint_connector        # noqa: E402

POSES = {
    "Idle": {"Pivot_Chest": [3, 0, 0], "Pivot_Head": [-5, 0, 0]},
    "Walk": {"Pivot_Shoulder_L": [18, 0, 0], "Pivot_Shoulder_R": [-18, 0, 0], "Pivot_Hip_L": [-18, 0, 0], "Pivot_Hip_R": [18, 0, 0],
             "Pivot_Knee_L": [12, 0, 0]},
    "Run": {"Pivot_Spine": [8, 0, 0], "Pivot_Shoulder_L": [30, 0, 0], "Pivot_Shoulder_R": [-30, 0, 0], "Pivot_Hip_L": [-28, 0, 0],
            "Pivot_Hip_R": [28, 0, 0], "Pivot_Knee_L": [22, 0, 0], "Pivot_Knee_R": [10, 0, 0], "_lift": 0.08},
    "Jump": {"Pivot_Hip_L": [-30, 0, 0], "Pivot_Hip_R": [-30, 0, 0], "Pivot_Knee_L": [35, 0, 0], "Pivot_Knee_R": [35, 0, 0],
             "Pivot_Shoulder_L": [-25, 0, 0], "Pivot_Shoulder_R": [-25, 0, 0], "_lift": 0.6},
    "Attack": {"Pivot_Chest": [-8, 0, 0], "Pivot_Shoulder_L": [-55, 0, 0], "Pivot_Elbow_L": [-25, 0, 0], "Pivot_Shoulder_R": [10, 0, 0], "_lift": 0.15},
    "Roar": {"Pivot_Chest": [-12, 0, 0], "Pivot_Head": [-18, 0, 0], "Pivot_Jaw": [25, 0, 0], "Pivot_Shoulder_L": [0, 25, 0],
             "Pivot_Shoulder_R": [0, -25, 0], "_lift": 0.1},
}


def pivot_worlds(pivots, pose, lift_m=0.0):
    """{pivot: world matrix} for a pose (Euler deg per pivot, rest rotation identity), root lifted by lift_m."""
    W = {"Monster_Root": am.translation([0, 0, lift_m])}
    pos = {p["name"]: p["position"] for p in pivots}
    pos["Monster_Root"] = [0, 0, 0]
    for p in pivots:
        local = am.from_rot(am.euler_deg(pose.get(p["name"], [0, 0, 0])), am.sub(p["position"], pos[p["parent"]]))
        W[p["name"]] = am.mul(W[p["parent"]], local)
    return W


def posed_parts(res, pose, lift_m=0.0):
    W = pivot_worlds(res["pivots"], pose, lift_m)
    rest = {p["name"]: am.translation(p["position"]) for p in res["pivots"]}
    return [dict(p, matrix=am.mul(W[p["owner"]], am.mul(am.inv_rigid(rest[p["owner"]]), p["matrix"]))) for p in res["parts"]]


def _zmin(ps):
    return min(c[2] for p in ps for c in am.corners(p["matrix"], p["dimensions"]))


POSES_BY_PLAN = {
    # four legs: swing legs bend at elbow / knee so the paw clears the ground; the body bobs a little
    "quadruped_dragon": {   # forearms point forward-down: the swing paw lifts with a NEGATIVE elbow bend; stance legs swing back only a little
        "Idle": {"Pivot_Chest": [3, 0, 0], "Pivot_Head": [-5, 0, 0], "Pivot_Tail": [5, 0, 0]},
        "Walk": {"Pivot_Shoulder_L": [-15, 0, 0], "Pivot_Elbow_L": [-25, 0, 0], "Pivot_Shoulder_R": [6, 0, 0], "Pivot_Hip_R": [-15, 0, 0],
                 "Pivot_Knee_R": [25, 0, 0], "Pivot_Hip_L": [6, 0, 0], "_lift": 0.05},
        "Run": {"Pivot_Spine": [6, 0, 0], "Pivot_Shoulder_L": [-25, 0, 0], "Pivot_Elbow_L": [-40, 0, 0], "Pivot_Shoulder_R": [8, 0, 0],
                "Pivot_Hip_R": [-25, 0, 0], "Pivot_Knee_R": [40, 0, 0], "Pivot_Hip_L": [8, 0, 0], "Pivot_Tail": [10, 0, 0], "_lift": 0.2},
        "Jump": {"Pivot_Shoulder_L": [-30, 0, 0], "Pivot_Shoulder_R": [-30, 0, 0], "Pivot_Elbow_L": [-35, 0, 0], "Pivot_Elbow_R": [-35, 0, 0],
                 "Pivot_Hip_L": [25, 0, 0], "Pivot_Hip_R": [25, 0, 0], "_lift": 0.6},
        "Attack": {"Pivot_Chest": [-10, 0, 0], "Pivot_Neck": [-10, 0, 0], "Pivot_Shoulder_L": [-45, 0, 0], "Pivot_Elbow_L": [-30, 0, 0], "_lift": 0.2},
        "Roar": {"Pivot_Chest": [-10, 0, 0], "Pivot_Neck": [-15, 0, 0], "Pivot_Head": [-15, 0, 0], "Pivot_Jaw": [25, 0, 0], "_lift": 0.05},
    },
}


def poses_for(res):
    """Default smoke poses + blueprint overrides (res['smoke_pose_overrides'], e.g. a root lift during Walk/Run for a
    knuckle-walker whose fists rest on the ground). Thresholds never change; overrides are reported."""
    base = POSES_BY_PLAN.get(str(res.get("body_plan") or ""), POSES)
    out = {k: dict(v) for k, v in base.items()}
    for name, ov in (res.get("smoke_pose_overrides") or {}).items():
        if name.startswith("_"): continue
        out.setdefault(name, {}).update(ov)
    return out


def check(res):
    parts, H = res["parts"], res["H_m"]
    items = []

    def item(name, ok, ev): items.append({"name": name, "ok": bool(ok), "evidence": ev})

    item("grounded (min Z = 0)", abs(_zmin(parts)) < 1e-3, round(_zmin(parts), 5))
    feet = [p for p in parts if p["role"] == "foot"]
    fz = {p["id"]: round(min(c[2] for c in am.corners(p["matrix"], p["dimensions"])) / H, 3) for p in feet}
    item("both feet on the ground (<= 0.04 H)", bool(feet) and all(v <= 0.04 for v in fz.values()), fz)
    fists = [p for p in parts if p["role"] in ("fist", "claw")]
    item("fists / claws not below the ground", all(min(c[2] for c in am.corners(p["matrix"], p["dimensions"])) >= -1e-4 for p in fists), "ok")
    smoke = {}
    if res["stage"] != "blockout":
        for name, pose in poses_for(res).items():
            ps = posed_parts(res, pose, pose.get("_lift", 0.0) * H)
            r = joint_connector.report(ps, H)
            z = _zmin(ps)
            smoke[name] = {"ok": len(r["clusters"]) == 1 and z >= -0.15 * H, "clusters": len(r["clusters"]), "detached": r["floating"][:6],
                           "min_z_H": round(z / H, 3)}
        item("animation smoke test (no detach, no deep ground penetration)", all(s["ok"] for s in smoke.values()), smoke)
    errors = [f"pose check failed: {i['name']} ({i['evidence']})" for i in items if not i["ok"]]
    return {"errors": errors, "warnings": [], "items": items, "smoke": smoke, "pose_overrides": res.get("smoke_pose_overrides") or {}, "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}
