"""Spec 6.0 section 13: orthographic role-ID / mask raster of a resolved blueprint (numpy only, no bpy).

Exact ray casting of every oriented box (slab method) through a square orthographic camera. The same camera
definition (centre, ortho_scale, view axes, resolution) drives the Blender ortho cameras (camera_builder.
build_v6_cameras), so the Blender mask render and this raster must agree (checked in main.run_v6).

Views (image right / up / looking direction), the monster faces -Y:
  front  camera at -Y looking +Y  right = +X (monster's left on image right)  up = +Z
  back   camera at +Y looking -Y  right = -X                                    up = +Z
  side   camera at -X looking +X  right = -Y (monster faces image right)        up = +Z
  top    camera at +Z looking -Z  right = -X                                    up = -Y (head at image top)
Any other direction: ortho_axes(azimuth, elevation) (used for the gameplay-angle eye visibility check).
"""
import math

import numpy as np

VIEWS = {
    "front": ((1, 0, 0), (0, 0, 1), (0, 1, 0)),
    "back": ((-1, 0, 0), (0, 0, 1), (0, -1, 0)),
    "side": ((0, -1, 0), (0, 0, 1), (1, 0, 0)),
    "top": ((-1, 0, 0), (0, -1, 0), (0, 0, -1)),
}


def ortho_axes(azimuth_deg, elevation_deg):
    """Camera looking at the model from (azimuth, elevation) - same convention as camera_builder.direction."""
    a, e = math.radians(azimuth_deg), math.radians(elevation_deg)
    to_cam = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)])
    fwd = -to_cam
    right = np.cross(fwd, [0, 0, 1.0]); right /= np.linalg.norm(right)
    up = np.cross(right, fwd)
    return tuple(right), tuple(up), tuple(fwd)


def axes_for(view):
    if isinstance(view, str): return VIEWS[view]
    return ortho_axes(*view)


def bounds(parts):
    pts = []
    for p in parts:
        m = np.array(p["matrix"]); h = np.array(p["dimensions"]) / 2
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    pts.append(m[:3, :3] @ (h * [sx, sy, sz]) + m[:3, 3])
    pts = np.array(pts)
    return pts.min(0), pts.max(0)


def camera(parts, view, res=512, margin=1.12, centre=None, ortho_scale=None):
    """Square ortho camera framing all parts for this view (padding ~6 % per side by default)."""
    right, up, fwd = (np.array(a, float) for a in axes_for(view))
    lo, hi = bounds(parts)
    c = (lo + hi) / 2 if centre is None else np.array(centre, float)
    if ortho_scale is None:
        corners = np.array([[x, y, z] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]) - c
        ext = max(np.abs(corners @ right).max(), np.abs(corners @ up).max()) * 2
        ortho_scale = ext * margin
    return {"view": view if isinstance(view, str) else list(view), "centre": [float(x) for x in c], "ortho_scale": float(ortho_scale), "res": int(res),
            "right": [float(x) for x in right], "up": [float(x) for x in up], "forward": [float(x) for x in fwd]}


def raycast(parts, cam):
    """Returns (ids HxW int32, -1 = background; depth HxW). Row 0 = image top."""
    res, s = cam["res"], cam["ortho_scale"]
    right, up, fwd, c = (np.array(cam[k], float) for k in ("right", "up", "forward", "centre"))
    u = ((np.arange(res) + 0.5) / res - 0.5) * s
    uu, vv = np.meshgrid(u, -u)                       # columns -> right, rows -> -up (row 0 at the top)
    far = s * 4
    origin = c[None, None, :] + uu[..., None] * right + vv[..., None] * up - fwd * far
    best = np.full((res, res), np.inf); ids = np.full((res, res), -1, np.int32)
    for k, p in enumerate(parts):
        m = np.array(p["matrix"]); R, t = m[:3, :3], m[:3, 3]; h = np.array(p["dimensions"]) / 2
        o = (origin - t) @ R                          # ray origins in box space
        d = fwd @ R
        tn = np.full((res, res), -np.inf); tf = np.full((res, res), np.inf)
        hit = np.ones((res, res), bool)
        for i in range(3):
            if abs(d[i]) < 1e-12:
                hit &= np.abs(o[..., i]) <= h[i]
                continue
            t1 = (-h[i] - o[..., i]) / d[i]; t2 = (h[i] - o[..., i]) / d[i]
            tn = np.maximum(tn, np.minimum(t1, t2)); tf = np.minimum(tf, np.maximum(t1, t2))
        hit &= (tn <= tf) & (tf > 0)
        closer = hit & (tn < best)
        best[closer] = tn[closer]; ids[closer] = k
    return ids, best


def project_point(cam, p):
    """Root-space point -> (col, row) pixel coordinates in this camera (floats)."""
    res, s = cam["res"], cam["ortho_scale"]
    d = np.array(p, float) - np.array(cam["centre"])
    x, y = d @ np.array(cam["right"]), d @ np.array(cam["up"])
    return (x / s + 0.5) * res - 0.5, (0.5 - y / s) * res - 0.5


def role_colors(n, seed=7):
    rng = np.random.default_rng(seed)
    return (rng.uniform(0.25, 1.0, (n, 3)) * 255).astype(np.uint8)
