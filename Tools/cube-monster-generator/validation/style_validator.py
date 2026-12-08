"""Check a measured model (tools/measure_style.py output) against config/style_lock/style_lock.json."""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load_lock(path=None):
    return json.load(open(path or os.path.join(ROOT, "config", "style_lock", "style_lock.json"), encoding="utf-8"))


def check(measured, lock=None, body_plan=None, ref_shares=None):
    lock = lock or load_lock()
    t = lock["targets"]
    m = measured
    vals = {
        "triangles": m["topology"]["triangles"],
        "median_face_area_H2": m["facets"]["median_face_area_H2"],
        "dihedral_chamfer_15_60": m["facets"]["dihedral_share"]["chamfer_15_60"],
        "dihedral_box_edge_60_120": m["facets"]["dihedral_share"]["box_edge_60_120"],
        "dihedral_coplanar_0_15": m["facets"]["dihedral_share"]["coplanar_0_15"],
        "axis_aligned_area_share": m["facets"]["axis_aligned_area_share"],
    }
    items = [{"name": k, "value": round(v, 4), "range": t[k], "ok": t[k][0] <= v <= t[k][1]} for k, v in vals.items()]
    items.append({"name": "distinct_colours", "value": m["colour"]["distinct_colours"], "range": [1, t["distinct_colours_max"]],
                  "ok": m["colour"]["distinct_colours"] <= t["distinct_colours_max"]})
    items.append({"name": "rig_bones", "value": m["rig"]["bones"], "range": [t["rig_bones"], t["rig_bones"]], "ok": m["rig"]["bones"] == t["rig_bones"]})
    kf = m["colour"].get("key_family_share")
    if kf and ref_shares:
        dev = sum(abs(kf.get(k, 0) - ref_shares.get(k, 0)) for k in ("main", "accent", "feature")) / 2
        items.append({"name": "colour mix vs own reference (main/accent/feature, total variation)", "value": round(dev, 4), "range": [0, 0.15], "ok": dev <= 0.15})
    else:
        gold = lock["colour_rules"]["golden_family_area_share"]
        fam = m["colour"]["family_area_share"]
        dev = sum(abs(fam.get(k, 0) - gold.get(k, 0)) for k in set(gold) | set(fam)) / 2
        items.append({"name": "colour_family_mix_vs_golden (total variation)", "value": round(dev, 4), "range": [0, 0.12], "ok": dev <= 0.12})
    pri = lock.get("body_plan_priors", {}).get(body_plan or "")
    if pri:
        sx, sy, sz = measured["bounds"]["size_m"]
        for k, v in (("width_to_height", sx / sz), ("depth_to_height", sy / sz)):
            items.append({"name": f"{body_plan} prior {k}", "value": round(v, 3), "range": pri[k], "ok": pri[k][0] <= v <= pri[k][1]})
    return {"style": lock["name"], "items": items, "pass": all(i["ok"] for i in items),
            "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}


if __name__ == "__main__":
    import sys
    r = check(json.load(open(sys.argv[1], encoding="utf-8")), body_plan=sys.argv[2] if len(sys.argv) > 2 else None)
    for i in r["items"]: print(("OK  " if i["ok"] else "FAIL"), i["name"], i["value"], i["range"])
    print("PASS" if r["pass"] else "FAIL", r["score"])
