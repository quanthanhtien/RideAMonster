"""Blueprint validation. Pure Python, no third-party packages (works inside Blender).

validate(raw_blueprint) -> ValidationResult with .ok, .errors, .warnings, .cube_count, .expanded
Errors block building; warnings are reported but allowed.

Both formats (see blueprint_loader): fields, ids/names, style + geometry mode, part types (cube only),
colours (#RRGGBB), material references, vec3 values and limits, unique names, parent references
(root / pivots / parts, no cycles), mirror rules, cube count vs min / target / max.
v2 only (spec 2.0): the 3-tone palette + required colour keys, the required Pivot_* empties,
limbs/horns/tails built from rotated segments (not mostly 0-rotation), and no single long box
standing in for a whole arm, leg or horn.
"""
import json
import os
import re
import sys

_HERE = os.path.dirname(os.path.abspath(__file__))
if _HERE not in sys.path: sys.path.insert(0, _HERE)
from blueprint_loader import DITHER_FACES, expand, is_v2, load_config, root_token   # noqa: E402
import geometry   # noqa: E402

NAME_RE = re.compile(r"^[A-Za-z][A-Za-z0-9_]*$")
ID_RE = re.compile(r"^[a-z][a-z0-9_]{1,63}$")
HEX_RE = re.compile(r"^#[0-9A-Fa-f]{6}$")
PIVOT_CATEGORIES = {"body", "head", "jaw", "arm", "leg", "tail", "decoration", "group"}
TOP_KEYS = {"id", "name", "description", "style", "geometry_mode", "cube_count_min", "cube_count_target", "cube_count_max",
            "body_plan", "colors", "pivots", "parts", "schema_version", "root_name", "reference"}
PART_KEYS_V1 = {"name", "type", "parent", "position", "rotation", "scale", "material", "role", "mirror", "visible", "notes"}
PART_KEYS_V2 = {"name", "type", "parent", "position", "rotation", "dimensions", "material", "role", "mirror_x", "visible", "notes", "dither"}
PIVOT_KEYS_V1 = {"name", "parent", "position", "category", "mirror", "notes"}
PIVOT_KEYS_V2 = {"name", "parent", "position", "category", "mirror_x", "notes"}
FORBIDDEN_WORDS = ("sphere", "cylinder", "cone", "capsule", "torus", "icosphere", "bevel", "subdiv", "mesh", "curve")
LONG_BOX_ROLES = ("arm", "forearm", "upper_arm", "leg", "thigh", "shin", "horn", "antler")


class ValidationResult:
    def __init__(self):
        self.errors, self.warnings = [], []
        self.cube_count = 0
        self.expanded = None
        self.version = 1

    @property
    def ok(self):
        return not self.errors

    def report(self):
        lines = [f"Blueprint valid: {'YES' if self.ok else 'NO'}  (format v{self.version})", f"Cube count: {self.cube_count}"]
        lines += [f"ERROR: {e}" for e in self.errors]
        lines += [f"WARNING: {w}" for w in self.warnings]
        return "\n".join(lines)


def _vec3(v):
    return isinstance(v, list) and len(v) == 3 and all(isinstance(x, (int, float)) and not isinstance(x, bool) for x in v)


