"""Spec 6.0 section 08: antler graph + built antler checks.
  graph       connected tree (antler_branch_generator.graph), >= 2 tips per side
  spread      first segment from the skull leans >= 40 deg from vertical (spreads sideways before rising: no V)
  span        antler span in range and >= shoulder span (anatomy_validator measures it)
  symmetric   every *_L antler box has an exact X-mirrored *_R twin
  joined      consecutive segments overlap at shared nodes (connectivity sockets)
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "generator"))
import anatomy_math as am               # noqa: E402
import antler_branch_generator as abg    # noqa: E402


def check(bp, res, conn=None):
    if not bp.get("modules", {}).get("antlers"):
        return {"errors": [], "warnings": [], "items": [], "score": None, "skipped": "no antler module (body plan without antlers)"}
    p = bp["params"]["antlers"]
    items = []

    def item(name, ok, ev): items.append({"name": name, "ok": bool(ok), "evidence": ev})

    try:
        _, tips = abg.graph(p)
        item("graph connected + acyclic", True, f"{len(p['nodes'])} nodes, {len(p['edges'])} edges")
        item(">= 2 tips per side", len(tips) >= 2, tips)
    except am.SolverError as e:
        item("graph connected + acyclic", False, str(e)); tips = []
    root = p.get("root_node", "P0")
    angs = []
    for a, b in [e for e in p["edges"] if root in e]:
        o = b if a == root else a
        angs.append(round(am.angle_deg(am.sub(p["nodes"][o], p["nodes"][root]), [0, 0, 1]), 1))
    item("first segment spreads sideways (>= 40 deg from vertical)", bool(angs) and all(a >= 40 for a in angs), angs)
    xs = [n[0] for n in p["nodes"].values()]
    item("main beam reaches out (outermost node x >= 1.2 H)", max(xs) >= 1.2, round(max(xs), 3))
    if res["stage"] != "blockout":
        parts = {q["id"]: q for q in res["parts"] if q["role"] == "antler"}
        asym = []
        for pid, q in parts.items():
            if not pid.endswith("_L"): continue
            r = parts.get(am.mirror_name(pid))
            if r is None or max(abs(a - b) for ra, rb in zip(am.mirror(q["matrix"]), r["matrix"]) for a, b in zip(ra, rb)) > 1e-5: asym.append(pid)
        item("left / right symmetric", not asym and bool(parts), asym or f"{len(parts)} boxes")
        if conn is not None:
            miss = [m for m in conn["report"]["missing_sockets"] if m[0].startswith("Antler") or m[1].startswith("Antler")]
            item("segments overlap at shared nodes", not miss, miss or "all joined")
    errors = [f"antler check failed: {i['name']} ({i['evidence']})" for i in items if not i["ok"]]
    return {"errors": errors, "warnings": [], "items": items, "tips_per_side": len(tips), "score": round(100 * sum(i["ok"] for i in items) / len(items), 1)}
