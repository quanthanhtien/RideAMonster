"""Phase 1 acceptance tests (plain Python, no Blender):  python tests/test_validator.py
- the example blueprint loads and validates (24 cubes after mirroring);
- each broken variant is rejected with the expected readable message."""
import copy
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "generator"))
from blueprint_loader import load_blueprint, expand          # noqa: E402
from blueprint_validator import validate                     # noqa: E402

EXAMPLE = os.path.join(ROOT, "blueprints", "examples", "purple_cube_beast.json")
base = load_blueprint(EXAMPLE)


def variant(fn):
    bp = copy.deepcopy(base); fn(bp); return bp


def part(bp, name):
    return next(p for p in bp["parts"] if p["name"] == name)


CASES = [
    ("sphere part", lambda b: part(b, "MainHead").update(type="sphere"), "forbidden primitive"),
    ("cylinder part", lambda b: part(b, "TailBase").update(type="cylinder"), "only 'cube' is supported"),
    ("missing scale", lambda b: part(b, "Torso").pop("scale"), "missing required field 'scale'"),
    ("bad colour", lambda b: b["colors"].update(primary="purple"), "is not '#RRGGBB'"),
    ("unknown material", lambda b: part(b, "Torso").update(material="gold"), "is not a key in colors"),
    ("unknown parent", lambda b: part(b, "Torso").update(parent="Spine"), "does not exist"),
    ("duplicate name", lambda b: b["parts"].append(copy.deepcopy(part(b, "Torso"))), "Duplicate name 'Torso'"),
    ("mirror without Left", lambda b: part(b, "Torso").update(mirror=True), "needs 'Left' in the name"),
    ("too many cubes", lambda b: b.update(cube_count_max=20), "exceeds cube_count_max"),
    ("zero dimension", lambda b: part(b, "Torso").update(scale=[1, 0, 1]), "must be >="),
    ("wrong geometry mode", lambda b: b.update(geometry_mode="free"), "geometry_mode must be 'cube_only'"),
    ("bevel field", lambda b: part(b, "Torso").update(bevel=0.1), "unknown field 'bevel'"),
    ("bad vec3", lambda b: part(b, "Torso").update(position=[0, 1]), "position must be 3 numbers"),
    ("missing id", lambda b: b.pop("id"), "Missing required field 'id'"),
    ("parent cycle", lambda b: [p for p in b["pivots"] if p["name"] == "Head"][0].update(parent="Jaw"), "cycle"),
]


def main():
    failures = 0
    res = validate(base)
    ok = res.ok and res.cube_count == 24
    print(f"[{'PASS' if ok else 'FAIL'}] example valid, cubes={res.cube_count}  warnings={res.warnings}")
    failures += 0 if ok else 1
    ex = expand(base)
    names = [p["name"] for p in ex["parts"]]
    ok = "RightEye" in names and "RightHand" in names and [p for p in ex["parts"] if p["name"] == "RightEye"][0]["position"][0] < 0
    print(f"[{'PASS' if ok else 'FAIL'}] mirroring creates Right* copies with negated X")
    failures += 0 if ok else 1
    for label, fn, expect in CASES:
        r = validate(variant(fn))
        hit = (not r.ok) and any(expect in e for e in r.errors)
        print(f"[{'PASS' if hit else 'FAIL'}] rejects {label}: {r.errors[0] if r.errors else 'NO ERROR'}")
        failures += 0 if hit else 1
    # bad JSON
    bad = os.path.join(ROOT, "tests", "invalid", "broken.json")
    with open(bad, "w") as f: f.write('{"id": "x", "parts": [ }')
    try:
        load_blueprint(bad); print("[FAIL] bad JSON accepted"); failures += 1
    except ValueError as e:
        print(f"[PASS] rejects bad JSON: {e}")
    print(f"\n{'ALL PASSED' if not failures else f'{failures} FAILED'}")
    return failures


if __name__ == "__main__":
    sys.exit(1 if main() else 0)
