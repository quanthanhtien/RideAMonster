"""Spec 6.0 anatomy solver (pure Python, no bpy): blueprint v6 -> resolved part records.

    resolved = anatomy_solver.solve(blueprint_dict, stage="final")

Stages (spec section 02 / 15):
  blockout  18 primary mass blocks + one proxy segment per antler (proportion / silhouette gate)
  anatomy   masses (forearm split) + face, antler graph, neck, tail
  detail    + attached accents (claws, studs, spines, chest plates, pupils)
  final     same geometry as detail (materials / QA / export happen in main.run_v6)

Each module emits part records {id, role, owner, matrix (root space, metres), dimensions, material,
source_module, adjacency}. Parts ending in _L with mirror=True get an _R twin (S @ M @ S). After all modules
ran, the whole model is grounded (min vertex Z = 0) and the result is a self-contained resolved blueprint that
rebuilds the same model without any AI step (main.build_resolved).
"""
import copy
import hashlib
import json

import anatomy_math as am
import landmark_builder
import skeleton_builder

GENERATOR_VERSION = "6.0.0"
STAGES = ("blockout", "anatomy", "detail", "final")
GEOMETRY_MODES = ("strict_cube", "deformed_cube")
ROLES = {
    "cranium", "brow", "eye_socket", "eye", "pupil", "snout", "nose", "mouth", "jaw", "fang", "cheek", "crest",
    "antler", "antler_proxy", "pelvis", "abdomen", "chest", "chest_plate", "neck", "shoulder", "upper_arm", "forearm",
    "fist", "claw", "stud", "thigh", "shin", "foot", "toe_claw", "spine", "tail",
    "leaf", "swirl", "flower", "whisker",
}
ACCENT_ROLES = {"pupil", "claw", "stud", "toe_claw", "spine", "chest_plate", "leaf", "swirl", "flower", "whisker"}


class Context:
    def __init__(self, bp, stage, lm, pivots):
        self.bp, self.stage, self.lm = bp, stage, lm
        self.H = float(bp.get("H_m", 1.0))
        self.pivots = {p["name"]: p for p in pivots}
        self.parts, self.by_id = [], {}

    def params(self, module):
        return self.bp.get("params", {}).get(module, {})

    def stage_at_least(self, s):
        return STAGES.index(self.stage) >= STAGES.index(s)

    def h(self, v):
        return [x * self.H for x in v]

    def add(self, pid, role, owner, matrix, dims, material, module, adjacency=(), mirror=False):
        if role not in ROLES: raise am.SolverError(f"{pid}: unknown role '{role}'")
        if owner not in self.pivots: raise am.SolverError(f"{pid}: unknown owner pivot '{owner}'")
        if pid in self.by_id: raise am.SolverError(f"duplicate part id '{pid}'")
        if any(d <= 0 for d in dims): raise am.SolverError(f"{pid}: dimensions must be > 0")
        if mirror and not pid.endswith("_L"): raise am.SolverError(f"{pid}: only *_L parts can be mirrored")
        p = {"id": pid, "role": role, "owner": owner, "matrix": matrix, "dimensions": [float(d) for d in dims], "material": material,
             "source_module": module, "adjacency": list(adjacency), "mirror": bool(mirror)}
        self.parts.append(p); self.by_id[pid] = p
        return p

    def frame(self, name):
        """Rest frame of a named pivot / part (root space)."""
        if name in self.by_id: return self.by_id[name]["matrix"]
        if name in self.pivots: return am.translation(self.pivots[name]["position"])
        raise am.SolverError(f"unknown frame '{name}'")

    def local(self, frame, centre_h, rot_deg=(0, 0, 0)):
        """Root matrix of a box placed at centre (H units) / Euler rot inside a frame."""
        return am.mul(frame, am.from_rot(am.euler_deg(rot_deg), self.h(centre_h)))


def _registry():
    import primary_mass_builder, face_generator, antler_branch_generator, limb_generator
    return {
        "blockout": {"brawler_v6": primary_mass_builder.build},
        "face": {"brute_face_v6": face_generator.build},
        "antlers": {"wide_branch_v6": antler_branch_generator.build},
        "limbs": {"heavy_forearm_v6": limb_generator.build_limbs},
        "tail": {"short_segmented_v6": limb_generator.build_tail},
    }


