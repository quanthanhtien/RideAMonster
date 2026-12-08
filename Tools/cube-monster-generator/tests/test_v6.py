"""Spec 6.0 section 17 required tests (pure Python, outside Blender):
    python -I -X utf8 tests/test_v6.py
Blender-side checks (mask vs raster, pivot smoke test, FBX re-import, export without cameras) run in main.run_v6
and are recorded in each validation_report.json."""
import copy
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [os.path.join(ROOT, "generator"), os.path.join(ROOT, "validation")]
import anatomy_math as am            # noqa: E402
import anatomy_solver                # noqa: E402
import blueprint_validator as bv     # noqa: E402
import deformed_cube_builder as dcb  # noqa: E402
import qa_v6                          # noqa: E402
import pose_validator                 # noqa: E402

BP = json.load(open(os.path.join(ROOT, "blueprints", "examples", "purple_antler_brute_v6.json"), encoding="utf-8"))
results = []


def test(name):
    def deco(fn):
        try: fn(); results.append((name, True, ""))
        except Exception as e: results.append((name, False, f"{type(e).__name__}: {e}"))   # noqa: BLE001
        return fn
    return deco


def raises(fn, exc=am.SolverError):
    try: fn()
    except exc: return
    raise AssertionError("expected an error")


def close(a, b, tol=1e-9):
    assert all(abs(x - y) <= tol for ra, rb in zip(a, b) for x, y in zip(ra, rb)), (a, b)


@test("segment of zero length is rejected")
def _(): raises(lambda: am.segment([1, 2, 3], [1, 2, 3], 0.5, 0.5))


@test("segment pointing -Z (anti-parallel to +Z) is valid, right-handed, long axis on Z")
def _():
    m, s = am.segment([0, 0, 1], [0, 0, 0], 0.4, 0.3, 0.1)
    assert abs(am.axis(m, 2)[2] + 1) < 1e-9 and abs(am.det3(am.rot3(m)) - 1) < 1e-9 and abs(s[2] - 1.1) < 1e-9


@test("segment parallel to the reference axis still gets a stable roll")
def _():
    m, _ = am.segment([0, 0, 0], [2, 0, 0], 0.4, 0.3)
    assert abs(am.det3(am.rot3(m)) - 1) < 1e-9


@test("mirror twice restores the matrix, keeps det = +1")
def _():
    m, _ = am.segment([0.3, -0.2, 1.0], [1.1, 0.4, 0.2], 0.4, 0.3)
    close(am.mirror(am.mirror(m)), m)
    assert abs(am.det3(am.rot3(am.mirror(m))) - 1) < 1e-9


@test("nested parent conversion keeps the world transform")
def _():
    res = anatomy_solver.solve(BP, "final")
    pos = {p["name"]: p["position"] for p in res["pivots"]}
    for p in res["parts"][:40]:
        local = am.mul(am.inv_rigid(am.translation(pos[p["owner"]])), p["matrix"])
        close(am.mul(am.translation(pos[p["owner"]]), local), p["matrix"], 1e-9)
    W = pose_validator.pivot_worlds(res["pivots"], {})
    for n, m in W.items():
        if n != "Monster_Root": close([[m[i][3]] for i in range(3)], [[x] for x in pos[n]], 1e-9)


@test("missing socket (accent host) is rejected")
def _():
    bp = copy.deepcopy(BP); bp["params"]["limbs"]["accents"][0]["host"] = "No_Such_Part"
    raises(lambda: anatomy_solver.solve(bp, "final"))


@test("narrow antlers are rejected")
def _():
    bp = copy.deepcopy(BP)
    for k, v in bp["params"]["antlers"]["nodes"].items(): v[0] = 0.33 + (v[0] - 0.33) * 0.3; v[2] = v[2] * 1.2
    rep, _ = qa_v6.evaluate(bp, "final", ROOT)
    assert rep["hard_failures"] and any("antler" in e for e in rep["hard_failures"]), rep["hard_failures"]


