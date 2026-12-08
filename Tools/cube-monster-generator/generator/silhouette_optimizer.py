"""Spec 6.0 section 15: bounded revision patches.

propose_bounded_patch(report, blueprint) changes at most `max_groups` (1-2) landmark / parameter groups per
iteration, each by at most `max_step` (10 %) towards the middle of its target range, and returns
(new_blueprint, diff). It never touches thresholds, cameras or the reference. Metrics without a known
parameter mapping are left for a human / agent decision (returned in diff["unmapped"]).
"""
import copy

# metric -> list of (path into the blueprint, component index or None for the whole vector / scalar)
MAP = {
    "chest_width": [("params.blockout.chest.size", 0)],
    "waist_width": [("params.blockout.abdomen.width", None)],
    "upper_arm_width": [("params.blockout.upper_arm.width", None)],
    "forearm_width": [("params.limbs.forearm_a.width", None), ("params.limbs.forearm_b.width", None), ("params.blockout.forearm.width", None)],
    "arm_span": [("landmarks.wrist_L", 0), ("landmarks.elbow_L", 0)],
    "antler_span": [("params.antlers.nodes.P3", 0), ("params.antlers.nodes.P4", 0), ("params.antlers.nodes.P2", 0)],
    "height_no_antler": [("landmarks.head", 2), ("landmarks.neck", 2), ("landmarks.jaw", 2)],
    "visible_legs": [("landmarks.pelvis", 2), ("landmarks.hip_L", 2)],
}


def _get(bp, path):
    cur = bp
    for k in path.split("."): cur = cur[k]
    return cur


def _set(bp, path, value):
    keys = path.split("."); cur = bp
    for k in keys[:-1]: cur = cur[k]
    cur[keys[-1]] = value


def propose_bounded_patch(proportions, bp, max_groups=2, max_step=0.10):
    """proportions: anatomy_validator 'proportions' dict {metric: {value, range, ok}}."""
    bad = [(k, v) for k, v in proportions.items() if not v["ok"] and v.get("range")]
    bad.sort(key=lambda kv: -abs(kv[1]["value"] - sum(kv[1]["range"]) / 2) / max(1e-6, sum(kv[1]["range"]) / 2))
    new = copy.deepcopy(bp); diff = {"changes": [], "unmapped": []}
    for metric, v in bad:
        if metric not in MAP: diff["unmapped"].append(metric); continue
        if len(diff["changes"]) >= max_groups: break
        target = sum(v["range"]) / 2
        ratio = max(1 - max_step, min(1 + max_step, target / v["value"] if v["value"] else 1))
        for path, idx in MAP[metric]:
            try: old = _get(new, path)
            except (KeyError, TypeError): continue
            if idx is None: val = round(old * ratio, 4)
            else: val = list(old); val[idx] = round(old[idx] * ratio, 4)
            _set(new, path, val)
            diff["changes"].append({"metric": metric, "path": path, "index": idx, "old": old, "new": val, "ratio": round(ratio, 4)})
    return new, diff
