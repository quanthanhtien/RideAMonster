"""Spec 6.0 section 09: pivot hierarchy (EMPTY pivots, rigid-transform animation). Pivot origins sit at the
joints (root-space landmark positions, rest rotation = identity), parents are created before children.

Monster_Root
  Pivot_Pelvis
    Pivot_Spine > Pivot_Chest
      Pivot_Neck > Pivot_Head > Pivot_Jaw
      Pivot_Shoulder_L > Pivot_Elbow_L > Pivot_Wrist_L      (and _R)
    Pivot_Hip_L > Pivot_Knee_L > Pivot_Ankle_L                (and _R)
    Pivot_Tail
"""
import anatomy_math as am

ROOT = "Monster_Root"
# pivot -> (parent, landmark or (landmark_a, landmark_b) midpoint)
LAYOUT = [
    ("Pivot_Pelvis", ROOT, "pelvis"),
    ("Pivot_Spine", "Pivot_Pelvis", ("pelvis", "chest")),
    ("Pivot_Chest", "Pivot_Spine", "chest"),
    ("Pivot_Neck", "Pivot_Chest", "neck"),
    ("Pivot_Head", "Pivot_Neck", "head"),
    ("Pivot_Jaw", "Pivot_Head", "jaw"),
    ("Pivot_Shoulder_L", "Pivot_Chest", "shoulder_L"),
    ("Pivot_Elbow_L", "Pivot_Shoulder_L", "elbow_L"),
    ("Pivot_Wrist_L", "Pivot_Elbow_L", "wrist_L"),
    ("Pivot_Shoulder_R", "Pivot_Chest", "shoulder_R"),
    ("Pivot_Elbow_R", "Pivot_Shoulder_R", "elbow_R"),
    ("Pivot_Wrist_R", "Pivot_Elbow_R", "wrist_R"),
    ("Pivot_Hip_L", "Pivot_Pelvis", "hip_L"),
    ("Pivot_Knee_L", "Pivot_Hip_L", "knee_L"),
    ("Pivot_Ankle_L", "Pivot_Knee_L", "ankle_L"),
    ("Pivot_Hip_R", "Pivot_Pelvis", "hip_R"),
    ("Pivot_Knee_R", "Pivot_Hip_R", "knee_R"),
    ("Pivot_Ankle_R", "Pivot_Knee_R", "ankle_R"),
    ("Pivot_Tail", "Pivot_Pelvis", "tail_base"),
]
REQUIRED_PIVOTS = [p[0] for p in LAYOUT]


def build(lm):
    """Returns ordered [{name, parent, position (root space, m), landmark}] - parents always first."""
    out = []
    for name, parent, src in LAYOUT:
        p = am.lerp(lm[src[0]], lm[src[1]], 0.5) if isinstance(src, tuple) else list(lm[src])
        out.append({"name": name, "parent": parent, "position": p, "landmark": src if isinstance(src, str) else "+".join(src)})
    names = [p["name"] for p in out]
    for p in out:
        if p["parent"] != ROOT and p["parent"] not in names[:names.index(p["name"])]:
            raise am.SolverError(f"pivot {p['name']} created before its parent {p['parent']}")
    return out
