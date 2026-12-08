"""Reference-first silhouette metrics (numpy only, runs in Blender too).

proportion_map(mask, H_px, landmarks)  bbox, width/height ratio, width profile per height band, feature widths
                                        (horn spread, head band, shoulder band, arm span, leg spacing) in H and as
                                        fractions of the bbox, landmark positions relative to the bbox.
compare(model, ref_aligned, part_ids, part_names, H_px)
                                        bbox / ratio / feature deltas, per-band width + left/right edge errors, and a
                                        mismatch grid (8 x 8 cells over the union bbox) naming the largest mismatched
                                        regions with the model parts responsible for them:
                                          model-only pixels -> the part that drew them (role-ID buffer)
                                          reference-only pixels -> the nearest model part in the same row
silhouette_images(model, ref_aligned)  black-on-white silhouettes + a diff image for side-by-side review.
Bands are fractions of the monster's bbox height measured from the GROUND up (0 = feet, 1 = top).
"""
import numpy as np

FEATURE_BANDS = {           # (low, high) fraction of bbox height from the ground
    "horn_spread": (0.78, 1.0),
    "head_band": (0.55, 0.70),
    "shoulder_band": (0.45, 0.58),
    "arm_span": (0.0, 0.6),
    "leg_band": (0.0, 0.12),
}


def bbox(mask):
    ys, xs = np.nonzero(mask)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def _band_rows(mask, lo, hi):
    x0, y0, x1, y1 = bbox(mask)
    h = y1 - y0
    return max(y0, int(round(y1 - hi * h))), min(y1, int(round(y1 - lo * h)))


def width_profile(mask, bands=12):
    x0, y0, x1, y1 = bbox(mask)
    out = []
    for i in range(bands):
        lo, hi = i / bands, (i + 1) / bands
        r0, r1 = _band_rows(mask, lo, hi)
        rows = mask[r0:r1]
        cols = np.nonzero(rows.any(0))[0]
        if len(cols) == 0: out.append({"band": [round(lo, 3), round(hi, 3)], "left": None, "right": None, "width": 0.0, "fill": 0.0}); continue
        out.append({"band": [round(lo, 3), round(hi, 3)], "left": int(cols.min()), "right": int(cols.max()) + 1,
                    "width": int(cols.max() + 1 - cols.min()), "fill": round(float(rows.sum()) / max(1, rows.size), 3)})
    return out


def leg_gap(mask):
    """Widest empty run between the two outermost filled runs in the bottom 12 % (leg / arm spacing)."""
    r0, r1 = _band_rows(mask, 0.0, 0.12)
    col = mask[r0:r1].mean(0) > 0.5
    xs = np.nonzero(col)[0]
    if len(xs) < 2: return 0
    inner = ~col[xs.min():xs.max() + 1]
    best = run = 0
    for v in inner:
        run = run + 1 if v else 0; best = max(best, run)
    return int(best)


def proportion_map(mask, H_px, landmarks=None):
    x0, y0, x1, y1 = bbox(mask)
    W, Hh = x1 - x0, y1 - y0
    feats = {}
    for k, (lo, hi) in FEATURE_BANDS.items():
        r0, r1 = _band_rows(mask, lo, hi)
        cols = np.nonzero(mask[r0:r1].any(0))[0]
        feats[k] = round((cols.max() + 1 - cols.min()) / H_px, 3) if len(cols) else 0.0
    feats["leg_gap"] = round(leg_gap(mask) / H_px, 3)
    out = {"bbox_px": [x0, y0, x1, y1], "width_H": round(W / H_px, 3), "height_H": round(Hh / H_px, 3), "width_to_height": round(W / Hh, 4),
           "area_fill": round(float(mask[y0:y1, x0:x1].mean()), 4), "features_H": feats, "width_profile": width_profile(mask)}
    if landmarks:
        out["landmarks_rel"] = {n: [round((x - x0) / W, 3), round((y1 - y) / Hh, 3)] for n, (x, y) in landmarks.items()}
    return out


def _zone(cx, cy):
    """cx, cy in 0..1 over the union bbox (cy from the ground up) -> readable zone name."""
    side = "left" if cx < 0.38 else ("right" if cx > 0.62 else "centre")
    level = "feet" if cy < 0.15 else "lower body" if cy < 0.4 else "chest / arms" if cy < 0.58 else "head / shoulders" if cy < 0.75 else "horns / top"
    return f"{level} {side}"


