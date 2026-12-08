"""Spec 6.0 section 13: crop reference panels and extract silhouette masks (offline, needs PIL + numpy + scipy).

    python -I -X utf8 tools/extract_reference_masks.py references/monster_reference/purple_antler_brute

Masks: a panel with "mask_file" uses that background-removal mask (BiRefNet via the local ComfyUI,
tools/comfy_rmbg.py: clean on busy backgrounds such as the hero 3/4 panel); otherwise the colour-threshold
fallback below is used.
Reads <dir>/calibration.json (panel crop boxes in sheet pixels, flip flags) and character_sheet.png, writes
<dir>/<view>_mask.png (white = character), <dir>/<view>_crop.png and <dir>/<view>_mask_check.png (crop | mask),
and fills calibration.json -> panels.<view>.mask_bbox / measured.
Background = per-row gradient estimated from the panel's left/right margins; a pixel is character when its
colour distance to that row's background exceeds `threshold` AND it is clearly more saturated or much darker
(ground shadows are only slightly darker and less saturated, so they drop out); pale cyan highlights that
match the sky's brightness are caught by hue (>12 deg away from the sky). Labels / ground shadows are cut by the crop box
(`y1` sits at the feet line). Large blobs kept, small specks dropped, holes under 500 px filled (pale highlights), bigger holes kept (negative space between the legs is real). The panels are an illustration, not a true
orthographic projection: calibration stays "approximate" and confidence is recorded per panel.
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as ndi


def row_background(c, margin=6):
    edge = np.concatenate([c[:, :margin], c[:, -margin:]], axis=1).astype(float)
    return np.median(edge, axis=1)                       # (rows, 3)


def extract(sheet, box, threshold, flip, max_hole=500):
    x0, y0, x1, y1 = box
    c = sheet[y0:y1, x0:x1].astype(float)
    bg = row_background(c)
    dist = np.sqrt(((c - bg[:, None, :]) ** 2).sum(-1))
    sat = lambda a: (a.max(-1) - a.min(-1)) / np.maximum(a.max(-1), 1)
    val = lambda a: a.max(-1)
    # ground shadows are darker but NOT more saturated than the sky: require a chroma or strong value change
    def hue(a):
        r, g, b = a[..., 0], a[..., 1], a[..., 2]
        return np.degrees(np.arctan2(np.sqrt(3) * (g - b), 2 * r - g - b)) % 360
    dh = np.abs((hue(c) - hue(bg)[:, None] + 180) % 360 - 180)
    m = (dist > threshold) & ((sat(c) > sat(bg)[:, None] + 0.22) | (val(c) < val(bg)[:, None] * 0.62))
    m |= (dh > 12) & (sat(c) > 0.2) & (dist > threshold * 0.6)      # pale cyan antler tips: same value, different hue
    m = ndi.binary_opening(m, iterations=1)
    lab, n = ndi.label(m)
    if n == 0: raise RuntimeError("empty mask")
    sizes = ndi.sum(m, lab, range(1, n + 1))
    keep = np.zeros(n + 1, bool); keep[1:] = sizes >= max(sizes.max() * 0.02, 30)   # main body + detached antler tips
    m = keep[lab]
    m = ndi.binary_closing(m, iterations=1)
    holes, nh = ndi.label(~m)                       # fill only SMALL holes (pale highlights inside the body);
    if nh:                                           # big ones (gap between the legs) are real negative space
        hs = ndi.sum(np.ones_like(m), holes, range(1, nh + 1))
        small = np.zeros(nh + 1, bool); small[1:] = hs < max_hole
        border = set(np.unique(np.concatenate([holes[0], holes[-1], holes[:, 0], holes[:, -1]])))
        for k in border: small[k] = False
        m |= small[holes]
    if flip: m = m[:, ::-1]; c = c[:, ::-1]
    return c.astype(np.uint8), m


def main(d):
    cal_path = os.path.join(d, "calibration.json")
    cal = json.load(open(cal_path, encoding="utf-8"))
    sheet = np.asarray(Image.open(os.path.join(d, cal["source"])).convert("RGB"))
    for view, p in cal["panels"].items():
        if p.get("mask_file"):          # preferred: BiRefNet mask from the local ComfyUI (tools/comfy_rmbg.py)
            x0, y0, x1, y1 = p["crop"]
            crop = sheet[y0:y1, x0:x1].copy()
            mm = np.asarray(Image.open(os.path.join(d, p["mask_file"])).convert("L").resize((x1 - x0, y1 - y0))) > 127
            lab, n = ndi.label(mm)
            if n:
                sizes = ndi.sum(mm, lab, range(1, n + 1)); keep = np.zeros(n + 1, bool); keep[1:] = sizes >= sizes.max() * 0.02; mm = keep[lab]
            m = mm[:, ::-1] if p.get("flip_x") else mm
            if p.get("flip_x"): crop = crop[:, ::-1]
        else:
            crop, m = extract(sheet, p["crop"], p.get("threshold", 38), p.get("flip_x", False))
        ys, xs = np.nonzero(m)
        p["mask_bbox"] = [int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())]
        p["mask_px"] = int(m.sum())
        Image.fromarray((m * 255).astype(np.uint8)).save(os.path.join(d, f"{view}_mask.png"))
        Image.fromarray(crop).save(os.path.join(d, f"{view}_crop.png"))
        chk = np.concatenate([crop, np.repeat((m * 255).astype(np.uint8)[..., None], 3, -1)], 1)
        Image.fromarray(chk).resize((chk.shape[1] * 2, chk.shape[0] * 2), Image.NEAREST).save(os.path.join(d, f"{view}_mask_check.png"))
        print(view, "bbox", p["mask_bbox"], "px", p["mask_px"])
    json.dump(cal, open(cal_path, "w", encoding="utf-8"), indent=2)


if __name__ == "__main__":
    main(sys.argv[1])
