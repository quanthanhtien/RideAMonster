"""Turn a 3D shape target (mesh_target) into an assembly of cuboid blocks (numpy only).

1. voxelize(target, voxel)  inside test per voxel centre by ray parity along X, Y and Z (majority vote, robust to
                            small holes in AI meshes); returns occupancy grid + grid origin.
2. colour per voxel         colour class of the nearest surface triangle (target["colors"] snapped to the palette).
3. greedy_boxes(occ, cls)   repeatedly takes the largest axis-aligned box that is fully occupied AND one colour
                            class, until the remaining voxels are only small leftovers; boxes smaller than
                            min_voxels are dropped (they read as noise in a block-style model).
Result: [{"lo": ijk, "hi": ijk (exclusive), "class": palette key}] -> metres via origin + voxel size.
Blocks are axis-aligned (stepped like stacked toy bricks); rotated limbs become staircases of blocks, which is the
intended "assembled blocks" look.
"""
import numpy as np


def _ray_parity(tris, origins, axis):
    """origins: M x 3 points; count crossings of rays from origin towards +axis with all triangles (Moller-Trumbore)."""
    d = np.zeros(3); d[axis] = 1.0
    v0, v1, v2 = tris[:, 0], tris[:, 1], tris[:, 2]
    e1, e2 = v1 - v0, v2 - v0
    p = np.cross(d, e2)
    det = (e1 * p).sum(1)
    ok = np.abs(det) > 1e-12
    v0, e1, e2, p, det = v0[ok], e1[ok], e2[ok], p[ok], det[ok]
    inv = 1.0 / det
    cnt = np.zeros(len(origins), np.int32)
    for s in range(0, len(origins), 512):
        o = origins[s:s + 512]
        tv = o[:, None, :] - v0[None]
        u = (tv * p[None]).sum(2) * inv[None]
        q = np.cross(tv, e1[None])
        v = (q * d[None, None, :]).sum(2) * inv[None]
        t = (q * e2[None]).sum(2) * inv[None]
        hit = (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0)
        cnt[s:s + 512] = hit.sum(1)
    return cnt % 2 == 1


def voxelize(target, voxel):
    tris = target["tris"]
    lo, hi = tris.reshape(-1, 3).min(0), tris.reshape(-1, 3).max(0)
    n = np.ceil((hi - lo) / voxel).astype(int) + 1
    origin = lo - (n * voxel - (hi - lo)) / 2
    ii, jj, kk = np.meshgrid(*[np.arange(x) for x in n], indexing="ij")
    centres = origin + (np.stack([ii, jj, kk], -1).reshape(-1, 3) + 0.5) * voxel
    jitter = np.array([1e-5, 2.3e-5, 3.1e-5])
    votes = sum(_ray_parity(tris, centres + jitter, a).astype(int) for a in range(3))
    occ = (votes >= 2).reshape(n)
    return occ, origin


def voxel_classes(target, occ, origin, voxel, classes):
    """Class of the nearest triangle centroid for every occupied voxel."""
    cen = target["tris"].mean(1)
    idx = np.argwhere(occ)
    pts = origin + (idx + 0.5) * voxel
    out = np.full(occ.shape, -1, np.int32)
    keys = sorted(set(classes)); kid = {k: i for i, k in enumerate(keys)}
    cid = np.array([kid[c] for c in classes])
    for s in range(0, len(pts), 2048):
        d = ((pts[s:s + 2048, None, :] - cen[None]) ** 2).sum(2)
        out[tuple(idx[s:s + 2048].T)] = cid[d.argmin(1)]
    return out, keys


def _largest_box(free, cls_grid, cls):
    """Largest fully-free box of one class, via max-rectangle-in-histogram per z-slab growth (exact for 2D,
    greedy over the 3rd axis). Returns (lo, hi, volume)."""
    m = free & (cls_grid == cls)
    X, Y, Z = m.shape
    best = (None, None, 0)
    for z0 in range(Z):
        acc = m[:, :, z0].copy()
        for z1 in range(z0, Z):
            if z1 > z0: acc &= m[:, :, z1]
            if not acc.any(): break
            h = np.zeros(Y, int)
            depth = z1 - z0 + 1
            for x in range(X):
                h = np.where(acc[x], h + 1, 0)
                stack = []
                for y in range(Y + 1):
                    cur = h[y] if y < Y else 0
                    start = y
                    while stack and stack[-1][1] >= cur:
                        s, hh = stack.pop()
                        vol = hh * (y - s) * depth
                        if vol > best[2]: best = ((x - hh + 1, s, z0), (x + 1, y, z1 + 1), vol)
                        start = s
                    stack.append((start, cur))
    return best


def greedy_boxes(occ, cls_grid, min_voxels=4, max_boxes=400):
    free = occ.copy()
    boxes = []
    while free.any() and len(boxes) < max_boxes:
        cands = [(_largest_box(free, cls_grid, c), c) for c in np.unique(cls_grid[free])]
        (lo, hi, vol), c = max(cands, key=lambda t: t[0][2])
        if vol < min_voxels: break
        free[lo[0]:hi[0], lo[1]:hi[1], lo[2]:hi[2]] = False
        boxes.append({"lo": list(map(int, lo)), "hi": list(map(int, hi)), "class": int(c), "voxels": int(vol)})
    return boxes, int(free.sum())
