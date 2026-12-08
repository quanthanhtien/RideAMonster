"""Reference analysis / proportion map (spec 6.0 + reference-first revision 21/11/2026).

    python -I -X utf8 tools/reference_proportion_map.py references/monster_reference/purple_antler_brute

For every calibrated panel (front, side, three_quarter) reads <view>_mask.png and writes proportion_map.json:
bbox, width/height ratio, fill, width profile over 12 height bands, feature widths (horn spread, head band,
shoulder band, arm span, leg spacing) in head widths H and annotated landmarks relative to the bbox; plus
proportion_map.png (black silhouettes with the bands and landmarks drawn) for review.
H scale: front panel H_px = 54 (cranium front block, hand-measured). The other panels are scaled so the whole
monster has the same height as in the front panel (assumption recorded in the json: perspective panels make it approximate).
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "validation"))
import silhouette_metrics as sm   # noqa: E402


def main(d):
    cal = json.load(open(os.path.join(d, "calibration.json"), encoding="utf-8"))
    H_front = cal.get("landmarks_2d", {}).get("front", {}).get("H_px", 54)
    masks = {v: np.asarray(Image.open(os.path.join(d, f"{v}_mask.png")).convert("L")) > 127 for v in cal["panels"]}
    fb = sm.bbox(masks["front"]); front_h = fb[3] - fb[1]
    out = {"_how": "silhouette masks (BiRefNet) + hand landmarks; H = cranium width; non-front panels scaled to the front height",
           "views": {}}
    tiles = []
    for v, m in masks.items():
        b = sm.bbox(m)
        H_px = H_front * (b[3] - b[1]) / front_h
        lms = {k: tuple(x) for k, x in cal.get("landmarks_2d", {}).get(v, {}).get("points", {}).items()}
        pm = sm.proportion_map(m, H_px, lms or None)
        pm["H_px"] = round(H_px, 2)
        out["views"][v] = pm
        img = Image.fromarray(np.where(m, 0, 255).astype(np.uint8)).convert("RGB")
        dr = ImageDraw.Draw(img)
        x0, y0, x1, y1 = b
        dr.rectangle([x0, y0, x1 - 1, y1 - 1], outline=(0, 160, 255))
        for k, (lo, hi) in sm.FEATURE_BANDS.items():
            if k == "arm_span": continue
            ya, yb = y1 - hi * (y1 - y0), y1 - lo * (y1 - y0)
            dr.line([x0, ya, x1, ya], fill=(255, 120, 0)); dr.text((x1 + 2, ya), k, fill=(255, 120, 0))
        for n, (x, y) in lms.items():
            dr.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(255, 0, 60))
        tiles.append(img.resize((int(img.width * 300 / img.height), 300)))
    W = sum(t.width for t in tiles) + 20 * len(tiles)
    sheet = Image.new("RGB", (W, 300), "white"); x = 0
    for t in tiles: sheet.paste(t, (x, 0)); x += t.width + 20
    sheet.save(os.path.join(d, "proportion_map.png"))
    json.dump(out, open(os.path.join(d, "proportion_map.json"), "w", encoding="utf-8"), indent=2)
    for v, pm in out["views"].items():
        print(v, "W/H", pm["width_to_height"], "size H", pm["width_H"], "x", pm["height_H"], pm["features_H"])


if __name__ == "__main__":
    main(sys.argv[1])