@test("eyes hidden behind the brow are rejected")
def _():
    bp = copy.deepcopy(BP)
    for p in bp["params"]["face"]["parts"]:
        if p["id"] == "Brow_L": p["center"] = [0.25, -0.62, 0.08]; p["size"] = [0.55, 0.12, 0.34]
    rep, _ = qa_v6.evaluate(bp, "final", ROOT)
    assert any("eyes visible front" in e for e in rep["hard_failures"]), rep["hard_failures"]


@test("disconnected accent is rejected")
def _():
    bp = copy.deepcopy(BP)
    bp["params"]["limbs"]["accents"][3]["sink"] = -2.0          # stud pushed 2 H off its shoulder
    rep, _ = qa_v6.evaluate(bp, "final", ROOT)
    assert any("connected cluster" in e or "socket" in e for e in rep["hard_failures"]), rep["hard_failures"]


@test("missing reference image is reported as a blocker")
def _():
    bp = copy.deepcopy(BP); bp["reference_manifest"]["character_reference"] = ["references/monster_reference/missing.png"]
    assert any("reference file not found" in e for e in bv.validate_v6(bp))
    bp2 = copy.deepcopy(BP); bp2["reference_manifest"].pop("calibration")
    rep, _ = qa_v6.evaluate(bp2, "final", ROOT)
    assert "reference calibration missing" in rep["hard_failures"]


@test("same seed / blueprint reproduces the same resolved model")
def _():
    a, b = anatomy_solver.solve(BP, "final"), anatomy_solver.solve(copy.deepcopy(BP), "final")
    assert anatomy_solver.resolved_hash(a) == anatomy_solver.resolved_hash(b)


@test("deformed_cube is rejected by default; frustum checks work when opted in")
def _():
    bp = copy.deepcopy(BP); bp["geometry_mode"] = "deformed_cube"
    raises(lambda: anatomy_solver.solve(bp, "final"))
    assert any("opt-in" in e for e in bv.validate_v6(bp))
    assert dcb.check(dcb.frustum_vertices(0.5, 0.5, 0.3, 0.3, 1.0)) == []
    raises(lambda: dcb.frustum_vertices(0.5, 0.5, 0, 0.3, 1.0))


@test("unknown geometry mode / module / role is rejected")
def _():
    bp = copy.deepcopy(BP); bp["geometry_mode"] = "sphere"; raises(lambda: anatomy_solver.solve(bp))
    bp = copy.deepcopy(BP); bp["modules"]["face"] = "nope"; raises(lambda: anatomy_solver.solve(bp))
    bp = copy.deepcopy(BP); bp["params"]["face"]["parts"][1]["role"] = "wing"; raises(lambda: anatomy_solver.solve(bp))


@test("antler graph with a cycle is rejected")
def _():
    bp = copy.deepcopy(BP); bp["params"]["antlers"]["edges"].append(["B2", "P4"]); bp["params"]["antlers"]["widths"].append(0.2)
    bp["params"]["antlers"]["materials"].append("cyan")
    raises(lambda: anatomy_solver.solve(bp))


@test("V5 blueprint version is not accepted as v6 (no silent overwrite)")
def _():
    bp = copy.deepcopy(BP); bp["version"] = "5.0"
    assert any("version" in e for e in bv.validate_v6(bp))


@test("example blueprint: valid, grounded, all hard gates pass")
def _():
    assert bv.validate_v6(BP) == []
    rep, res = qa_v6.evaluate(BP, "final", ROOT)
    assert not rep["hard_failures"], rep["hard_failures"]
    assert rep["approval_status"] == "NOT_APPROVED"


for n, ok, msg in results: print(("PASS " if ok else "FAIL ") + n + ("" if ok else f"  -> {msg}"))
print("ALL PASSED" if all(ok for _, ok, _ in results) else f"{sum(not ok for _, ok, _ in results)} FAILED")
sys.exit(0 if all(ok for _, ok, _ in results) else 1)
