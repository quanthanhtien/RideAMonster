"""Spec 6.0 section 03: proportions measured per semantic role group in the rest pose (never from the whole
model's bbox), in head widths H. Two range sets are reported:
  spec_seed   - the starting ranges of spec 6.0 section 03,
  calibrated  - blueprint["proportion_ranges"] measured on the character reference (used for the gate when present).
Plus the structural rules: antlers at least shoulder-wide, forearm wider than upper arm, legs apart, face in
front of the chest, no cyan ring around the wrist (robot glove), torso leaning forward.
"""
import math
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "generator"))
import anatomy_math as am   # noqa: E402

SPEC_SEED = {"head_height": [0.85, 0.95], "chest_width": [1.25, 1.45], "waist_width": [0.85, 1.05], "arm_span": [2.8, 3.3],
             "antler_span": [2.8, 3.5], "height_no_antler": [2.2, 2.5], "height_with_antler": [3.0, 3.4], "upper_arm_width": [0.4, 0.55],
             "forearm_width": [0.65, 0.8], "visible_legs": [0.65, 0.85], "torso_lean_deg": [15, 25]}
GROUPS = {
    "head": {"cranium", "brow", "snout", "nose", "jaw"},
    "arm": {"shoulder", "upper_arm", "forearm", "fist", "claw", "stud"},
    "antler": {"antler", "antler_proxy"},
    "leg": {"thigh", "shin", "foot", "toe_claw"},
    "torso_low": {"pelvis", "abdomen"},
}
CYAN = {"cyan", "cyan_shadow", "cyan_tip"}


def _extent(parts, roles=None, ids=None):
    pts = [c for p in parts if (roles is None or p["role"] in roles) and (ids is None or p["id"] in ids)
           for c in am.corners(p["matrix"], p["dimensions"])]
    if not pts: return None
    return [min(c[i] for c in pts) for i in range(3)], [max(c[i] for c in pts) for i in range(3)]


def measure(res):
    parts, H = res["parts"], res["H_m"]
    lm = res["landmarks"]
    m = {}
    e = _extent(parts, GROUPS["head"]); m["head_height"] = (e[1][2] - e[0][2]) / H if e else None
    e = _extent(parts, {"chest"}); m["chest_width"] = (e[1][0] - e[0][0]) / H if e else None
    e = _extent(parts, {"abdomen"}); m["waist_width"] = (e[1][0] - e[0][0]) / H if e else None
    e = _extent(parts, GROUPS["arm"]); m["arm_span"] = (e[1][0] - e[0][0]) / H if e else None
    e = _extent(parts, GROUPS["antler"]); m["antler_span"] = (e[1][0] - e[0][0]) / H if e else None
    on_antler = {p["id"] for p in parts if p["role"] in GROUPS["antler"]}
    non_antler = [p for p in parts if p["role"] not in GROUPS["antler"] | {"crest"}
                  and not any(a in on_antler for a in p.get("adjacency", []))]   # skull top: no antlers, no crest, nothing hosted on them
    m["height_no_antler"] = max(c[2] for p in non_antler for c in am.corners(p["matrix"], p["dimensions"])) / H
    m["height_with_antler"] = max(c[2] for p in parts for c in am.corners(p["matrix"], p["dimensions"])) / H
    ua = [p["dimensions"][0] for p in parts if p["role"] == "upper_arm"]; m["upper_arm_width"] = max(ua) / H if ua else None
    fa = [p["dimensions"][0] for p in parts if p["role"] == "forearm"]; m["forearm_width"] = max(fa) / H if fa else None
    e = _extent(parts, GROUPS["torso_low"]); m["visible_legs"] = e[0][2] / H if e else None
    m["torso_lean_deg"] = am.angle_deg(am.sub(lm["chest"], lm["pelvis"]), [0, 0, 1])
    e = _extent(parts, {"shoulder"}); m["_shoulder_span"] = (e[1][0] - e[0][0]) / H if e else None
    return {k: (round(v, 3) if isinstance(v, float) else v) for k, v in m.items()}


def check(res, calibrated=None):
    parts, H = res["parts"], res["H_m"]
    m = measure(res)
    ranges = calibrated or SPEC_SEED
    errors, warnings, props = [], [], {}
    for k, rng in SPEC_SEED.items():
        v = m.get(k)
        if v is None: continue
        r = (calibrated or {}).get(k, rng)
        ok = r[0] <= v <= r[1]
        props[k] = {"value": v, "range": r, "ok": ok, "spec_seed_range": rng, "spec_seed_ok": rng[0] <= v <= rng[1]}
        if not ok: errors.append(f"{k} = {v} H outside {'calibrated' if calibrated and k in calibrated else 'spec'} range {r}")
    rules = []
    brawler = "brawler" in str(res.get("body_plan") or "")         # these two rules describe the hunched brawler only
    if brawler and m.get("antler_span") is not None and m.get("_shoulder_span") is not None:
        ok = m["antler_span"] >= m["_shoulder_span"]
        rules.append(("antlers at least shoulder width", ok, f"{m['antler_span']} vs shoulders {m['_shoulder_span']}"))
    if brawler and m.get("forearm_width") and m.get("upper_arm_width"):
        rules.append(("forearm wider than upper arm", m["forearm_width"] > m["upper_arm_width"], f"{m['forearm_width']} > {m['upper_arm_width']}"))
    eL, eR = _extent(parts, GROUPS["leg"], {p["id"] for p in parts if p["id"].endswith("_L")}), _extent(parts, GROUPS["leg"], {p["id"] for p in parts if p["id"].endswith("_R")})
    if eL and eR: rules.append(("legs separated", eL[0][0] > eR[1][0], f"gap {round((eL[0][0] - eR[1][0]) / H, 3)} H"))
    eh, ec = _extent(parts, {"cranium", "snout", "nose"}), _extent(parts, {"chest"})
    if eh and ec: rules.append(("face ahead of the chest (not covered)", eh[0][1] < ec[0][1], f"face front y {round(eh[0][1], 3)} < chest front y {round(ec[0][1], 3)}"))
    ring = [p["id"] for p in parts if p["material"] in CYAN and p["role"] not in ("claw", "antler", "antler_proxy", "spine", "crest", "chest_plate", "toe_claw", "tail")
            and any(am.length(am.sub(am.pos(p["matrix"]), res["landmarks"][w])) < 0.35 * H for w in ("wrist_L", "wrist_R"))]
    rules.append(("no cyan ring around the wrist", not ring and not any(p["role"] == "cuff" for p in parts), str(ring)))
    for name, ok, ev in rules:
        if not ok: errors.append(f"anatomy rule failed: {name} ({ev})")
    return {"errors": errors, "warnings": warnings, "proportions": props, "rules": [{"name": n, "ok": o, "evidence": e} for n, o, e in rules],
            "metrics": m, "range_source": "calibrated" if calibrated else "spec_seed"}
