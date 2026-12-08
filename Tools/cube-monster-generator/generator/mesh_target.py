"""3D shape target (numpy only): an existing reference model (AI-generated sample, approved model, ...) dumped by
tools/dump_mesh_target.py. Because it is real 3D, its front / side / back / top / any-angle silhouettes are EXACT
orthographic projections in metres - no illustration perspective, no scale guessing. The cube model is compared
with the SAME camera definitions (projection.raycast), so IoU needs no alignment at all.

load(npz)                -> {"tris": N x 3 x 3, "colors": N x 3 sRGB}
cameras(target, res)     -> fixed ortho cameras framed on the TARGET's bbox (front, side, back, top, three_quarter)
raster(target, cam)      -> (triangle id buffer, depth) with a z-buffer; mask = ids >= 0
color_classes(target, palette) -> per-triangle nearest palette key (used to decide which parts are cyan / purple / yellow)
"""
import math

import numpy as np

import projection


def load(path):
    d = np.load(path)
    return {"tris": d["tris"], "colors": d["colors"]}


def bounds(target):
    p = target["tris"].reshape(-1, 3)
    return p.min(0), p.max(0)


def cameras(target, res=512, margin=1.12, views=("front", "side", "back", "top"), extra=None):
    lo, hi = bounds(target)
    c = (lo + hi) / 2
    out = {}
    allv = list(views) + list((extra or {}).items())
    for v in allv:
        name, view = (v, v) if isinstance(v, str) else (v[0], tuple(v[1]))
        right, up, fwd = (np.array(a, float) for a in projection.axes_for(view))
        corners = np.array([[x, y, z] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]) - c
        ext = max(np.abs(corners @ right).max(), np.abs(corners @ up).max()) * 2 * margin
        out[name] = {"view": name, "centre": [float(x) for x in c], "ortho_scale": float(ext), "res": int(res),
                     "right": [float(x) for x in right], "up": [float(x) for x in up], "forward": [float(x) for x in fwd]}
    return out


def raster(target, cam):
    res, s = cam["res"], cam["ortho_scale"]
    right, up, fwd, c = (np.array(cam[k], float) for k in ("right", "up", "forward", "centre"))
    P = target["tris"] - c
    X = (P @ right / s + 0.5) * res - 0.5
    Y = (0.5 - P @ up / s) * res - 0.5
    Z = P @ fwd
    ids = np.full((res, res), -1, np.int32); depth = np.full((res, res), np.inf)
    for k in range(len(P)):
        xs, ys, zs = X[k], Y[k], Z[k]
        x0, x1 = int(max(0, math.floor(xs.min()))), int(min(res - 1, math.ceil(xs.max())))
        y0, y1 = int(max(0, math.floor(ys.min()))), int(min(res - 1, math.ceil(ys.max())))
        if x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(d) < 1e-12: continue
        a = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
        b = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d
        g = 1 - a - b
        inside = (a >= -1e-6) & (b >= -1e-6) & (g >= -1e-6)
        z = a * zs[0] + b * zs[1] + g * zs[2]
        sub_d = depth[y0:y1 + 1, x0:x1 + 1]; sub_i = ids[y0:y1 + 1, x0:x1 + 1]
        win = inside & (z < sub_d)
        sub_d[win] = z[win]; sub_i[win] = k
    return ids, depth


def hex_rgb(h):
    h = h.lstrip("#"); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def color_classes(target, palette, keys=None):
    keys = keys or list(palette)
    pal = np.array([hex_rgb(palette[k]) for k in keys])
    d = ((target["colors"][:, None, :] - pal[None]) ** 2).sum(-1)
    return [keys[i] for i in d.argmin(1)]
