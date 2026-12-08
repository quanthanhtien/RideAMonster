"""Palette from a reference image (style lock "chunky_lowpoly_block_v1" colour rules).

    python -I -X utf8 tools/extract_palette.py <reference_dir> [--write <blueprint.json>]

Uses the calibrated panels (calibration.json crops + <view>_mask.png, background removed) so only character pixels count.
k-means (12 clusters) -> clusters sorted into families by hue/saturation/value:
  main ramp (the body colour family with the largest area) -> 4 tones shadow / base / light / highlight: the family's pixels
    sorted by luminance, cut at the locked tone shares (31/30/22/17 %), mean colour per band
  families = saturated clusters grouped by hue gaps > 25 deg; low-saturation glare clusters are ignored
  accent ramp (the second largest saturated family)       -> 3 tones cyan_shadow / cyan / cyan_tip (the key names are
                                                             fixed by the generator; the colours can be any hue)
  yellow-ish small family -> yellow + eye (eye a touch more saturated), near-white -> teeth, very dark -> mouth
Prints the palette, family area shares and writes it into the blueprint with --write (keeps palette_source).
"""
import colorsys
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy.cluster.vq import kmeans2


def hexc(c): return "#%02X%02X%02X" % tuple(int(round(x)) for x in c)


def main(d, write=None):
    cal = json.load(open(os.path.join(d, "calibration.json"), encoding="utf-8"))
    sheet = np.asarray(Image.open(os.path.join(d, cal["source"])).convert("RGB")).astype(float)
    px = []
    for view, p in cal["panels"].items():
        x0, y0, x1, y1 = p["crop"]
        crop = sheet[y0:y1, x0:x1]
        m = np.asarray(Image.open(os.path.join(d, f"{view}_mask.png")).convert("L")) > 127
        if p.get("flip_x"): m = m[:, ::-1]
        m = m[:crop.shape[0], :crop.shape[1]]
        px.append(crop[m])
    P = np.concatenate(px)
    rng = np.random.default_rng(1)
    P = P[rng.choice(len(P), min(60000, len(P)), replace=False)]
    cent, lab = kmeans2(P, 12, seed=3, minit="++")
    share = np.bincount(lab, minlength=12) / len(lab)
    info = []
    for c, s in zip(cent, share):
        h, sa, v = colorsys.rgb_to_hsv(*(c / 255))
        info.append({"rgb": c, "share": float(s), "h": h * 360, "s": sa, "v": v})
    fams = {}
    colour = []
    for i in info:
        if i["v"] < 0.2: fams.setdefault("dark", []).append(i)
        elif i["s"] < 0.2 and i["v"] > 0.8: fams.setdefault("white", []).append(i)
        elif 35 <= i["h"] <= 75 and i["s"] > 0.35: fams.setdefault("yellow", []).append(i)
        elif i["s"] >= 0.35: colour.append(i)           # low-saturation clusters = glare / shading, not ramp colours
    colour.sort(key=lambda i: i["h"])                   # colour families = runs of clusters separated by hue gaps > 25 deg
    gi = 0
    for k, i in enumerate(colour):
        if k and i["h"] - colour[k - 1]["h"] > 25: gi += 1
        fams.setdefault(f"hue{gi}", []).append(i)
    if len(colour) > 1 and (colour[0]["h"] + 360 - colour[-1]["h"]) <= 25:   # wrap-around (reds)
        fams["hue0"] += fams.pop(f"hue{gi}")
    big = sorted([k for k in fams if k.startswith("hue")], key=lambda k: -sum(i["share"] for i in fams[k]))
    def ramp(k, n):
        lum = lambda i: 0.299 * i["rgb"][0] + 0.587 * i["rgb"][1] + 0.114 * i["rgb"][2]
        cs = sorted(fams[k], key=lambda i: -i["share"])
        if len(cs) >= n:                              # the n largest-area clusters of the family, dark -> light
            return [hexc(i["rgb"]) for i in sorted(cs[:n], key=lum)]
        base = cs[len(cs) // 2]["rgb"]
        return [hexc(np.clip(base * f, 0, 255)) for f in np.linspace(0.6, 1.25, n)]
    # pixel-band ramps: every pixel joins its cluster's family; inside a family, pixels sorted by luminance are cut at the
    # LOCKED tone shares and each band's mean colour is one tone -> the image's own light/dark spread, in the style's proportions
    lock = json.load(open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "config", "style_lock", "style_lock.json"), encoding="utf-8"))
    sh = lock["colour_rules"]["tone_shares"]
    fam_of = {}
    for k, lst in fams.items():
        for i in lst: fam_of[id(i)] = k
    pix_fam = np.array([fam_of.get(id(info[l]), "") for l in lab])
    lumP = P @ np.array([0.299, 0.587, 0.114])
    def band_ramp(k, shares):
        sel = pix_fam == k
        q, l = P[sel], lumP[sel]
        o = np.argsort(l); q = q[o]
        cuts = (np.cumsum([0] + list(shares)) * len(q)).astype(int)
        return [hexc(q[cuts[j]:max(cuts[j] + 1, cuts[j + 1])].mean(0)) for j in range(len(shares))]
    main_r = band_ramp(big[0], sh["main"])
    acc_r = band_ramp(big[1], sh["accent"]) if len(big) > 1 else ramp(big[0], 3)
    pal = dict(zip(["shadow", "base", "light", "highlight"], main_r)) | dict(zip(["cyan_shadow", "cyan", "cyan_tip"], acc_r))
    yel = max(fams.get("yellow", []), key=lambda i: i["share"], default=None)
    pal["yellow"] = hexc(yel["rgb"]) if yel else "#FAE351"
    pal["eye"] = pal["yellow"]
    wh = max(fams.get("white", []), key=lambda i: i["share"], default=None)
    pal["teeth"] = hexc(wh["rgb"]) if wh else "#FFF6E6"
    dk = min(fams.get("dark", []), key=lambda i: i["v"], default=None)
    pal["mouth"] = hexc(dk["rgb"]) if dk else "#1E0E33"
    shares = {"main": round(sum(i["share"] for i in fams[big[0]]), 3), "accent": round(sum(i["share"] for i in fams[big[1]]), 3) if len(big) > 1 else 0,
              "yellow": round(sum(i["share"] for i in fams.get("yellow", [])), 3)}
    print(json.dumps({"palette": pal, "family_shares": shares}, indent=1))
    if write:
        bp = json.load(open(write, encoding="utf-8"))
        bp["palette"] = pal
        bp["palette_source"] = f"tools/extract_palette.py on {d} (k-means 12, main/accent ramps), shares {shares}"
        json.dump(bp, open(write, "w", encoding="utf-8"), indent=2)
        print("written to", write)


if __name__ == "__main__":
    a = sys.argv[1:]
    main(a[0], a[a.index("--write") + 1] if "--write" in a else None)
