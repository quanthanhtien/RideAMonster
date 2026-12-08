"""Pure-Python box geometry (no bpy): world transforms of blueprint cubes and oriented-box overlap.

Spec 5.0 "natural block spacing": cubes do NOT have to be packed or deeply sunk into each other, but
every STRUCTURAL cube must touch the body (all structural cubes form ONE connected cluster: no detached
tail tips, wrists or horns). Accent roles (studs, surface plates) may float proud of the surface.
An optional min_ratio > 0 brings back the old "sink >= x % into a neighbour" rule (reported as gaps). The same check runs offline on the blueprint
(blueprint_validator) and on the built Blender objects (monster_builder.joint_check).

Penetration depth between two oriented boxes = the smallest overlap of their projections over the 15
separating-axis-theorem axes (negative when they are apart).
"""
import math

JOINT_MIN_RATIO = 0.0          # spec 5.0: contact is enough (no brick-packing)
CONTACT_EPS = 0.004            # boxes must interpenetrate by at least 4 mm to count as touching
ACCENT_ROLES = ("stud", "surface_plate")


def _mat_mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def _mat_vec(a, v):
    return [a[i][0] * v[0] + a[i][1] * v[1] + a[i][2] * v[2] for i in range(3)]


def euler_xyz(deg):
    """Blender 'XYZ' Euler (degrees) -> 3x3 rotation matrix (R = Rz @ Ry @ Rx)."""
    x, y, z = (math.radians(a) for a in deg)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    rx = [[1, 0, 0], [0, cx, -sx], [0, sx, cx]]
    ry = [[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]
    rz = [[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]
    return _mat_mul(rz, _mat_mul(ry, rx))


IDENTITY = [[1, 0, 0], [0, 1, 0], [0, 0, 1]]


def blueprint_boxes(ex):
    """Expanded blueprint -> {part name: (centre, axes[3 unit vectors], half extents[3], role)} in world space
    (before grounding, which only shifts everything by the same Z)."""
    local = ex.get("_coords") == "local"
    items = {it["name"]: it for it in ex.get("pivots", []) + ex.get("parts", [])}
    pivots = {p["name"] for p in ex.get("pivots", [])}
    cache = {ex.get("_root", "Root"): ([0.0, 0.0, 0.0], IDENTITY)}

    def world(name):
        if name in cache: return cache[name]
        it = items[name]
        rot = IDENTITY if name in pivots else euler_xyz(it.get("rotation", [0, 0, 0]))
        if local:
            pt, pr = world(it["parent"])
            off = _mat_vec(pr, it["position"])
            res = ([pt[i] + off[i] for i in range(3)], _mat_mul(pr, rot))
        else:
            res = (list(it["position"]), rot)
        cache[name] = res
        return res

    out = {}
    for p in ex.get("parts", []):
        c, r = world(p["name"])
        axes = [[r[0][j], r[1][j], r[2][j]] for j in range(3)]
        out[p["name"]] = (c, axes, [s / 2.0 for s in p["scale"]], p.get("role", ""))
    return out


def _dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def _cross(a, b):
    return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]


def penetration(a, b):
    """Smallest projection overlap of two oriented boxes over the SAT axes (< 0 = separated)."""
    ca, aa, ha = a[0], a[1], a[2]
    cb, ab, hb = b[0], b[1], b[2]
    d = [cb[i] - ca[i] for i in range(3)]
    axes = list(aa) + list(ab)
    for u in aa:
        for v in ab:
            w = _cross(u, v); n = math.sqrt(_dot(w, w))
            if n > 1e-6: axes.append([w[0] / n, w[1] / n, w[2] / n])
    best = float("inf")
    for L in axes:
        ra = sum(ha[i] * abs(_dot(aa[i], L)) for i in range(3))
        rb = sum(hb[i] * abs(_dot(ab[i], L)) for i in range(3))
        ov = ra + rb - abs(_dot(d, L))
        if ov < best:
            best = ov
            if best < 0: return best
    return best


def coplanar_faces(a, b, tol=0.002):
    """True when two overlapping boxes have a face in the same plane facing the same way (Cycles renders
    such faces as black streaks / z-fighting). Faces of parallel axes whose outer ends coincide."""
    for i, u in enumerate(a[1]):
        for j, v in enumerate(b[1]):
            if abs(abs(_dot(u, v)) - 1.0) > 1e-4: continue
            ca, cb = _dot(a[0], u), _dot(b[0], u)
            ha, hb = a[2][i], b[2][j]
            if abs((ca + ha) - (cb + hb)) < tol or abs((ca - ha) - (cb - hb)) < tol: return True
    return False


def joint_report(boxes, min_ratio=JOINT_MIN_RATIO, accent_roles=ACCENT_ROLES):
    """boxes: {name: (centre, axes, half, role)}. Returns dict:
    gaps      [(name, best_ratio)]  cubes whose deepest overlap with any other cube is < min_ratio
    clusters  list of name lists     connected groups (joined by overlaps >= min_ratio); 1 = all joined
    ratio     {name: best ratio}
    coplanar  [(a, b)]               overlapping cubes sharing a face plane (render artefacts)"""
    names = sorted(n for n in boxes if boxes[n][3] not in accent_roles)
    rad = {n: math.sqrt(sum(h * h for h in boxes[n][2])) for n in names}
    best = {n: -1.0 for n in names}
    adj = {n: set() for n in names}
    coplanar = []
    for i, a in enumerate(names):
        A = boxes[a]
        for b in names[i + 1:]:
            B = boxes[b]
            dist = math.sqrt(sum((A[0][k] - B[0][k]) ** 2 for k in range(3)))
            if dist > rad[a] + rad[b]: continue
            depth = penetration(A, B)
            if depth <= 0: continue
            if coplanar_faces(A, B): coplanar.append((a, b))
            ratio = depth / (2.0 * min(min(A[2]), min(B[2])))
            best[a] = max(best[a], ratio); best[b] = max(best[b], ratio)
            if ratio >= min_ratio and depth >= CONTACT_EPS: adj[a].add(b); adj[b].add(a)
    seen, clusters = set(), []
    for n in names:
        if n in seen: continue
        stack, comp = [n], []
        seen.add(n)
        while stack:
            cur = stack.pop(); comp.append(cur)
            for m in adj[cur]:
                if m not in seen: seen.add(m); stack.append(m)
        clusters.append(sorted(comp))
    clusters.sort(key=len, reverse=True)
    gaps = [(n, round(best[n], 3)) for n in names if min_ratio > 0 and best[n] < min_ratio]
    return {"gaps": gaps, "clusters": clusters, "ratio": {n: round(v, 3) for n, v in best.items()}, "coplanar": coplanar}