def validate(bp, config=None):
    config = config or load_config()
    r = ValidationResult()
    E, W = r.errors.append, r.warnings.append
    if not isinstance(bp, dict):
        E("Blueprint must be a JSON object."); return r
    v2 = is_v2(bp); r.version = 2 if v2 else 1
    size_key = "dimensions" if v2 else "scale"
    mirror_key = "mirror_x" if v2 else "mirror"
    part_keys = PART_KEYS_V2 if v2 else PART_KEYS_V1
    pivot_keys = PIVOT_KEYS_V2 if v2 else PIVOT_KEYS_V1
    part_required = ["name", "type", "parent", "position", "rotation", size_key, "material", "role"]
    pivot_required = ["name", "parent", "position"] + ([] if v2 else ["category"])
    root = root_token(bp)

    # ---------- top level
    for k in ("id", "name", "style", "geometry_mode", "colors", "parts"):
        if k not in bp: E(f"Missing required field '{k}'.")
    for k in bp:
        if k not in TOP_KEYS: E(f"Unknown top-level field '{k}'.")
    if "id" in bp and not (isinstance(bp["id"], str) and ID_RE.match(bp["id"])):
        E(f"id '{bp.get('id')}' must be lowercase snake_case (letters, digits, _), 2-64 chars.")
    if bp.get("style", "roblox_cube_monster") not in ("roblox_cube_monster", "roblox_simulator_cube_monster"):
        E(f"style must be roblox_cube_monster or roblox_simulator_cube_monster, got '{bp.get('style')}'.")
    if bp.get("geometry_mode", "cube_only") != "cube_only":
        E(f"geometry_mode must be 'cube_only', got '{bp.get('geometry_mode')}'.")
    for k in ("cube_count_min", "cube_count_target", "cube_count_max"):
        if k in bp and not (isinstance(bp[k], int) and bp[k] > 0): E(f"{k} must be a positive integer.")

    # ---------- colours
    colors = bp.get("colors", {})
    if not isinstance(colors, dict) or not colors:
        E("colors must be an object of name -> '#RRGGBB'."); colors = {}
    for name, value in colors.items():
        if not (isinstance(value, str) and HEX_RE.match(value)): E(f"Color '{name}' = '{value}' is not '#RRGGBB'.")
    req = config.get("v2_required_color_keys", []) if v2 else config.get("required_color_keys", [])
    for k in req:
        if colors and k not in colors: E(f"colors is missing required key '{k}'" + (" (spec 2.0 needs the 3-tone primary_base/light/dark palette)." if v2 else "."))
    if len(colors) > config.get("max_palette_colors", 10):
        W(f"Palette has {len(colors)} colors (style asks for {'7-9' if v2 else '4-6'}).")

    raw_parts = bp.get("parts", [])
    raw_pivots = bp.get("pivots", [])
    if not isinstance(raw_parts, list) or not raw_parts: E("parts must be a non-empty list."); raw_parts = []
    if not isinstance(raw_pivots, list): E("pivots must be a list."); raw_pivots = []

    def check_item(it, kind, keys, required, idx):
        label = f"{kind}[{idx}] '{it.get('name', '?')}'" if isinstance(it, dict) else f"{kind}[{idx}]"
        if not isinstance(it, dict): E(f"{label} must be an object."); return False
        for k in required:
            if k not in it: E(f"{label}: missing required field '{k}'.")
        for k in it:
            if k not in keys: E(f"{label}: unknown field '{k}'" + (" (v2 blueprints use 'dimensions' and 'mirror_x')." if k in ("scale", "mirror") and v2 else "."))
        n = it.get("name")
        if n is not None and not (isinstance(n, str) and NAME_RE.match(n)):
            E(f"{label}: name must start with a letter and use only letters, digits and _.")
        if it.get(mirror_key) and isinstance(n, str):
            if v2 and not n.endswith("_L"): E(f"{label}: mirror_x=true needs the name to end with '_L' (the copy is named '_R').")
            if not v2 and "Left" not in n: E(f"{label}: mirror=true needs 'Left' in the name (the copy is named 'Right').")
        for k in ("position", "rotation", size_key):
            if k in it and not _vec3(it[k]): E(f"{label}: {k} must be 3 numbers.")
        if _vec3(it.get("position")) and any(abs(x) > config["position_limit"] for x in it["position"]):
            E(f"{label}: position is outside +/-{config['position_limit']} m.")
        return True

    for i, p in enumerate(raw_pivots):
        if check_item(p, "pivot", pivot_keys, pivot_required, i) and "category" in p and p["category"] not in PIVOT_CATEGORIES:
            E(f"pivot[{i}] '{p.get('name')}': category '{p.get('category')}' is not one of {sorted(PIVOT_CATEGORIES)}.")
    for i, p in enumerate(raw_parts):
        if not check_item(p, "part", part_keys, part_required, i): continue
        label = f"part[{i}] '{p.get('name', '?')}'"
        t = p.get("type")
        if t != "cube":
            hint = " (forbidden primitive)" if isinstance(t, str) and any(w in t.lower() for w in FORBIDDEN_WORDS) else ""
            E(f"{label}: type '{t}' is not allowed{hint}; only 'cube' is supported.")
        if "material" in p and colors and p["material"] not in colors:
            E(f"{label}: material '{p['material']}' is not a key in colors.")
        if "dither" in p:
            d = p["dither"]
            if not v2: E(f"{label}: 'dither' is only supported in v2 blueprints.")
            elif not isinstance(d, dict) or not isinstance(d.get("faces"), list) or not d["faces"]:
                E(f"{label}: dither must be {{\"faces\": [...], \"count\": n}}.")
            else:
                bad = [f for f in d["faces"] if f not in DITHER_FACES]
                if bad: E(f"{label}: dither faces {bad} not in {sorted(DITHER_FACES)}.")
                if not (isinstance(d.get("count", 3), int) and 1 <= d.get("count", 3) <= 6): E(f"{label}: dither count must be 1-6.")
        if _vec3(p.get(size_key)):
            lo = config["dimension_min"]; hi = config.get("v2_dimension_max", config["dimension_max"]) if v2 else config["dimension_max"]
            if any(x < lo for x in p[size_key]): E(f"{label}: every dimension must be >= {lo} m (got {p[size_key]}).")
            if any(x > hi for x in p[size_key]): E(f"{label}: every dimension must be <= {hi} m (got {p[size_key]}).")
    if r.errors:
        return r

    # ---------- after expansion: names, parents, counts
    ex = expand(bp, config); r.expanded = ex
    names = {}
    for kind in ("pivots", "parts"):
        for it in ex[kind]:
            if it["name"] in names or it["name"] == root: E(f"Duplicate name '{it['name']}'.")
            names[it["name"]] = kind
    parent_of = {it["name"]: it["parent"] for kind in ("pivots", "parts") for it in ex[kind]}
    for n, par in parent_of.items():
        if par != root and par not in names: E(f"'{n}': parent '{par}' does not exist (use '{root}' or a pivot/part name).")
    for n in parent_of:
        seen, cur = set(), n
        while cur in parent_of:
            if cur in seen: E(f"Parent cycle involving '{n}'."); break
            seen.add(cur); cur = parent_of[cur]
    r.cube_count = len(ex["parts"])
    if r.cube_count > ex["cube_count_max"]:
        E(f"Cube count {r.cube_count} exceeds cube_count_max {ex['cube_count_max']}.")
    elif r.cube_count < ex["cube_count_min"]:
        E(f"Cube count {r.cube_count} is below cube_count_min {ex['cube_count_min']}" + (" (spec 2.0 voxel-cluster style needs 65+)." if v2 else "."))
    elif r.cube_count > ex["cube_count_target"]:
        W(f"Cube count {r.cube_count} is above the target {ex['cube_count_target']} (allowed, max {ex['cube_count_max']}).")
    cats = {p["category"] for p in ex["pivots"]}
    for c in ("head", "body"):
        if c not in cats: W(f"No '{c}' pivot: that part can't be animated on its own.")

    if v2:
        for pv in config.get("v2_required_pivots", []):
            if pv not in names or names[pv] != "pivots": E(f"Missing required pivot '{pv}'.")
        rot_roles = config.get("v2_rotation_required_roles", [])
        organic = [p for p in ex["parts"] if any(rr in p["role"] for rr in rot_roles)]
        flat = [p["name"] for p in organic if all(abs(a) < 1e-6 for a in p["rotation"])]
        if organic and len(flat) > 0.5 * len(organic):
            E(f"{len(flat)}/{len(organic)} limb/horn/tail/claw parts have zero rotation; spec 2.0 needs angled segments (e.g. {flat[:4]}).")
        elif flat:
            W(f"{len(flat)} limb/horn/tail parts have zero rotation: {flat[:6]}")
        lim = config.get("single_box_limb_max_length", 1.4)
        for p in ex["parts"]:
            if any(rr in p["role"] for rr in LONG_BOX_ROLES) and max(p["scale"]) > lim:
                E(f"'{p['name']}' ({p['role']}) is a single {max(p['scale']):.2f} m box; split it into segments (max {lim} m).")
        # connectivity (spec 5.0): structural cubes all touch one body; accents may float proud
        ratio = config.get("joint_min_overlap_ratio", geometry.JOINT_MIN_RATIO)
        boxes = geometry.blueprint_boxes(ex)
        jr = geometry.joint_report(boxes, ratio, tuple(config.get("accent_roles", geometry.ACCENT_ROLES)))
        r.joints = jr
        if jr["gaps"]:
            E(f"{len(jr['gaps'])} cubes overlap their neighbours by less than {int(ratio * 100)}% (gaps at joints): "
              + ", ".join(f"{n} ({v:.2f})" for n, v in jr["gaps"][:10]))
        if jr["coplanar"]:
            W(f"{len(jr['coplanar'])} cube pairs share a face plane (Cycles shows black streaks there; offset one by >= 0.01 m): "
              + ", ".join(f"{x}/{y}" for x, y in jr["coplanar"][:8]))
        if len(jr["clusters"]) > 1:
            loose = jr["clusters"][1:]
            E(f"{len(loose)} structural cube groups do not touch the main body: "
              + "; ".join(", ".join(c[:4]) + (" ..." if len(c) > 4 else "") for c in loose[:6]))
        _face_and_antlers(ex, boxes, config, E, W)
    return r