MODULE_ORDER = ("blockout", "face", "antlers", "limbs", "tail")


def input_hash(bp):
    return hashlib.sha256(json.dumps(bp, sort_keys=True).encode()).hexdigest()[:16]


def _expand_mirrors(parts):
    out = []
    for p in parts:
        out.append(p)
        if p["mirror"]:
            q = copy.deepcopy(p)
            q["id"] = am.mirror_name(p["id"]); q["owner"] = am.mirror_name(p["owner"])
            q["matrix"] = am.mirror(p["matrix"]); q["adjacency"] = [am.mirror_name(a) for a in p["adjacency"]]
            q["mirror"] = False; q["mirror_of"] = p["id"]
            out.append(q)
    return out


def solve(bp, stage="final"):
    if stage not in STAGES: raise am.SolverError(f"unknown stage '{stage}' (use {STAGES})")
    mode = bp.get("geometry_mode", "strict_cube")
    if mode not in GEOMETRY_MODES: raise am.SolverError(f"unknown geometry_mode '{mode}'")
    if mode == "deformed_cube":
        import deformed_cube_builder
        deformed_cube_builder.require_opt_in(bp)
    lm = landmark_builder.build(bp["landmarks"], float(bp.get("H_m", 1.0)), bp.get("body_plan", "hunched_brawler"))
    pivots = skeleton_builder.build(lm)
    ctx = Context(bp, stage, lm, pivots)
    reg = _registry()
    for key in MODULE_ORDER:
        name = bp.get("modules", {}).get(key)
        if name is None: continue                      # e.g. no antlers on another body plan
        fn = reg.get(key, {}).get(name)
        if fn is None: raise am.SolverError(f"unknown module {key}='{name}' (known: {sorted(reg.get(key, {}))})")
        fn(ctx)
    if bp.get("modules", {}).get("limbs"):
        import limb_generator
        limb_generator.build_accents(ctx)
    parts = _expand_mirrors(ctx.parts)
    ids = [p["id"] for p in parts]
    if len(ids) != len(set(ids)): raise am.SolverError("duplicate part ids after mirroring")
    known = set(ids)
    for p in parts:
        bad = [a for a in p["adjacency"] if a not in known]
        if bad: raise am.SolverError(f"{p['id']}: adjacency to unknown parts {bad}")
    # ground the whole root by the minimum vertex world Z (spec 03)
    zmin = min(c[2] for p in parts for c in am.corners(p["matrix"], p["dimensions"]))
    dz = -zmin
    for p in parts: p["matrix"][2][3] += dz
    for pv in pivots: pv["position"][2] += dz
    lm_g = {k: [v[0], v[1], v[2] + dz] for k, v in lm.items()}
    for p in parts:
        p["matrix"] = [[round(x, 6) for x in row] for row in p["matrix"]]
        p["dimensions"] = [round(x, 6) for x in p["dimensions"]]
        p.pop("mirror", None)
    for pv in pivots: pv["position"] = [round(x, 6) for x in pv["position"]]
    return {
        "schema": "cmg.resolved.v6", "id": bp["id"], "name": bp.get("name", bp["id"]), "version": bp.get("version", "6.0"),
        "stage": stage, "generator_version": GENERATOR_VERSION, "geometry_mode": mode, "seed": bp.get("seed", 0),
        "H_m": ctx.H, "body_plan": bp.get("body_plan"), "input_hash": input_hash(bp), "palette": bp.get("palette", {}),
        "emission": bp.get("emission", {}), "root": skeleton_builder.ROOT, "grounding_offset_m": round(dz, 6),
        "landmarks": {k: [round(x, 6) for x in v] for k, v in lm_g.items()}, "pivots": pivots, "parts": parts,
        "cube_count": len(parts), "tri_count": 12 * len(parts), "smoke_pose_overrides": bp.get("smoke_pose_overrides", {}),
    }


def resolved_hash(res):
    keep = {k: res[k] for k in ("pivots", "parts", "palette")}
    return hashlib.sha256(json.dumps(keep, sort_keys=True).encode()).hexdigest()[:16]
