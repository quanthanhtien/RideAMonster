"""One command: reference image (already calibrated) + V6 blueprint -> finished monster in the locked style.

    python -I -X utf8 tools/make_monster_from_ref.py <blueprint.json> <out_dir> <ExportName> [--palette] [--sweeps 8] [--no-fit]
           [--blender D:\\dev\\toolGame\\blender.exe] [--voxel 0.055] [--tris 1150]

Steps (stops at the first failure and says why):
  1. --palette: tools/extract_palette.py on the blueprint's reference dir -> palette written into the blueprint
  2. fit: tools/fit_to_mesh_target.py (2D reference mode, rule-aware, style-lock body-plan priors)
  3. qa: qa_v6.evaluate -> hard failures stop the run (landmark NME vs unverified hand annotations is reported only)
  4. style pass: tools/stylize_from_blueprint.py in headless Blender -> FBX + .blend + renders + rig + re-import check
  5. style check: tools/measure_style.py + validation/style_validator.py (with the blueprint's body plan priors)
Writes <out_dir>/make_report.json. The result is a CANDIDATE: it still needs the user's approval.
"""
import json
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path[:0] = [os.path.join(ROOT, "generator"), os.path.join(ROOT, "validation")]


def opt(a, k, d):
    return a[a.index(k) + 1] if k in a else d


def run(cmd):
    print(">", " ".join(cmd)[:200], flush=True)
    r = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    return r.returncode, r.stdout + r.stderr


def main(a):
    bp_path, out, name = os.path.abspath(a[0]), os.path.abspath(a[1]), a[2]
    blender = opt(a, "--blender", r"D:\dev\toolGame\blender.exe")
    py = sys.executable
    os.makedirs(out, exist_ok=True)
    rep = {"blueprint": bp_path, "steps": {}}
    bp = json.load(open(bp_path, encoding="utf-8"))
    ref_dir = os.path.dirname(os.path.join(ROOT, bp["reference_manifest"]["calibration"]))
    if "--palette" in a:
        code, log = run([py, "-I", "-X", "utf8", os.path.join(ROOT, "tools", "extract_palette.py"), ref_dir, "--write", bp_path])
        rep["steps"]["palette"] = {"ok": code == 0, "log": log[-600:]}
        if code: return finish(rep, out, "palette extraction failed")
    if "--no-fit" not in a:
        code, log = run([py, "-I", "-X", "utf8", os.path.join(ROOT, "tools", "fit_to_mesh_target.py"), bp_path, "--sweeps", opt(a, "--sweeps", "8"), "--res", "192"])
        rep["steps"]["fit"] = {"ok": code == 0, "log": log[-900:]}
        if code: return finish(rep, out, "fit failed")
    import qa_v6
    bp = json.load(open(bp_path, encoding="utf-8"))
    qa, res = qa_v6.evaluate(bp, "final", ROOT, out_dir=os.path.join(out, "qa"))
    rep["steps"]["qa"] = {"status": qa["status"], "iou": {k: v["iou"] for k, v in qa["validators"]["silhouette"]["views"].items()},
                          "hard_failures": qa["hard_failures"], "stage_failures": qa["stage_failures"]}
    if qa["hard_failures"]: return finish(rep, out, "hard QA failures - fix the blueprint first")
    code, log = run([blender, "--background", "--factory-startup", "--python", os.path.join(ROOT, "tools", "stylize_from_blueprint.py"), "--",
                     bp_path, out, name, opt(a, "--voxel", "0.055"), opt(a, "--tris", "1150"), opt(a, "--chamfer", "0")])
    line = next((l for l in log.splitlines() if l.startswith("STYLIZE")), None)
    sty = json.loads(line[7:]) if line else {}
    rep["steps"]["style_pass"] = {"ok": bool(line) and not sty.get("errors"), "errors": sty.get("errors"), "mesh": sty.get("mesh"),
                                  "reimport": sty.get("reimport"), "fbx": sty.get("fbx"), "renders": sty.get("renders")}
    if not rep["steps"]["style_pass"]["ok"]: return finish(rep, out, "style pass failed: " + log[-600:])
    mj = os.path.join(out, "style_measured.json")
    code, log = run([blender, "--background", "--factory-startup", "--python", os.path.join(ROOT, "tools", "measure_style.py"), "--",
                     os.path.join(out, f"{name}.blend"), mj, str(res["H_m"])])
    import style_validator
    sv = style_validator.check(json.load(open(mj, encoding="utf-8")), body_plan=bp.get("body_plan"), ref_shares=bp.get("palette_shares_ref"))
    rep["steps"]["style_check"] = sv
    return finish(rep, out, None if sv["pass"] else "style lock check failed")


def finish(rep, out, error):
    rep["status"] = "CANDIDATE_AWAITING_USER_APPROVAL" if error is None else "FAILED"
    rep["error"] = error
    json.dump(rep, open(os.path.join(out, "make_report.json"), "w", encoding="utf-8"), indent=2, default=str)
    print(rep["status"], error or "")
    return 0 if error is None else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
