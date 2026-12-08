"""Load a monster blueprint JSON and expand it into the exact list of pivots and cubes to build.

Pure Python (no bpy) so it runs both in Blender and from the command line.

Two blueprint formats
- v2 (spec 2.0, detected by "schema_version": 2 or parts using "dimensions"):
  positions/rotations are LOCAL to the parent, "dimensions" = full size, root is "Monster_Root"
  (or "root_name"), "mirror_x": true on an item whose name ends with "_L" also builds "_R"
  (local X negated, Y/Z rotation negated, a parent ending in "_L" becomes the "_R" one).
  Object names are used exactly as written.
- v1 (spec 1.0): positions are WORLD-space cube centres, "scale" = full size, root token "Root",
  "mirror": true on a name containing "Left" builds "Right". Object names get a "<IdPascal>_" prefix.

Voxel surface dithering (v2): a part with "dither": {"faces": ["top", "front", "outer"], "count": 3}
gets tonal plates in primary_light / primary_dark (primary_base when the part already uses one of
those) laid in a staggered checker on each listed face, sunk 0.02 m and standing "proud" (default 0.06 m,
spec 5.0 step-outs of 0.05-0.15) out of the surface
and parented to the part so they follow its rotation. "outer" = +X for *_L parts, -X for *_R parts.
Plates are named <Stem>_Vox<Face><k>[_L|_R] with role "surface_plate" and count towards the cube count.

expand() returns the blueprint with defaults applied, mirrors added and, for both formats, the
internal keys: _v2 (bool), _coords ("local" | "world"), _root (root token used in "parent").
Every expanded part has "scale" (= dimensions).
"""
import copy
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

DITHER_FACES = {"top": (2, 1), "bottom": (2, -1), "front": (1, -1), "back": (1, 1), "left": (0, 1), "right": (0, -1),
                "outer": (0, None), "inner": (0, None)}
PLATE_THICKNESS = 0.04
PIVOT_CATEGORY_BY_NAME = [("jaw", "jaw"), ("head", "head"), ("arm", "arm"), ("leg", "leg"), ("tail", "tail"), ("body", "body")]


def load_config(name="generator_config.json"):
    with open(os.path.join(ROOT, "config", name), encoding="utf-8") as f:
        return json.load(f)


def load_blueprint(path):
    """Read the JSON file. Raises ValueError with a readable message on bad JSON."""
    try:
        with open(path, encoding="utf-8") as f:
            return json.load(f)
    except json.JSONDecodeError as e:
        raise ValueError(f"{os.path.basename(path)}: invalid JSON at line {e.lineno}, column {e.colno}: {e.msg}") from None


def is_v2(bp):
    if not isinstance(bp, dict): return False
    if bp.get("schema_version") == 2: return True
    return any(isinstance(p, dict) and "dimensions" in p for p in bp.get("parts", []) or [])


def root_token(bp):
    return bp.get("root_name", "Monster_Root") if is_v2(bp) else "Root"


def infer_category(name):
    low = name.lower()
    for key, cat in PIVOT_CATEGORY_BY_NAME:
        if key in low: return cat
    return "group"


def _mirror_v1(item):
    m = copy.deepcopy(item)
    m["name"] = item["name"].replace("Left", "Right")
    if "Left" in m.get("parent", ""): m["parent"] = m["parent"].replace("Left", "Right")
    p = m["position"]; m["position"] = [-p[0], p[1], p[2]]
    if "rotation" in m:
        r = m["rotation"]; m["rotation"] = [r[0], -r[1], -r[2]]
    m.pop("mirror", None); m["mirrored_from"] = item["name"]
    return m


def _mirror_v2(item):
    m = copy.deepcopy(item)
    m["name"] = item["name"][:-2] + "_R"
    par = m.get("parent", "")
    if par.endswith("_L"): m["parent"] = par[:-2] + "_R"
    p = m["position"]; m["position"] = [-p[0], p[1], p[2]]
    if "rotation" in m:
        r = m["rotation"]; m["rotation"] = [r[0], -r[1], -r[2]]
    m.pop("mirror_x", None); m["mirrored_from"] = item["name"]
    return m


def dither_plates(part):
    """Deterministic voxel plates for one expanded v2 part (see module doc)."""
    spec = part.get("dither")
    if not spec: return []
    name, d = part["name"], part["scale"]
    suffix = name[-2:] if name.endswith(("_L", "_R")) else ""
    stem = name[:-2] if suffix else name
    side = 1 if suffix == "_L" else -1 if suffix == "_R" else 0
    tones = [t for t in ("primary_light", "primary_dark") if t != part.get("material")]
    if len(tones) < 2: tones = tones + ["primary_base"]
    seed = sum(ord(ch) for ch in stem)
    out = []
    for face in spec["faces"]:
        axis, sign = DITHER_FACES[face]
        if face in ("outer", "inner"):
            if not side: continue
            sign = side if face == "outer" else -side
        u, v = [i for i in range(3) if i != axis]
        if d[v] > d[u]: u, v = v, u          # u = the longer edge of the face: 3 columns, 2 rows
        nu, nv = 3, 2
        cu, cv = d[u] / nu, d[v] / nv
        parity = (seed + axis) % 2
        cells = [(i, j) for j in range(nv) for i in range(nu) if (i + j) % 2 == parity][:spec.get("count", 3)]
        for k, (i, j) in enumerate(cells):
            pos, dim = [0.0, 0.0, 0.0], [0.0, 0.0, 0.0]
            stagger = (cu * 0.12) * (1 if j % 2 else -1)
            pos[u] = round(-d[u] / 2 + cu * (i + 0.5) + stagger, 4)
            pos[v] = round(-d[v] / 2 + cv * (j + 0.5), 4)
            proud = spec.get("proud", 0.06)
            pos[axis] = round(sign * (d[axis] / 2 + proud / 2 - 0.01), 4)
            dim[u] = round(cu * 0.82, 4); dim[v] = round(cv * 0.8, 4); dim[axis] = round(proud + 0.02, 4)
            out.append({"name": f"{stem}_Vox{face.capitalize()}{k + 1}{suffix}", "type": "cube", "parent": name,
                        "position": pos, "rotation": [0, 0, 0], "scale": dim, "material": tones[k % 2],
                        "role": "surface_plate", "generated_from": name})
    return out


def expand(bp, config=None):
    """Return a new dict with defaults applied and mirrored items added (deterministic order)."""
    config = config or load_config()
    out = copy.deepcopy(bp)
    v2 = is_v2(bp)
    out.setdefault("cube_count_target", config["cube_count_target"])
    out.setdefault("cube_count_max", config["cube_count_max"])
    if v2: out.setdefault("cube_count_min", config.get("cube_count_min", 1))
    else: out.setdefault("cube_count_min", 1)
    out.setdefault("pivots", [])
    out["_v2"] = v2
    out["_coords"] = "local" if v2 else "world"
    out["_root"] = root_token(bp)
    flag = "mirror_x" if v2 else "mirror"
    for key in ("pivots", "parts"):
        items = []
        for it in out.get(key, []):
            base = copy.deepcopy(it)
            mirror = base.pop(flag, False)
            if v2:
                if key == "parts" and "dimensions" in base: base["scale"] = base.pop("dimensions")
                if key == "pivots": base.setdefault("category", infer_category(base["name"]))
            items.append(base)
            if mirror:
                if v2 and base["name"].endswith("_L"): items.append(_mirror_v2(base))
                elif not v2 and "Left" in base["name"]: items.append(_mirror_v1(base))
        if v2 and key == "parts":
            items = items + [pl for it in items for pl in dither_plates(it)]
        out[key] = items
    return out
