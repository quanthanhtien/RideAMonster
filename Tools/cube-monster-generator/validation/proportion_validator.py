"""Stance / proportion checks on the built model (spec 2.0 brawler rules). Measured from world-space bounds
of cubes grouped by role. Grounding is an error; the stance checks are warnings that feed the visual QA.

- grounded: lowest vertex at Z = 0 (+/- 2 mm)
- head forward: the head is in front of (more -Y than) the torso centre
- hunched torso: at least one torso part pitched forward 10-35 deg on X
- heavy fists: arm volume grows towards the fist (forearm+fist bigger than shoulder+upper arm)
- low head: head top is not far above the shoulders (head not stacked like a humanoid)
- segmented limbs: each arm/leg pivot holds >= 3 cubes
"""
import math

from mathutils import Vector


def _bounds(obs):
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    if not pts: return None
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi


def _vol(o):
    d = o.get("cmg_dimensions") or [1, 1, 1]
    return d[0] * d[1] * d[2]


def check(root, pivots, body_plan="hunched_brawler_creature"):
    """pivots: {pivot name in blueprint: object}. The hunch / head / fist notes only apply to brawler body plans."""
    brawler = "brawler" in (body_plan or "") or "brute" in (body_plan or "")
    errors, warnings, stats = [], [], {}
    meshes = [o for o in [root] + list(root.children_recursive) if o.type == 'MESH']
    lo, hi = _bounds(meshes)
    stats["height"] = round(hi.z - lo.z, 3)
    if abs(lo.z) > 0.002: errors.append(f"Not grounded: lowest vertex at Z = {lo.z:.3f}.")
    role = lambda o: str(o.get("cmg_role", ""))
    torso = [o for o in meshes if "torso" in role(o) or role(o) in ("body", "chest", "hunch", "belly")]
    head = [o for o in meshes if role(o) in ("main_head", "cranium") or "head" in role(o)]
    if brawler and torso and head:
        tb, hb = _bounds(torso), _bounds(head)
        tc, hc = (tb[0] + tb[1]) / 2, (hb[0] + hb[1]) / 2
        stats["head_forward_m"] = round(tc.y - hc.y, 3)
        if hc.y >= tc.y - 0.1: warnings.append("Head is not forward of the torso (looks stacked/upright).")
        shoulders = [o for o in meshes if "shoulder" in role(o)]
        if shoulders:
            sb = _bounds(shoulders)
            stats["head_above_shoulders_m"] = round(hb[1].z - sb[1].z, 3)
            if hb[1].z - sb[1].z > 0.9: warnings.append("Head sits high above the shoulders (humanoid look); lower it.")
        pitches = [math.degrees(o.rotation_euler.x) for o in torso]
        stats["torso_pitch_max_deg"] = round(max(pitches), 1) if pitches else 0
        if not any(10 <= p <= 35 for p in pitches): warnings.append("No torso part pitched forward 10-35 deg (not hunched).")
    lower = sum(_vol(o) for o in meshes if any(k in role(o) for k in ("forearm", "fist")))
    up_all = sum(_vol(o) for o in meshes if any(k in role(o) for k in ("shoulder", "upper_arm")))
    stats["arm_volume_upper_vs_lower"] = [round(up_all, 2), round(lower, 2)]
    if brawler and up_all and lower and lower < up_all: warnings.append("Forearms + fists are smaller than shoulders + upper arms (fists should be the heaviest).")
    for name, ob in pivots.items():
        cat = ob.get("cmg_pivot", "")
        if cat in ("arm", "leg"):
            n = sum(1 for c in ob.children_recursive if c.type == 'MESH')
            if n < 3: warnings.append(f"{name}: only {n} cubes (limbs should be 3-4+ segments).")
    return errors, warnings, stats
