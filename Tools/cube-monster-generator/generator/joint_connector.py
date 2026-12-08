"""Spec 6.0 section 05: semantic adjacency + connectivity on resolved parts (pure Python, OBB / SAT).

- sockets: every declared adjacency (part -> neighbour) must really touch (SAT depth >= CONTACT_EPS);
- clusters: all parts, accents included, must form ONE touching cluster (no floating eyes, teeth, studs);
- unexpected collisions: non-adjacent pairs whose boxes interpenetrate deeper than `deep` x H are listed
  (warnings: intended negative space such as the mouth gap or the space between antler tines is never filled
  by this check, it only reports unplanned deep overlaps such as an arm sunk into the chest).
"""
import geometry
import anatomy_math as am

CONTACT_EPS = 0.004


def _boxes(parts):
    return {p["id"]: am.box_tuple(p) for p in parts}


def report(parts, H=1.0, deep=0.18, eps=CONTACT_EPS):
    boxes = _boxes(parts)
    ids = list(boxes)
    depth = {}
    for i, a in enumerate(ids):
        ca, ha = boxes[a][0], max(boxes[a][2])
        for b in ids[i + 1:]:
            cb, hb = boxes[b][0], max(boxes[b][2])
            if am.length(am.sub(ca, cb)) > (ha + hb) * 1.75: continue      # cheap reject
            d = geometry.penetration(boxes[a], boxes[b])
            if d >= eps: depth[(a, b)] = d; depth[(b, a)] = d
    adj = {n: set() for n in ids}
    for (a, b) in depth: adj[a].add(b)
    seen, clusters = set(), []
    for n in ids:
        if n in seen: continue
        stack, comp = [n], []
        seen.add(n)
        while stack:
            x = stack.pop(); comp.append(x)
            for y in adj[x]:
                if y not in seen: seen.add(y); stack.append(y)
        clusters.append(sorted(comp))
    clusters.sort(key=len, reverse=True)
    missing = []
    declared = set()
    for p in parts:
        for q in p["adjacency"]:
            declared.add((p["id"], q)); declared.add((q, p["id"]))
            if (p["id"], q) not in depth: missing.append((p["id"], q))
    collisions = sorted(((a, b, round(d, 4)) for (a, b), d in depth.items() if a < b and (a, b) not in declared and d > deep * H),
                        key=lambda x: -x[2])
    return {"clusters": clusters, "floating": [n for c in clusters[1:] for n in c], "missing_sockets": missing,
            "collisions": collisions, "contacts": len(depth) // 2}
