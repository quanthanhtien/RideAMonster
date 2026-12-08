"""Spec 6.0 section 05: pure-Python transform math shared by the V6 modules (no bpy, unit-testable outside Blender).

Matrices are 4x4 row-major nested lists; column j of the 3x3 block is the part's local axis j expressed in
root space, the last column is the translation. Root space: +Z up, -Y forward (the monster faces -Y),
+X = the monster's left. All box sizes are baked into the mesh (object scale stays 1), so a part is fully
described by (root matrix, dimensions).

segment(A, B, width, depth, overlap): box whose local +Z runs from A to B, length |B - A| + overlap, local X
kept as close as possible to the reference axis (+X by default) so the roll is stable; falls back to -Y / +Z
when the segment is (nearly) parallel to the reference. Zero-length segments are rejected.
Mirror (left -> right): M_R = S @ M_L @ S with S = diag(-1, 1, 1, 1); keeps det(R) = +1, positive sizes and
outward normals, and mirroring twice gives the original back.
"""
import math

MIN_SEGMENT = 1e-3     # metres


class SolverError(ValueError):
    pass


# ---------------------------------------------------------------- vectors
def add(a, b): return [a[0] + b[0], a[1] + b[1], a[2] + b[2]]
def sub(a, b): return [a[0] - b[0], a[1] - b[1], a[2] - b[2]]
def scale(a, s): return [a[0] * s, a[1] * s, a[2] * s]
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def cross(a, b): return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]
def length(a): return math.sqrt(dot(a, a))
def lerp(a, b, t): return [a[i] + (b[i] - a[i]) * t for i in range(3)]


def normalize(a):
    n = length(a)
    if n < 1e-12: raise SolverError("cannot normalise a zero vector")
    return scale(a, 1.0 / n)


def finite_vec3(v):
    return isinstance(v, (list, tuple)) and len(v) == 3 and all(isinstance(x, (int, float)) and not isinstance(x, bool) and math.isfinite(x) for x in v)


# ---------------------------------------------------------------- matrices
def identity():
    return [[1.0, 0.0, 0.0, 0.0], [0.0, 1.0, 0.0, 0.0], [0.0, 0.0, 1.0, 0.0], [0.0, 0.0, 0.0, 1.0]]


def mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def from_rot(r, t=(0.0, 0.0, 0.0)):
    return [[r[0][0], r[0][1], r[0][2], t[0]], [r[1][0], r[1][1], r[1][2], t[1]], [r[2][0], r[2][1], r[2][2], t[2]], [0.0, 0.0, 0.0, 1.0]]


def from_axes(x, y, z, t):
    return from_rot([[x[0], y[0], z[0]], [x[1], y[1], z[1]], [x[2], y[2], z[2]]], t)


def translation(t): return from_rot([[1, 0, 0], [0, 1, 0], [0, 0, 1]], t)
def rot3(m): return [row[:3] for row in m[:3]]
def pos(m): return [m[0][3], m[1][3], m[2][3]]
def axis(m, j): return [m[0][j], m[1][j], m[2][j]]


def apply(m, p):
    return [m[i][0] * p[0] + m[i][1] * p[1] + m[i][2] * p[2] + m[i][3] for i in range(3)]


def inv_rigid(m):
    """Inverse of a rotation + translation matrix (no scale)."""
    r = rot3(m); rt = [[r[j][i] for j in range(3)] for i in range(3)]
    t = pos(m)
    return from_rot(rt, [-(rt[i][0] * t[0] + rt[i][1] * t[1] + rt[i][2] * t[2]) for i in range(3)])


def euler_deg(e):
    """Blender 'XYZ' Euler in degrees -> 3x3 (R = Rz @ Ry @ Rx). Degrees are converted to radians here, once."""
    x, y, z = (math.radians(a) for a in e)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    return [[cy * cz, sx * sy * cz - cx * sz, cx * sy * cz + sx * sz],
            [cy * sz, sx * sy * sz + cx * cz, cx * sy * sz - sx * cz],
            [-sy, sx * cy, cx * cy]]


def det3(r):
    return (r[0][0] * (r[1][1] * r[2][2] - r[1][2] * r[2][1]) - r[0][1] * (r[1][0] * r[2][2] - r[1][2] * r[2][0])
            + r[0][2] * (r[1][0] * r[2][1] - r[1][1] * r[2][0]))


S_MIRROR = [[-1.0, 0, 0, 0], [0, 1.0, 0, 0], [0, 0, 1.0, 0], [0, 0, 0, 1.0]]


def mirror(m):
    return mul(mul(S_MIRROR, m), S_MIRROR)


def mirror_name(n):
    if n.endswith("_L"): return n[:-2] + "_R"
    if n.endswith("_R"): return n[:-2] + "_L"
    return n


def mirror_point(p): return [-p[0], p[1], p[2]]


# ---------------------------------------------------------------- boxes
def segment(a, b, width, depth, overlap=0.0, ref=(1.0, 0.0, 0.0)):
    """Box from joint A to joint B. Returns (root matrix, [width, depth, |B-A| + overlap])."""
    v = sub(b, a)
    n = length(v)
    if n < MIN_SEGMENT: raise SolverError(f"segment length {n:.5f} m is ~0 (A == B)")
    if width <= 0 or depth <= 0: raise SolverError("segment width/depth must be > 0")
    z = scale(v, 1.0 / n)
    for r in (list(ref), [0.0, -1.0, 0.0], [0.0, 0.0, 1.0]):
        if abs(dot(r, z)) < 0.95: break
    x = normalize(sub(r, scale(z, dot(r, z))))
    y = cross(z, x)
    return from_axes(x, y, z, scale(add(a, b), 0.5)), [width, depth, n + overlap]


def corners(m, size):
    hx, hy, hz = size[0] / 2.0, size[1] / 2.0, size[2] / 2.0
    return [apply(m, [sx * hx, sy * hy, sz * hz]) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]


def box_tuple(part):
    """(centre, [3 axes], half extents, role) for geometry.penetration."""
    m = part["matrix"]
    return (pos(m), [axis(m, 0), axis(m, 1), axis(m, 2)], [d / 2.0 for d in part["dimensions"]], part["role"])


def angle_deg(a, b):
    c = max(-1.0, min(1.0, dot(normalize(a), normalize(b))))
    return math.degrees(math.acos(c))