def _corners(box):
    c, ax, h = box[0], box[1], box[2]
    return [[c[k] + sx * h[0] * ax[0][k] + sy * h[1] * ax[1][k] + sz * h[2] * ax[2][k] for k in range(3)]
            for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]


def _face_and_antlers(ex, boxes, config, E, W):
    """Spec 5.0 section 6: 7-layer expressive face + wide-spreading antlers."""
    import math
    parts = ex["parts"]
    under = {}
    parent = {it["name"]: it["parent"] for it in ex["pivots"] + parts}

    def ancestors(n):
        out = []
        while n in parent: n = parent[n]; out.append(n)
        return out
    head = [p for p in parts if "Pivot_Head" in ancestors(p["name"])]
    if not head: return
    roles = [p["role"].lower() for p in head]
    missing = [layer for layer, keys in config.get("face_layers", {}).items() if not any(any(k in r for k in keys) for r in roles)]
    if missing: E(f"Face is missing expressive layers {missing} (spec 5.0 needs brow, eyes, snout, nose, jaw, fangs, cheek tufts and a crest).")
    fangs = [p for p in head if any(k in p["role"].lower() for k in ("tooth", "fang", "tusk"))]
    if 0 < len(fangs) < 2: E("Only one fang/tusk; spec 5.0 needs 2-4.")
    brows = [p for p in head if "brow" in p["role"].lower()]
    if brows and not any(4.5 <= max(abs(a) for a in p["rotation"]) <= 14 for p in brows):
        W("No brow block is angled 5-12 deg (scowl).")
    eyes = [p for p in head if p["role"].lower() == "eye"]
    if brows and eyes:
        bfront = min(min(c[1] for c in _corners(boxes[p["name"]])) for p in brows)
        efront = min(min(c[1] for c in _corners(boxes[p["name"]])) for p in eyes)
        btop_eye = max(max(c[2] for c in _corners(boxes[p["name"]])) for p in eyes)
        bbottom = min(min(c[2] for c in _corners(boxes[p["name"]])) for p in brows)
        if bfront > efront - 0.04: W("Brow does not overhang the eyes (brow front should be >= 4 cm in front of the eyes).")
        if btop_eye > bbottom + 0.12: W("Eyes sit above the brow line; tuck them under the brow shadow.")
    tusks = [p for p in fangs if p["name"].endswith(("_L", "_R"))]
    if tusks and not any(4 <= abs(p["rotation"][1]) or 4 <= abs(p["rotation"][2]) for p in tusks):
        W("Fangs/tusks have no outward tilt (5-10 deg).")
    ant = [p for p in parts if "antler" in p["role"].lower()]
    if ant:
        shoulder = [p for p in parts if "shoulder" in p["role"].lower()]
        spread = max(abs(c[0]) for p in ant for c in _corners(boxes[p["name"]]))
        if shoulder:
            sw = max(abs(c[0]) for p in shoulder for c in _corners(boxes[p["name"]]))
            if spread < sw * 0.95:
                E(f"Antlers are too narrow: spread {spread:.2f} m vs shoulders {sw:.2f} m (spec 5.0: match or exceed shoulder width).")
        for side in ("_L", "_R"):
            seg = [p for p in ant if p["name"].endswith(side)]
            if not seg: continue
            hc = boxes[head[0]["name"]][0]
            base = min(seg, key=lambda p: sum((boxes[p["name"]][0][k] - hc[k]) ** 2 for k in range(3)))
            b = boxes[base["name"]]
            longest = max(range(3), key=lambda i: b[2][i])
            tilt = math.degrees(math.acos(min(1.0, abs(b[1][longest][2]))))
            if tilt < 40: E(f"{base['name']}: the antler starts straight up ({tilt:.0f} deg from vertical); spread it outward 40-65 deg first.")


