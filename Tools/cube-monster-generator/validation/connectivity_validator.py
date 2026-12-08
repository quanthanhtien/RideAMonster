"""Spec 6.0 sections 05 / 14 (geometry): sockets, ONE connected cluster (no floating accents), unexpected deep
collisions (warnings), cube budget, positive baked sizes - on resolved parts."""
import json
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "generator"))
import joint_connector   # noqa: E402


def check(res, budget):
    r = joint_connector.report(res["parts"], res["H_m"])
    items = []

    def item(name, ok, ev): items.append({"name": name, "ok": bool(ok), "evidence": ev})

    item("every declared socket touches", not r["missing_sockets"], r["missing_sockets"][:12] or f"{r['contacts']} contacts")
    item("one connected cluster (no floating parts)", len(r["clusters"]) == 1, r["floating"][:12] or "1 cluster")
    lockp = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "config", "style_lock", "style_lock.json")
    painted = set(json.load(open(lockp, encoding="utf-8"))["colour_rules"].get("painted_features", [])) if os.path.exists(lockp) else set()
    n = sum(1 for p in res["parts"] if p["role"] not in painted)          # painted features (swirls) add no geometry
    item(f"cube count within {budget['min']}-{budget['max']}", budget["min"] <= n <= budget["max"], n)
    item("positive baked sizes", all(min(p["dimensions"]) > 0 for p in res["parts"]), "ok")
    warnings = [f"deep unplanned overlap {a} / {b}: {d} m" for a, b, d in r["collisions"][:8]]
    if res["stage"] != "blockout" and not (60 <= n <= 95): warnings.append(f"cube count {n} outside the 60-95 aim")
    errors = [f"connectivity check failed: {i['name']} ({i['evidence']})" for i in items if not i["ok"]]
    return {"errors": errors, "warnings": warnings, "items": items, "report": {k: v for k, v in r.items() if k != "clusters"},
            "clusters": len(r["clusters"]), "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}