def compare(model, ref, part_ids=None, part_names=None, H_px=1.0, grid=8):
    """model, ref: aligned bool masks of the same shape. part_ids: int buffer (-1 = empty) from the role-ID raster."""
    inter, union = (model & ref).sum(), (model | ref).sum()
    pm, pr = proportion_map(model, H_px), proportion_map(ref, H_px)
    feat = {k: {"model": pm["features_H"][k], "reference": pr["features_H"][k], "delta": round(pm["features_H"][k] - pr["features_H"][k], 3)}
            for k in pm["features_H"]}
    bands = []
    for a, b in zip(width_profile(model), width_profile(ref)):
        if a["left"] is None or b["left"] is None: continue
        bands.append({"band": a["band"], "width_delta_H": round((a["width"] - b["width"]) / H_px, 3),
                      "left_edge_delta_H": round((b["left"] - a["left"]) / H_px, 3), "right_edge_delta_H": round((a["right"] - b["right"]) / H_px, 3)})
    # mismatch grid over the union bbox
    U = model | ref
    x0, y0, x1, y1 = bbox(U)
    mo, ro = model & ~ref, ref & ~model
    nearest = None
    if part_ids is not None:
        nearest = np.full(model.shape, -1, np.int32)
        for y in range(model.shape[0]):
            cols = np.nonzero(part_ids[y] >= 0)[0]
            need = np.nonzero(ro[y])[0]
            if len(cols) == 0 or len(need) == 0: continue
            j = np.clip(np.searchsorted(cols, need), 1, len(cols) - 1)
            pick = np.where(np.abs(cols[j - 1] - need) <= np.abs(cols[j] - need), cols[j - 1], cols[j])
            nearest[y, need] = part_ids[y, pick]
    cells = []
    gx, gy = (x1 - x0) / grid, (y1 - y0) / grid
    for i in range(grid):
        for j in range(grid):
            ys, ye = int(y0 + i * gy), int(y0 + (i + 1) * gy); xs, xe = int(x0 + j * gx), int(x0 + (j + 1) * gx)
            m_only, r_only = int(mo[ys:ye, xs:xe].sum()), int(ro[ys:ye, xs:xe].sum())
            if m_only + r_only == 0: continue
            resp = {}
            if part_ids is not None:
                for k in part_ids[ys:ye, xs:xe][mo[ys:ye, xs:xe]]: resp[int(k)] = resp.get(int(k), 0) + 1
                for k in nearest[ys:ye, xs:xe][ro[ys:ye, xs:xe]]:
                    if k >= 0: resp[int(k)] = resp.get(int(k), 0) + 1
            top = sorted(resp.items(), key=lambda kv: -kv[1])[:3]
            cells.append({"zone": _zone((j + 0.5) / grid, 1 - (i + 0.5) / grid), "cell": [i, j], "model_only_px": m_only, "reference_only_px": r_only,
                          "error_H2": round((m_only + r_only) / H_px ** 2, 3),
                          "action": "model too big here (trim / move in)" if m_only > r_only else "model missing mass here (extend / move out)",
                          "responsible_parts": [part_names[k] for k, _ in top] if part_names else []})
    cells.sort(key=lambda c: -(c["model_only_px"] + c["reference_only_px"]))
    return {"iou": round(float(inter) / max(1, float(union)), 4), "bbox_ratio": {"model": pm["width_to_height"], "reference": pr["width_to_height"]},
            "features": feat, "bands": bands, "largest_mismatches": cells[:8],
            "model_only_px": int(mo.sum()), "reference_only_px": int(ro.sum())}


def silhouette_images(model, ref):
    """-> (reference black-on-white, model black-on-white, diff) as float RGB arrays."""
    def bw(m):
        img = np.ones(m.shape + (3,), np.float32); img[m] = 0.0; return img
    diff = np.ones(model.shape + (3,), np.float32)
    diff[model & ref] = 0.0
    diff[model & ~ref] = (0.9, 0.1, 0.1)    # red: model only (too much)
    diff[~model & ref] = (0.1, 0.35, 0.95)  # blue: reference only (missing)
    return bw(ref), bw(model), diff