V6_REQUIRED = ("id", "version", "body_plan", "geometry_mode", "unit", "landmarks", "modules", "palette", "reference_manifest")
V6_MANIFEST = ("character_reference", "style_reference", "map_reference", "rejected_reference")


def validate_v6(bp):
    """Spec 6.0 section 11 blueprint contract (mirrors schemas/monster_blueprint_v6.schema.json, no jsonschema
    dependency so it also runs inside Blender). Returns a list of errors (empty = valid). The anatomy solver then
    enforces roles, unique ids, referential integrity and acyclic graphs while it resolves the parts."""
    import anatomy_math as am
    import anatomy_solver
    E = []
    if not isinstance(bp, dict): return ["blueprint must be a JSON object"]
    for k in V6_REQUIRED:
        if k not in bp: E.append(f"missing required key '{k}'")
    if E: return E
    if not re.match(r"^6\.\d+$", str(bp["version"])): E.append(f"version must be '6.x' (V5 files are migrated, never overwritten), got {bp['version']!r}")
    if not re.match(r"^[a-z][a-z0-9_]*$", str(bp["id"])): E.append("id must be snake_case")
    if bp["geometry_mode"] not in anatomy_solver.GEOMETRY_MODES: E.append(f"unknown geometry_mode '{bp['geometry_mode']}'")
    elif bp["geometry_mode"] == "deformed_cube" and not bp.get("deformed_cube_approved_by_user"):
        E.append("geometry_mode 'deformed_cube' is opt-in: needs deformed_cube_approved_by_user = true")
    if bp["unit"] != "head_width": E.append("unit must be 'head_width'")
    h = bp.get("H_m", 1.0)
    if not isinstance(h, (int, float)) or not h > 0: E.append("H_m must be a number > 0")
    if not isinstance(bp["landmarks"], dict) or not bp["landmarks"]: E.append("landmarks must be a non-empty object")
    else:
        for n, v in bp["landmarks"].items():
            if not am.finite_vec3(v): E.append(f"landmark '{n}' must be exactly 3 finite numbers")
    mods = bp["modules"]
    if not isinstance(mods, dict) or "blockout" not in mods: E.append("modules.blockout is required")
    pal = bp["palette"]
    for k, hx in (pal.items() if isinstance(pal, dict) else []):
        if not re.match(r"^#[0-9A-Fa-f]{6}$", str(hx)): E.append(f"palette '{k}' must be #RRGGBB")
    for k in V6_MANIFEST:
        if k not in bp["reference_manifest"]: E.append(f"reference_manifest.{k} missing (use [] when there is none)")
    for k in ("character_reference", "style_reference", "map_reference", "rejected_reference"):
        for p in bp["reference_manifest"].get(k, []):
            if not os.path.exists(os.path.join(os.path.dirname(_HERE), p)): E.append(f"reference file not found: {p} (blocker: add the image or remove the entry)")
    if E: return E
    try:
        res = anatomy_solver.solve(bp, "final")
        bad_mat = sorted({p["material"] for p in res["parts"]} - set(pal))
        if bad_mat: E.append(f"materials not in palette: {bad_mat}")
        b = bp.get("budget", {"max": 115})
        lockp = os.path.join(os.path.dirname(_HERE), "config", "style_lock", "style_lock.json")
        painted = set(json.load(open(lockp, encoding="utf-8"))["colour_rules"].get("painted_features", [])) if os.path.exists(lockp) else set()
        res["cube_count"] = sum(1 for p in res["parts"] if p["role"] not in painted)   # painted features add no geometry
        if res["cube_count"] > b.get("max", 115): E.append(f"cube count {res['cube_count']} > max {b.get('max', 115)}")
    except (am.SolverError, KeyError, TypeError, ValueError) as e:
        E.append(f"solver rejected the blueprint: {e}")
    return E


if __name__ == "__main__":
    import json as _json
    from blueprint_loader import load_blueprint
    bad = 0
    for path in sys.argv[1:]:
        with open(path, encoding="utf-8") as _f: _raw = _json.load(_f)
        if str(_raw.get("version", "")).startswith("6"):
            errs = validate_v6(_raw)
            print(f"== {path} (v6)\n" + ("\n".join(f"ERROR: {e}" for e in errs) if errs else "OK") + "\n")
            bad += 1 if errs else 0
            continue
        try:
            res = validate(load_blueprint(path))
            print(f"== {path}\n{res.report()}\n")
            bad += 0 if res.ok else 1
        except ValueError as e:
            print(f"== {path}\nERROR: {e}\n"); bad += 1
    sys.exit(1 if bad else 0)
