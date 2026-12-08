"""Spec 6.0 section 05: deformed_cube (taper / shear, 8 vertices) - EXPERIMENTAL and OPT-IN only.

Default geometry is strict_cube. A blueprint with geometry_mode "deformed_cube" is rejected unless it carries
"deformed_cube_approved_by_user": true (set only after the user agreed). This module also provides the
checks a tapered box must pass (planar quads, convex, outward normals, positive face areas and volume); the
V6 builder does not create deformed cubes yet.
"""
import anatomy_math as am


def require_opt_in(bp):
    if not bp.get("deformed_cube_approved_by_user", False):
        raise am.SolverError("geometry_mode 'deformed_cube' is experimental: it needs the user's explicit approval "
                             "(deformed_cube_approved_by_user: true); strict_cube is the default")


def frustum_vertices(w0, d0, w1, d1, length, shear=(0.0, 0.0)):
    if min(w0, d0, w1, d1, length) <= 0: raise am.SolverError("taper sizes must be > 0")
    lo = [[sx * w0 / 2, sy * d0 / 2, -length / 2] for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    hi = [[shear[0] + sx * w1 / 2, shear[1] + sy * d1 / 2, length / 2] for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    return lo + hi


FACES = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]


def check(verts, tol=1e-6):
    errors = []
    if len(verts) != 8: return ["deformed cube needs exactly 8 vertices"]
    centre = am.scale([sum(v[i] for v in verts) for i in range(3)], 1 / 8)
    vol = 0.0
    for f in FACES:
        a, b, c, d = (verts[i] for i in f)
        n = am.cross(am.sub(b, a), am.sub(c, a))
        area = am.length(n)
        if area < tol: errors.append(f"face {f} has zero area"); continue
        if abs(am.dot(am.sub(d, a), n)) / area > 1e-4: errors.append(f"face {f} is not planar")
        if am.dot(n, am.sub(a, centre)) <= 0: errors.append(f"face {f} normal points inward")
        for v in verts:
            if am.dot(am.sub(v, a), n) / area > 1e-4: errors.append(f"not convex at face {f}"); break
        vol += am.dot(a, am.cross(b, c)) / 6 + am.dot(a, am.cross(c, d)) / 6
    if vol <= 0: errors.append("volume must be positive")
    return errors
