"""Spec 6.0 section 07: face checklist with evidence from the role-ID raster (generator/projection.py).

Each item passes or fails on measured evidence:
  roles present        two brows, two eyes, snout, nose, mouth backing, jaw, 2-4 fangs, >= 2 cheeks, crest
  eyes visible         each eye >= 60 % of its own area visible in the front view and >= 30 % at the gameplay angle
  brow angle           8-12 deg, outer end higher than the inner end (angry)
  mouth gap            mouth backing visible between snout and jaw in the front view
  fangs                parented to Pivot_Jaw, visible in front, short (<= 0.3 H)
  nose                 protrudes in front of the snout
  cheeks               flared 15-40 deg away from the head's side axis
  jaw opens            rotating Pivot_Jaw 25 deg open does not push jaw / fangs into snout or nose
  eye colour           saturated, bright (not pale)
"""
import colorsys
import math
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "generator"))
import anatomy_math as am   # noqa: E402
import geometry             # noqa: E402
import projection           # noqa: E402


def _visible_fraction(parts, ids, view, res=384):
    head = [p for p in parts if p["owner"] in ("Pivot_Head", "Pivot_Jaw")]
    cam = projection.camera(head, view, res=res, margin=1.3)
    buf, _ = projection.raycast(parts, cam)
    out = {}
    for pid in ids:
        k = next(i for i, p in enumerate(parts) if p["id"] == pid)
        alone, _ = projection.raycast([parts[k]], cam)
        total = int((alone == 0).sum())
        out[pid] = round(float((buf == k).sum()) / total, 3) if total else 0.0
    return out, buf, cam


def _jaw_open(parts, pivots, angle=25.0):
    jaw = next(p for p in pivots if p["name"] == "Pivot_Jaw")["position"]
    R = am.from_rot(am.euler_deg([angle, 0, 0]))
    T = am.mul(am.translation(jaw), am.mul(R, am.translation(am.scale(jaw, -1))))
    moved = [dict(p, matrix=am.mul(T, p["matrix"])) for p in parts if p["owner"] == "Pivot_Jaw"]
    upper = [p for p in parts if p["role"] in ("snout", "nose")]
    hits = []
    for a in moved:
        for b in upper:
            d = geometry.penetration(am.box_tuple(a), am.box_tuple(b))
            if d > 0.01: hits.append((a["id"], b["id"], round(d, 3)))
    return hits


def check(res):
    parts, H, pal = res["parts"], res["H_m"], res.get("palette", {})
    by_role = {}
    for p in parts: by_role.setdefault(p["role"], []).append(p)
    items = []

    def item(name, ok, evidence):
        items.append({"name": name, "ok": bool(ok), "evidence": evidence})

    n = {r: len(by_role.get(r, [])) for r in ("brow", "eye", "snout", "nose", "mouth", "jaw", "fang", "cheek", "crest")}
    item("roles present", n["brow"] >= 2 and n["eye"] >= 2 and n["snout"] >= 1 and n["nose"] >= 1 and n["mouth"] >= 1 and n["jaw"] >= 1
         and 2 <= n["fang"] <= 4 and n["cheek"] >= 2 and n["crest"] >= 1, n)
    eyes = [p["id"] for p in by_role.get("eye", [])]
    if eyes:
        vis_f, buf, cam = _visible_fraction(parts, eyes, "front")
        vis_g, _, _ = _visible_fraction(parts, eyes, (30, 42))
        item("eyes visible front (>= 60 %)", all(v >= 0.6 for v in vis_f.values()), vis_f)
        item("eyes visible gameplay angle (>= 30 %)", all(v >= 0.3 for v in vis_g.values()), vis_g)
        mouth_k = [i for i, p in enumerate(parts) if p["role"] == "mouth"]
        mouth_px = int(np.isin(buf, mouth_k).sum())
        item("mouth gap visible (front)", mouth_px >= 0.002 * buf.size, f"{mouth_px} px of mouth backing visible")
        fang_k = {i: p["id"] for i, p in enumerate(parts) if p["role"] == "fang"}
        fang_vis = {fang_k[k]: int((buf == k).sum()) for k in fang_k}
        item("fangs visible (front)", sum(1 for v in fang_vis.values() if v > 20) >= 2, fang_vis)
    else:
        item("eyes visible front (>= 60 %)", False, "no eyes")
    fangs = by_role.get("fang", [])
    item("fangs on the jaw, short", fangs and all(f["owner"] == "Pivot_Jaw" and f["dimensions"][2] <= 0.3 * H for f in fangs),
         [(f["id"], f["owner"], round(f["dimensions"][2] / H, 3)) for f in fangs])
    brows = [p for p in by_role.get("brow", []) if am.pos(p["matrix"])[0] > 0]
    ang = []
    for b in brows:
        x = am.axis(b["matrix"], 0)
        ang.append(round(math.degrees(math.asin(max(-1, min(1, x[2])))), 2))   # >0: outer (+X) end higher
    item("brow tilt 8-12 deg, outer end up", ang and all(8 <= a <= 12 for a in ang), ang)
    sn, no = by_role.get("snout", []), by_role.get("nose", [])
    if sn and no:
        front = lambda p: min(c[1] for c in am.corners(p["matrix"], p["dimensions"]))
        item("nose protrudes past the snout", min(front(p) for p in no) < min(front(p) for p in sn) - 0.03 * H,
             f"nose {round(min(front(p) for p in no), 3)} vs snout {round(min(front(p) for p in sn), 3)}")
    cheeks = [p for p in by_role.get("cheek", []) if am.pos(p["matrix"])[0] > 0]
    flare = [round(am.angle_deg(am.axis(c["matrix"], 0), [1, 0, 0]), 1) for c in cheeks]
    item("cheeks flared 15-40 deg", flare and all(15 <= f <= 40 for f in flare), flare)
    hits = _jaw_open(parts, res["pivots"])
    item("jaw opens 25 deg without hitting snout / nose", not hits, hits or "clear")
    ec = pal.get("eye") or pal.get("yellow")
    if ec:
        r, g, b = (int(ec.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4))
        _, s, v = colorsys.rgb_to_hsv(r, g, b)
        item("eye colour saturated + bright", s >= 0.7 and v >= 0.85, {"hex": ec, "s": round(s, 2), "v": round(v, 2)})
    errors = [f"face check failed: {i['name']} ({i['evidence']})" for i in items if not i["ok"]]
    return {"errors": errors, "warnings": [], "items": items, "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}
