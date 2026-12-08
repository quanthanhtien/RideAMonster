"""Spec 6.0 sections 03-04: landmarks. Blueprint landmarks are in head-width units (H, root space, before
grounding); *_L entries are mirrored to *_R (x negated) unless an explicit *_R is given. Output is in metres
(x H_m). Landmarks live in root space; meshes are later expressed pivot-local (anatomy_solver converts once)."""
import anatomy_math as am

REQUIRED = {
    "hunched_brawler": ["pelvis", "chest", "neck", "head", "jaw", "shoulder_L", "elbow_L", "wrist_L", "hip_L", "knee_L", "ankle_L", "tail_base", "tail_tip"],
}


def build(landmarks, h_m, body_plan="hunched_brawler"):
    errors = []
    for name in REQUIRED.get(body_plan, []):
        if name not in landmarks: errors.append(f"missing landmark '{name}'")
    for name, v in landmarks.items():
        if not am.finite_vec3(v): errors.append(f"landmark '{name}' must be 3 finite numbers, got {v!r}")
    if errors: raise am.SolverError("; ".join(errors))
    out = {}
    for name, v in landmarks.items():
        out[name] = am.scale(list(v), h_m)
    for name in list(out):
        if name.endswith("_L") and am.mirror_name(name) not in out:
            out[am.mirror_name(name)] = am.mirror_point(out[name])
    for name, v in out.items():
        if name.endswith("_L") and v[0] <= 0: raise am.SolverError(f"left landmark '{name}' must have x > 0 (+X = monster's left)")
    return out
